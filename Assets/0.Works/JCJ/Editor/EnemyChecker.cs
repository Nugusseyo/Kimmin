using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace JCJ.Editor
{
    /// <summary>적 프리팹에서 오류 없이 조용히 잘못되는 것(빈 참조, 데이터 누락, 판정, 약점, 동작)을 찾는다.</summary>
    internal static class EnemyChecker
    {
        internal const string PrefabFolder = "Assets/0.Works/JCJ/Prefabs";
        private const string MenuPath = "JCJ/적 프리팹 점검";

        // EnemyView가 움직이는 Animator 파라미터.
        private static readonly string[] Parameters =
            { "Attack", "Hit", "Die", "Moving", "Telegraph", "Cheer", "MoveSpeed", "CycleOffset" };

        [MenuItem(MenuPath)]
        private static void CheckAll()
        {
            var count = 0;
            var broken = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (!prefab.TryGetComponent<Enemy>(out var enemy)) continue;
                count++;
                var problems = Check(enemy);
                if (problems.Count == 0) continue;
                broken++;
                Debug.LogWarning($"{prefab.name}: 고칠 것 {problems.Count}개\n- {string.Join("\n- ", problems)}", prefab);
            }
            Debug.Log($"적 프리팹 {count}개 점검: " + (broken == 0 ? "모두 이상 없음" : $"{broken}개에 고칠 것이 있음(위 경고)"));
        }

        /// <returns>고칠 것의 목록. 비어 있으면 바로 게임에 쓸 수 있다</returns>
        internal static List<string> Check(Enemy enemy)
        {
            var problems = FindBrokenReferences(enemy.gameObject);
            if (enemy.Data) CheckData(enemy, problems);
            CheckColliders(enemy, problems);
            CheckWeakPoints(enemy, problems);
            CheckMotion(enemy, problems);
            CheckTint(enemy, problems);
            return problems;
        }

        /// <returns>사라진 스크립트, 지워진 에셋을 가리키거나 비어 있으면 안 되는 참조, 그릴 것이 없는 렌더러</returns>
        internal static List<string> FindBrokenReferences(GameObject root)
        {
            var broken = new List<string>();
            foreach (var item in root.GetComponentsInChildren<Transform>(true))
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject) > 0)
                    broken.Add($"{item.name}: 사라진 스크립트");

            foreach (var component in root.GetComponentsInChildren<Component>(true))
            {
                if (!component) continue;
                var type = component.GetType();
                var isOurs = type.Assembly == typeof(Enemy).Assembly;
                var property = new SerializedObject(component).GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference
                        || property.objectReferenceValue) continue;
                    var isDeleted = property.objectReferenceEntityIdValue != default;
                    // m_로 시작하는 것은 UI의 부모 클래스가 가진 필드다.
                    var isRequired = isOurs && !property.name.StartsWith("m_")
                                     && !CanBeEmpty(type, property.propertyPath.Split('.')[0]);
                    if (isDeleted || isRequired)
                        broken.Add($"{component.name}: {type.Name}의 " +
                                   $"{property.propertyPath.Replace(".Array.data", "")} 칸이 비었다");
                }
            }

            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var mesh = renderer is SkinnedMeshRenderer skinned ? skinned.sharedMesh
                    : renderer.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
                if (renderer is not ParticleSystemRenderer && !mesh) broken.Add($"{renderer.name}: 메시가 없다");
                if (!renderer.sharedMaterial) broken.Add($"{renderer.name}: 머티리얼이 없다");
            }
            return broken;
        }

        // 비워도 되는 칸은 인스펙터 설명(Tooltip이나 Header)에 '비우면 …'이라고 적는다. 그렇지 않으면 꼭 채워야 한다.
        private static bool CanBeEmpty(Type type, string field)
        {
            // 플레이어는 씬에 있으므로 프리팹에서는 비어 있다.
            if (type == typeof(EnemySpawner) && field == nameof(EnemySpawner.targetPoint)) return true;
            // EnemySystem 프리팹이 채운다.
            if (type == typeof(WeakPointHud)
                && field is nameof(WeakPointHud.spawner) or nameof(WeakPointHud.director)) return true;
            var info = type.GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var text = info?.GetCustomAttribute<TooltipAttribute>()?.tooltip
                       + info?.GetCustomAttribute<HeaderAttribute>()?.header;
            return text.Contains("비우") || text.Contains("비워");
        }

        private static void CheckData(Enemy enemy, List<string> problems)
        {
            var data = enemy.Data;
            void Need(bool isFine, string problem)
            {
                if (!isFine) problems.Add($"{data.name} 데이터: {problem}");
            }

            Need(!string.IsNullOrWhiteSpace(data.DisplayName), "Display Name이 비었다");
            Need(!string.IsNullOrWhiteSpace(data.Tip), "Tip이 비어 처음 나올 때 소개하지 않는다");
            Need(HasLines(data.Shouts), "Shouts에 할 말이 없거나 빈 줄이 있다");
            Need(HasLines(data.LastWords), "LastWords에 할 말이 없거나 빈 줄이 있다");
            Need(data.Gold > 0, "Gold가 0이라 처치해도 골드를 주지 않는다");
            Need(data.MoveSpeed > 0f, "Move Speed가 0이라 다가오지 않는다");
            Need(data.Damage > 0f, "Damage가 0이라 맞아도 아프지 않다");
            if (enemy.TryGetComponent<EnemyView>(out var view))
                Need(data.TelegraphTime >= view.attackLead,
                    "Telegraph Time이 EnemyView의 Attack Lead보다 짧아 공격 동작이 끝나기 전에 맞는다");
        }

        private static bool HasLines(string[] lines) => lines.Length > 0 && !lines.Any(string.IsNullOrWhiteSpace);

        private static void CheckColliders(Enemy enemy, List<string> problems)
        {
            var hasBody = false;
            foreach (var part in enemy.GetComponentsInChildren<Collider>(true))
            {
                if (part.isTrigger) problems.Add($"{part.name}: Is Trigger가 켜져 있어 무기가 맞지 않는다");
                if (!part.enabled) problems.Add($"{part.name}: 콜라이더가 꺼져 있다");
                if (part.GetComponent<EnemyWeakPoint>() || part.GetComponent<EnemyShield>()) continue;
                hasBody = true;
                if (enemy.TryGetComponent<EnemyView>(out var view) && view.visual && part.transform.IsChildOf(view.visual))
                    problems.Add($"{part.name}: 모델에 붙은 콜라이더라 Hitbox 밖에서도 맞는다. 지운다");
            }
            if (!hasBody) problems.Add("몸통 콜라이더(Hitbox)가 없어 쏴도 맞지 않는다");
        }

        private static void CheckWeakPoints(Enemy enemy, List<string> problems)
        {
            foreach (var weakPoint in enemy.GetComponentsInChildren<EnemyWeakPoint>(true))
            {
                void Need(bool isFine, string problem)
                {
                    if (!isFine) problems.Add($"{weakPoint.name}({weakPoint.label}): {problem}");
                }

                Need(!weakPoint.followBone || weakPoint.followBone.IsChildOf(enemy.transform),
                    "Follow Bone이 이 적의 본이 아니다");
                Need(weakPoint.damageMultiplier > 1f, "Damage Multiplier가 1이라 몸통과 차이가 없다");
                Need(Mathf.Approximately(weakPoint.radius * 2f, weakPoint.transform.localScale.x),
                    "보이는 크기와 맞는 크기가 다르다. Radius를 다시 넣는다");
                Need(!WeakPointPlacer.NeverOpens(enemy, weakPoint),
                    "열리지 않는 약점이다. Always Exposed를 켜거나 보스 패턴의 Weak Points에 넣는다");
            }

            // 물리 검사는 씬에 있는 것만 할 수 있어 사본을 잠깐 놓는다.
            var copy = Object.Instantiate(enemy, Vector3.down * 1000f, Quaternion.identity);
            foreach (var item in copy.GetComponentsInChildren<Transform>(true))
                item.gameObject.hideFlags = HideFlags.HideAndDontSave;
            foreach (var weakPoint in copy.GetComponentsInChildren<EnemyWeakPoint>(true))
                if (WeakPointPlacer.IsBuried(copy, weakPoint))
                    problems.Add($"{weakPoint.name}({weakPoint.label}): 정면에서 쏘면 몸통 판정에 먼저 막힌다");
            Object.DestroyImmediate(copy.gameObject);
        }

        private static void CheckMotion(Enemy enemy, List<string> problems)
        {
            var animator = enemy.GetComponentInChildren<Animator>(true);
            if (!animator || !animator.runtimeAnimatorController)
            {
                problems.Add("Animator나 Animator Controller가 없어 움직이는 동작이 나오지 않는다");
                return;
            }

            var controller = animator.runtimeAnimatorController;
            var original = (AnimatorController)(controller is AnimatorOverrideController replaced
                ? replaced.runtimeAnimatorController : controller);
            var canStun = enemy.GetComponents<WeakPointPattern>().Any(pattern => pattern.weakPoints.Length > 0);
            var needed = canStun ? Parameters.Append("Stunned") : Parameters;
            var missing = needed.Except(original.parameters.Select(item => item.name)).ToArray();
            if (missing.Length > 0)
                problems.Add($"{original.name} 컨트롤러에 파라미터 {string.Join(", ", missing)}가 없어 그 동작이 나오지 않는다");

            var still = controller.animationClips.Distinct().Where(clip => !CanMove(animator, clip))
                .Select(clip => clip.name).ToArray();
            if (still.Length > 0)
                problems.Add($"동작 {string.Join(", ", still)}이 이 모델의 뼈대와 맞지 않아 움직이지 않는다. " +
                             "모델 파일의 Rig를 Humanoid로 바꾸고 JCJ > 적 외형 바꾸기를 다시 실행한다");
        }

        private static bool CanMove(Animator animator, AnimationClip clip)
        {
            var isHuman = animator.avatar && animator.avatar.isHuman;
            if (clip.isHumanMotion || isHuman) return clip.isHumanMotion && isHuman;
            return AnimationUtility.GetCurveBindings(clip).Any(item => animator.transform.Find(item.path));
        }

        private static void CheckTint(Enemy enemy, List<string> problems)
        {
            if (!enemy.TryGetComponent<EnemyView>(out var view) || !view.visual) return;
            foreach (var material in view.visual.GetComponentsInChildren<Renderer>(true)
                         .SelectMany(item => item.sharedMaterials).Distinct())
                if (material && !material.HasProperty("_Overlay") && !material.HasProperty("_BaseColor"))
                    problems.Add($"{material.name} 머티리얼: 색을 덧입힐 수 없는 셰이더라 맞거나 예고할 때 번쩍이지 않는다. " +
                                 "JCJ/Toon을 쓴다");
        }
    }
}
