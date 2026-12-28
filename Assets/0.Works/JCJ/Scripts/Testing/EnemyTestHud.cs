using UnityEngine;
using UnityEngine.InputSystem;

namespace JCJ.Testing
{
    /// <summary>테스트 씬 전용 표시와 단축키. 골드 구독 예시를 겸한다.</summary>
    public sealed class EnemyTestHud : MonoBehaviour
    {
        private const float RefreshInterval = 0.2f;

        [SerializeField] internal SurvivalDirector director;
        [SerializeField] internal EnemySpawner spawner;
        [SerializeField] internal TestPlayer player;
        [SerializeField] internal TestGun gun;
        [Tooltip("숫자 키 1번부터 순서대로 소환")]
        [SerializeField] internal Enemy[] spawnPrefabs = System.Array.Empty<Enemy>();

        private string text = "";
        private float refreshTimer;
        private GUIStyle style;

        public int Gold { get; private set; }
        public int Kills { get; private set; }

        private void OnEnable() => EnemyEvents.Killed += OnKilled;

        private void OnDisable()
        {
            EnemyEvents.Killed -= OnKilled;
            Time.timeScale = 1f;
        }

        private void OnKilled(EnemyKilledInfo info)
        {
            Gold += info.Gold;
            Kills++;
        }

        private void Update()
        {
            HandleKeys();
            refreshTimer -= Time.unscaledDeltaTime;
            if (refreshTimer > 0f) return;
            refreshTimer = RefreshInterval;
            text = $"{director.State}  웨이브 {director.Wave}  {director.Elapsed:0.0}s " +
                   $"(남은 시간 {director.Remaining:0})  x{Time.timeScale:0}\n" +
                   $"HP {player.Health:0}{(player.Invincible ? " (무적)" : "")}   탄약 {gun.Ammo}   " +
                   $"골드 {Gold}   처치 {Kills}\n" +
                   $"적 {spawner.AliveCount}   투사체 {spawner.ProjectileCount}\n" +
                   $"좌클릭 발사 | 1~{spawnPrefabs.Length} 소환 | T 배속 | G 무적 | F 자동 사격 | B 보스 | R 재시작";
        }

        private void HandleKeys()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            for (var i = 0; i < spawnPrefabs.Length && i < 9; i++)
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame)
                    spawner.SpawnAt(spawnPrefabs[i], spawner.spawnPoints[i % spawner.spawnPoints.Length].position);

            if (keyboard.tKey.wasPressedThisFrame) Time.timeScale = Time.timeScale >= 4f ? 1f : Time.timeScale * 2f;
            if (keyboard.gKey.wasPressedThisFrame) player.Invincible = !player.Invincible;
            if (keyboard.fKey.wasPressedThisFrame) gun.AutoFire = !gun.AutoFire;
            if (keyboard.bKey.wasPressedThisFrame) director.SkipTo(director.config.BossTime);
#if UNITY_EDITOR
            // 빌드 설정을 건드리지 않고 씬을 다시 불러온다.
            if (keyboard.rKey.wasPressedThisFrame)
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path,
                    new UnityEngine.SceneManagement.LoadSceneParameters());
#endif
        }

        private void OnGUI()
        {
            style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerLeft };
            // 위쪽의 보스 체력바와 겹치지 않게 왼쪽 아래에 둔다.
            style.fontSize = Mathf.RoundToInt(Screen.height * 0.022f);
            GUI.Label(new Rect(16, 0, Screen.width, Screen.height - 10), text, style);
        }
    }
}
