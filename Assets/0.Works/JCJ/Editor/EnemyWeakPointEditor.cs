using UnityEditor;
using UnityEngine;

namespace JCJ.Editor
{
    /// <summary>Enemy 인스펙터에서 약점을 모델 표면에 찍고 편집한다.</summary>
    [CustomEditor(typeof(Enemy))]
    internal sealed class EnemyWeakPointEditor : UnityEditor.Editor
    {
        private static readonly Color NormalColor = new Color(1f, 0.25f, 0.2f);
        private static readonly Color SelectedColor = new Color(1f, 0.95f, 0.2f);

        private EnemyWeakPoint selected;
        private UnityEditor.Editor selectedEditor;
        private bool placing;

        private Enemy Enemy => (Enemy)target;

        private void OnDisable()
        {
            placing = false;
            if (selectedEditor) DestroyImmediate(selectedEditor);
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("약점", EditorStyles.boldLabel);

            if (PrefabUtility.IsPartOfPrefabAsset(Enemy))
            {
                EditorGUILayout.HelpBox("프리팹을 열면 Scene 뷰에서 약점을 배치할 수 있습니다.", MessageType.Info);
                if (GUILayout.Button("프리팹 열기")) AssetDatabase.OpenAsset(Enemy.gameObject);
                return;
            }
            if (Application.isPlaying)
            {
                EditorGUILayout.HelpBox("플레이 중에는 편집할 수 없습니다.", MessageType.Info);
                return;
            }

            DrawPlaceButton();
            DrawList();
            DrawSelected();
        }

        private void DrawPlaceButton()
        {
            var label = placing ? "모델 표면을 클릭하세요 (Esc 취소)" : "약점 추가";
            var next = GUILayout.Toggle(placing, label, "Button", GUILayout.Height(28));
            if (next == placing) return;
            placing = next;
            SceneView.RepaintAll();
            if (placing && SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.Focus();
        }

        private void DrawList()
        {
            foreach (var weakPoint in Enemy.GetComponentsInChildren<EnemyWeakPoint>(true))
            {
                using var row = new EditorGUILayout.HorizontalScope();
                if (GUILayout.Toggle(weakPoint == selected, $"{weakPoint.label}  x{weakPoint.damageMultiplier:0.##}",
                        "Button") && weakPoint != selected) Select(weakPoint);

                if (GUILayout.Button("복제", GUILayout.Width(44)))
                {
                    Duplicate(weakPoint);
                    GUIUtility.ExitGUI();
                }
                if (GUILayout.Button("삭제", GUILayout.Width(44)))
                {
                    WeakPointPlacer.Delete(Enemy, weakPoint);
                    GUIUtility.ExitGUI();
                }
            }

            foreach (var weakPoint in Enemy.GetComponentsInChildren<EnemyWeakPoint>(true))
                if (WeakPointPlacer.IsBuried(Enemy, weakPoint))
                    EditorGUILayout.HelpBox(
                        $"'{weakPoint.label}'은 정면에서 쏘면 Hitbox에 먼저 막힙니다. 앞으로 옮기거나 반지름을 키우세요.",
                        MessageType.Warning);
        }

        private void DrawSelected()
        {
            if (!selected) return;
            EditorGUILayout.Space();
            CreateCachedEditor(selected, null, ref selectedEditor);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox)) selectedEditor.OnInspectorGUI();
        }

        private void OnSceneGUI()
        {
            if (Application.isPlaying) return;

            if (placing)
            {
                HandlePlacing();
                return;
            }
            foreach (var weakPoint in Enemy.GetComponentsInChildren<EnemyWeakPoint>(true)) DrawHandles(weakPoint);
        }

        private void HandlePlacing()
        {
            var current = Event.current;
            // 클릭이 다른 오브젝트 선택으로 넘어가지 않게 막는다.
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));

            if (current.type == EventType.KeyDown && current.keyCode == KeyCode.Escape)
            {
                placing = false;
                current.Use();
                Repaint();
                return;
            }

            var ray = HandleUtility.GUIPointToWorldRay(current.mousePosition);
            var found = WeakPointPlacer.TryPickSurface(Enemy, ray, out var point, out var bone);
            if (found) DrawReticle(point, WeakPointPlacer.DefaultRadius, SelectedColor);
            if (current.type == EventType.MouseMove) SceneView.RepaintAll();

            if (!found || current.type != EventType.MouseDown || current.button != 0 || current.alt) return;
            Select(WeakPointPlacer.Create(Enemy, point, bone));
            placing = false;
            current.Use();
        }

        private void DrawHandles(EnemyWeakPoint weakPoint)
        {
            var position = weakPoint.transform.position;
            var isSelected = weakPoint == selected;
            DrawReticle(position, weakPoint.radius, isSelected ? SelectedColor : NormalColor);
            Handles.Label(position + Vector3.up * (weakPoint.radius + 0.1f), weakPoint.label, EditorStyles.whiteBoldLabel);

            if (!isSelected)
            {
                if (Handles.Button(position, FacingCamera, weakPoint.radius, weakPoint.radius,
                        Handles.CircleHandleCap)) Select(weakPoint);
                return;
            }

            EditorGUI.BeginChangeCheck();
            var moved = Handles.PositionHandle(position, Quaternion.identity);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObject(weakPoint.transform, "약점 이동");
                weakPoint.transform.position = moved;
            }

            EditorGUI.BeginChangeCheck();
            var radius = Handles.RadiusHandle(Quaternion.identity, position, weakPoint.radius);
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObjects(new Object[] { weakPoint, weakPoint.transform }, "약점 크기 변경");
                weakPoint.radius = Mathf.Max(0.02f, radius);
                weakPoint.ApplyRadius();
                PrefabUtility.RecordPrefabInstancePropertyModifications(weakPoint);
            }
        }

        private static Quaternion FacingCamera => Camera.current ? Camera.current.transform.rotation : Quaternion.identity;

        // 게임 화면의 조준 마커와 비슷한 모양으로 미리 보여준다.
        private static void DrawReticle(Vector3 center, float radius, Color color)
        {
            Handles.color = color;
            if (Event.current.type != EventType.Repaint) return;
            var facing = FacingCamera;
            Handles.DrawWireDisc(center, facing * Vector3.forward, radius, 3f);
            for (var i = 0; i < 4; i++)
            {
                var direction = facing * Quaternion.Euler(0f, 0f, i * 90f) * Vector3.right;
                Handles.DrawLine(center + direction * (radius * 0.45f), center + direction * (radius * 0.75f), 2f);
            }
        }

        private void Duplicate(EnemyWeakPoint source)
        {
            var copy = Instantiate(source, source.transform.parent);
            copy.name = source.name + " Copy";
            copy.label = source.label + " 복사";
            var position = source.transform.position + Enemy.transform.right * (source.radius * 2f);
            // 옆으로 옮긴 자리의 모델 표면에 다시 붙인다. 표면이 없으면 옮긴 자리에 둔다.
            var forward = Enemy.transform.forward;
            var ray = new Ray(position + forward * 20f, -forward);
            if (WeakPointPlacer.TryPickSurface(Enemy, ray, out var point, out var bone))
            {
                position = point;
                copy.followBone = bone;
            }
            copy.transform.position = position;
            Undo.RegisterCreatedObjectUndo(copy.gameObject, "약점 복제");
            Select(copy);
        }

        private void Select(EnemyWeakPoint weakPoint)
        {
            selected = weakPoint;
            Repaint();
            SceneView.RepaintAll();
        }
    }
}
