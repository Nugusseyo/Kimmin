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
            text = $"{director.State}  웨이브 {director.Wave}  {director.Elapsed:0.0}s" +
                   $"{(director.IsResting ? "  휴식" : director.IsHoldingWave ? "  정리" : "")}" +
                   $"{(director.config.IsEndless ? $"  (다음 보스까지 {director.Remaining:0})" : "")}  x{Time.timeScale:0}\n" +
                   $"HP {player.Health:0}{(player.Invincible ? " (무적)" : "")}   탄약 {gun.Ammo}   " +
                   $"골드 {Gold}   처치 {Kills}\n" +
                   $"적 {spawner.AliveCount}   투사체 {spawner.ProjectileCount}\n" +
                   $"좌클릭 발사 | 1~{spawnPrefabs.Length} 소환 | Shift+숫자 정예 소환 | K 모두 처치 | N 다음 웨이브 | B 보스 | " +
                   "C 마지막 보스\n" +
                   "T 배속 | G 무적 | F 자동 사격 | R 재시작";
        }

        private void HandleKeys()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            for (var i = 0; i < spawnPrefabs.Length && i < 9; i++)
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame) Summon(i, keyboard.shiftKey.isPressed);

            if (keyboard.tKey.wasPressedThisFrame) Time.timeScale = Time.timeScale >= 4f ? 1f : Time.timeScale * 2f;
            if (keyboard.gKey.wasPressedThisFrame) player.Invincible = !player.Invincible;
            if (keyboard.fKey.wasPressedThisFrame) gun.AutoFire = !gun.AutoFire;
            if (keyboard.bKey.wasPressedThisFrame) director.SkipTo(director.Elapsed + (director.config.IsEndless ? director.Remaining : director.config.BossTime - director.Elapsed));
            if (keyboard.nKey.wasPressedThisFrame) SkipToNextWave();
            if (keyboard.cKey.wasPressedThisFrame) SkipToLastBoss();
            if (keyboard.kKey.wasPressedThisFrame) KillAll();
#if UNITY_EDITOR
            // 빌드 설정을 건드리지 않고 씬을 다시 불러온다.
            if (keyboard.rKey.wasPressedThisFrame)
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path,
                    new UnityEngine.SceneManagement.LoadSceneParameters());
#endif
        }

        internal void Summon(int index, bool isElite) => spawner.SpawnAt(spawnPrefabs[index],
            spawner.spawnPoints[index % spawner.spawnPoints.Length].position,
            isElite ? spawner.Difficulty.AsElite(spawner.elite) : spawner.Difficulty);

        /// <summary>마지막 보스가 나와 있으면 쓰러뜨리고, 아니면 그 등장 시각으로 건너뛴다.</summary>
        internal void SkipToLastBoss()
        {
            var bosses = director.config.bosses;
            if (bosses.Length == 0) return;
            var current = director.CurrentBoss;
            if (current && current.IsAlive)
            {
                current.Health.TakeDamage(new DamageInfo(current.Health.Current));
                return;
            }
            director.SkipTo(bosses[bosses.Length - 1].time);
        }

        /// <summary>끝이 있는 판의 마지막 웨이브면 그대로 둔다.</summary>
        internal void SkipToNextWave()
        {
            var next = float.MaxValue;
            foreach (var phase in director.config.phases)
                if (phase.startTime > director.Elapsed) next = Mathf.Min(next, phase.startTime);
            if (next == float.MaxValue && director.config.IsEndless)
                next = director.config.PhaseAt(director.Elapsed).startTime + director.config.endless.waveLength;
            if (next < float.MaxValue) director.SkipTo(next);
        }

        internal void KillAll()
        {
            foreach (var enemy in spawner.ActiveEnemies)
                if (enemy.IsAlive) enemy.Health.TakeDamage(new DamageInfo(enemy.Health.Current));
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
