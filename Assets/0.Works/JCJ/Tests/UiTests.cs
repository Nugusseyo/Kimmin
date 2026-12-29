using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace JCJ.Tests
{
    /// <summary>실제 HUD 프리팹이 전투 상황을 규칙대로 보여주는지 확인한다.</summary>
    public sealed class UiTests : EnemyTestBase
    {
        private const string Folder = "Assets/0.Works/JCJ/Prefabs/";

        private EnemySpawner spawner;
        private SurvivalDirector director;
        private WeakPointHud hud;
        private Camera view;

        [SetUp]
        public void SetUp()
        {
            spawner = CreateSpawner();
            var config = Track(ScriptableObject.CreateInstance<SurvivalConfig>());
            config.Duration = 100f;
            config.RestTime = 0f;
            config.WaveRestTime = 0f;
            config.bosses = System.Array.Empty<SurvivalConfig.BossSpawn>();
            config.phases = new[] { Wave(0f), Wave(10f), Wave(20f) };
            director = CreateObject("Director").AddComponent<SurvivalDirector>();
            director.config = config;
            director.spawner = spawner;

            view = CreateObject("View").AddComponent<Camera>();
            view.transform.SetPositionAndRotation(new Vector3(0.35f, 2.4f, -4f), Quaternion.Euler(3f, 0f, 0f));
            SetResolution(1920, 1080);

            hud = Object.Instantiate(Load<WeakPointHud>("WeakPointHud"));
            Track(hud.gameObject);
            // 화면에 붙는 캔버스는 편집 모드에서 크기가 정해지지 않으므로 픽셀 좌표를 그대로 쓰는 월드 캔버스로 바꾼다.
            hud.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            hud.transform.position = Vector3.zero;
            hud.transform.localScale = Vector3.one;
            hud.spawner = spawner;
            hud.director = director;
            hud.viewCamera = view;
            hud.AimScreenPoint = new Vector2(-1000f, -1000f);
            EnableLifecycle(hud);
            Hud<SpeechHud>().shoutChance = Hud<SpeechHud>().lastWordsChance = 1f;
            director.Begin();
        }

        [TearDown]
        public void TearDown()
        {
            // 풀은 남은 것을 Object.Destroy로 지우는데 편집 모드에서는 쓸 수 없다. 모두 반납한 뒤 먼저 지운다.
            hud.gameObject.SetActive(false);
            while (hud.worldLayer.childCount > 0) Object.DestroyImmediate(hud.worldLayer.GetChild(0).gameObject);
            view.targetTexture = null;
        }

        [Test]
        public void IntroCard_ShowsEachNewEnemyOnceInTurn()
        {
            var card = Hud<EnemyIntroCard>();
            var first = CreateIntroduced("첫째");
            var second = CreateIntroduced("둘째");
            Spawn(first);
            Spawn(second);
            Spawn(first);
            card.Tick(0.1f);
            Assert.AreEqual("첫째", card.title.text);
            Assert.IsFalse(card.tip.gameObject.activeSelf, "대응법 팁은 보여주지 않는다");
            card.Tick(3f);
            Assert.AreEqual("첫째", card.title.text, "읽는 동안 다음 적이 끼어들지 않는다");
            card.Tick(2f);
            card.Tick(0.1f);
            Assert.AreEqual("둘째", card.title.text);
            card.Tick(5f);
            Spawn(second);
            card.Tick(0.1f);
            Assert.IsFalse(card.IsShowing, "이미 소개한 적은 다시 소개하지 않는다");
        }

        [Test]
        public void IntroCard_IntroducesFirstEliteButNeverBoss()
        {
            var card = Hud<EnemyIntroCard>();
            Spawn(CreateIntroduced("보스", data => data.IsBoss = true));
            card.Tick(0.1f);
            Assert.IsFalse(card.IsShowing, "보스는 띠로 알린다");

            var known = CreateIntroduced("졸개");
            Spawn(known);
            card.Tick(0.1f);
            card.Tick(5f);
            SpawnElite(known);
            card.Tick(0.1f);
            StringAssert.Contains("정예", card.title.text, "이미 아는 적이라도 첫 정예는 알린다");
            card.Tick(5f);
            SpawnElite(known);
            card.Tick(0.1f);
            Assert.IsFalse(card.IsShowing);
        }

        [Test]
        public void IntroCard_StartsOverInTheNextGame()
        {
            var card = Hud<EnemyIntroCard>();
            var enemy = CreateIntroduced("졸개");
            Spawn(enemy);
            card.Tick(0.1f);
            EndBattle();
            card.Tick(0.1f);
            Assert.IsFalse(card.IsShowing, "끝난 뒤에는 남지 않는다");

            director.Begin();
            Spawn(enemy);
            card.Tick(0.1f);
            Assert.IsTrue(card.IsShowing);
        }

        [Test]
        public void Banner_AnnouncesEveryWaveFromTheFirst()
        {
            var banner = Hud<BattleBanner>();
            director.Tick(0.1f);
            Assert.IsTrue(banner.IsShowing);
            Assert.AreEqual("웨이브 1", banner.title.text);
            Run(banner, 2f);
            Assert.IsFalse(banner.IsShowing, "잠깐 스쳐 지나간다");
            director.Tick(10f);
            Assert.IsTrue(banner.IsShowing);
            Assert.AreEqual("웨이브 2", banner.title.text);
        }

        [Test]
        public void Banner_LeavesBossWaveToTheBossWarning()
        {
            var banner = Hud<BattleBanner>();
            var boss = CreateEnemy(data =>
            {
                data.DisplayName = "대장";
                data.IsBoss = true;
            });
            EnemyEvents.RaiseBossMoment(new BossMomentInfo(BossMoment.Incoming, Vector3.zero, boss.Data));
            StringAssert.Contains("대장", banner.title.text);
            director.Tick(0.1f);
            StringAssert.Contains("대장", banner.title.text, "웨이브 알림이 보스 경고를 덮지 않는다");
            Run(banner, 2.99f);
            Assert.IsFalse(banner.IsShowing, "3초 뒤 보스가 떨어질 때는 같은 자리에 체력바가 뜬다");
            director.Tick(10f);
            Assert.AreNotEqual("웨이브 2", banner.title.text, "보스 경고 자리에는 웨이브를 알리지 않는다");
        }

        [Test]
        public void Banner_AnnouncesRest()
        {
            var banner = Hud<BattleBanner>();
            director.config.RestTime = 6f;
            director.config.bosses = new[]
            {
                new SurvivalConfig.BossSpawn
                {
                    time = 0f,
                    prefab = CreateEnemy(data =>
                    {
                        data.DisplayName = "대장";
                        data.IsBoss = true;
                    }),
                },
                new SurvivalConfig.BossSpawn
                {
                    time = 40f,
                    prefab = CreateEnemy(data => data.IsBoss = true),
                },
            };
            director.Begin();
            director.Tick(0.1f);
            director.Tick(3.1f);
            Kill(spawner.ActiveEnemies.First(enemy => enemy.Data.IsBoss));
            director.Tick(0.1f);
            Run(banner, 4.5f);
            Assert.IsTrue(banner.IsShowing);
            Assert.AreEqual("휴식", banner.title.text);
            Assert.AreEqual("적이 물러난다", banner.subtitle.text);
        }

        [Test]
        public void Banner_AnnouncesWaveClear()
        {
            var banner = Hud<BattleBanner>();
            director.config.WaveRestTime = 5f;
            director.Begin();
            director.Tick(0.1f);
            Run(banner, 2f);
            var leftover = Spawn(CreateEnemy());
            director.Tick(10f);
            Assert.AreEqual("남은 적", banner.title.text);
            Kill(leftover);
            director.Tick(0.1f);
            Assert.AreEqual("1웨이브 Clear", banner.title.text);
        }

        [Test]
        public void Banner_ShowsBossKillBeforeRest()
        {
            var banner = Hud<BattleBanner>();
            director.config.RestTime = 6f;
            director.config.bosses = new[]
            {
                new SurvivalConfig.BossSpawn
                {
                    time = 0f,
                    prefab = CreateEnemy(data =>
                    {
                        data.DisplayName = "대장";
                        data.IsBoss = true;
                    }),
                },
            };
            director.Begin();
            director.Tick(0.1f);
            director.Tick(3.1f);
            var boss = spawner.ActiveEnemies.First(enemy => enemy.Data.IsBoss);
            Kill(boss);
            director.Tick(0.1f);
            Run(banner, 0.7f);
            Assert.AreNotEqual("휴식", banner.title.text, "쓰러지는 동안에는 격파를 기다린다");
            Run(banner, 1.2f);
            StringAssert.Contains("격파", banner.title.text);
            Run(banner, 3f);
            Assert.AreEqual("휴식", banner.title.text);
        }

        [Test]
        public void Banner_AnnouncesEnrage()
        {
            var banner = Hud<BattleBanner>();
            var boss = CreateEnemy(data =>
            {
                data.DisplayName = "대장";
                data.IsBoss = true;
            });
            EnemyEvents.RaiseBossMoment(new BossMomentInfo(BossMoment.Enraged, Vector3.zero, boss.Data));
            Assert.IsTrue(banner.IsShowing);
            Assert.AreEqual("방패줄!", banner.title.text);
            Assert.AreEqual("진격!", banner.subtitle.text);
        }

        [Test]
        public void BossHealthBar_EnlargesLoudShoutAndDazesWhenStunned()
        {
            var health = Hud<HealthBarHud>();
            var shout = CreateEnemy(data =>
            {
                data.IsBoss = true;
                data.DisplayName = "대장";
                data.SpawnDuration = 0f;
                data.TelegraphTime = 10f;
                data.AttackRange = 20f;
            });
            shout.gameObject.AddComponent<EnemyView>().visual = shout.transform;
            var barrage = shout.gameObject.AddComponent<BarragePattern>();
            barrage.warning = "야!";
            barrage.loud = true;
            barrage.muzzle = shout.transform;
            barrage.projectilePrefab = CreateProjectile();
            var shoutController = shout.gameObject.AddComponent<BossController>();
            shoutController.patterns = new BossPattern[] { barrage };
            var spawnedShout = Spawn(shout, Vector3.forward * 8f);
            var spawnedShoutController = spawnedShout.GetComponent<BossController>();
            AdvanceUntil(() => spawnedShout.State == EnemyState.Attacking, "큰 고함 시작", spawnedShout);
            AdvanceTasks();
            health.Tick(0.1f);
            Assert.AreEqual("야!", health.bossBar.statusText.text);
            Assert.AreEqual(FontStyle.Bold, health.bossBar.statusText.fontStyle);
            Assert.Greater(health.bossBar.statusText.fontSize, 60);
            Kill(spawnedShout);
            health.Tick(0.1f);

            var stunned = CreateEnemy(data =>
            {
                data.IsBoss = true;
                data.DisplayName = "대장";
                data.SpawnDuration = 0f;
                data.AttackRange = 20f;
            });
            stunned.gameObject.AddComponent<EnemyView>().visual = stunned.transform;
            var charge = stunned.gameObject.AddComponent<ChargePattern>();
            var weakPoint = AddWeakPoint(stunned, false, 10f);
            charge.weakPoints = new[] { weakPoint };
            Set(charge, "chargeTime", 10f);
            var stunController = stunned.gameObject.AddComponent<BossController>();
            stunController.patterns = new BossPattern[] { charge };
            Set(stunController, "stunTime", 10f);
            var spawnedStun = Spawn(stunned, Vector3.forward * 8f);
            var spawnedStunController = spawnedStun.GetComponent<BossController>();
            AdvanceUntil(() => spawnedStun.State == EnemyState.Attacking, "차지 시작", spawnedStun);
            AdvanceTasks();
            health.Tick(0.1f);
            Assert.IsEmpty(health.bossBar.statusText.text, "차지는 문구 없이 모으는 동작으로 알린다");
            var opened = spawnedStun.WeakPoints[0];
            opened.TakeDamage(new DamageInfo(opened.breakHealth));
            AdvanceTasks();
            Assert.IsTrue(spawnedStunController.IsStunned, "차지를 끊으면 기절한다");
            health.Tick(0.2f);
            StringAssert.IsMatch("[#@!$%*]+", health.bossBar.statusText.text);
        }

        [Test]
        public void VictoryBanner_WaitsUntilBossHasFallen()
        {
            var banner = Hud<BattleBanner>();
            Kill(Spawn(CreateEnemy(data => data.IsBoss = true)));
            Run(banner, 0.7f);
            Assert.AreEqual(0f, banner.transform.localScale.y, "쓰러지는 동안에는 펼쳐지지 않는다");
            Run(banner, 1f);
            Assert.AreEqual(1f, banner.transform.localScale.y, 0.01f);
            EndBattle();
            Run(banner, 0.1f);
            Assert.AreEqual(0f, banner.GetComponent<CanvasGroup>().alpha, "끝난 뒤에는 남지 않는다");
        }

        [Test]
        public void ProjectileWarning_PicksOnlyTheClosestFew()
        {
            var warning = Hud<ProjectileWarningHud>();
            var shots = Fire(warning.maxShown + 2);
            warning.Tick();
            Assert.IsEmpty(warning.Nearest, "막 쏜 투사체는 표시하지 않는다");

            for (var i = 0; i < shots.Count; i++) FlyTo(shots[i], 0.5f + 0.06f * i);
            warning.Tick();
            var expected = shots.AsEnumerable().Reverse().Take(warning.maxShown);
            CollectionAssert.AreEqual(expected, warning.Nearest, "곧 맞을 것부터 정해진 수까지만");
            Assert.AreEqual(warning.maxShown, warning.rings.Rings.Count);
            Assert.Greater(warning.rings.Rings[0].Danger, warning.rings.Rings[1].Danger, "가까울수록 더 조여든다");
        }

        [Test]
        public void ProjectileWarning_DisappearsWithTheProjectile()
        {
            var warning = Hud<ProjectileWarningHud>();
            var shot = Fire(1)[0];
            FlyTo(shot, 0.7f);
            warning.Tick();
            Assert.AreEqual(1, warning.rings.Rings.Count);

            view.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            warning.Tick();
            Assert.IsEmpty(warning.rings.Rings, "카메라 뒤에 있으면 보이지 않는다");

            view.transform.rotation = Quaternion.identity;
            warning.Tick();
            Assert.AreEqual(1, warning.rings.Rings.Count);
            shot.TakeDamage(new DamageInfo(10f));
            warning.Tick();
            Assert.IsEmpty(warning.rings.Rings, "격추하면 사라진다");
        }

        [Test]
        public void ProjectileCross_FollowsTargetedShotsFromLaunch()
        {
            var warning = Hud<ProjectileWarningHud>();
            var shot = Fire(1)[0];
            warning.Tick();
            Assert.AreEqual(1, warning.rings.Crosses.Count, "쏘자마자 과녁 위에 뜬다");
            Assert.Greater(warning.rings.Crosses[0].Radius, 0f);

            shot.hasTarget = false;
            warning.Tick();
            Assert.IsEmpty(warning.rings.Crosses, "과녁이 없는 투사체에는 띄우지 않는다");

            shot.hasTarget = true;
            shot.TakeDamage(new DamageInfo(10f));
            warning.Tick();
            Assert.IsEmpty(warning.rings.Crosses, "격추하면 사라진다");
        }

        [Test]
        public void ProjectileWarning_ShowsHealthOnlyWhenOneShotIsNotEnough()
        {
            var warning = Hud<ProjectileWarningHud>();
            var small = Fire(1)[0];
            var large = Fire(1, 2f, 4f)[0];
            FlyTo(small, 0.8f);
            FlyTo(large, 0.6f);
            warning.Tick();
            Assert.Less(warning.rings.Rings[0].Health, 0f, "한 발이면 떨어지는 투사체");
            Assert.AreEqual(1f, warning.rings.Rings[1].Health, "맞히기 전부터 여러 발이 필요하다는 것을 알 수 있다");
            large.TakeDamage(new DamageInfo(1f));
            warning.Tick();
            Assert.AreEqual(0.75f, warning.rings.Rings[1].Health, 0.001f);
        }

        [Test]
        public void Speech_LimitsBubblesAndNeverRepeatsTheSameSpeaker()
        {
            var speech = Hud<SpeechHud>();
            var prefab = CreateTalker();
            var enemies = new List<Enemy>();
            for (var i = 0; i < speech.maxBubbles + 2; i++) enemies.Add(Spawn(prefab, new Vector3(i * 7f - 14f, 0f, 20f)));

            Attack(enemies[0]);
            Attack(enemies[0]);
            Assert.AreEqual(1, speech.Bubbles.Count);
            speech.Tick(5f);
            Assert.IsEmpty(speech.Bubbles);
            Attack(enemies[0]);
            Assert.IsEmpty(speech.Bubbles, "같은 적이 연달아 말하지 않는다");

            foreach (var enemy in enemies) Attack(enemy);
            Assert.AreEqual(speech.maxBubbles, speech.Bubbles.Count);
        }

        [Test]
        public void Speech_DoesNotOverlapOnScreen()
        {
            var speech = Hud<SpeechHud>();
            var prefab = CreateTalker();
            Attack(Spawn(prefab, new Vector3(0f, 0f, 10f)));
            Attack(Spawn(prefab, new Vector3(0f, 0f, 16f)));
            Assert.AreEqual(1, speech.Bubbles.Count, "앞뒤로 떨어져 있어도 화면에서는 겹친다");
            Attack(Spawn(prefab, new Vector3(6f, 0f, 10f)));
            Assert.AreEqual(2, speech.Bubbles.Count);
        }

        [Test]
        public void Speech_AlwaysShowsBossLines()
        {
            var speech = Hud<SpeechHud>();
            var prefab = CreateTalker();
            for (var i = 0; i < speech.maxBubbles; i++) Attack(Spawn(prefab, new Vector3(i * 7f, 0f, 20f)));
            speech.shoutChance = speech.lastWordsChance = 0f;

            var boss = Spawn(CreateTalker(data => data.IsBoss = true));
            for (var i = 0; i < 3; i++)
            {
                Attack(boss);
                Assert.AreEqual(speech.maxBubbles, speech.Bubbles.Count);
                Assert.IsTrue(speech.Bubbles.Any(bubble => bubble.Speaker == boss), $"{i + 1}번째 공격");
                speech.Tick(5f);
                Assert.IsEmpty(speech.Bubbles);
                speech.shoutChance = 1f;
                for (var k = 0; k < speech.maxBubbles; k++) Attack(Spawn(prefab, new Vector3(k * 7f, 0f, 20f)));
                speech.shoutChance = 0f;
            }
            Kill(boss);
            Assert.IsTrue(speech.Bubbles.Any(bubble => bubble.line.text == "유언"));
        }

        [Test]
        public void Speech_EndsWhenTheSpeakerDiesAndLeavesLastWords()
        {
            var speech = Hud<SpeechHud>();
            var enemy = Spawn(CreateTalker());
            Attack(enemy);
            speech.Tick(Frame);
            Assert.AreEqual("외침", speech.Bubbles.Single().line.text);

            speech.lastWordsChance = 0f;
            Kill(enemy);
            speech.Tick(Frame);
            Assert.IsEmpty(speech.Bubbles, "죽은 적의 외침은 사라진다");

            speech.lastWordsChance = 1f;
            Kill(Spawn(CreateTalker()));
            speech.Tick(Frame);
            Assert.AreEqual("유언", speech.Bubbles.Single().line.text);
            EndBattle();
            speech.Tick(Frame);
            Assert.IsEmpty(speech.Bubbles, "끝난 뒤에는 남지 않는다");
        }

        [Test]
        public void Speech_LastWordsFadeOutWhenAimed()
        {
            var speech = Hud<SpeechHud>();
            speech.lastWordsChance = 1f;
            Kill(Spawn(CreateTalker(), Vector3.forward * 12f));
            speech.Tick(0.2f);
            var bubble = speech.Bubbles.Single();
            hud.AimScreenPoint = bubble.transform.position;
            speech.Tick(0.05f);
            Assert.IsNotEmpty(speech.Bubbles, "바로 꺼지지 않고 흐려진다");
            Assert.Less(bubble.group.alpha, 1f);
            speech.Tick(0.25f);
            Assert.IsEmpty(speech.Bubbles, "조준점이 가리면 다잉 메시지가 빨리 사라진다");
        }

        [Test]
        public void Gold_RisesFromTheKilledEnemyAndIsBiggerForEliteAndBoss()
        {
            var gold = Hud<GoldHud>();
            Kill(Spawn(CreateEnemy(data => data.Gold = 7)));
            var normal = gold.Popups.Single();
            Assert.AreEqual("+7", normal.amount.text);
            gold.Tick(0.1f);
            var start = normal.transform.position.y;
            gold.Tick(0.3f);
            Assert.Greater(normal.transform.position.y, start);

            var elite = SpawnElite(CreateEnemy());
            var expected = elite.Gold;
            Kill(elite);
            Assert.AreEqual($"+{expected}", gold.Popups[1].amount.text, "정예 보정까지 더한 골드");
            Assert.Greater(gold.Popups[1].Size, normal.Size);
            Kill(Spawn(CreateEnemy(data => data.IsBoss = true)));
            Assert.Greater(gold.Popups[2].Size, gold.Popups[1].Size);

            gold.Tick(5f);
            Assert.IsEmpty(gold.Popups);
            Kill(Spawn(CreateEnemy()));
            Assert.AreEqual(1f, gold.Popups.Single().Size, "다시 쓰일 때 보스의 크기가 남지 않는다");
        }

        [Test]
        public void Gold_FliesIntoTheWalletOneAfterAnother()
        {
            var gold = Hud<GoldHud>();
            gold.Wallet = Track(new GameObject("Wallet", typeof(RectTransform))).GetComponent<RectTransform>();
            gold.Wallet.position = new Vector3(1600f, 1000f, 0f);
            var prefab = CreateEnemy(data => data.Gold = 7);
            Kill(Spawn(prefab));
            Kill(Spawn(prefab));
            Assert.AreEqual(14, gold.Flying);

            var first = gold.Popups[0];
            gold.Tick(gold.launchDelay - 0.01f);
            var start = Vector3.Distance(first.transform.position, gold.Wallet.position);
            for (var i = 0; i < 44; i++) gold.Tick(0.01f);
            Assert.Less(Vector3.Distance(first.transform.position, gold.Wallet.position), start * 0.2f);
            gold.Tick(0.03f);
            Assert.AreEqual(7, gold.Flying, "한꺼번에 처치해도 차례로 들어간다");
            gold.Tick(0.1f);
            Assert.AreEqual(0, gold.Flying);
        }

        [Test]
        public void Gold_NeverPilesUpPastTheLimit()
        {
            var gold = Hud<GoldHud>();
            var prefab = CreateEnemy();
            for (var i = 0; i < gold.maxPopups + 3; i++) Kill(Spawn(prefab));
            Assert.AreEqual(gold.maxPopups, gold.Popups.Count);
        }

        [Test]
        public void BossHealthBar_RebindsAfterThePreviousBossFalls()
        {
            var health = Hud<HealthBarHud>();
            var first = Spawn(CreateEnemy(data =>
            {
                data.IsBoss = true;
                data.DisplayName = "첫째";
            }));
            health.Tick(Frame);
            Assert.AreEqual("첫째", health.bossBar.nameText.text);

            Kill(first);
            var second = Spawn(CreateEnemy(data =>
            {
                data.IsBoss = true;
                data.DisplayName = "둘째";
            }));
            health.Tick(Frame);
            Assert.AreEqual("둘째", health.bossBar.nameText.text, "앞 보스가 쓰러지면 다음 보스에 다시 붙는다");
        }

        [Test]
        public void HealthBar_AppearsOnlyOnDamagedEnemyAndLeavesWithIt()
        {
            var health = Hud<HealthBarHud>();
            var hurt = Spawn(CreateEnemy());
            var untouched = Spawn(CreateEnemy());
            health.Tick(Frame);
            Assert.IsEmpty(health.Bars, "멀쩡한 적에게는 체력바가 없다");

            hurt.Health.TakeDamage(new DamageInfo(5f));
            health.Tick(Frame);
            Assert.IsTrue(health.Bars.ContainsKey(hurt));
            Assert.IsFalse(health.Bars.ContainsKey(untouched));

            Kill(hurt);
            health.Tick(Frame);
            health.Tick(1f);
            Assert.IsEmpty(health.Bars);
        }

        [Test]
        public void HealthBar_HidesAWhileAfterTheLastHit()
        {
            var bar = Object.Instantiate(Load<EnemyHealthBar>("EnemyHealthBar"), hud.worldLayer);
            var enemy = Spawn(CreateEnemy());
            enemy.Health.TakeDamage(new DamageInfo(5f));
            bar.Bind(enemy);
            Assert.IsTrue(bar.Tick(view, 1f, 1f));
            enemy.Health.TakeDamage(new DamageInfo(5f));
            Assert.IsTrue(bar.Tick(view, 1f, 1f), "다시 맞으면 더 오래 남는다");
            Assert.IsFalse(bar.Tick(view, 1f, 1f));
        }

        [Test]
        public void HealthBar_ShowsShieldAboveHealth()
        {
            var bar = Object.Instantiate(Load<EnemyHealthBar>("EnemyHealthBar"), hud.worldLayer);
            var enemy = Spawn(CreateEnemy(data => data.MaxShield = 20f));
            enemy.Health.TakeDamage(new DamageInfo(5f));
            bar.Bind(enemy);
            bar.Tick(view, 1f, Frame);
            Assert.AreEqual(0.75f, enemy.Health.ShieldRatio, 0.001f);
            Assert.AreEqual(1f, enemy.Health.Ratio, "쉴드가 남아 있으면 체력바는 가득하다");

            enemy.Health.TakeDamage(new DamageInfo(20f));
            bar.Tick(view, 1f, Frame);
            Assert.AreEqual(0f, enemy.Health.ShieldCurrent);
            Assert.Less(enemy.Health.Ratio, 1f, "쉴드가 깨진 뒤에야 체력이 줄어든다");
        }

        [Test]
        public void HealthBar_MarksEliteAndForgetsItWhenReused()
        {
            var bar = Object.Instantiate(Load<EnemyHealthBar>("EnemyHealthBar"), hud.worldLayer);
            bar.Bind(SpawnElite(CreateEnemy()));
            bar.Tick(view, 1f, Frame);
            Assert.IsTrue(bar.eliteLabel.enabled);
            Assert.Greater(bar.GetComponent<HealthBarGraphic>().frameColor.a, 0f);

            bar.Bind(Spawn(CreateEnemy()));
            bar.Tick(view, 1f, Frame);
            Assert.IsFalse(bar.eliteLabel.enabled);
            Assert.AreEqual(0f, bar.GetComponent<HealthBarGraphic>().frameColor.a);
        }

        [Test]
        public void DamageNumber_AddsPelletsAndColorsByPart()
        {
            var hits = Hud<HitFeedbackHud>();
            var enemy = CreateEnemy();
            AddWeakPoint(enemy);
            enemy = Spawn(enemy);
            enemy.Health.TakeDamage(new DamageInfo(3f));
            enemy.Health.TakeDamage(new DamageInfo(4f));
            Assert.AreEqual("7", TextOf(hits.Numbers.Single()).text, "같은 프레임에 맞은 피해는 합친다");
            enemy.WeakPoints[0].TakeDamage(new DamageInfo(5f));
            Assert.AreEqual("10", TextOf(hits.Numbers[1]).text, "약점 배율이 적용된 피해");
            hits.Tick(0.1f);
            Assert.AreNotEqual(TextOf(hits.Numbers[0]).color, TextOf(hits.Numbers[1]).color);

            var white = TextOf(hits.Numbers[0]).color;
            Kill(enemy);
            hits.Tick(5f);
            Assert.IsEmpty(hits.Numbers);
            Spawn(CreateEnemy()).Health.TakeDamage(new DamageInfo(2f));
            hits.Tick(0.1f);
            Assert.AreEqual("2", TextOf(hits.Numbers.Single()).text);
            Assert.AreEqual(white, TextOf(hits.Numbers.Single()).color, "다시 쓰일 때 처치한 색이 남지 않는다");
        }

        [Test]
        public void HitMarker_IgnoresDamageThatWasNotAimed()
        {
            var hits = Hud<HitFeedbackHud>();
            var enemy = Spawn(CreateEnemy());
            enemy.Health.TakeDamage(new DamageInfo(1f));
            hits.Tick(Frame);
            Assert.IsFalse(hits.hitMarker.enabled, "쪼기처럼 맞은 위치가 없는 피해");
            Assert.AreEqual("1", TextOf(hits.Numbers.Single()).text, "얼마나 들어갔는지는 보여준다");

            var center = enemy.AttachPoint.position;
            enemy.Health.TakeDamage(new DamageInfo(1f, center));
            hits.Tick(Frame);
            Assert.IsFalse(hits.hitMarker.enabled, "다른 적의 폭발에 휩쓸린 피해");

            enemy.Health.TakeDamage(new DamageInfo(1f, center + Vector3.back * 0.3f));
            hits.Tick(Frame);
            Assert.IsTrue(hits.hitMarker.enabled, "탄이 몸에 맞았다");
        }

        [Test]
        public void WeakPointMarker_DoesNotLookAimedBehindAnotherEnemy()
        {
            var prefab = CreateEnemy();
            AddWeakPoint(prefab);
            var weakPoint = Spawn(prefab, Vector3.forward * 20f).WeakPoints[0];
            hud.AimScreenPoint = view.WorldToScreenPoint(weakPoint.transform.position);
            for (var i = 0; i < 60; i++) hud.Tick(Frame);
            var open = Marker().GetComponent<ReticleGraphic>().color;

            var middle = Vector3.Lerp(view.transform.position, weakPoint.transform.position, 0.5f);
            var front = Spawn(CreateEnemy(), new Vector3(middle.x, 0f, middle.z));
            var wall = front.gameObject.AddComponent<BoxCollider>();
            wall.size = new Vector3(2f, 10f, 0.5f);
            Physics.SyncTransforms();
            for (var i = 0; i < 60; i++) hud.Tick(Frame);
            Assert.IsTrue(Marker().GetComponent<ReticleGraphic>().enabled, "어디에 있는지는 계속 알려준다");
            Assert.AreNotEqual(open, Marker().GetComponent<ReticleGraphic>().color, "쏴도 앞의 적에게 맞는다");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void WeakPointMarker_IsEmphasizedOnlyOnBosses(bool isBoss)
        {
            var prefab = CreateEnemy(data => data.IsBoss = isBoss);
            AddWeakPoint(prefab);
            Spawn(prefab);
            for (var i = 0; i < 10; i++) hud.Tick(Frame);
            Assert.AreEqual(isBoss, Marker().GetComponentInChildren<WeakPointFlare>(true).enabled);
        }

        [Test]
        public void WeakPointMarker_FollowsWhetherTheWeakPointIsOpen()
        {
            var prefab = CreateEnemy();
            AddWeakPoint(prefab, false);
            var enemy = Spawn(prefab);
            hud.Tick(Frame);
            Assert.IsNull(Marker(), "닫힌 약점에는 마커가 없다");
            enemy.WeakPoints[0].Open();
            for (var i = 0; i < 10; i++) hud.Tick(Frame);
            Assert.IsTrue(Marker().GetComponent<ReticleGraphic>().enabled);
            enemy.WeakPoints[0].SetExposed(false);
            for (var i = 0; i < 10; i++) hud.Tick(Frame);
            Assert.IsNull(Marker());

            enemy.WeakPoints[0].Open();
            hud.Tick(Frame);
            Assert.IsNotNull(Marker());
            EndBattle();
            hud.Tick(Frame);
            Assert.IsNull(Marker(), "끝난 뒤에는 남지 않는다");
        }

        [TestCase(1920, 1080)]
        [TestCase(1280, 720)]
        [TestCase(2560, 1080)]
        [TestCase(1024, 768)]
        public void FixedPanels_StayClearOfTheCombatHud(int width, int height)
        {
            SetResolution(width, height);
            var health = Hud<HealthBarHud>();
            Spawn(CreateEnemy(data => data.IsBoss = true));
            Spawn(CreateIntroduced("졸개"));
            director.Tick(0.1f);
            Run(Hud<BattleBanner>(), 0.5f);
            Hud<EnemyIntroCard>().Tick(0.1f);
            Hud<EnemyIntroCard>().Tick(1f);
            health.Tick(1f);

            // 전투 HUD가 차지하는 자리(1920x1080 기준). CanvasScaler의 Match 0.5와 같은 배율로 커진다.
            var scale = Mathf.Sqrt(width / 1920f * (height / 1080f));
            var boss = Area(health.bossBar.nameText.rectTransform);
            var bossBottom = Area(health.bossBar.castBar.rectTransform).center.y;
            var banner = Area((RectTransform)Hud<BattleBanner>().transform);
            var card = Area((RectTransform)Hud<EnemyIntroCard>().transform);
            Assert.Less(boss.center.y + 16f * scale, height - 145f * scale, "보스 이름이 웨이브 표시 아래에 있다");
            Assert.Greater(bossBottom, height * 0.74f, "보스 얼굴 위에서 끝난다");
            Assert.LessOrEqual(banner.yMax, height - 145f * scale);
            Assert.Greater(banner.yMin, height * 0.72f, "하늘을 나는 적 위에서 끝난다");
            Assert.Less(banner.xMax, width - 300f * scale, "오른쪽 위의 상점 안내를 가리지 않는다");
            Assert.Less(card.yMax, height - 110f * scale, "설정 단추 아래");
            Assert.Greater(card.yMin, 260f * scale, "체력 표시 위");
            Assert.GreaterOrEqual(card.xMin, 0f);
        }

        private T Hud<T>() where T : Component => hud.GetComponentInChildren<T>(true);

        private WeakPointMarker Marker() => hud.worldLayer.GetComponentInChildren<WeakPointMarker>();

        private static UnityEngine.UI.Text TextOf(Component item) => item.GetComponent<UnityEngine.UI.Text>();

        private static T Load<T>(string name) where T : Component =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}{name}.prefab").GetComponent<T>();

        private static SurvivalConfig.Phase Wave(float start) => new SurvivalConfig.Phase { startTime = start };

        private static void Run(BattleBanner banner, float seconds)
        {
            for (var i = Mathf.RoundToInt(seconds / 0.01f); i > 0; i--) banner.Tick(0.01f);
        }

        private void SetResolution(int width, int height) =>
            view.targetTexture = Track(new RenderTexture(width, height, 0));

        private void EndBattle()
        {
            Player.health = 0f;
            director.Tick(Frame);
            Assert.AreEqual(SurvivalState.Failed, director.State);
            Player.health = 1000f;
        }

        private Enemy CreateIntroduced(string name, System.Action<EnemyData> setup = null) => CreateEnemy(data =>
        {
            data.DisplayName = name;
            setup?.Invoke(data);
        });

        private Enemy CreateTalker(System.Action<EnemyData> setup = null) => CreateEnemy(data =>
        {
            data.Shouts = new[] { "외침" };
            data.LastWords = new[] { "유언" };
            setup?.Invoke(data);
        });

        private Enemy Spawn(Enemy prefab, Vector3? position = null)
        {
            var enemy = spawner.SpawnAt(prefab, position ?? Vector3.forward * 15f);
            enemy.Tick(1f);
            return enemy;
        }

        private Enemy SpawnElite(Enemy prefab)
        {
            var enemy = spawner.SpawnAt(prefab, Vector3.forward * 15f, EnemyPower.Normal.AsElite(spawner.elite));
            enemy.Tick(1f);
            return enemy;
        }

        private static void Attack(Enemy enemy) =>
            EnemyEvents.RaiseAttacked(new EnemyAttackInfo(enemy, AttackKind.Shout, enemy.HeadPosition));

        private static void Kill(Enemy enemy) => enemy.Health.TakeDamage(new DamageInfo(1000000f));

        /// <summary>적이 투사체를 하나씩 쏘게 한다. 투사체는 아직 날아가지 않는다.</summary>
        private List<EnemyProjectile> Fire(int count, float size = 1f, float health = 1f)
        {
            var before = Events.Fired.Count;
            var prefab = CreateShooter();
            var projectile = prefab.GetComponent<ProjectileAttack>().projectilePrefab;
            projectile.transform.localScale = Vector3.one * size;
            Set(projectile, "maxHealth", health);
            var enemies = new List<Enemy>();
            for (var i = 0; i < count; i++) enemies.Add(Spawn(prefab, new Vector3(i * 2f - count, 0f, 9f)));
            for (var i = 0; i < 400 && Events.Fired.Count < before + count; i++)
                foreach (var enemy in enemies) enemy.Tick(Frame);
            Assert.GreaterOrEqual(Events.Fired.Count, before + count);
            return Events.Fired.GetRange(before, count);
        }

        private static void FlyTo(EnemyProjectile projectile, float progress)
        {
            while (projectile.Progress < progress) projectile.Tick(0.005f);
        }

        private static Rect Area(RectTransform item)
        {
            var corners = new Vector3[4];
            item.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }
    }
}
