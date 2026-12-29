using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using JCJ;
using JCJ.Integration;
using JJM.Shop;
using JYG.Weapons;
using Kimmin.Settings;
using Kimmin.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Kimmin.Tutorial
{
    /// <summary>
    /// 튜토리얼 진행. 실제 게임 씬을 불러와 웨이브만 끄고, 적을 하나씩 내보내며 조작을 직접 해 보게 한다.
    /// 안내가 뜨면 게임이 멈추고, 알려 준 키를 눌러야 이어진다.
    /// </summary>
    // 안내를 푼 키가 같은 프레임에 게임에도 먹히도록 게임의 입력보다 먼저 실행한다.
    [DefaultExecutionOrder(-200)]
    public class TutorialGuide : MonoBehaviour
    {
        [SerializeField] private TutorialView view;
        [SerializeField, Tooltip("게임 시작, 타이틀로 순서")] private MenuButton[] endItems;
        [SerializeField, Tooltip("씬을 여닫을 때 화면을 덮는 판")] private RectTransform cover;

        [Header("씬. 빌드 설정에도 들어 있어야 한다")]
        [SerializeField] private string gameScene = "Game";
        [SerializeField] private string titleScene = "Title";

        [Header("적")]
        [SerializeField, Tooltip("다가와서 때리는 적")] private Enemy walker;
        [SerializeField, Tooltip("멀리서 쏘는 적. 엄폐를 배울 때 나온다")] private Enemy shooter;
        [SerializeField, Min(0f), Tooltip("적의 공격력 배율")] private float enemyDamage = 0.2f;
        [SerializeField, Min(1f), Tooltip("멀리서 쏘는 적의 체력 배율. 앞에서 궁극기로 부른 고양이들이 엄폐를 배우는 동안 쓰러뜨리지 못할 만큼 높인다")] private float shooterHealth = 100f;
        [SerializeField, Min(0f), Tooltip("궁극기로 부른 고양이들이 머무는 시간(초). 엄폐를 배울 때 날아오는 발사체를 다 떨어뜨리지 않게 짧게 한다")] private float catStay = 4f;

        private readonly HashSet<GameKey> learned = new();
        private readonly List<Enemy> foes = new();
        private readonly Vector3[] corners = new Vector3[4];
        private readonly List<RaycastResult> hits = new();
        private EnemySpawner spawner;
        private WeaponController weapons;
        private PlayerHealth player;
        private PlayerCover playerCover;
        private SkillGauge gauge;
        private BarricadeHealth barricade;
        private ShopInstaller shop;
        private SettingsScreen settings;
        private GameOverScreen result;
        private WeaponTooltip tooltip;

        private GameKey asked;       // 안내 카드가 기다리는 키
        private bool waitsContinue;  // 아무 조작 없이 넘기는 카드
        private bool waitsClick;     // 가리키는 곳을 누르거나 마우스를 올려야 하는 카드
        private bool isPreviewing;   // 안내 없이 결과나 랭킹 화면만 보여 주는 동안
        private bool ready, ending, leaving;
        private int selected;

        private bool IsShopOpen => shop.gameObject.activeSelf;
        private bool IsCardOpen => asked != null || waitsContinue || waitsClick || isPreviewing || ending;

        private IEnumerator Start()
        {
            for (int i = 0; i < endItems.Length; i++) endItems[i].Bind(i, Point, Choose);
            if (!Application.CanStreamedLevelBeLoaded(gameScene))
            {
                Debug.LogError($"[TutorialGuide] '{gameScene}' 씬을 열 수 없다. 빌드 설정에 넣었는지 볼 것", this);
                yield break;
            }

            SceneManager.sceneLoaded += OnSceneLoaded;
            yield return SceneManager.LoadSceneAsync(gameScene, LoadSceneMode.Additive);
            yield return null;
            spawner.Prewarm(walker, 5);
            spawner.Prewarm(shooter, 2);
            ready = true;
            cover.DOAnchorPosX(cover.rect.width, 0.45f).SetEase(Ease.InOutCubic).SetUpdate(true).SetLink(cover.gameObject)
                .OnComplete(() => cover.gameObject.SetActive(false));
            yield return new WaitForSeconds(0.8f);

            yield return LearnFire();
            yield return LearnSwap();
            yield return LearnUltimate();
            yield return LearnCover();
            yield return LearnShop();
            yield return ExplainWaves();
            yield return ExplainRanking();
            End();
        }

        // 게임 씬의 Start보다 먼저 불리므로, 웨이브가 시작되기 전에 멈출 수 있다.
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != gameScene) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.SetActiveScene(scene); // 하늘과 빛은 활성 씬의 것을 쓴다

            // 시작만 해 두고 꺼서 시간과 웨이브가 흐르지 않게 한다. 시작한 상태여야 상점이 열린다.
            SurvivalDirector director = FindAnyObjectByType<SurvivalDirector>();
            director.enabled = false;
            director.Begin();
            FindAnyObjectByType<CombatHud>().SetWave(1); // 웨이브를 멈춰 두어 HUD가 받지 못한다

            spawner = FindAnyObjectByType<EnemySpawner>();
            weapons = FindAnyObjectByType<WeaponController>();
            player = weapons.GetComponent<PlayerHealth>();
            playerCover = weapons.GetComponent<PlayerCover>();
            gauge = weapons.GetComponent<SkillGauge>();
            weapons.GetComponent<UltimateSkill>().Used += ShortenCats;
            barricade = FindAnyObjectByType<BarricadeHealth>();
            shop = FindAnyObjectByType<ShopInstaller>(FindObjectsInactive.Include);
            settings = FindAnyObjectByType<SettingsScreen>();
            result = FindAnyObjectByType<GameOverScreen>();
            tooltip = shop.GetComponentInChildren<WeaponTooltip>(true);
        }

        private void ShortenCats(UltimateDataSO ultimate, float power)
        {
            if (ultimate is CatSquadDataSO) FindAnyObjectByType<CatSquad>().Shorten(catStay);
        }

        // 다른 씬으로 나가도 멈춘 시간과 꺼 둔 키가 남지 않게 한다
        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Time.timeScale = 1f;
            GameKeys.SetEnabled(true);
        }

        private void Update()
        {
            if (!ready || leaving) return;
            KeepAlive();
            if (settings.IsOpen || IsShopOpen && !IsCardOpen) return;
            // 설정이나 상점이 닫히면서 안내 중인 게임을 다시 흐르게 할 수 있다.
            if (IsCardOpen && !GamePause.IsPaused) GamePause.Set(true);
            LimitKeys();
            if (IsCardOpen && ClickedSettings()) return;
            if (ending) ReadMenu();
            else if (asked != null && asked.WasPressed) Resume();
            else if (waitsContinue && ContinuePressed())
            {
                JJM.UI.UiClickSound.Click();
                Resume();
            }
        }

        // 배우는 동안에는 쓰러지지 않는다
        private void KeepAlive()
        {
            if (player.Ratio < 0.5f) player.Heal(player.Max);
            if (barricade.Current < barricade.Max * 0.3f) barricade.Repair(barricade.Max);
        }

        // 설정 화면은 닫히며 모든 키를 켜므로 매 프레임 맞춘다.
        // 아이템을 손에 든 동안의 발사 키는 ItemInput(JYG)이 맡는다.
        private void LimitKeys()
        {
            foreach (GameKey key in GameKeys.All)
            {
                if (key == GameKeys.Fire && weapons.IsHolstered && !IsCardOpen) continue;
                key.SetEnabled(IsCardOpen ? key == asked : learned.Contains(key));
            }
        }

        private void Resume()
        {
            // 안내를 푸는 클릭으로 엉뚱한 곳에 쏘지 않게, 발사는 떼었다가 다시 눌러야 나간다.
            if (asked == GameKeys.Fire) GameKeys.Fire.SetEnabled(false);
            if (asked != null) learned.Add(asked);
            CloseCard();
        }

        private void CloseCard()
        {
            asked = null;
            waitsContinue = waitsClick = false;
            view.Hide();
            if (!IsShopOpen) GamePause.Set(false); // 상점이 열려 있으면 닫힐 때 ShopLink(JCJ)가 푼다
        }

        private IEnumerator LearnFire()
        {
            Send(walker, 1f, 17f, 3f);
            yield return new WaitForSeconds(1f);
            yield return Ask(GameKeys.Fire, "적이 있어요!\n마우스로 조준하고 쏴서 쓰러뜨리세요!", AreaOf(foes[0]), "적을 쓰러뜨리세요");
            yield return Defeat();
        }

        private IEnumerator LearnSwap()
        {
            Send(walker, 1f, 20f, -4f, 4f);
            yield return new WaitForSeconds(0.8f);
            Weapon before = weapons.CurrentWeapon;
            yield return Ask(GameKeys.Swap, "무기를 교체해 보세요!\n보관한 무기는 자동으로 장전돼요.", AreaOf("CombatHUD/WeaponPanel"), "무기를 교체하세요");
            while (weapons.CurrentWeapon == before) yield return null;
            view.ShowGoal("바꾼 무기로 적을 쓰러뜨리세요", () => NameOf(GameKeys.Fire));
            yield return Defeat();
        }

        private IEnumerator LearnUltimate()
        {
            Send(walker, 1f, 22f, -7f, -3.5f, 0f, 3.5f, 7f);
            gauge.Add(float.MaxValue);
            yield return new WaitForSeconds(0.8f);
            yield return Ask(GameKeys.Aim, "게이지가 찼어요! 궁극기를 써 보세요!\n게이지가 많을수록 더 강해요.\n쓰고 나면 다음 무기로 바뀌어요.", AreaOf("GameUI/SkillGauge"), "궁극기를 쓰세요");
            while (gauge.Ratio >= 1f) yield return null; // 쓰면 가득 찼던 게이지가 줄어든다
            view.ShowGoal("남은 적을 쓰러뜨리세요", () => NameOf(GameKeys.Fire));
            yield return Defeat();
        }

        private IEnumerator LearnCover()
        {
            const float holdTime = 2f;
            barricade.Repair(barricade.Max);
            Send(shooter, shooterHealth, 16f, -4f, 4f);
            yield return new WaitForSeconds(1.2f);
            yield return Ask(GameKeys.Cover, "누르고 있으면 바리케이드 뒤로 숨어요!\n숨은 동안에는 쏠 수 없어요.", AreaOf(barricade), "누르고 있으세요");
            for (float hidden = 0f; hidden < holdTime; hidden += playerCover.IsHiding ? Time.deltaTime : 0f) yield return null;
            Dismiss();
            yield return Praise();
        }

        private IEnumerator LearnShop()
        {
            yield return Ask(GameKeys.Shop, "모은 골드로 상점을 이용할 수 있어요!\n상점을 열어 볼까요?", AreaOf("GameUI/ShopHint"), "상점을 열어 보세요");
            while (!IsShopOpen) yield return null;
            view.HideGoal();

            // 둘러보는 도중에 Esc로 닫으면 남은 상점 안내는 건너뛴다
            Coroutine tour = StartCoroutine(TourShop());
            while (IsShopOpen) yield return null;
            StopCoroutine(tour);
            tooltip.enabled = true; // 툴팁을 붙잡아 둔 채로 닫았을 수 있다
            if (IsCardOpen) CloseCard();
        }

        // 상점을 열어 둔 채 탭을 차례로 눌러 보게 한다
        private IEnumerator TourShop()
        {
            const float side = 0.87f; // 손가락이 말풍선에 겹치지 않게 오른쪽을 가리킨다
            ShopView window = shop.view;
            Rect goods = Union(window.rows.Select(row => AreaOf((RectTransform)row.transform)));
            Rect heads = Union(new[] { AreaOf("UpgradeShopPopup/Shop/Tab0_dog"), AreaOf("UpgradeShopPopup/Shop/Tab5_skunk") });

            yield return Explain("여기는 무기 강화 탭이에요!\n왼쪽에서 무기를 골라 하나씩 강화해요.", Union(new[] { goods, heads }), side);

            // 툴팁이 말풍선에 가리지 않게 아래쪽에 있는 것을 가리킨다
            yield return AskHover("무기에 마우스를 올려 보세요!\n무기와 궁극기 설명을 볼 수 있어요.", window.Tabs[(int)WeaponType.HedgehogShotgun], tooltip.WeaponTip,
                "무기마다 궁극기가 달라요!\n강화할수록 궁극기도 함께 강해져요.", side);
            yield return AskHover("강화 카드에도 마우스를 올려 보세요!\n끝까지 강화했을 때의 효과가 나와요.", window.rows[^1], tooltip.CardTip,
                "끝까지 강화하면 이런 효과가 붙어요!\n읽어 보고 마음에 드는 것을 골라 보세요.");

            yield return AskClick("기본 스탯 탭을 눌러 보세요!", window.pages[(int)ShopPage.Stats], () => window.Page == ShopPage.Stats);
            yield return Explain("여기서는 능력치를 강화해요!\n모든 무기의 공격력과 내 체력 등이 올라요.", goods, side);

            yield return AskClick("이번에는 아이템 탭을 눌러 보세요!", window.pages[(int)ShopPage.Items], () => window.Page == ShopPage.Items);
            string itemKeys = string.Join(", ", GameKeys.Items.Select(NameOf));
            yield return Explain($"여기서는 아이템을 사요!\n산 아이템은 {itemKeys} 키로 꺼내 써요.", goods, side);

            // 골드가 모자라면 누를 수 없으므로 넘어간다
            RunShop run = shop.Run;
            int rerolls = run.Rerolls;
            yield return AskClick("원하는 아이템이 없다면 리롤해 보세요!\n골드를 내고 진열된 아이템을 새로 바꿔요.", window.reroll, () => run.Rerolls > rerolls || !run.CanRoll);
            if (run.Rerolls > rerolls)
                yield return Explain("아이템이 새로 바뀌었어요!\n리롤할수록 값이 비싸지니 잘 생각하고 쓰세요.", goods, side);

            // 마우스에 물린 상점 키로는 상점이 닫히지 않는다(ShopLink). 그때는 Esc를 알려 준다
            bool byKey = !GameKeys.Shop.Path.StartsWith("<Mouse>");
            RectTransform close = (RectTransform)shop.transform.Find("Shop/Close");
            view.Show("다 봤으면 상점을 닫아 주세요!\n상점은 전투 중에도 언제든 열 수 있어요.", AreaOf(close), () => byKey ? NameOf(GameKeys.Shop) : "Esc", button: close);
            if (byKey) asked = GameKeys.Shop;
            else waitsClick = true;
        }

        private IEnumerator ExplainWaves()
        {
            yield return Explain("웨이브를 클리어하면 클리어 문구가 떠요!\n그 뒤 잠시 동안 정비 시간이 주어져요.", AreaOf("CombatHUD/Wave"));
            yield return Explain("발바닥이 다 차면 보스가 나타나요!\n보스의 약점이 열리면 집중해서 쏘세요.", AreaOf("CombatHUD/Wave"));
        }

        // 결과 화면을 예시로 띄워 랭킹 버튼을 눌러 보게 하고, 열린 랭킹 화면에서 설명한다.
        // 기록은 판이 끝나면 저절로 올라간다(RankingLink). 랭킹 화면에서는 이름과 색만 고른다
        private IEnumerator ExplainRanking()
        {
            const float lookTime = 1.6f;  // 안내가 어둡게 덮기 전에 결과 화면을 보여 주는 시간
            const float slideTime = 0.8f; // 랭킹 화면이 다 미끄러져 들어올 때까지의 시간
            isPreviewing = true;
            GamePause.Set(true);
            int order = view.GetComponent<Canvas>().sortingOrder;
            result.Preview(new RunResult(7, 412f, 86, 2350), order - 2);
            yield return new WaitForSecondsRealtime(lookTime);
            isPreviewing = false;

            GraphicRaycaster clicks = result.GetComponent<GraphicRaycaster>();
            clicks.enabled = true; // 랭킹 단추 말고는 안내의 어둠이 막는다
            RankingScreen ranking = null;
            yield return AskClick("게임이 끝나면 이런 화면이 나와요!\n랭킹 버튼을 눌러 보세요!", result.GetComponentInChildren<RankingButton>(),
                () => (ranking = FindAnyObjectByType<RankingScreen>()) != null);
            clicks.enabled = false;

            // 설명하는 동안 Esc로 닫히거나 이름이 바뀌지 않게 한다
            isPreviewing = true;
            GamePause.Set(true);
            ranking.enabled = ranking.GetComponent<GraphicRaycaster>().enabled = false;
            ranking.GetComponent<Canvas>().sortingOrder = order - 1;
            yield return new WaitForSecondsRealtime(slideTime);
            isPreviewing = false;

            IEnumerable<Rect> choices = ranking.GetComponentsInChildren<RankingSwatch>().Select(swatch => AreaOf((RectTransform)swatch.transform));
            Rect nameArea = AreaOf((RectTransform)ranking.GetComponentInChildren<TMP_InputField>().transform);
            yield return Explain("게임이 끝나면 기록이 랭킹에 올라가요!\n여기서 이름과 색을 골라 보세요.", Union(choices.Append(nameArea)));

            // 랭킹 화면은 스스로 닫혀야 설정 화면의 Esc를 돌려준다
            ranking.Close();
            ranking.enabled = true;
            result.gameObject.SetActive(false);
        }

        private void End()
        {
            view.ShowMenu("준비 끝!\n이제 바리케이드를 지키러 가 볼까요?");
            ending = true;
            GamePause.Set(true);
            Select(0);
        }

        /// <summary>한 곳을 가리키며 알려 준 키를 누를 때까지 멈춘다. 그다음에는 할 일을 화면 위에 남겨 둔다.</summary>
        private IEnumerator Ask(GameKey key, string message, Rect area, string goal)
        {
            view.Show(message, area, () => NameOf(key));
            asked = key;
            GamePause.Set(true);
            while (asked != null) yield return null;
            view.ShowGoal(goal, () => NameOf(key));
        }

        /// <summary>한 곳을 가리키며 설명하고, 읽고 넘길 때까지 멈춘다.</summary>
        private IEnumerator Explain(string message, Rect area, float pointAt = 0.5f)
        {
            view.Show(message, area, () => "클릭하여 계속하기", pointAt);
            waitsContinue = true;
            GamePause.Set(true);
            while (waitsContinue) yield return null;
        }

        /// <summary>단추 하나만 누를 수 있게 하고, 눌러서 할 일이 끝날 때까지 기다린다.</summary>
        private IEnumerator AskClick(string message, Component button, Func<bool> isDone)
        {
            RectTransform part = (RectTransform)button.transform;
            view.Show(message, AreaOf(part), () => KeyNames.Of("<Mouse>/leftButton"), button: part);
            waitsClick = true;
            while (!isDone()) yield return null;
            CloseCard();
        }

        /// <summary>한 곳에 마우스를 올려 툴팁을 띄우게 하고, 뜬 툴팁을 밝혀 둔 채 설명한다.</summary>
        private IEnumerator AskHover(string message, Component spot, RectTransform tip, string explanation, float pointAt = 0.5f)
        {
            RectTransform part = (RectTransform)spot.transform;
            view.Show(message, AreaOf(part), () => "마우스 올리기", button: part);
            waitsClick = true;
            while (!tip.gameObject.activeSelf) yield return null;
            waitsClick = false;

            tooltip.enabled = false; // 읽는 동안 마우스를 치워도 사라지지 않게 붙잡아 둔다
            yield return Explain(explanation, Union(new[] { AreaOf(part), AreaOf(tip) }), pointAt);
            tooltip.enabled = true;
        }

        // 게임 씬의 화면 요소는 이름으로 찾는다. 이름이 바뀌면 가운데를 가리키고 알린다.
        private Rect AreaOf(string path)
        {
            GameObject found = GameObject.Find(path);
            if (found == null)
            {
                Debug.LogError($"[TutorialGuide] '{gameScene}' 씬에서 '{path}'를 찾지 못했다", this);
                return new Rect(Screen.width * 0.5f, Screen.height * 0.5f, 0f, 0f);
            }
            return AreaOf((RectTransform)found.transform);
        }

        private Rect AreaOf(RectTransform part)
        {
            part.GetWorldCorners(corners); // 오버레이 캔버스라 화면 픽셀과 같다
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        // 모두 감싸는 영역
        private static Rect Union(IEnumerable<Rect> areas) => areas.Aggregate((a, b) =>
            Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax)));

        // 물체의 모든 메시를 감싸는 화면 영역
        private static Rect AreaOf(Component target)
        {
            Camera eye = Camera.main;
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            foreach (Renderer part in target.GetComponentsInChildren<Renderer>())
            {
                if (part is not (MeshRenderer or SkinnedMeshRenderer)) continue;
                Bounds box = part.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 sign = new((i & 1) * 2 - 1, (i & 2) - 1, (i >> 2) * 2 - 1);
                    Vector2 point = eye.WorldToScreenPoint(box.center + Vector3.Scale(box.extents, sign));
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // health는 첫 웨이브의 체력에 곱하는 배율이다. 전체 난이도를 바꿔도 배우는 데 걸리는 시간은 그대로다.
        private void Send(Enemy prefab, float health, float distance, params float[] sides)
        {
            var power = new EnemyPower(health * spawner.Difficulty.Health, enemyDamage);
            foes.Clear();
            foreach (float side in sides)
                foes.Add(spawner.SpawnAt(prefab, new Vector3(side, 0f, distance), power));
        }

        private IEnumerator Defeat()
        {
            while (foes.Any(foe => foe.IsAlive)) yield return null;
            yield return Praise();
        }

        private void Dismiss()
        {
            foreach (Enemy foe in foes) foe.Retreat();
        }

        private IEnumerator Praise()
        {
            view.ShowGoal("좋아요!");
            yield return new WaitForSeconds(1.2f);
            view.HideGoal();
        }

        private static string NameOf(GameKey key) => KeyNames.Of(key.Path);

        // 안내 위에 떠 있는 설정 단추를 누른 클릭으로 안내까지 넘어가지 않게 한다
        private bool ClickedSettings()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return false;
            EventSystem events = EventSystem.current;
            events.RaycastAll(new PointerEventData(events) { position = mouse.position.ReadValue() }, hits);
            return hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(settings.transform);
        }

        private static bool ContinuePressed()
        {
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            return keys != null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame)
                || mouse != null && mouse.leftButton.wasPressedThisFrame;
        }

        private void ReadMenu()
        {
            Keyboard keys = Keyboard.current;
            if (keys == null) return;
            if (keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame) Select(selected + 1);
            else if (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame) Select(selected - 1);
            else if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame) Choose(selected);
        }

        private void Point(int index)
        {
            if (ending && !leaving && index != selected) Select(index);
        }

        private void Choose(int index)
        {
            if (!ending || leaving) return;
            Select(index);
            endItems[index].PlayChoose();
            Leave(index == 0 ? gameScene : titleScene);
        }

        private void Select(int index)
        {
            selected = (index + endItems.Length) % endItems.Length;
            for (int i = 0; i < endItems.Length; i++) endItems[i].SetSelected(i == selected);
        }

        private void Leave(string scene)
        {
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError($"[TutorialGuide] '{scene}' 씬을 열 수 없다. 빌드 설정에 넣었는지 볼 것", this);
                return;
            }
            leaving = true;
            settings.enabled = false; // 화면이 덮이는 동안 Esc로 세팅이 열리지 않게
            cover.gameObject.SetActive(true);
            cover.anchoredPosition = Vector2.left * cover.rect.width;
            cover.DOAnchorPosX(0f, 0.45f).SetEase(Ease.InOutCubic).SetUpdate(true).SetLink(cover.gameObject)
                .OnComplete(() => SceneManager.LoadScene(scene));
        }
    }
}
