using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>상점과 결과 화면이 게임을 멈추고 커서를 꺼낼 때 쓴다. 설정 화면은 같은 일을 스스로 한다.</summary>
    internal static class GamePause
    {
        internal static bool IsPaused => Time.timeScale == 0f;

        internal static void Set(bool paused)
        {
            Time.timeScale = paused ? 0f : 1f;
            // 조준점은 마우스 이동량으로 움직이므로 전투 중에는 커서를 잠근다.
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
        }
    }
}
