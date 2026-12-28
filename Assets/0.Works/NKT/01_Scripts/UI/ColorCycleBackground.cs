using System;
using UnityEngine;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>색이 천천히 돌아가며 바뀌는 대각선 그라데이션 배경. 게임이 멈춰 있어도 바뀐다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class ColorCycleBackground : MaskableGraphic
    {
        [Serializable]
        public struct Palette
        {
            [Tooltip("왼쪽 위")] public Color start;
            [Tooltip("오른쪽 아래")] public Color end;
            [Tooltip("빛줄기")] public Color light;
            [Tooltip("머물지 않고 스쳐 지나가는 색. 바로 섞으면 회색이 되는 두 색 사이에 넣는다")] public bool passing;
        }

        [SerializeField, Tooltip("이 순서대로 바뀌고 끝나면 처음으로 돌아간다")] private Palette[] palettes;
        [SerializeField, Tooltip("배경과 함께 색이 바뀌는 흰 그림. 투명도는 그대로 둔다")] private Graphic[] lights;
        [SerializeField, Min(0f), Tooltip("한 색에 머무는 시간(초)")] private float hold = 3f;
        [SerializeField, Min(0.1f), Tooltip("다음 색으로 넘어가는 시간(초)")] private float blend = 3f;

        private int index;
        private float time;
        private float shown = -1f;
        private Color start = Color.white, end = Color.white;

        protected override void OnEnable()
        {
            base.OnEnable();
            index = 0;
            time = 0f;
            shown = -1f;
            if (palettes is { Length: > 0 }) Show(0f);
        }

#if UNITY_EDITOR
        // 인스펙터에서 고친 첫 색이 바로 보이게 한다
        protected override void OnValidate()
        {
            base.OnValidate();
            if (Application.isPlaying || palettes is not { Length: > 0 }) return;
            shown = -1f;
            Show(0f);
        }
#endif

        // Graphic은 편집 중에도 Update가 돌므로 플레이 중에만 움직인다
        private void Update()
        {
            if (!Application.isPlaying || palettes.Length < 2) return;
            time += Time.unscaledDeltaTime;
            float length = Length(index);
            if (time >= length)
            {
                time = Mathf.Min(time - length, 0.1f); // 오래 멈췄다 돌아와도 색이 튀지 않게
                index = (index + 1) % palettes.Length;
            }
            float wait = palettes[index].passing ? 0f : hold;
            Show(index + Ease(Mathf.Clamp01((time - wait) / (Length(index) - wait))));
        }

        private bool NextPassing => palettes[(index + 1) % palettes.Length].passing;

        // 스쳐 가는 색을 거치면 앞뒤로 절반씩 써서 전체 시간이 같다
        private float Length(int from)
        {
            bool passing = palettes[from].passing, next = palettes[(from + 1) % palettes.Length].passing;
            return (passing ? 0f : hold) + (passing || next ? blend * 0.5f : blend);
        }

        // 스쳐 가는 색에서는 속도가 줄지 않아야 멈칫하지 않는다
        private float Ease(float t)
        {
            if (palettes[index].passing) return NextPassing ? t : 1f - (1f - t) * (1f - t);
            return NextPassing ? t * t : Mathf.SmoothStep(0f, 1f, t);
        }

        /// <param name="position">0이면 첫 색, 1이면 둘째 색, 0.5면 그 사이</param>
        private void Show(float position)
        {
            if (Mathf.Approximately(position, shown)) return; // 머무는 동안에는 다시 그리지 않는다
            shown = position;
            int first = (int)position;
            Palette from = palettes[first % palettes.Length], to = palettes[(first + 1) % palettes.Length];
            float t = position - first;
            start = Color.Lerp(from.start, to.start, t);
            end = Color.Lerp(from.end, to.end, t);
            SetVerticesDirty();
            if (!Application.isPlaying) return;
            Color light = Color.Lerp(from.light, to.light, t);
            foreach (Graphic each in lights)
            {
                if (each == null) continue;
                light.a = each.color.a;
                each.color = light;
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            Rect r = GetPixelAdjustedRect();
            Color middle = Color.Lerp(start, end, 0.5f);
            mesh.Clear();
            mesh.AddVert(new Vector3(r.xMin, r.yMin), middle * color, Vector2.zero);
            mesh.AddVert(new Vector3(r.xMin, r.yMax), start * color, Vector2.zero);
            mesh.AddVert(new Vector3(r.xMax, r.yMax), middle * color, Vector2.zero);
            mesh.AddVert(new Vector3(r.xMax, r.yMin), end * color, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);
        }
    }
}
