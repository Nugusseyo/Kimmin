using UnityEngine;

namespace JCJ
{
    /// <summary>1920x1080 기준 픽셀을 실제 화면에 맞추는 배율.</summary>
    internal static class HudScale
    {
        private const float Width = 1920f;
        private const float Height = 1080f;

        /// <summary>적을 따라다니는 표시용. 적은 화면 높이에 비례해 보이므로 높이만 따른다.</summary>
        public static float Follow(Camera view) => view.pixelHeight / Height;

        /// <summary>
        /// 자리가 정해진 표시용. 전투 HUD의 CanvasScaler(Match 0.5)와 같은 식이라
        /// 화면 비율이 달라져도 전투 HUD와의 간격이 유지된다.
        /// </summary>
        public static float Fixed(Camera view) =>
            Mathf.Sqrt(view.pixelWidth / Width * (view.pixelHeight / Height));
    }
}
