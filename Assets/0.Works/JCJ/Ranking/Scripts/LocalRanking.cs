using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JCJ.Ranking
{
    /// <summary>이 PC에 저장하는 랭킹. 서버가 없거나 연결이 끊겼을 때 쓴다. 판마다 한 줄씩 남고, 내 기록은 마지막 판이다.</summary>
    internal sealed class LocalRanking : IRankingService
    {
        private const int MaxPerKind = 50;

        [Serializable]
        private struct Line
        {
            public string name;
            public int color;
            public double score;
            public int run;
        }

        [Serializable]
        private sealed class Board
        {
            public List<Line> lines = new List<Line>();
        }

        [Serializable]
        private sealed class Save
        {
            public int lastRun;
            public Board[] boards = Array.Empty<Board>();
        }

        private static readonly int KindCount = Enum.GetValues(typeof(RankingKind)).Length;

        private readonly string key;
        private readonly Save save;

        internal LocalRanking(string key)
        {
            this.key = key;
            save = Read(key);
        }

        public UniTask Submit(RunRecord record)
        {
            save.lastRun++;
            var player = Rankings.Player;
            for (var i = 0; i < KindCount; i++)
            {
                var line = new Line
                {
                    name = player.Name, color = player.Color, score = record[(RankingKind)i], run = save.lastRun,
                };
                if (!(line.score > 0)) continue;
                var lines = save.boards[i].lines;
                // 점수가 같으면 먼저 세운 기록이 위에 남는다.
                var at = lines.FindIndex(other => other.score < line.score);
                lines.Insert(at < 0 ? lines.Count : at, line);
                if (lines.Count > MaxPerKind) lines.RemoveAt(MaxPerKind);
            }
            Write();
            return UniTask.CompletedTask;
        }

        public UniTask<RankingPage> Load(RankingKind kind, int count)
        {
            var lines = save.boards[(int)kind].lines;
            var top = new List<RankingEntry>();
            RankingEntry? mine = null;
            for (var i = 0; i < lines.Count; i++)
            {
                var entry = new RankingEntry(i + 1, new RankingPlayer(lines[i].name, lines[i].color), lines[i].score,
                    lines[i].run == save.lastRun);
                if (i < count) top.Add(entry);
                if (entry.IsMine) mine = entry;
            }
            return UniTask.FromResult(new RankingPage(top, mine, false));
        }

        /// <summary>마지막 판만 바꾼다. 한 PC에서 번갈아 해도 앞사람 이름과 색은 남는다.</summary>
        public UniTask ChangePlayer(RankingPlayer player)
        {
            foreach (var board in save.boards)
            {
                for (var i = 0; i < board.lines.Count; i++)
                {
                    var line = board.lines[i];
                    if (line.run != save.lastRun) continue;
                    line.name = player.Name;
                    line.color = player.Color;
                    board.lines[i] = line;
                }
            }
            Write();
            return UniTask.CompletedTask;
        }

        private static Save Read(string key)
        {
            Save save = null;
            try
            {
                save = JsonUtility.FromJson<Save>(PlayerPrefs.GetString(key, ""));
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("랭킹: 이 PC에 저장된 기록을 읽지 못해 새로 시작합니다.");
            }
            save ??= new Save();
            // 종류를 나중에 더해도 앞의 기록은 남는다.
            var known = save.boards.Length;
            if (known >= KindCount) return save;
            Array.Resize(ref save.boards, KindCount);
            for (var i = known; i < KindCount; i++) save.boards[i] = new Board();
            return save;
        }

        private void Write()
        {
            PlayerPrefs.SetString(key, JsonUtility.ToJson(save));
            PlayerPrefs.Save();
        }
    }
}
