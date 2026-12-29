using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace JCJ.Editor
{
    /// <summary>
    /// 적의 외형만 새 모델로 바꾼다. 소품은 새 모델의 같은 부위로 옮기고, 옛 모델의 본을 가리키던 칸을 다시 잇는다.
    /// 잇지 못한 것은 목록으로 돌려준다.
    /// </summary>
    internal sealed class ModelSwapper
    {
        private const string UndoName = "적 외형 바꾸기";

        private readonly List<string> problems = new List<string>();
        private readonly HashSet<Transform> props = new HashSet<Transform>();
        private readonly Enemy enemy;
        private readonly Transform visual;
        private readonly Animator oldAnimator;
        private readonly Transform oldModel;
        private readonly BodyMap oldBody;
        private Transform newModel;
        private Animator newAnimator;
        private BodyMap newBody;

        private ModelSwapper(Enemy enemy)
        {
            this.enemy = enemy;
            visual = enemy.GetComponent<EnemyView>().visual;
            oldAnimator = visual.GetComponentInChildren<Animator>(true);
            oldModel = oldAnimator.transform;
            while (oldModel.parent != visual) oldModel = oldModel.parent;
            oldBody = new BodyMap(oldAnimator);
        }

        /// <summary>프리팹의 사본에서 외형을 바꿔 path에 저장한다. path가 원본과 다르면 원본은 바뀌지 않는다.</summary>
        internal static List<string> SaveSwapped(Enemy prefab, GameObject model, RuntimeAnimatorController controller,
            string path)
        {
            var root = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(prefab));
            Undo.IncrementCurrentGroup();
            try
            {
                var problems = Swap(root.GetComponent<Enemy>(), model, controller, path);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                return problems;
            }
            finally
            {
                // 곧 사라질 사본의 기록이 사용자의 Ctrl+Z에 남지 않게 한다.
                Undo.RevertAllInCurrentGroup();
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>열려 있는 적의 외형을 바꾼다. Undo 한 번으로 되돌아간다.</summary>
        /// <param name="controller">비우면 지금 동작을 그대로 쓴다. 새 모델이 Humanoid면 그에 맞게 옮긴 것을 만든다</param>
        /// <param name="prefabPath">옮긴 동작을 옆에 저장할 프리팹 경로</param>
        internal static List<string> Swap(Enemy enemy, GameObject model, RuntimeAnimatorController controller,
            string prefabPath)
        {
            Undo.SetCurrentGroupName(UndoName);
            var swapper = new ModelSwapper(enemy);
            swapper.Run(model, controller, System.IO.Path.ChangeExtension(prefabPath, "controller"));
            return swapper.problems;
        }

        private bool IsHumanoid => newAnimator.avatar && newAnimator.avatar.isHuman;

        private void Run(GameObject model, RuntimeAnimatorController controller, string controllerPath)
        {
            var group = Undo.GetCurrentGroup();
            CreateModel(model);
            // 만들기와 소품 옮기기가 한 묶음이면, 취소할 때 새 모델로 옮긴 소품까지 함께 지워진다. 나눴다가 끝에서 합친다.
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(UndoName);
            // 동작은 옛 모델이 온전할 때 옮긴다.
            var motion = controller ? controller : CarryMotion(controllerPath);
            FindProps();
            MatchProportions();
            MatchHeight();
            MatchFootsteps(motion);

            var weakPoints = enemy.GetComponentsInChildren<EnemyWeakPoint>(true)
                .Where(item => item.followBone).Select(item => (item, FindCarry(item.followBone))).ToArray();
            foreach (var prop in props) MoveProp(prop);
            foreach (var component in enemy.GetComponentsInChildren<Component>(true)) Reconnect(component);
            foreach (var (weakPoint, carry) in weakPoints)
            {
                if (carry is not { } matrix) continue;
                Undo.RecordObject(weakPoint.transform, UndoName);
                weakPoint.transform.position = matrix.MultiplyPoint3x4(weakPoint.transform.position);
            }

            var outfits = enemy.GetComponent<EnemyView>().outfits;
            if (outfits.Length > 0 && !newModel.GetComponentsInChildren<Renderer>(true).Any(item =>
                    !IsInProp(item.transform) && outfits.Contains(item.sharedMaterial)))
                problems.Add("EnemyView의 Outfits: 새 모델이 쓰는 머티리얼이 목록에 없어 옷 색이 무작위로 바뀌지 않는다. " +
                             "색을 바꾸려면 새 모델의 머티리얼로 목록을 다시 채운다");

            SetController(motion);
            newAnimator.applyRootMotion = false;
            newAnimator.cullingMode = oldAnimator.cullingMode;
            RecordChanges();
            Undo.DestroyObjectImmediate(oldModel.gameObject);
            Undo.CollapseUndoOperations(group);
        }

        // 컨트롤러를 넣으면 본이 모델 파일에 저장된 자세로 돌아간다. 바로 세운 자세와 체형을 되살린다.
        private void SetController(RuntimeAnimatorController controller)
        {
            var pose = newModel.GetComponentsInChildren<Transform>(true).Where(item => !IsInProp(item))
                .Select(item => (item, item.localPosition, item.localRotation, item.localScale)).ToArray();
            newAnimator.runtimeAnimatorController = controller;
            foreach (var (item, position, rotation, scale) in pose)
            {
                item.SetLocalPositionAndRotation(position, rotation);
                item.localScale = scale;
            }
        }

        // 새 모델은 프리팹 안의 프리팹이라, 바꾼 값을 알려 주지 않으면 저장할 때 모델 파일의 값으로 돌아간다.
        private void RecordChanges()
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(newAnimator);
            foreach (var item in newModel.GetComponentsInChildren<Transform>(true))
            {
                if (IsInProp(item)) continue;
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
                PrefabUtility.RecordPrefabInstancePropertyModifications(item.gameObject);
            }
        }

        private void CreateModel(GameObject model)
        {
            newModel = ((GameObject)PrefabUtility.InstantiatePrefab(model, visual)).transform;
            newModel.localPosition = Vector3.zero;
            Undo.RegisterCreatedObjectUndo(newModel.gameObject, UndoName);
            // 모델에 딸려 온 판정이 있으면 Hitbox 밖에서도 맞는다.
            foreach (var body in newModel.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
            foreach (var body in newModel.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(body);
            foreach (var item in newModel.GetComponentsInChildren<Transform>(true))
                item.gameObject.layer = oldModel.gameObject.layer;

            newAnimator = newModel.GetComponentInChildren<Animator>(true);
            if (!newAnimator) newAnimator = newModel.gameObject.AddComponent<Animator>();
            newBody = new BodyMap(newAnimator);
            if (!IsHumanoid)
            {
                if (newBody.Bones.Count == 0)
                    problems.Add("새 모델이 Humanoid가 아니다. 소품, 약점, 발소리가 따라갈 본을 찾지 못하고 걷기, 공격, 죽는 " +
                                 "동작이 나오지 않는다. 모델 파일의 Rig > Animation Type을 Humanoid로 바꾸고 다시 실행한다");
                return;
            }
            StandInTPose();
            var hips = newBody.Find(HumanBodyBones.RightUpperLeg).position
                       - newBody.Find(HumanBodyBones.LeftUpperLeg).position;
            var facing = Vector3.ProjectOnPlane(Vector3.Cross(hips, Vector3.up), Vector3.up);
            newModel.rotation = Quaternion.FromToRotation(facing, visual.forward) * newModel.rotation;
        }

        // 파일에 저장된 자세는 동작 도중의 한 장면일 수 있다. 아바타에 적힌 기준 자세로 세워야 키와 위치를 잴 수 있다.
        private void StandInTPose()
        {
            var bones = newAnimator.GetComponentsInChildren<Transform>(true).Where(bone => bone != newAnimator.transform)
                .ToLookup(bone => bone.name);
            foreach (var pose in newAnimator.avatar.humanDescription.skeleton)
                foreach (var bone in bones[pose.name])
                {
                    bone.SetLocalPositionAndRotation(pose.position, pose.rotation);
                    bone.localScale = pose.scale;
                }
        }

        private RuntimeAnimatorController CarryMotion(string path)
        {
            var current = oldAnimator.runtimeAnimatorController;
            var isGeneric = !(oldAnimator.avatar && oldAnimator.avatar.isHuman);
            return IsHumanoid && isGeneric && oldBody.Bones.Count > 0
                ? HumanoidClipBaker.CreateController(oldAnimator, path)
                : current;
        }

        // 소품은 모델 파일에 없던 것 가운데 몸 메시를 뺀 나머지다.
        private void FindProps()
        {
            foreach (var item in oldModel.GetComponentsInChildren<Transform>(true))
                if (PrefabUtility.IsAddedGameObjectOverride(item.gameObject) && !IsInProp(item)
                    && !item.GetComponentInChildren<SkinnedMeshRenderer>(true)) props.Add(item);
        }

        private void MatchProportions()
        {
            if (!enemy.TryGetComponent<BodyProportions>(out var proportions)) return;
            foreach (var part in proportions.parts)
                if (part.bone && FindBone(part.bone) is { } bone && bone) bone.localScale = Vector3.one * part.scale;
            problems.Add("BodyProportions의 Parts: 옛 모델에 맞춘 체형 보정이 새 모델에도 걸린다. " +
                         "모델 그대로의 체형을 원하면 목록을 비운다");
        }

        private void MatchHeight()
        {
            var before = MeasureBody(oldModel);
            var after = MeasureBody(newModel);
            if (after.size.y <= 0f)
            {
                problems.Add("새 모델에 보이는 메시가 없어 키를 맞추지 못했다");
                return;
            }
            newModel.localScale *= before.size.y / after.size.y;
            newModel.position += Vector3.up * (before.min.y - MeasureBody(newModel).min.y);
        }

        // 발목 높이와 보폭이 모델마다 달라, 걷는 동안 발이 오르내리는 범위 안에서 같은 비율로 맞춘다.
        private void MatchFootsteps(RuntimeAnimatorController motion)
        {
            if (!enemy.TryGetComponent<BossFootsteps>(out var footsteps)) return;
            var foot = footsteps.feet.FirstOrDefault(item => item);
            var newFoot = foot ? FindBone(foot) : null;
            if (!newFoot) return;
            var before = MeasureStep(oldAnimator, oldAnimator.runtimeAnimatorController, foot);
            var after = MeasureStep(newAnimator, motion, newFoot);
            if (before.size <= 0f || after.size <= 0f)
            {
                problems.Add("BossFootsteps의 Lift Height, Plant Height: 걷는 동작에서 발이 움직이지 않아 맞추지 못했다. " +
                             "발소리가 나지 않으면 직접 맞춘다");
                return;
            }
            Undo.RecordObject(footsteps, UndoName);
            footsteps.liftHeight = after.low + (footsteps.liftHeight - before.low) / before.size * after.size;
            footsteps.plantHeight = after.low + (footsteps.plantHeight - before.low) / before.size * after.size;
        }

        private (float low, float size) MeasureStep(Animator animator, RuntimeAnimatorController controller, Transform foot)
        {
            var walk = FindMotion(controller, "Move");
            if (!walk) return default;
            var copy = Object.Instantiate(animator.gameObject, animator.transform.parent);
            var copiedFoot = copy.transform.Find(AnimationUtility.CalculateTransformPath(foot, animator.transform));
            var low = float.MaxValue;
            var high = float.MinValue;
            const int samples = 30;
            for (var i = 0; i < samples; i++)
            {
                walk.SampleAnimation(copy, walk.length * i / samples);
                var height = copiedFoot.position.y - enemy.transform.position.y;
                low = Mathf.Min(low, height);
                high = Mathf.Max(high, height);
            }
            Object.DestroyImmediate(copy);
            return (low, high - low);
        }

        private static AnimationClip FindMotion(RuntimeAnimatorController controller, string state)
        {
            var replaced = controller as AnimatorOverrideController;
            var original = (AnimatorController)(replaced ? replaced.runtimeAnimatorController : controller);
            var clip = original.layers[0].stateMachine.states.FirstOrDefault(item => item.state.name == state).state?.motion
                as AnimationClip;
            return replaced && clip ? replaced[clip] : clip;
        }

        private Bounds MeasureBody(Transform model)
        {
            Bounds? total = null;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                if (IsInProp(renderer.transform)) continue;
                using var surface = new RendererSurface(renderer);
                foreach (var vertex in surface.Vertices)
                {
                    var point = surface.ToWorld.MultiplyPoint3x4(vertex);
                    var bounds = total ?? new Bounds(point, Vector3.zero);
                    bounds.Encapsulate(point);
                    total = bounds;
                }
            }
            return total ?? default;
        }

        private void MoveProp(Transform prop)
        {
            var oldBone = prop.parent;
            var bone = FindBone(oldBone);
            var carry = FindCarry(oldBone);
            var position = prop.position;
            var rotation = prop.rotation;
            var size = prop.lossyScale.x;
            Undo.SetTransformParent(prop, bone ? bone : newModel, UndoName);
            Undo.RecordObject(prop, UndoName);
            if (carry is { } matrix)
            {
                position = matrix.MultiplyPoint3x4(position);
                rotation = matrix.rotation * rotation;
            }
            else
            {
                problems.Add($"{Path(prop)}: 붙어 있던 '{oldBone.name}' 자리를 찾지 못해 새 모델에 고정했다. " +
                             "알맞은 본의 자식으로 옮긴다");
            }
            prop.SetPositionAndRotation(position, rotation);
            prop.localScale = Vector3.one * (size / prop.parent.lossyScale.x);
        }

        private void Reconnect(Component component)
        {
            if (component is Transform || component.transform.IsChildOf(newModel) && !IsInProp(component.transform)
                || component.transform.IsChildOf(oldModel)) return;
            var serialized = new SerializedObject(component);
            var property = serialized.GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                var target = property.objectReferenceValue switch
                {
                    GameObject item => item.transform,
                    Component item => item.transform,
                    _ => null,
                };
                if (!target || !target.IsChildOf(oldModel)) continue;
                var bone = property.objectReferenceValue is Transform ? FindBone(target) : null;
                property.objectReferenceValue = bone;
                if (!bone) problems.Add($"{Path(component.transform)}의 {component.GetType().Name} > " +
                                        $"{property.propertyPath.Replace(".Array.data", "")}: 옛 모델의 " +
                                        $"'{target.name}'을 가리켰다. 새 모델에서 골라 넣는다");
            }
            serialized.ApplyModifiedProperties();
        }

        private bool IsInProp(Transform item) => props.Any(item.IsChildOf);

        /// <summary>옛 모델의 본과 같은 부위의 새 본. 없으면 null.</summary>
        private Transform FindBone(Transform oldBone)
        {
            if (oldBone == oldModel) return newModel;
            if (!IsHumanoid)
                return newAnimator.transform.Find(AnimationUtility.CalculateTransformPath(oldBone, oldAnimator.transform));
            return oldBody.TryGetPart(oldBone, out var part) ? newBody.Find(part) : null;
        }

        /// <summary>옛 본을 기준으로 놓인 것을 새 본의 같은 자리로 옮기는 행렬. 새 본이 없으면 null.</summary>
        private Matrix4x4? FindCarry(Transform oldBone)
        {
            var bone = FindBone(oldBone);
            if (!bone) return null;
            // 뼈대가 같으면 본의 축도 같다.
            if (!IsHumanoid || oldBone == oldModel) return bone.localToWorldMatrix * oldBone.worldToLocalMatrix;
            oldBody.TryGetPart(oldBone, out var part);
            var from = Matrix4x4.TRS(oldBody.Anchor(part), oldBody.Facing(part, enemy.transform), Vector3.one);
            return Matrix4x4.TRS(newBody.Anchor(part), newBody.Facing(part, enemy.transform), Vector3.one) * from.inverse;
        }

        private string Path(Transform item) =>
            item == enemy.transform ? enemy.name : AnimationUtility.CalculateTransformPath(item, enemy.transform);
    }
}
