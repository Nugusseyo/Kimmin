using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using JCJ.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace JCJ.Tests
{
    /// <summary>인스펙터에서 약점을 배치하는 도구.</summary>
    public sealed class EditorToolTests : EnemyTestBase
    {
        [Test]
        public void Placer_FindsSurface_AndUndoRemovesWeakPoint()
        {
            var enemy = CreateEnemy();
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.SetParent(enemy.transform, false);
            cube.transform.localScale = new Vector3(2f, 2f, 2f);

            var ray = new Ray(new Vector3(0.3f, 0.2f, 5f), Vector3.back);
            Assert.IsTrue(WeakPointPlacer.TryPickSurface(enemy, ray, out var point, out _));
            Assert.AreEqual(1f, point.z, 0.001f);
            Assert.IsFalse(WeakPointPlacer.TryPickSurface(enemy, new Ray(Vector3.one * 9f, Vector3.up), out _, out _));

            Undo.IncrementCurrentGroup();
            WeakPointPlacer.Create(enemy, point);
            Assert.AreEqual(1, enemy.GetComponentsInChildren<EnemyWeakPoint>().Length);
            Undo.PerformUndo();
            Assert.AreEqual(0, enemy.GetComponentsInChildren<EnemyWeakPoint>().Length);
        }

        [Test]
        public void Placer_DeleteAlsoRemovesFromChargeList()
        {
            var enemy = CreateEnemy();
            var charge = enemy.gameObject.AddComponent<ChargePattern>();
            var first = WeakPointPlacer.Create(enemy, Vector3.up);
            var second = WeakPointPlacer.Create(enemy, Vector3.up * 2f);
            charge.weakPoints = new[] { first, second };

            WeakPointPlacer.Delete(enemy, first);
            CollectionAssert.AreEqual(new[] { second }, charge.weakPoints);
        }

        [Test]
        public void Placer_WarnsOnlyWhenBodyHidesWeakPoint()
        {
            var enemy = CreateEnemy();
            var weakPoint = WeakPointPlacer.Create(enemy, new Vector3(0f, 1f, 0.3f));
            Assert.IsFalse(WeakPointPlacer.IsBuried(enemy, weakPoint));
            weakPoint.transform.position = new Vector3(0f, 1f, -0.3f);
            Assert.IsTrue(WeakPointPlacer.IsBuried(enemy, weakPoint), "몸통 뒤에 있으면 앞에서 쏴도 맞지 않는다");
        }

        [Test]
        public void Placer_FindsHeadBoneOnUnreadableSkinnedModel()
        {
            var enemy = CopyEnemy("Enemy_Flyer");
            var body = enemy.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert.IsFalse(body.sharedMesh.isReadable, "읽을 수 없는 메시에서도 되는지 보는 테스트다");
            var head = System.Array.Find(body.bones, bone => bone.name == "Head");

            var target = head.position + Vector3.up * 0.15f;
            Assert.IsTrue(WeakPointPlacer.TryPickSurface(enemy, new Ray(target + Vector3.forward * 10f, Vector3.back),
                out var point, out var picked));
            Assert.AreSame(head, picked);
            Assert.AreEqual(target.x, point.x, 0.001f);
            Assert.That(point.z - head.position.z, Is.InRange(0.01f, 0.6f), "얼굴 앞면에 붙는다");
        }

        [Test]
        public void Placer_FollowsThePoseShownInTheEditor()
        {
            var enemy = CopyEnemy("Enemy_Rusher");
            var head = System.Array.Find(enemy.GetComponentInChildren<SkinnedMeshRenderer>().bones,
                bone => bone.name == "Head");
            var ray = new Ray(head.position + new Vector3(0f, 0.15f, 10f), Vector3.back);
            Assert.IsTrue(WeakPointPlacer.TryPickSurface(enemy, ray, out var before, out _));

            head.position += Vector3.forward;
            Assert.IsTrue(WeakPointPlacer.TryPickSurface(enemy, ray, out var after, out _));
            Assert.AreEqual(before.z + 1f, after.z, 0.01f, "본을 움직이면 보이는 표면도 함께 움직인다");
        }

        [Test]
        public void Placer_DuplicateOfChargeWeakPoint_AlsoOpensInGame()
        {
            var enemy = CreateEnemy();
            var charge = enemy.gameObject.AddComponent<ChargePattern>();
            var source = WeakPointPlacer.Create(enemy, Vector3.up);
            source.alwaysExposed = false;
            Assert.IsTrue(WeakPointPlacer.NeverOpens(enemy, source));

            charge.weakPoints = new[] { source };
            var copy = WeakPointPlacer.Duplicate(enemy, source);
            CollectionAssert.AreEqual(new[] { source, copy }, charge.weakPoints);
            Assert.IsFalse(WeakPointPlacer.NeverOpens(enemy, copy));
        }

        [Test]
        public void Placer_MovedWeakPoint_FollowsTheNewPart()
        {
            var enemy = CopyEnemy("Enemy_Flyer");
            var weakPoint = enemy.GetComponentInChildren<EnemyWeakPoint>();
            Assert.AreEqual("Head", weakPoint.followBone.name);

            var leg = System.Array.Find(enemy.GetComponentInChildren<SkinnedMeshRenderer>().bones,
                bone => bone.name == "LowerLeg.R");
            WeakPointPlacer.Move(enemy, weakPoint, leg.position + Vector3.down * 0.2f);
            Assert.AreSame(leg, weakPoint.followBone);
        }

        [Test]
        public void Checker_FindsWhatWasBroken()
        {
            var enemy = CopyEnemy("Enemy_Shooter");
            Assert.IsEmpty(EnemyChecker.Check(enemy));

            enemy.GetComponent<ProjectileAttack>().muzzle = null;
            enemy.data = Track(Object.Instantiate(enemy.Data));
            enemy.data.Tip = "";
            enemy.data.Shouts = new[] { "야!", " " };
            enemy.GetComponentInChildren<BoxCollider>().isTrigger = true;
            var buried = WeakPointPlacer.Create(enemy, new Vector3(0f, 1f, -0.2f), enemy.transform, 0.1f);
            buried.alwaysExposed = false;
            enemy.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh = null;

            var problems = EnemyChecker.Check(enemy);
            foreach (var expected in new[]
                         { "muzzle", "Tip", "Shouts", "Is Trigger", "몸통 판정에 먼저", "열리지 않는", "메시가 없다" })
                Assert.IsTrue(problems.Exists(item => item.Contains(expected)),
                    $"'{expected}'을 찾지 못했다\n{string.Join("\n", problems)}");
            Assert.AreEqual(7, problems.Count, string.Join("\n", problems));
        }

        [Test]
        public void Installer_AimsAtThePlayer_AndFacesTheSameWay()
        {
            var system = CreateSystem(out var spawner);
            var player = CreateHealth("Player", 100f).transform;
            player.SetPositionAndRotation(new Vector3(3f, 1f, -6f), Quaternion.Euler(0f, 90f, 0f));
            var aim = CreateChild(player, "AimPoint");
            var barricade = CreateHealth("Barricade", 100f).transform;

            LogAssert.Expect(LogType.Log, new Regex("^'Player'"));
            EnemySystemInstaller.ConnectPlayer(system, spawner, new[] { barricade, player });
            Assert.AreSame(aim, spawner.targetPoint, "발밑이 아니라 조준점을 노린다");
            Assert.AreEqual(player.position, system.position);
            Assert.Less(Vector3.Angle(player.forward, spawner.transform.forward), 0.1f, "적은 플레이어 앞에서 온다");
        }

        [Test]
        public void Installer_WithoutPlayer_AddsTemporaryOne()
        {
            var system = CreateSystem(out var spawner);
            EnemySystemInstaller.ConnectPlayer(system, spawner, new Transform[0]);
            Track(spawner.targetPoint.root.gameObject);
            Assert.IsTrue(spawner.targetPoint.GetComponentInParent<JCJ.Testing.TestPlayer>());
            Assert.Greater(spawner.targetPoint.position.y, 1f);
        }

        [Test]
        public void Installer_TellsWhatItTookForThePlayer()
        {
            var system = CreateSystem(out var spawner);
            var barricade = CreateHealth("Barricade", 100f).transform;
            LogAssert.Expect(LogType.Log, new Regex("^'Barricade'"));
            LogAssert.Expect(LogType.Warning, new Regex("AimPoint"));
            EnemySystemInstaller.ConnectPlayer(system, spawner, new[] { barricade });
            Assert.AreSame(barricade, spawner.targetPoint);
        }

        [Test]
        public void Installer_LeavesTheChoiceWhenItCannotTellThePlayer()
        {
            var system = CreateSystem(out var spawner);
            LogAssert.Expect(LogType.Warning, new Regex("고르지 못했습니다"));
            EnemySystemInstaller.ConnectPlayer(system, spawner,
                new[] { CreateHealth("Player", 100f).transform, CreateHealth("Barricade", 100f).transform });
            Assert.IsFalse(spawner.targetPoint);
        }

        [Test]
        public void Readme_NamesOnlyExistingMenusAndEveryEvent()
        {
            var text = File.ReadAllText("Assets/0.Works/JCJ/README.md");
            var menus = TypeCache.GetMethodsWithAttribute<MenuItem>()
                .SelectMany(method => method.GetCustomAttributes(typeof(MenuItem), false))
                .Select(item => ((MenuItem)item).menuItem).Where(path => path.StartsWith("JCJ/")).Distinct();
            CollectionAssert.AreEquivalent(menus, Regex.Matches(text, @"\*\*JCJ > (.+?)\*\*")
                .Select(match => "JCJ/" + match.Groups[1].Value).Distinct());
            CollectionAssert.AreEquivalent(typeof(EnemyEvents).GetEvents().Select(item => item.Name),
                Regex.Matches(text, @"EnemyEvents\.([A-Z]\w+)").Select(match => match.Groups[1].Value).Distinct());
        }

        [Test]
        public void TestHud_SummonsEliteSkipsWaveAndKillsAll()
        {
            var spawner = CreateSpawner();
            var director = CreateObject("Director").AddComponent<SurvivalDirector>();
            director.spawner = spawner;
            director.config = Track(ScriptableObject.CreateInstance<SurvivalConfig>());
            director.config.phases = new[]
                { new SurvivalConfig.Phase(), new SurvivalConfig.Phase { startTime = 40f }, new SurvivalConfig.Phase { startTime = 90f } };
            var hud = CreateObject("Hud").AddComponent<JCJ.Testing.EnemyTestHud>();
            hud.spawner = spawner;
            hud.director = director;
            hud.spawnPrefabs = new[] { CreateMelee() };

            hud.Summon(0, true);
            hud.Summon(0, false);
            Assert.AreEqual(1, System.Linq.Enumerable.Count(spawner.ActiveEnemies, enemy => enemy.IsElite));
            hud.KillAll();
            Assert.AreEqual(2, Events.Killed.Count);

            foreach (var expected in new[] { 40f, 90f, 90f })
            {
                hud.SkipToNextWave();
                Assert.AreEqual(expected, director.Elapsed);
            }
        }

        private Transform CreateSystem(out EnemySpawner spawner)
        {
            var system = CreateObject("System").transform;
            spawner = CreateChild(system, "Spawner").gameObject.AddComponent<EnemySpawner>();
            return system;
        }

        private Enemy CopyEnemy(string name) => Track(Object.Instantiate(
            AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyChecker.PrefabFolder}/{name}.prefab"))).GetComponent<Enemy>();
    }
}
