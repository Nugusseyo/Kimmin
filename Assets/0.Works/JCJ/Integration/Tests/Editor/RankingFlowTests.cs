using System.Collections;
using Cysharp.Threading.Tasks;
using JCJ.Ranking;
using Kimmin.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace JCJ.Integration.Tests
{
    /// <summary>한 판의 기록이 랭킹에 들어가고, 게임 오버에서 연 랭킹 화면에 나오는지 본다.</summary>
    public sealed class RankingFlowTests : GameSession
    {
        [UnityTest]
        public IEnumerator Defeat_SendsRun_AndGameOverOpensRanking()
        {
            var first = SpawnStill("Rusher", new Vector3(-2f, 0f, 14f));
            var second = SpawnStill("Rusher", new Vector3(2f, 0f, 14f));
            yield return Ready(first, second);
            var gold = first.Data.Gold;
            var health = first.Health.Max;
            first.Health.TakeDamage(new DamageInfo(10f));
            // 남은 체력을 넘는 피해는 세지 않는다.
            first.Health.TakeDamage(new DamageInfo(99999f));
            second.Health.TakeDamage(new DamageInfo(5f));

            Director.enabled = true;
            yield return null;
            Player.TakeDamage(new DamageInfo(99999f));
            var gameOver = Object.FindAnyObjectByType<GameOverScreen>();
            yield return Until(() => gameOver.IsOpen, 5f);

            Assert.AreEqual(Director.Elapsed, Score(RankingKind.Survival), 0.001);
            Assert.AreEqual(gold, Score(RankingKind.Gold));
            Assert.AreEqual(health + 5f, Score(RankingKind.Damage), 0.01);
            Assert.AreEqual(1, Score(RankingKind.Kills));

            var button = Object.FindAnyObjectByType<RankingButton>();
            button.OnPointerClick(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
            var screen = Object.FindAnyObjectByType<RankingScreen>();
            Assert.IsTrue(screen.IsOpen);
            Assert.IsFalse(gameOver.enabled, "랭킹을 보는 동안 엔터로 다시 시작되지 않는다");
            Assert.AreEqual(1, screen.GetComponentsInChildren<RankingRow>().Length);

            var tabs = screen.GetComponentsInChildren<RankingTab>();
            Assert.AreEqual(System.Enum.GetValues(typeof(RankingKind)).Length, tabs.Length, "랭킹 종류마다 탭이 하나씩 있다");
            foreach (var tab in tabs)
            {
                tab.OnPointerDown(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
                Assert.AreEqual(1, screen.GetComponentsInChildren<RankingRow>().Length, $"{tab.name}에 방금 끝난 판이 나온다");
            }

            var swatch = screen.GetComponentsInChildren<RankingSwatch>()[2];
            var saved = Rankings.Player;
            swatch.OnPointerDown(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
            var chosen = Rankings.Load(RankingKind.Survival, 1).GetAwaiter().GetResult().Mine.Value.Player.Color;
            var mine = screen.GetComponentInChildren<RankingRow>().transform.Find("Body");
            var nameColor = mine.Find("Name").GetComponent<TMPro.TMP_Text>().color;
            var pawColor = mine.Find("Paw").GetComponent<UnityEngine.UI.Image>().color;
            Rankings.ChangePlayer(saved.Name, saved.Color).Forget();
            Assert.AreEqual(2, chosen, "고른 색이 방금 끝난 판에 남는다");
            Assert.AreEqual(pawColor, nameColor, "내 줄의 이름도 고른 색으로 나온다");

            screen.Close();
            yield return null;
            Assert.IsFalse(screen.gameObject.activeSelf);
            Assert.IsTrue(gameOver.enabled);
        }

        private static double Score(RankingKind kind) => Rankings.Load(kind, 1).GetAwaiter().GetResult().Mine.Value.Score;
    }
}
