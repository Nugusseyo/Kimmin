using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using JCJ;
using JCJ.Integration;
using JJM.Shop;
using JYG.Items;
using JYG.Weapons;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace JYG.EditorTools
{
    /// <summary>에디터에서 플레이할 때마다 웨이브와 보스전별 기록을 남긴다. 게임에는 아무 영향도 주지 않고 빌드에도 들어가지 않는다.</summary>
    internal sealed class PlayRecorder
    {
        // 한 프레임에 게임 시계가 이보다 많이 뛰면 테스트 키로 건너뛴 것이다.
        private const float SkipTime = 2f;
        private const float SearchInterval = 0.5f;

        private static CancellationTokenSource _playing;

        private readonly SurvivalDirector _director;
        private readonly EnemySpawner _spawner;
        private readonly PlayerHealth _health;
        private readonly PlayerCover _cover;
        private readonly WeaponController _weapons;
        private readonly UltimateSkill _ultimate;
        private readonly ItemUser _items;
        private readonly BarricadeHealth _barricade;
        private readonly ShopInstaller _shop;
        private readonly Dictionary<Enemy, float> _enemyHealth = new();
        private readonly PlayRecord _record;

        private PlayRecord.Segment _segment;
        private Enemy _boss;
        private float _lastHealth, _lastMaxHealth, _lastBarricade, _lastElapsed;
        private int _lastUpgrades;

        private bool IsAlive => _director != null && _health != null && _director.State == SurvivalState.Running;

        [InitializeOnLoadMethod]
        private static void Initialize() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            _playing?.Cancel();
            _playing?.Dispose();
            _playing = null;
            if (state != PlayModeStateChange.EnteredPlayMode) return;

            _playing = new CancellationTokenSource();
            WatchAsync(_playing.Token).Forget();
        }

        private static async UniTaskVoid WatchAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                PlayRecorder recorder = Find();
                if (recorder != null) await recorder.RecordAsync(token);
                await UniTask.Delay(TimeSpan.FromSeconds(SearchInterval), DelayType.Realtime, cancellationToken: token)
                    .SuppressCancellationThrow();
            }
        }

        /// <summary>시작한 판을 찾는다. 사람이 하지 않는 판(고정 프레임으로 도는 봇)은 기록하지 않는다.</summary>
        private static PlayRecorder Find()
        {
            if (Time.captureDeltaTime > 0f) return null;

            var director = Object.FindAnyObjectByType<SurvivalDirector>();
            var weapons = Object.FindAnyObjectByType<WeaponController>();
            if (director == null || weapons == null || director.State != SurvivalState.Running) return null;
            return weapons.TryGetComponent(out PlayerHealth _) ? new PlayRecorder(director, weapons) : null;
        }

        private PlayRecorder(SurvivalDirector director, WeaponController weapons)
        {
            _director = director;
            _weapons = weapons;
            _health = weapons.GetComponent<PlayerHealth>();
            _cover = weapons.GetComponent<PlayerCover>();
            _ultimate = weapons.GetComponent<UltimateSkill>();
            _items = weapons.GetComponent<ItemUser>();
            _spawner = Object.FindAnyObjectByType<EnemySpawner>();
            _barricade = Object.FindAnyObjectByType<BarricadeHealth>();
            _shop = Object.FindAnyObjectByType<ShopInstaller>(FindObjectsInactive.Include);
            _record = new PlayRecord
            {
                startedAt = DateTime.Now.ToString("yyyyMMdd_HHmmss"),
                scene = director.gameObject.scene.name,
                settings = PlayRecord.GetSettings(),
            };
        }

        private async UniTask RecordAsync(CancellationToken token)
        {
            _lastHealth = _health.Current;
            _lastMaxHealth = _health.Max;
            _lastBarricade = GetBarricade();
            _lastElapsed = _director.Elapsed;
            _lastUpgrades = CountUpgrades();

            _director.BossSpawned += OnBossSpawned;
            _director.WaveRewarded += OnWaveRewarded;
            EnemyEvents.Killed += OnKilled;
            if (_ultimate != null) _ultimate.Used += OnUltimateUsed;
            if (_items != null) _items.Used += OnItemUsed;
            try
            {
                while (!token.IsCancellationRequested && IsAlive)
                {
                    if (Time.captureDeltaTime > 0f) return;
                    Tick(Time.deltaTime);
                    // 플레이를 끄면 다음 프레임이 오지 않으므로 바로 이어서 저장한다.
                    await UniTask.Yield(PlayerLoopTiming.PostLateUpdate, token, cancelImmediately: true)
                        .SuppressCancellationThrow();
                }

                if (_health != null && _director != null) Tick(0f);
                if (_director != null && _director.State == SurvivalState.Failed) _record.result = "패배";
                if (_director != null && _director.State == SurvivalState.Cleared) _record.result = "승리";
                _record.endedIn = _segment?.name;
                _record.Save();
            }
            finally
            {
                if (_director != null)
                {
                    _director.BossSpawned -= OnBossSpawned;
                    _director.WaveRewarded -= OnWaveRewarded;
                }
                EnemyEvents.Killed -= OnKilled;
                if (_ultimate != null) _ultimate.Used -= OnUltimateUsed;
                if (_items != null) _items.Used -= OnItemUsed;
            }
        }

        private void Tick(float deltaTime)
        {
            if (_director.Elapsed - _lastElapsed > SkipTime || Time.timeScale > 1.01f) _record.isCheated = true;
            _lastElapsed = _director.Elapsed;

            SelectSegment();
            _record.gameTime = _director.Elapsed;
            _record.playTime += deltaTime;
            _segment.seconds += deltaTime;
            if (_director.IsHoldingWave) _segment.cleanupSeconds += deltaTime;
            if (_cover != null && _cover.IsHiding) _segment.hideSeconds += deltaTime;

            TrackHealth();
            TrackWeapon(deltaTime);
        }

        private void SelectSegment()
        {
            bool isBoss = _boss != null && _boss.IsAlive;
            string name = isBoss ? $"{_boss.Data.DisplayName} ({_director.Wave}웨이브)" : $"{_director.Wave}웨이브";
            if (_segment != null && _segment.name == name) return;

            if (_segment != null)
            {
                _segment.isCleared = true;
                _record.endedIn = name;
            }

            // 보스를 잡고 돌아온 웨이브는 하던 구간을 이어서 적는다.
            _segment = _record.segments.Find(segment => segment.name == name);
            if (_segment == null)
            {
                _segment = new PlayRecord.Segment
                {
                    name = name, wave = _director.Wave, isBoss = isBoss, startHealth = _health.Current,
                };
                _record.segments.Add(_segment);
            }
            _segment.isCleared = false;
            _record.Save();
        }

        private void TrackHealth()
        {
            // 최대 체력을 늘리거나 줄여서 바뀐 체력은 맞거나 치료한 것이 아니다.
            float change = _health.Current - _lastHealth;
            if (!Mathf.Approximately(_health.Max, _lastMaxHealth)) change = 0f;
            if (change < 0f)
            {
                _segment.damageTaken -= change;
                _segment.hits++;
            }
            else _segment.healed += change;

            float barricade = GetBarricade();
            if (barricade < _lastBarricade) _segment.barricadeDamage += _lastBarricade - barricade;

            _segment.endHealth = _lastHealth = _health.Current;
            _segment.maxHealth = _lastMaxHealth = _health.Max;
            _segment.lowestRatio = Mathf.Min(_segment.lowestRatio, _health.Ratio);
            _segment.barricadeEnd = _lastBarricade = barricade;
            _segment.barricadeMax = _barricade != null ? _barricade.Max : 0f;

            int upgrades = CountUpgrades();
            _segment.upgrades += upgrades - _lastUpgrades;
            _lastUpgrades = upgrades;
        }

        // 독이나 설치물의 피해도 그때 들고 있던 무기의 것으로 적힌다.
        private void TrackWeapon(float deltaTime)
        {
            PlayRecord.WeaponUse use = GetWeaponUse();
            if (use != null) use.seconds += deltaTime;
            if (_spawner == null) return;

            int alive = 0;
            foreach (Enemy enemy in _spawner.ActiveEnemies)
            {
                float health = enemy.IsAlive ? enemy.Health.Current + enemy.Health.ShieldCurrent : 0f;
                if (use != null && _enemyHealth.TryGetValue(enemy, out float last) && last > health)
                    use.damage += last - health;
                _enemyHealth[enemy] = health;
                if (enemy.IsAlive) alive++;
            }
            _segment.mostEnemies = Mathf.Max(_segment.mostEnemies, alive);
        }

        private PlayRecord.WeaponUse GetWeaponUse()
        {
            if (_segment == null || _weapons.CurrentWeapon == null) return null;

            string name = _weapons.CurrentWeapon.Data.DisplayName;
            PlayRecord.WeaponUse use = _segment.weapons.Find(weapon => weapon.name == name);
            if (use == null) _segment.weapons.Add(use = new PlayRecord.WeaponUse { name = name });
            return use;
        }

        private float GetBarricade() => _barricade != null ? _barricade.Current : 0f;

        private int CountUpgrades()
        {
            if (_shop == null || _shop.Run == null) return 0;

            int count = 0;
            foreach (WeaponProfile profile in _shop.profiles)
                for (int i = 0; i < profile.rules.Length; i++) count += _shop.Level(profile.weapon, i);
            for (int i = 0; i < _shop.commonRules.Length; i++) count += _shop.Run.Level(i);
            return count;
        }

        private void OnBossSpawned(Enemy boss) => _boss = boss;

        private void OnKilled(EnemyKilledInfo info)
        {
            if (_segment == null) return;
            _segment.kills++;
            _segment.gold += info.Gold;
        }

        private void OnWaveRewarded(int gold)
        {
            if (_segment != null) _segment.gold += gold;
        }

        private void OnItemUsed(InstantItemDataSO item)
        {
            if (_segment != null) _segment.items++;
        }

        private void OnUltimateUsed(UltimateDataSO ultimate, float ratio)
        {
            PlayRecord.WeaponUse use = GetWeaponUse();
            if (use != null) use.ultimates++;
        }
    }
}
