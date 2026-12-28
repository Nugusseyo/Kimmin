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
            // 조준점은 실제 마우스 위치를 따르므로 커서는 잠그지 않고, 전투 중에만 숨긴다.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = paused;
        }
    }
}
