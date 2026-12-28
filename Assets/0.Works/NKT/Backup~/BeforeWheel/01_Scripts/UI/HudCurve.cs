using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>부모 <see cref="HudCurvePanel"/>의 곡면에 맞춰 Image나 TMP 글자의 메시를 휜다.</summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Graphic))]
    public class HudCurve : MonoBehaviour, IMeshModifier
    {
        private const int Columns = 10; // 사각형 하나를 세로로 나누는 수. 클수록 곡선이 매끈하다

        private static readonly List<UIVertex> Source = new();

        private Graphic graphic;
        private TMP_Text text;
        private HudCurvePanel panel;
        private Matrix4x4 bentWith; // 마지막으로 휠 때의 위치와 크기
        private Vector2 bentSize;

        private void OnEnable()
        {
            graphic = GetComponent<Graphic>();
            FindPanel();
            text = graphic as TMP_Text; // TMP는 IMeshModifier를 부르지 않아 따로 끼어든다
            if (text != null) text.OnPreRenderText += BendText;
            Refresh();
        }

        private void OnDisable()
        {
            if (text != null) text.OnPreRenderText -= BendText;
            Refresh();
        }

        private void OnTransformParentChanged() => Rebind();

        // 연출로 크기가 변하는 동안에도 곡면 위에 붙어 있게 한다
        private void LateUpdate()
        {
            if (panel != null && (ToPanel() != bentWith || panel.Size != bentSize)) Refresh();
        }

        /// <summary>패널이 켜지거나 꺼졌을 때 다시 연결한다.</summary>
        public void Rebind()
        {
            FindPanel();
            Refresh();
        }

        public void Refresh()
        {
            if (graphic != null) graphic.SetAllDirty();
        }

        public void ModifyMesh(Mesh mesh) { }

        public void ModifyMesh(VertexHelper vh)
        {
            if (!isActiveAndEnabled || !Begin(out Matrix4x4 toPanel, out Matrix4x4 toLocal)) return;

            Source.Clear();
            vh.GetUIVertexStream(Source);
            vh.Clear();

            // 스트림은 사각형마다 정점 6개: 왼아래, 왼위, 오른위, 오른위, 오른아래, 왼아래
            for (int q = 0; q + 5 < Source.Count; q += 6)
            {
                UIVertex bottomLeft = Source[q], topLeft = Source[q + 1], topRight = Source[q + 2], bottomRight = Source[q + 4];
                int first = vh.currentVertCount;
                for (int c = 0; c <= Columns; c++)
                {
                    float t = (float)c / Columns;
                    vh.AddVert(Bend(Lerp(bottomLeft, bottomRight, t), toPanel, toLocal));
                    vh.AddVert(Bend(Lerp(topLeft, topRight, t), toPanel, toLocal));
                    if (c == 0) continue;
                    int i = first + c * 2;
                    vh.AddTriangle(i - 2, i - 1, i + 1);
                    vh.AddTriangle(i + 1, i, i - 2);
                }
            }
        }

        private void BendText(TMP_TextInfo info)
        {
            if (!Begin(out Matrix4x4 toPanel, out Matrix4x4 toLocal)) return;
            for (int m = 0; m < info.materialCount; m++)
            {
                Vector3[] vertices = info.meshInfo[m].vertices;
                int count = info.meshInfo[m].vertexCount;
                for (int i = 0; i < count; i++)
                    vertices[i] = toLocal.MultiplyPoint3x4(panel.Bend(toPanel.MultiplyPoint3x4(vertices[i])));
            }
        }

        private void FindPanel()
        {
            panel = GetComponentInParent<HudCurvePanel>(true);
            if (panel != null && !panel.enabled) panel = null;
        }

        private bool Begin(out Matrix4x4 toPanel, out Matrix4x4 toLocal)
        {
            toPanel = toLocal = Matrix4x4.identity;
            if (panel == null) return false;
            bentWith = toPanel = ToPanel();
            bentSize = panel.Size;
            if (Mathf.Approximately(toPanel.determinant, 0f)) return false; // 크기 0에서는 되돌릴 수 없다
            toLocal = toPanel.inverse;
            return true;
        }

        private Matrix4x4 ToPanel() => panel.transform.worldToLocalMatrix * transform.localToWorldMatrix;

        private UIVertex Bend(UIVertex v, in Matrix4x4 toPanel, in Matrix4x4 toLocal)
        {
            v.position = toLocal.MultiplyPoint3x4(panel.Bend(toPanel.MultiplyPoint3x4(v.position)));
            return v;
        }

        private static UIVertex Lerp(UIVertex a, UIVertex b, float t)
        {
            a.position = Vector3.LerpUnclamped(a.position, b.position, t);
            a.uv0 = Vector4.LerpUnclamped(a.uv0, b.uv0, t);
            return a;
        }
    }
}
