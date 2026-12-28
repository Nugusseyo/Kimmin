using System;
using System.IO;
using JCJ.Testing;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace JCJ.Editor
{
    /// <summary>임시 외형의 적과 테스트 씬을 만든다. 이미 있는 에셋은 덮어쓰지 않는다.</summary>
    internal static class EnemyPrototypeBuilder
    {
        private const string Root = "Assets/0.Works/JCJ";
        private const string ScenePath = Root + "/Scenes/EnemyTest.unity";

        [MenuItem("JCJ/프로토타입 에셋 생성")]
        internal static void Build()
        {
            foreach (var folder in new[] { "Data", "Prefabs", "Materials", "Scenes" })
                if (!AssetDatabase.IsValidFolder($"{Root}/{folder}")) AssetDatabase.CreateFolder(Root, folder);

            var projectile = BuildProjectile();
            var rusher = BuildRusher();
            var shooter = BuildShooter(projectile);
            var flyer = BuildFlyer(projectile);
            var tank = BuildTank();
            var boss = BuildBoss(projectile, rusher);
            BuildWeakPointHud();
            var config = BuildConfig(rusher, shooter, flyer, tank, boss);
            AssetDatabase.SaveAssets();

            if (!File.Exists(ScenePath)) BuildScene(config, new[] { rusher, shooter, flyer, tank, boss });
        }

        private static EnemyProjectile BuildProjectile() => GetPrefab<EnemyProjectile>("EnemyProjectile", root =>
        {
            AddShape(root.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.5f,
                GetMaterial("M_Projectile", new Color(1f, 0.2f, 0.5f), true));
            root.AddComponent<SphereCollider>().radius = 0.35f;
            AddBody(root);
            root.AddComponent<EnemyProjectile>();
        });

        private static Enemy BuildRusher() => GetPrefab<Enemy>("Enemy_Rusher", root =>
        {
            var material = GetMaterial("M_Rusher", new Color(0.9f, 0.45f, 0.2f));
            var visual = SetupEnemy(root, "Rusher", new Vector3(1f, 1f, 1f), 0.5f, d =>
            {
                d.MaxHealth = 30; d.Gold = 5; d.MoveSpeed = 7; d.Damage = 5; d.AttackRange = 4;
                d.AttackInterval = 1.2f; d.TelegraphTime = 0.4f;
            });
            AddShape(visual, PrimitiveType.Sphere, Vector3.up * 0.5f, Vector3.one, material);
            AddEyes(visual, new Vector3(0f, 0.6f, 0.45f), 0.2f);
            root.AddComponent<MeleeAttack>();
        });

        private static Enemy BuildShooter(EnemyProjectile projectile) => GetPrefab<Enemy>("Enemy_Shooter", root =>
        {
            var material = GetMaterial("M_Shooter", new Color(0.3f, 0.7f, 0.4f));
            var visual = SetupEnemy(root, "Shooter", new Vector3(0.9f, 1.8f, 0.9f), 0.9f, d =>
            {
                d.MaxHealth = 50; d.Gold = 10; d.MoveSpeed = 4; d.Damage = 8; d.AttackRange = 12;
                d.AttackInterval = 2.2f; d.TelegraphTime = 0.6f;
            });
            AddShape(visual, PrimitiveType.Capsule, Vector3.up * 0.9f, new Vector3(0.9f, 0.9f, 0.9f), material);
            AddShape(visual, PrimitiveType.Cube, new Vector3(0f, 1f, 0.6f), new Vector3(0.25f, 0.25f, 0.8f), material);
            AddEyes(visual, new Vector3(0f, 1.45f, 0.4f), 0.18f);
            AddProjectileAttack(root, projectile, new Vector3(0f, 1f, 1.1f));
        });

        private static Enemy BuildFlyer(EnemyProjectile projectile) => GetPrefab<Enemy>("Enemy_Flyer", root =>
        {
            var material = GetMaterial("M_Flyer", new Color(0.35f, 0.6f, 0.95f));
            var visual = SetupEnemy(root, "Flyer", new Vector3(1.2f, 0.8f, 1f), 0f, d =>
            {
                d.MaxHealth = 40; d.Gold = 10; d.MoveSpeed = 5; d.Damage = 6; d.AttackRange = 14;
                d.AttackInterval = 1.8f; d.TelegraphTime = 0.5f; d.HoverHeight = 4; d.BobAmplitude = 0.5f;
            });
            AddShape(visual, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.9f, 0.7f, 0.9f), material);
            AddShape(visual, PrimitiveType.Cube, Vector3.up * 0.15f, new Vector3(2.2f, 0.08f, 0.5f), material);
            AddEyes(visual, new Vector3(0f, 0.1f, 0.4f), 0.18f);
            AddProjectileAttack(root, projectile, new Vector3(0f, -0.2f, 0.7f));
        });

        private static Enemy BuildTank() => GetPrefab<Enemy>("Enemy_Tank", root =>
        {
            var material = GetMaterial("M_Tank", new Color(0.5f, 0.45f, 0.55f));
            var visual = SetupEnemy(root, "Tank", new Vector3(2f, 2.2f, 1.8f), 1.1f, d =>
            {
                d.MaxHealth = 250; d.Gold = 30; d.MoveSpeed = 2; d.Damage = 25; d.AttackRange = 5.5f;
                d.AttackInterval = 2.5f; d.TelegraphTime = 1f; d.KnockbackResistance = 0.9f;
            });
            AddShape(visual, PrimitiveType.Cube, Vector3.up * 1.1f, new Vector3(2f, 2.2f, 1.8f), material);
            AddEyes(visual, new Vector3(0f, 1.8f, 0.9f), 0.3f);
            root.AddComponent<MeleeAttack>();
            WeakPointPlacer.Create(root.GetComponent<Enemy>(), new Vector3(0f, 1.1f, 0.95f), 0.35f).label = "코어";
        });

        private static Enemy BuildBoss(EnemyProjectile projectile, Enemy minion) => GetPrefab<Enemy>("Enemy_Boss", root =>
        {
            var material = GetMaterial("M_Boss", new Color(0.65f, 0.15f, 0.2f));
            var visual = SetupEnemy(root, "Boss", new Vector3(5f, 6f, 4f), 3f, d =>
            {
                d.IsBoss = true; d.MaxHealth = 3000; d.Gold = 300; d.MoveSpeed = 4; d.Damage = 12; d.AttackRange = 20;
                d.TelegraphTime = 1f; d.KnockbackResistance = 1f; d.SpawnDuration = 1f; d.DeathDuration = 1.2f;
            });
            AddShape(visual, PrimitiveType.Cube, Vector3.up * 3f, new Vector3(5f, 6f, 4f), material);
            AddShape(visual, PrimitiveType.Cylinder, new Vector3(-3f, 3.5f, 0.5f), new Vector3(1f, 1.5f, 1f), material);
            AddShape(visual, PrimitiveType.Cylinder, new Vector3(3f, 3.5f, 0.5f), new Vector3(1f, 1.5f, 1f), material);
            AddEyes(visual, new Vector3(0f, 5f, 2f), 0.8f);

            var enemy = root.GetComponent<Enemy>();
            var left = AddChargeWeakPoint(enemy, "왼쪽 코어", new Vector3(-1.5f, 3f, 2.1f));
            var right = AddChargeWeakPoint(enemy, "오른쪽 코어", new Vector3(1.5f, 3f, 2.1f));

            var barrage = root.AddComponent<BarragePattern>();
            barrage.projectilePrefab = projectile;
            barrage.muzzle = AddPoint(root.transform, "Muzzle", new Vector3(0f, 3.5f, 2.8f));
            var summon = root.AddComponent<SummonPattern>();
            summon.minionPrefab = minion;
            var charge = root.AddComponent<ChargePattern>();
            charge.weakPoints = new[] { left, right };
            root.AddComponent<BossController>().patterns = new BossPattern[] { barrage, summon, charge };
        });

        private static WeakPointHud BuildWeakPointHud()
        {
            var marker = GetPrefab<WeakPointMarker>("WeakPointMarker", root =>
            {
                root.AddComponent<RectTransform>();
                root.AddComponent<ReticleGraphic>().raycastTarget = false;
                root.AddComponent<WeakPointMarker>();
            });
            return GetPrefab<WeakPointHud>("WeakPointHud", root =>
            {
                root.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                root.AddComponent<WeakPointHud>().markerPrefab = marker;
                AddHitFeedback(root);
                AddCrosshair(root);
                AddHealthBars(root);
            });
        }

        internal static void AddCrosshair(GameObject hudRoot)
        {
            var crosshair = new GameObject("Crosshair", typeof(RectTransform));
            crosshair.transform.SetParent(hudRoot.transform, false);
            // 데미지 숫자나 약점 마커보다 항상 위에 그린다.
            var canvas = crosshair.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 1;
            crosshair.AddComponent<CrosshairGraphic>().raycastTarget = false;
        }

        internal static void AddHealthBars(GameObject hudRoot)
        {
            var hud = hudRoot.AddComponent<HealthBarHud>();
            hud.barPrefab = GetPrefab<EnemyHealthBar>("EnemyHealthBar", root =>
            {
                AddBarGraphic(root, new Color(1f, 0.3f, 0.25f));
                root.AddComponent<EnemyHealthBar>();
            });

            var bossRoot = new GameObject("BossHealthBar", typeof(RectTransform));
            bossRoot.transform.SetParent(hudRoot.transform, false);
            var graphic = AddBarGraphic(bossRoot, new Color(0.95f, 0.2f, 0.25f));
            graphic.skew = 14f;
            graphic.border = 3f;
            var bossBar = bossRoot.AddComponent<BossHealthBar>();
            bossBar.nameText = AddBarText(bossRoot.transform, "Name", TextAnchor.LowerLeft);
            bossBar.percentText = AddBarText(bossRoot.transform, "Percent", TextAnchor.LowerRight);
            hud.bossBar = bossBar;
            AddBossBanner(hudRoot);
        }

        internal static void AddBossBanner(GameObject hudRoot)
        {
            var root = new GameObject("BossBanner", typeof(RectTransform), typeof(CanvasGroup));
            root.transform.SetParent(hudRoot.transform, false);
            ((RectTransform)root.transform).sizeDelta = new Vector2(1920f, 150f);
            AddStrip(root.transform, "Back", 0f, 0f, new Color(0.04f, 0.03f, 0.05f, 0.8f), true);
            AddStrip(root.transform, "Top", 71f, 8f, new Color(0.95f, 0.2f, 0.25f), false);
            AddStrip(root.transform, "Bottom", -71f, 8f, new Color(0.95f, 0.2f, 0.25f), false);

            var banner = root.AddComponent<BossBanner>();
            banner.title = AddBannerText(root.transform, "Title", 60, 14f, Color.white);
            AddBannerText(root.transform, "Slogan", 26, -40f, new Color(1f, 0.45f, 0.4f)).text = "전 구역 퍼리 출입 금지";
            hudRoot.GetComponent<HealthBarHud>().bossBanner = banner;
        }

        private static void AddStrip(Transform parent, string name, float y, float height, Color color, bool fill)
        {
            var strip = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            strip.transform.SetParent(parent, false);
            strip.color = color;
            strip.raycastTarget = false;
            strip.rectTransform.anchorMin = new Vector2(0f, fill ? 0f : 0.5f);
            strip.rectTransform.anchorMax = new Vector2(1f, fill ? 1f : 0.5f);
            strip.rectTransform.sizeDelta = new Vector2(0f, height);
            strip.rectTransform.anchoredPosition = new Vector2(0f, y);
        }

        private static Text AddBannerText(Transform parent, string name, int size, float y, Color color)
        {
            var text = AddBarText(parent, name, TextAnchor.MiddleCenter);
            text.fontSize = size;
            text.color = color;
            text.rectTransform.sizeDelta = new Vector2(1600f, 80f);
            text.rectTransform.anchoredPosition = new Vector2(0f, y);
            return text;
        }

        private static HealthBarGraphic AddBarGraphic(GameObject root, Color color)
        {
            var graphic = root.AddComponent<HealthBarGraphic>();
            graphic.color = color;
            graphic.raycastTarget = false;
            var group = root.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            return graphic;
        }

        private static Text AddBarText(Transform parent, string name, TextAnchor alignment)
        {
            var text = new GameObject(name, typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(parent, false);
            text.rectTransform.sizeDelta = new Vector2(810f, 40f);
            text.rectTransform.anchoredPosition = new Vector2(0f, 36f);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 28;
            text.fontStyle = FontStyle.Bold;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
            return text;
        }

        internal static void AddHitFeedback(GameObject hudRoot)
        {
            var hitMarker = new GameObject("HitMarker", typeof(RectTransform)).AddComponent<HitMarkerGraphic>();
            hitMarker.transform.SetParent(hudRoot.transform, false);
            hitMarker.raycastTarget = false;

            var feedback = hudRoot.AddComponent<HitFeedbackHud>();
            feedback.hitMarker = hitMarker;
            feedback.numberPrefab = GetPrefab<DamageNumber>("DamageNumber", root =>
            {
                var text = root.AddComponent<Text>();
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.fontSize = 46;
                text.fontStyle = FontStyle.BoldAndItalic;
                text.alignment = TextAnchor.MiddleCenter;
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                text.raycastTarget = false;
                var outline = root.AddComponent<Outline>();
                outline.effectColor = new Color(0.1f, 0.02f, 0.02f, 0.9f);
                outline.effectDistance = new Vector2(2.5f, -2.5f);
                root.AddComponent<DamageNumber>();
            });
        }

        /// <summary>현재 씬에 약점 표시 UI를 추가하고 스포너와 연결한다.</summary>
        [MenuItem("JCJ/현재 씬에 약점 UI 추가")]
        internal static void AddWeakPointHudToScene()
        {
            var spawner = Object.FindAnyObjectByType<EnemySpawner>();
            if (!spawner || Object.FindAnyObjectByType<WeakPointHud>())
            {
                Debug.LogWarning("EnemySpawner가 없거나 약점 UI가 이미 있습니다.");
                return;
            }
            var hud = (WeakPointHud)PrefabUtility.InstantiatePrefab(BuildWeakPointHud(), spawner.gameObject.scene);
            hud.spawner = spawner;
            PrefabUtility.RecordPrefabInstancePropertyModifications(hud);
            Undo.RegisterCreatedObjectUndo(hud.gameObject, "약점 UI 추가");
            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
        }

        private static EnemyWeakPoint AddChargeWeakPoint(Enemy enemy, string label, Vector3 position)
        {
            var weakPoint = WeakPointPlacer.Create(enemy, position, 0.6f);
            weakPoint.label = label;
            weakPoint.alwaysExposed = false;
            weakPoint.breakable = true;
            weakPoint.breakHealth = 100f;
            return weakPoint;
        }

        private static Transform SetupEnemy(GameObject root, string dataName, Vector3 hitboxSize, float hitboxHeight,
            Action<EnemyData> configure)
        {
            var enemy = root.AddComponent<Enemy>();
            enemy.data = GetAsset<EnemyData>($"{Root}/Data/{dataName}.asset", d =>
            {
                d.DisplayName = dataName;
                configure(d);
            });
            AddBody(root);

            var visual = AddPoint(root.transform, "Visual", Vector3.zero);
            root.AddComponent<EnemyView>().visual = visual;
            AddPoint(root.transform, "Hitbox", Vector3.up * hitboxHeight).gameObject
                .AddComponent<BoxCollider>().size = hitboxSize;
            enemy.attachPoint = AddPoint(root.transform, "AttachPoint", Vector3.up * hitboxHeight);
            return visual;
        }

        private static void AddProjectileAttack(GameObject root, EnemyProjectile projectile, Vector3 muzzle)
        {
            var attack = root.AddComponent<ProjectileAttack>();
            attack.projectilePrefab = projectile;
            attack.muzzle = AddPoint(root.transform, "Muzzle", muzzle);
        }

        // 무기가 트리거/충돌 방식 투사체를 써도 감지되도록 kinematic Rigidbody를 붙인다.
        private static void AddBody(GameObject root)
        {
            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
        }

        private static Transform AddPoint(Transform parent, string name, Vector3 position)
        {
            var point = new GameObject(name).transform;
            point.SetParent(parent, false);
            point.localPosition = position;
            return point;
        }

        private static void AddEyes(Transform parent, Vector3 center, float size)
        {
            var white = GetMaterial("M_EyeWhite", Color.white);
            var black = GetMaterial("M_EyeBlack", Color.black);
            for (var side = -1; side <= 1; side += 2)
            {
                var position = center + Vector3.right * (side * size * 0.8f);
                AddShape(parent, PrimitiveType.Sphere, position, Vector3.one * size, white);
                AddShape(parent, PrimitiveType.Sphere, position + new Vector3(-side * size * 0.15f, 0f, size * 0.35f),
                    Vector3.one * (size * 0.5f), black);
            }
        }

        private static GameObject AddShape(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale,
            Material material)
        {
            var shape = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(shape.GetComponent<Collider>());
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            shape.GetComponent<Renderer>().sharedMaterial = material;
            return shape;
        }

        private static SurvivalConfig BuildConfig(Enemy rusher, Enemy shooter, Enemy flyer, Enemy tank, Enemy boss) =>
            GetAsset<SurvivalConfig>($"{Root}/Data/SurvivalConfig.asset", config =>
            {
                config.BossPrefab = boss;
                config.phases = new[]
                {
                    Phase(0f, 2f, 1f, (rusher, 1f)),
                    Phase(45f, 1.8f, 1.1f, (rusher, 3f), (shooter, 2f)),
                    Phase(90f, 1.6f, 1.2f, (rusher, 3f), (shooter, 2f), (flyer, 2f)),
                    Phase(150f, 1.5f, 1.35f, (rusher, 3f), (shooter, 2f), (flyer, 2f), (tank, 1f)),
                    Phase(240f, 3f, 1.5f, (rusher, 3f), (shooter, 1f), (flyer, 1f)),
                };
            });

        private static SurvivalConfig.Phase Phase(float start, float interval, float multiplier,
            params (Enemy prefab, float weight)[] entries) => new SurvivalConfig.Phase
        {
            startTime = start,
            spawnInterval = interval,
            healthMultiplier = multiplier,
            damageMultiplier = multiplier,
            entries = Array.ConvertAll(entries, e => new SurvivalConfig.Entry { prefab = e.prefab, weight = e.weight }),
        };

        private static void BuildScene(SurvivalConfig config, Enemy[] prefabs)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var camera = Camera.main;
            camera.transform.SetPositionAndRotation(new Vector3(0.8f, 2.4f, -4f), Quaternion.Euler(3f, 0f, 0f));

            var ground = AddShape(null, PrimitiveType.Cube, new Vector3(0f, -0.5f, 18f), new Vector3(60f, 1f, 60f),
                GetMaterial("M_Ground", new Color(0.45f, 0.43f, 0.4f)));
            ground.name = "Ground";
            var cover = AddShape(null, PrimitiveType.Cube, new Vector3(0f, 0.5f, 1.2f), new Vector3(3f, 1f, 0.5f),
                GetMaterial("M_Cover", new Color(0.3f, 0.32f, 0.36f)));
            cover.name = "Cover";

            var player = new GameObject("TestPlayer").AddComponent<TestPlayer>();
            AddShape(player.transform, PrimitiveType.Capsule, Vector3.up * 0.8f, Vector3.one * 0.8f,
                GetMaterial("M_Player", new Color(0.95f, 0.75f, 0.5f)));
            var aim = AddPoint(player.transform, "AimPoint", Vector3.up * 1.2f);

            var spawner = new GameObject("EnemySpawner").AddComponent<EnemySpawner>();
            spawner.targetPoint = aim;
            spawner.spawnPoints = new Transform[5];
            var points = new GameObject("SpawnPoints").transform;
            for (var i = 0; i < 5; i++)
                spawner.spawnPoints[i] = AddPoint(points, $"SpawnPoint {i + 1}", new Vector3((i - 2) * 6f, 0f, 34f));

            var director = new GameObject("SurvivalDirector").AddComponent<SurvivalDirector>();
            director.config = config;
            director.spawner = spawner;

            var tools = new GameObject("TestTools");
            var gun = tools.AddComponent<TestGun>();
            gun.aimCamera = camera;
            gun.spawner = spawner;
            var hud = tools.AddComponent<EnemyTestHud>();
            hud.director = director;
            hud.spawner = spawner;
            hud.player = player;
            hud.gun = gun;
            hud.spawnPrefabs = prefabs;
            AddWeakPointHudToScene();

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static T GetPrefab<T>(string name, Action<GameObject> build) where T : Component
        {
            var path = $"{Root}/Prefabs/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing) return existing;

            // 열려 있는 씬이 수정된 것으로 표시되지 않도록 미리보기 씬에서 만든다.
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject(name);
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, preview);
                build(root);
                return PrefabUtility.SaveAsPrefabAsset(root, path).GetComponent<T>();
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static T GetAsset<T>(string path, Action<T> configure) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            configure(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Material GetMaterial(string name, Color color, bool unlit = false)
        {
            var path = $"{Root}/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Shader.Find(unlit
                ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
