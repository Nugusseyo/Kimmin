using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 조준하는 동안처럼 이어지는 슬로우 모션의 배속. 히트스톱과 컷인은 끝날 때 1이 아니라 이 배속으로 돌아온다.
    /// </summary>
    public static class SlowMotion
    {
        private static float fixedStep;
        private static float soundSpeed = 1f;

        /// <summary>다른 연출이 시간을 바꾸지 않았을 때의 배속. 평소에는 1이다.</summary>
        public static float Scale { get; private set; } = 1f;
        /// <summary>효과음의 빠르기. 배경 음악은 따르지 않고, 게임을 멈춘 화면의 소리도 느려지지 않는다.</summary>
        public static float SoundSpeed => Time.timeScale == 0f ? 1f : soundSpeed;

        // 플레이를 시작할 때 도메인을 다시 불러오지 않는 설정이라 지난 값이 남아 있을 수 있다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize()
        {
            Scale = soundSpeed = 1f;
            fixedStep = Time.fixedDeltaTime;
        }

        public static void Set(float scale, float sound)
        {
            // 상점, 설정, 히트스톱, 컷인이 넣어 둔 배속은 덮어쓰지 않는다.
            var isFree = Time.timeScale == Scale || Time.timeScale == 1f;
            Scale = scale;
            soundSpeed = sound;
            // 물리도 함께 잘게 나눠야 느려진 탄환이 끊겨 보이지 않는다.
            if (fixedStep > 0f) Time.fixedDeltaTime = fixedStep * scale;
            if (isFree) Time.timeScale = scale;
        }
    }
}
