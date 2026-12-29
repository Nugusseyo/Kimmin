using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using JCJ.Ranking;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace JCJ.Tests
{
    public sealed class RankingTests
    {
        private const string TestKey = "ranking.unit-test";
        private const string NameKey = "ranking.name";

        private const string ColorKey = "ranking.color";

        private string savedName;
        private int savedColor;

        [SetUp]
        public void UseTestStorage()
        {
            savedName = PlayerPrefs.GetString(NameKey, null);
            savedColor = PlayerPrefs.GetInt(ColorKey, 0);
            PlayerPrefs.DeleteKey(NameKey);
            PlayerPrefs.DeleteKey(ColorKey);
            PlayerPrefs.DeleteKey(TestKey);
            Rankings.Reset(new LocalRanking(TestKey));
        }

        [TearDown]
        public void Restore()
        {
            Rankings.Reset(null);
            PlayerPrefs.DeleteKey(TestKey);
            if (string.IsNullOrEmpty(savedName)) PlayerPrefs.DeleteKey(NameKey);
            else PlayerPrefs.SetString(NameKey, savedName);
            PlayerPrefs.SetInt(ColorKey, savedColor);
        }

        [Test]
        public void Local_SortsEachKind_AndMarksLastRun()
        {
            Send(100, 5, 900, 3);
            Send(200, 9, 300, 8);
            Send(150, 7, 600, 1);

            CollectionAssert.AreEqual(new[] { 200.0, 150.0, 100.0 }, Scores(RankingKind.Survival));
            CollectionAssert.AreEqual(new[] { 9.0, 7.0, 5.0 }, Scores(RankingKind.Gold));
            CollectionAssert.AreEqual(new[] { 900.0, 600.0, 300.0 }, Scores(RankingKind.Damage));
            CollectionAssert.AreEqual(new[] { 8.0, 3.0, 1.0 }, Scores(RankingKind.Kills));
            Assert.AreEqual(2, Load(RankingKind.Survival).Mine.Value.Rank);
            Assert.IsFalse(Load(RankingKind.Survival).IsOnline);
        }

        [Test]
        public void Local_KeepsRecordsAfterRestart_AndMineOutsideTop()
        {
            Send(300, 1, 1);
            Send(200, 1, 1);
            Send(100, 1, 1);
            Rankings.Reset(new LocalRanking(TestKey));

            var page = Load(RankingKind.Survival, 2);
            Assert.AreEqual(2, page.Top.Count);
            Assert.AreEqual(3, page.Mine.Value.Rank);
        }

        [Test]
        public void Local_LeavesOutZeroScores()
        {
            Send(30, 0, 0);
            Assert.AreEqual(1, Load(RankingKind.Survival).Top.Count);
            Assert.AreEqual(0, Load(RankingKind.Gold).Top.Count);
            Assert.AreEqual(0, Load(RankingKind.Kills).Top.Count);
            Assert.IsNull(Load(RankingKind.Gold).Mine);
        }

        [Test]
        public void ChangePlayer_ChangesNameAndColorOfOnlyLastRun()
        {
            Send(100, 1, 1);
            Rankings.ChangePlayer("앞사람", 3).GetAwaiter().GetResult();
            Send(200, 1, 1);
            Rankings.ChangePlayer("뒷사람", 5).GetAwaiter().GetResult();

            var top = Load(RankingKind.Survival).Top;
            Assert.AreEqual(new RankingPlayer("뒷사람", 5), top[0].Player);
            Assert.AreEqual(new RankingPlayer("앞사람", 3), top[1].Player);
            Assert.AreEqual(new RankingPlayer("뒷사람", 5), Rankings.Player);

            Rankings.ChangePlayer("  ", 1).GetAwaiter().GetResult();
            Assert.AreEqual(new RankingPlayer("뒷사람", 1), Rankings.Player, "이름이 비면 색만 바뀐다");
        }

        [TestCase("냥 이<b>1</b>", "냥이b1b")]
        [TestCase("가나다라마바사아자차카타", "가나다라마바사아자차")]
        [TestCase(" #<> ", "")]
        public void Clean_KeepsOnlyUsableLetters(string typed, string expected) =>
            Assert.AreEqual(expected, Rankings.Clean(typed));

        [Test]
        public void Server_GetsRecord_AndItsPageIsShown()
        {
            var server = new FakeServer();
            Rankings.Use(server);
            Send(100, 5, 900, 4);

            Assert.AreEqual(1, server.Sent.Count);
            Assert.AreEqual(900, server.Sent[0].Damage);
            Assert.AreEqual(4, server.Sent[0].Kills);
            Assert.IsTrue(Load(RankingKind.Damage).IsOnline);
            Assert.AreEqual(1, server.Sent.Count, "이미 보낸 기록을 또 보내지 않는다");
        }

        [Test]
        public void ServerDown_ShowsLocal_ThenSendsBestOfUnsent()
        {
            LogAssert.ignoreFailingMessages = true;
            var server = new FakeServer { Down = true };
            Rankings.Use(server);
            Send(100, 9, 1);
            Send(200, 5, 2);
            Assert.IsFalse(Load(RankingKind.Survival).IsOnline);
            Assert.AreEqual(2, Load(RankingKind.Survival).Top.Count);

            server.Down = false;
            Assert.IsTrue(Load(RankingKind.Survival).IsOnline);
            Assert.AreEqual(1, server.Sent.Count);
            Assert.AreEqual(200, server.Sent[0].Seconds);
            Assert.AreEqual(9, server.Sent[0].Gold);
        }

        [Test]
        public void ChangingColorQuickly_LeavesLastChoiceOnServer()
        {
            var server = new FakeServer { Slow = new UniTaskCompletionSource() };
            Rankings.Use(server);
            Rankings.ChangePlayer("냥이", 1).Forget();
            Rankings.ChangePlayer("냥이", 2).Forget();
            Rankings.ChangePlayer("냥이", 3).Forget();
            server.Slow.TrySetResult();

            Assert.AreEqual(2, server.Players.Count, "보내는 동안 바뀐 것은 마지막 하나만 보낸다");
            Assert.AreEqual(new RankingPlayer("냥이", 3), server.Players[1]);
        }

        private static void Send(double seconds, double gold, double damage, double kills = 0) =>
            Rankings.Submit(new RunRecord(seconds, gold, damage, kills)).GetAwaiter().GetResult();

        private static RankingPage Load(RankingKind kind, int count = 10) =>
            Rankings.Load(kind, count).GetAwaiter().GetResult();

        private static List<double> Scores(RankingKind kind)
        {
            var scores = new List<double>();
            foreach (var entry in Load(kind).Top) scores.Add(entry.Score);
            return scores;
        }

        private sealed class FakeServer : IRankingService
        {
            public readonly List<RunRecord> Sent = new List<RunRecord>();
            public readonly List<RankingPlayer> Players = new List<RankingPlayer>();
            public bool Down;
            public UniTaskCompletionSource Slow;

            public UniTask Submit(RunRecord record)
            {
                Check();
                Sent.Add(record);
                return UniTask.CompletedTask;
            }

            public UniTask<RankingPage> Load(RankingKind kind, int count)
            {
                Check();
                return UniTask.FromResult(new RankingPage(Array.Empty<RankingEntry>(), null, true));
            }

            public UniTask ChangePlayer(RankingPlayer player)
            {
                Check();
                Players.Add(player);
                return Slow?.Task ?? UniTask.CompletedTask;
            }

            private void Check()
            {
                if (Down) throw new InvalidOperationException("연결 끊김");
            }
        }
    }
}
