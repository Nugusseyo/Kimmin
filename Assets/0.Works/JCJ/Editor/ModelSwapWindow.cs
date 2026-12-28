using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JCJ.Editor
{
    /// <summary>적 프리팹의 외형을 새 모델로 바꾸고, 직접 손볼 것을 보여주는 창.</summary>
    internal sealed class ModelSwapWindow : EditorWindow
    {
        [SerializeField] private Enemy enemy;
        [SerializeField] private GameObject model;
        [SerializeField] private RuntimeAnimatorController controller;

        private readonly List<string> problems = new List<string>();
        private Enemy result;
        private Vector2 scroll;

        [MenuItem("JCJ/적 외형 바꾸기")]
        private static void Open()
        {
            var window = GetWindow<ModelSwapWindow>("적 외형 바꾸기");
            if (Selection.activeGameObject && Selection.activeGameObject.TryGetComponent<Enemy>(out var selected)
                && EditorUtility.IsPersistent(selected)) window.enemy = selected;
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox("이동, 공격, 판정, 소리는 그대로 두고 모델만 바꿉니다. " +
                                    "새 모델은 Rig가 Humanoid여야 모든 동작과 소품이 이어집니다.", MessageType.Info);
            enemy = (Enemy)EditorGUILayout.ObjectField("적 프리팹", enemy, typeof(Enemy), false);
            model = (GameObject)EditorGUILayout.ObjectField("새 모델", model, typeof(GameObject), false);
            controller = (RuntimeAnimatorController)EditorGUILayout.ObjectField(
                new GUIContent("Animator Controller", "비우면 지금 동작을 새 모델에 맞게 옮긴다"),
                controller, typeof(RuntimeAnimatorController), false);

            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            var opened = stage ? stage.prefabContentsRoot.GetComponent<Enemy>() : null;
            using (new EditorGUI.DisabledScope(!model || Application.isPlaying))
            {
                using (new EditorGUI.DisabledScope(!enemy))
                    if (GUILayout.Button("새 프리팹으로 저장...", GUILayout.Height(28))) Save();
                using (new EditorGUI.DisabledScope(!opened))
                    if (GUILayout.Button(opened ? $"열려 있는 {opened.name}에 적용 (Ctrl+Z로 되돌림)"
                            : "열려 있는 프리팹에 적용 (먼저 적 프리팹을 연다)")) ApplyTo(opened, stage);
            }
            DrawResult();
        }

        private void Save()
        {
            var original = AssetDatabase.GetAssetPath(enemy);
            var path = EditorUtility.SaveFilePanelInProject("바꾼 적 저장", $"{enemy.name}_{model.name}", "prefab",
                "원본을 고르면 덮어쓸지 다시 묻습니다.", System.IO.Path.GetDirectoryName(original));
            if (path == "") return;
            if (path == original && !EditorUtility.DisplayDialog("원본 덮어쓰기",
                    $"{enemy.name} 원본의 외형이 바뀌고, 이 적이 나오는 모든 곳에 적용됩니다. 되돌리려면 Git을 써야 합니다.",
                    "덮어쓰기", "취소")) return;

            problems.Clear();
            problems.AddRange(ModelSwapper.SaveSwapped(enemy, model, controller, path));
            result = AssetDatabase.LoadAssetAtPath<Enemy>(path);
            problems.AddRange(EnemyChecker.Check(result));
            EditorGUIUtility.PingObject(result);
        }

        private void ApplyTo(Enemy opened, PrefabStage stage)
        {
            if (stage.assetPath == "" || !EditorUtility.DisplayDialog("열린 프리팹에 적용",
                    $"{opened.name}의 외형을 바꿉니다. Auto Save가 켜져 있으면 원본에 바로 저장됩니다.", "적용", "취소")) return;
            problems.Clear();
            problems.AddRange(ModelSwapper.Swap(opened, model, controller, stage.assetPath));
            EditorSceneManager.MarkSceneDirty(stage.scene);
            result = opened;
            problems.AddRange(EnemyChecker.Check(opened));
        }

        private void DrawResult()
        {
            if (!result) return;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(problems.Count == 0 ? $"{result.name}: 모두 이어졌습니다"
                : $"{result.name}: 직접 확인할 것 {problems.Count}개", EditorStyles.boldLabel);
            using var view = new EditorGUILayout.ScrollViewScope(scroll);
            scroll = view.scrollPosition;
            foreach (var problem in problems) EditorGUILayout.HelpBox(problem, MessageType.Warning);
            EditorGUILayout.HelpBox("소품을 쥔 모양과 약점 위치는 프리팹을 열어 눈으로 한 번 확인하세요.", MessageType.None);
        }
    }
}
