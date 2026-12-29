using System.Collections.Generic;
using System.IO;
using System.Linq;
using JCJ.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JCJ.Tests
{
    /// <summary>적의 외형을 새 모델로 바꾸는 도구. 만든 에셋은 임시 폴더에 두었다가 지운다.</summary>
    public sealed class ModelSwapTests : EnemyTestBase
    {
        private const string Parent = "Assets/0.Works/JCJ/Tests";
        private const string Folder = Parent + "/_Temp";

        [OneTimeSetUp]
        public void CreateFolder() => AssetDatabase.CreateFolder(Parent, "_Temp");

        [OneTimeTearDown]
        public void DeleteFolder() => AssetDatabase.DeleteAsset(Folder);

        [Test]
        public void HumanoidModel_TakesOverPropsBonesHeightAndMotion()
        {
            var original = LoadEnemy("Enemy_Boss");
            var before = File.ReadAllText(AssetDatabase.GetAssetPath(original));
            var boss = SaveSwapped(original, CreateHumanoid(), out var problems);

            Assert.AreEqual(before, File.ReadAllText(AssetDatabase.GetAssetPath(original)), "원본은 바뀌지 않는다");
            Assert.IsEmpty(EnemyChecker.Check(boss), "모든 칸이 다시 이어졌다");
            Assert.AreEqual(1, problems.Count, string.Join("\n", problems));
            StringAssert.Contains("BodyProportions", problems[0]);

            var model = boss.GetComponentInChildren<Animator>().transform;
            var feet = boss.GetComponent<BossFootsteps>();
            CollectionAssert.AreEqual(new[] { "LeftFoot", "RightFoot" }, feet.feet.Select(foot => foot.name));
            Assert.Greater(feet.liftHeight, feet.plantHeight);
            Assert.IsTrue(boss.GetComponent<AttackAnnouncer>().source.IsChildOf(FindBone(model, "RightHand")));
            Assert.IsTrue(boss.GetComponent<EnemyView>().stunEffect.transform.IsChildOf(FindBone(model, "Head")));
            var weakPoints = boss.GetComponentsInChildren<EnemyWeakPoint>();
            var oldWeakPoints = original.GetComponentsInChildren<EnemyWeakPoint>();
            for (var i = 0; i < weakPoints.Length; i++)
            {
                if (oldWeakPoints[i].followBone.GetComponent<EnemyProp>())
                {
                    Assert.IsTrue(weakPoints[i].followBone.IsChildOf(FindBone(model, "RightHand")), "새 손에 든 소품을 따라간다");
                    Assert.Less(Vector3.Distance(OnBone(oldWeakPoints[i]), OnBone(weakPoints[i])), 0.01f,
                        "소품의 같은 자리에 붙어 있다");
                    continue;
                }
                Assert.AreEqual("Chest", weakPoints[i].followBone.name, "윗가슴이 없는 모델은 가슴을 따라간다");
                Assert.Less(Vector3.Distance(Offset(oldWeakPoints[i]), Offset(weakPoints[i])), 0.01f,
                    "본에서 떨어진 자리가 원래와 같다");
            }
            Assert.Less(Vector3.Angle(FindBone(model, "Head").position - FindBone(model, "Hips").position, Vector3.up), 1f,
                "구부정하게 저장된 모델도 바로 세운다");
            Assert.AreEqual(MeasureHeight(original), MeasureHeight(boss), 0.02f, "키가 원래와 같다");
            Assert.IsEmpty(model.GetComponentsInChildren<Collider>().Where(part => !part.GetComponentInParent<EnemyProp>()),
                "모델에 딸려 온 콜라이더는 지운다");
        }

        [Test]
        public void SwappedEnemy_StillWalksInAndAttacks()
        {
            var prefab = SaveSwapped(LoadEnemy("Enemy_Shooter"), CreateHumanoid(), out _);
            var enemy = CreateSpawner().SpawnAt(prefab, Vector3.forward * 20f);
            AdvanceUntil(() => Player.Hits.Count == 2, "플레이어를 두 번 때림", enemy);
            Assert.AreEqual(prefab.Data.AttackRange, DistanceToPlayer(enemy), 0.3f);
        }

        [Test]
        public void BakedMotion_MovesTheHumanoidModel()
        {
            var enemy = Track(Object.Instantiate(
                SaveSwapped(LoadEnemy("Enemy_Rusher"), CreateHumanoid(), out _).gameObject));
            var animator = enemy.GetComponentInChildren<Animator>();
            var foot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var heights = new List<float>();
            var walk = animator.runtimeAnimatorController.animationClips.First(clip => clip.name == "Run");
            for (var i = 0; i < 10; i++)
            {
                walk.SampleAnimation(animator.gameObject, walk.length * i / 10f);
                heights.Add(foot.position.y);
            }
            Assert.Greater(heights.Max() - heights.Min(), 0.15f, "걸을 때 발을 든다");

            var fall = animator.runtimeAnimatorController.animationClips.First(clip => clip.name == "Death");
            fall.SampleAnimation(animator.gameObject, fall.length);
            Assert.Less(animator.GetBoneTransform(HumanBodyBones.Head).position.y, 0.6f, "죽으면 바닥에 쓰러진다");
        }

        [Test]
        public void ModelWithoutBones_ListsEverythingThatWasLost()
        {
            var cube = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            var boss = SaveSwapped(LoadEnemy("Enemy_Boss"),
                PrefabUtility.SaveAsPrefabAsset(cube, Folder + "/Cube.prefab"), out var problems);

            foreach (var expected in new[] { "Humanoid가 아니다", "followBone", "feet[0]", "feet[1]", "parts[0].bone", "Prop" })
                Assert.IsTrue(problems.Exists(item => item.Contains(expected)),
                    $"'{expected}'을 알리지 않았다\n{string.Join("\n", problems)}");
            Assert.IsTrue(boss.GetComponent<AttackAnnouncer>().source, "소품과 총구는 남아 공격이 끊기지 않는다");
            Assert.IsTrue(EnemyChecker.Check(boss).Exists(item => item.Contains("뼈대와 맞지 않아")));
        }

        [Test]
        public void SameSkeleton_KeepsPropsExactly_AndUndoRestoresOriginal()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = (GameObject)PrefabUtility.InstantiatePrefab(LoadEnemy("Enemy_Shooter").gameObject, scene);
                PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                var enemy = root.GetComponent<Enemy>();
                var muzzle = enemy.GetComponent<ProjectileAttack>().muzzle;
                var place = muzzle.position;
                var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/0.Works/JCJ/Art/People/Punk.fbx");

                Undo.IncrementCurrentGroup();
                ModelSwapper.Swap(enemy, model, null, Folder + "/Unused.prefab");
                Assert.IsEmpty(EnemyChecker.Check(enemy));
                Assert.AreEqual("Punk", enemy.GetComponentInChildren<Animator>().name);
                Assert.IsTrue(muzzle.IsChildOf(enemy.GetComponentInChildren<Animator>().transform));
                Assert.Less(Vector3.Distance(place, muzzle.position), 0.15f, "총구가 같은 손에 있다");

                Undo.PerformUndo();
                Assert.AreEqual("Farmer", enemy.GetComponentInChildren<Animator>().name);
                Assert.AreEqual(1, enemy.GetComponentsInChildren<Animator>().Length);
                Assert.IsEmpty(EnemyChecker.Check(enemy));
                Assert.Less(Vector3.Distance(place, muzzle.position), 0.001f);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static Enemy SaveSwapped(Enemy prefab, GameObject model, out List<string> problems)
        {
            var path = AssetDatabase.GenerateUniqueAssetPath($"{Folder}/{prefab.name}.prefab");
            problems = ModelSwapper.SaveSwapped(prefab, model, null, path);
            return AssetDatabase.LoadAssetAtPath<Enemy>(path);
        }

        /// <summary>키 1.7m에 팔을 벌리고 뒤를 보고 선, 콜라이더가 붙은 Humanoid 모델. 저장된 자세는 구부정하다.</summary>
        private GameObject CreateHumanoid()
        {
            var root = CreateObject("Humanoid").transform;
            var hips = AddBone(root, "Hips", 0f, 1f);
            var chest = AddBone(AddBone(hips, "Spine", 0f, 1.15f), "Chest", 0f, 1.3f);
            AddBone(AddBone(chest, "Neck", 0f, 1.45f), "Head", 0f, 1.5f);
            foreach (var (side, x) in new[] { ("Left", 1f), ("Right", -1f) })
            {
                var arm = AddBone(chest, side + "UpperArm", x * 0.2f, 1.4f);
                AddBone(AddBone(arm, side + "LowerArm", x * 0.45f, 1.4f), side + "Hand", x * 0.7f, 1.4f);
                var leg = AddBone(hips, side + "UpperLeg", x * 0.1f, 0.95f);
                AddBone(AddBone(leg, side + "LowerLeg", x * 0.1f, 0.52f), side + "Foot", x * 0.1f, 0.1f);
            }
            var body = Track(GameObject.CreatePrimitive(PrimitiveType.Cube)).transform;
            body.SetParent(hips);
            body.position = new Vector3(0f, 0.85f, 0f);
            body.localScale = new Vector3(0.4f, 1.7f, 0.3f);
            body.GetComponent<Renderer>().sharedMaterial =
                AssetDatabase.LoadAssetAtPath<Material>("Assets/0.Works/JCJ/Art/People/Materials/Enemy_A.mat");

            var bones = root.GetComponentsInChildren<Transform>().Where(item => item != body).ToArray();
            var avatar = AvatarBuilder.BuildHumanAvatar(root.gameObject, new HumanDescription
            {
                human = bones.Skip(1).Select(bone => new HumanBone
                {
                    boneName = bone.name,
                    humanName = bone.name,
                    limit = new HumanLimit { useDefaultValues = true },
                }).ToArray(),
                skeleton = bones.Select(bone => new SkeletonBone
                {
                    name = bone.name, position = bone.localPosition, rotation = bone.localRotation, scale = bone.localScale,
                }).ToArray(),
                upperArmTwist = 0.5f, lowerArmTwist = 0.5f, upperLegTwist = 0.5f, lowerLegTwist = 0.5f,
                armStretch = 0.05f, legStretch = 0.05f,
            });
            Assert.IsTrue(avatar.isValid && avatar.isHuman);
            AssetDatabase.CreateAsset(avatar, AssetDatabase.GenerateUniqueAssetPath(Folder + "/Humanoid.asset"));
            root.gameObject.AddComponent<Animator>().avatar = avatar;
            // 동작 도중의 자세로 저장된 모델 파일을 흉내 낸다.
            hips.localRotation = Quaternion.Euler(40f, 20f, 0f);
            chest.localRotation = Quaternion.Euler(0f, 50f, 0f);
            return PrefabUtility.SaveAsPrefabAsset(root.gameObject,
                AssetDatabase.GenerateUniqueAssetPath(Folder + "/Humanoid.prefab"));
        }

        private static Transform AddBone(Transform parent, string name, float x, float y)
        {
            var bone = CreateChild(parent, name);
            bone.position = new Vector3(x, y, 0f);
            return bone;
        }

        private static Vector3 Offset(EnemyWeakPoint weakPoint) =>
            weakPoint.transform.position - weakPoint.followBone.position;

        private static Vector3 OnBone(EnemyWeakPoint weakPoint) =>
            weakPoint.followBone.InverseTransformPoint(weakPoint.transform.position);

        private static Transform FindBone(Transform model, string name) =>
            model.GetComponentsInChildren<Transform>().First(bone => bone.name == name);

        /// <summary>소품을 뺀 몸의 높이.</summary>
        private static float MeasureHeight(Enemy enemy)
        {
            var low = float.MaxValue;
            var high = float.MinValue;
            foreach (var renderer in enemy.GetComponent<EnemyView>().visual.GetComponentsInChildren<Renderer>())
            {
                // 프리팹 파일은 꺼진 것으로 쳐서, true를 넣지 않으면 소품을 찾지 못하고 모자까지 잰다.
                if (renderer.GetComponentInParent<EnemyProp>(true) || renderer.GetComponentInParent<LoopMotion>(true)
                    || renderer.GetComponentInParent<PropSway>(true)) continue;
                using var surface = new RendererSurface(renderer);
                foreach (var vertex in surface.Vertices)
                {
                    var y = surface.ToWorld.MultiplyPoint3x4(vertex).y;
                    low = Mathf.Min(low, y);
                    high = Mathf.Max(high, y);
                }
            }
            return high - low;
        }

        private static Enemy LoadEnemy(string name) =>
            AssetDatabase.LoadAssetAtPath<Enemy>($"{EnemyChecker.PrefabFolder}/{name}.prefab");
    }
}
