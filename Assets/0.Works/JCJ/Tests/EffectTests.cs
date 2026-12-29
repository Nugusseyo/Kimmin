using JCJ.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace JCJ.Tests
{
    /// <summary>피격 번쩍임, 히트스톱, 정예와 골드 효과, 효과음.</summary>
    public sealed class EffectTests : EnemyTestBase
    {
        private const string Prefabs = "Assets/0.Works/JCJ/Prefabs/";

        [TearDown]
        public void RestoreTime()
        {
            Time.timeScale = 1f;
            // 편집 모드에서 배율을 바꾸면 유니티가 팀 공용 설정 파일을 다시 저장하므로 바뀐 표시를 지운다.
            EditorUtility.ClearDirty(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset")[0]);
        }

        [Test]
        public void HitFlash_ShowsOriginalColorDuringRapidFire()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Enemy_Tank.prefab");
            var view = Track(Object.Instantiate(prefab)).GetComponent<EnemyView>();
            var renderer = view.GetComponentInChildren<SkinnedMeshRenderer>();
            view.PlaySpawn(0f, false);

            var tinted = 0;
            for (var frame = 0; frame < 200; frame++)
            {
                if (frame % 5 == 0) view.PlayHit();
                view.TickTint(0.01f);
                if (renderer.HasPropertyBlock()) tinted++;
            }
            Assert.That(tinted, Is.InRange(40, 100), "계속 맞아도 절반 넘게는 원래 색이 보인다");

            for (var frame = 0; frame < 10; frame++) view.TickTint(0.01f);
            Assert.IsFalse(renderer.HasPropertyBlock());
        }

        [Test]
        public void SoundCue_LimitsRateAndAvoidsRepeats()
        {
            var clips = new AudioClip[3];
            for (var i = 0; i < clips.Length; i++) clips[i] = Track(AudioClip.Create($"c{i}", 16, 1, 44100, false));
            var cue = new SoundCue { clips = clips, minInterval = 0.1f };

            Assert.IsTrue(cue.TryNext(1f, out var last, out _));
            Assert.IsFalse(cue.TryNext(1.05f, out _, out _));
            for (var i = 2; i < 30; i++)
            {
                Assert.IsTrue(cue.TryNext(i, out var clip, out _));
                Assert.AreNotSame(last, clip);
                last = clip;
            }
        }

        [Test]
        public void SoundCue_FollowsWeights_AndAlwaysChangesPitch()
        {
            var often = Track(AudioClip.Create("often", 16, 1, 44100, false));
            var rare = Track(AudioClip.Create("rare", 16, 1, 44100, false));
            var cue = new SoundCue
            {
                clips = new[] { often, rare }, weights = new[] { 7f, 3f }, pitchVariation = 0.1f, minInterval = 0f
            };

            var count = 0;
            var last = 0f;
            for (var i = 0; i < 2000; i++)
            {
                Assert.IsTrue(cue.TryNext(i, out var clip, out var pitch));
                if (clip == often) count++;
                Assert.That(pitch, Is.InRange(0.899f, 1.101f));
                Assert.Greater(Mathf.Abs(pitch - last), 0.049f, "앞의 소리와 음높이가 뚜렷이 다르다");
                last = pitch;
            }
            Assert.That(count, Is.InRange(1280, 1520), "7:3으로 나온다");
        }

        [Test]
        public void SoundTable_EveryClipPlaysAtTheLevelOfItsKind()
        {
            var table = SoundTable.Current;
            foreach (var cue in SoundMeter.FindCues())
            foreach (var clip in cue.Clips)
            {
                var name = $"{cue.Name}의 {clip.name}";
                Assert.IsTrue(table.TryFind(clip, out var info), $"{name}: 메뉴 JCJ/소리 크기 재기를 누른다");
                Assert.AreEqual(SoundMeter.Measure(clip).loudness, info.loudness, 0.2f, $"{name}: 파일이 바뀌었다. 다시 잰다");
                Assert.AreEqual(table.levels[(int)cue.Kind].loudness + cue.Trim, SoundMeter.PlayedLoudness(table, cue, clip), 1f, name);
            }
        }

        [Test]
        public void SoundTable_ImportantKindsAreLouder()
        {
            var levels = SoundTable.Current.levels;
            Assert.AreEqual(System.Enum.GetValues(typeof(SoundKind)).Length, levels.Length);
            for (var i = 0; i < levels.Length; i++)
            {
                Assert.AreEqual((SoundKind)i, levels[i].kind);
                if (i == 0) continue;
                Assert.That(levels[i - 1].loudness - levels[i].loudness, Is.InRange(0.5f, 3f), $"{levels[i].kind}: 약간씩만 다르다");
                Assert.GreaterOrEqual(levels[i - 1].priority, levels[i].priority);
            }
        }

        [Test]
        public void SoundTable_HeadroomIsReturnedByTheMixer()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("Assets/0.Works/NKT/03_Assets/Audio/GameMixer.mixer");
            Object Find(string type, string name) =>
                System.Array.Find(assets, asset => asset.GetType().Name == type && (name == null || asset.name == name));
            object Get(object owner, string property) => owner.GetType().GetProperty(property).GetValue(owner);

            var mixer = Find("AudioMixerController", null);
            var limiter = ((System.Array)Get(Find("AudioMixerGroupController", "SFX"), "effects")).GetValue(0);
            var gain = limiter.GetType().GetMethod("GetValueForParameter")
                .Invoke(limiter, new[] { mixer, Get(mixer, "startSnapshot"), "Make-up Gain" });
            Assert.AreEqual(SoundTable.Headroom, (float)gain, 0.01f);
        }

        [Test]
        public void SoundPrefabs_AreFullyWired()
        {
            var sounds = AssetDatabase.LoadAssetAtPath<EnemySounds>(Prefabs + "EnemySounds.prefab");
            foreach (var cue in new[] { sounds.land, sounds.footstep, sounds.bossShout, sounds.bossWarning,
                         sounds.bossEnrage, sounds.chargeStart, sounds.chargeBlast, sounds.chargeStopped, sounds.shout,
                         sounds.swing, sounds.slam, sounds.blaster, sounds.bodyHit, sounds.shieldHit,
                         sounds.weakPointHit, sounds.weakPointBreak, sounds.shotDown, sounds.kill,
                         sounds.bossDeath, sounds.largeShot, sounds.largeShotDown, sounds.eliteSpawn, sounds.goldBurst })
            {
                Assert.IsNotEmpty(cue.clips);
                CollectionAssert.AllItemsAreNotNull(cue.clips);
            }
        }

        [Test]
        public void HitStop_SlowsTimeBriefly_ThenRestoresIt()
        {
            var stop = CreateHitStop();
            BreakWeakPoint();
            Assert.Less(Time.timeScale, 0.2f);
            Assert.Greater(Time.timeScale, 0f, "0이면 상점이나 설정이 멈춘 것으로 보인다");

            stop.Tick(0.03f);
            Assert.Less(Time.timeScale, 0.2f);
            stop.Tick(0.05f);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void HitStop_LeavesPausedOrChangedTimeAlone([Values(0f, 2f)] float scale)
        {
            var stop = CreateHitStop();
            Time.timeScale = scale;
            BreakWeakPoint();
            Assert.AreEqual(scale, Time.timeScale, "멈춘 동안에는 시작하지 않는다");

            Time.timeScale = 1f;
            BreakWeakPoint();
            Time.timeScale = scale;
            stop.Tick(1f);
            Assert.AreEqual(scale, Time.timeScale, "도중에 다른 화면이 바꾼 배율은 되돌리지 않는다");
        }

        [Test]
        public void HitStop_RecoversWhenSettingsRestoresTheSlowedTime()
        {
            var stop = CreateHitStop();
            BreakWeakPoint();
            var slowed = Time.timeScale;
            Time.timeScale = 0f;
            stop.Tick(3f);

            // 설정 화면은 닫힐 때 열리기 전의 배율을 되돌린다.
            Time.timeScale = slowed;
            stop.Tick(0.01f);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void HitStop_DoesNotPileUp_WhenWeakPointsBreakInARow()
        {
            var stop = CreateHitStop();
            var slowed = 0f;
            for (var time = 0f; time < 1f; time += 0.01f)
            {
                BreakWeakPoint();
                stop.Tick(0.01f);
                if (Time.timeScale < 1f) slowed += 0.01f;
            }
            Assert.That(slowed, Is.InRange(0.05f, 0.3f), "1초 내내 부서져도 대부분은 제 속도로 흐른다");
        }

        [Test]
        public void HitStop_BossDeathTakesOverShorterStop()
        {
            var stop = CreateHitStop();
            BreakWeakPoint();
            Kill(CreateEnemy(data => data.IsBoss = true));
            stop.Tick(0.3f);
            Assert.Less(Time.timeScale, 1f, "보스가 쓰러질 때는 더 오래 느려진다");
            stop.Tick(1f);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void HitStop_RestoresTime_WhenDisabled()
        {
            var stop = CreateHitStop();
            BreakWeakPoint();
            Assert.Less(Time.timeScale, 1f);
            stop.enabled = false;
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void EliteGlitter_StopsWithTheElite_AndDoesNotFollowReusedBody()
        {
            var effects = CreateEffects();
            var enemy = CreateEnemy();
            var elite = EnemyPower.Normal.AsElite(new EliteStats { health = 3f, damage = 1f, gold = 4f, scale = 1.3f });

            Assert.AreEqual(0, Glitter(effects));
            SpawnAs(enemy, elite);
            Assert.AreEqual(10, Glitter(effects));
            SpawnAs(enemy, elite);
            Assert.AreEqual(10, Glitter(effects), "풀에서 다시 나온 정예에게 두 겹으로 뿌리지 않는다");
            Kill(enemy);
            Assert.AreEqual(0, Glitter(effects));

            SpawnAs(enemy, elite);
            SpawnAs(enemy, EnemyPower.Normal);
            Assert.AreEqual(0, Glitter(effects), "정예였던 몸이 보통 적으로 다시 나오면 빛나지 않는다");
        }

        [Test]
        public void Coins_GrowWithGold_UpToLimit()
        {
            var effects = CreateEffects();
            var few = CoinsFor(effects, 5);
            var many = CoinsFor(effects, 40);
            Assert.Greater(few, 0);
            Assert.Greater(many, few * 3);
            var limit = CoinsFor(effects, 1000);
            Assert.Greater(limit, many);
            Assert.AreEqual(limit, CoinsFor(effects, 100000), "골드가 아무리 많아도 동전 수는 늘지 않는다");
            Assert.LessOrEqual(limit, 40);
        }

        [Test]
        public void ShotDownEffect_MatchesProjectileSize()
        {
            var effects = CreateEffects();
            Assert.Greater(ShotDownRing(effects, 2.5f), ShotDownRing(effects, 1f) * 2f);
        }

        private HitStop CreateHitStop()
        {
            var stop = CreateObject("HitStop").AddComponent<HitStop>();
            EnableLifecycle(stop);
            // 방금 켜져 OnEnable이 불리지 않았으므로 다시 켠다.
            stop.enabled = false;
            stop.enabled = true;
            return stop;
        }

        private EnemyEffects CreateEffects()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "EnemyEffects.prefab");
            var item = Track(Object.Instantiate(prefab));
            item.SetActive(false);
            var effects = item.GetComponent<EnemyEffects>();
            EnableLifecycle(effects);
            item.SetActive(true);
            // 편집 모드에서는 저절로 재생되지 않아, 켜 두지 않으면 뿌린 파티클이 세어지지 않는다.
            foreach (var system in item.GetComponentsInChildren<ParticleSystem>())
            {
                system.Simulate(0.001f, false);
                system.Play();
            }
            return effects;
        }

        private void BreakWeakPoint()
        {
            var enemy = CreateEnemy(data => data.MaxHealth = 1000f);
            var weakPoint = AddWeakPoint(enemy, breakHealth: 1f);
            Spawn(enemy, 10f);
            weakPoint.TakeDamage(new DamageInfo(5f));
            Assert.IsTrue(weakPoint.IsBroken);
        }

        private void SpawnAs(Enemy enemy, EnemyPower power)
        {
            EnableLifecycle(enemy);
            enemy.Spawn(CreateContext(), power);
            EnemyEvents.RaiseSpawned(new EnemySpawnedInfo(enemy, enemy.transform.position));
        }

        private void Kill(Enemy enemy)
        {
            if (!enemy.IsAlive) SpawnAs(enemy, EnemyPower.Normal);
            enemy.Health.TakeDamage(new DamageInfo(99999f));
        }

        /// <returns>금빛 알갱이가 10번 나올 만큼 시간을 흘렸을 때 나온 수</returns>
        private static int Glitter(EnemyEffects effects)
        {
            effects.glitter.Clear();
            for (var i = 0; i < 10; i++) effects.TickElites(0.1f);
            return effects.glitter.particleCount;
        }

        private int CoinsFor(EnemyEffects effects, int gold)
        {
            effects.coins.Clear();
            Kill(CreateEnemy(data => data.Gold = gold));
            return effects.coins.particleCount;
        }

        private static float ShotDownRing(EnemyEffects effects, float size)
        {
            effects.rings.Clear();
            EnemyEvents.RaiseProjectileShotDown(new ProjectileShotDownInfo(Vector3.zero, size));
            var rings = new ParticleSystem.Particle[1];
            Assert.AreEqual(1, effects.rings.GetParticles(rings));
            return rings[0].startSize;
        }
    }
}
