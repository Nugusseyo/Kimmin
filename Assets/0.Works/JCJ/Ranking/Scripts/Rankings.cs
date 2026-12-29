using System;
using System.Text;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace JCJ.Ranking
{
    /// <summary>
    /// 랭킹의 창구. 게임과 화면은 이것만 부른다.
    /// 기록은 늘 이 PC에 저장하고, 서버가 연결되어 있으면 서버에도 보낸다.
    /// </summary>
    public static class Rankings
    {
        public const int MaxNameLength = 10;
        public const string DefaultName = "신입냥이";

        private const string NameKey = "ranking.name";
        private const string ColorKey = "ranking.color";
        private const string LocalKey = "ranking.local";

        private static IRankingService local;
        private static IRankingService server;
        private static RunRecord? unsent;
        private static UniTask sending = UniTask.CompletedTask;
        private static bool sendingPlayer;

        private static IRankingService Local => local ??= new LocalRanking(LocalKey);

        /// <summary>내 이름과 색.</summary>
        public static RankingPlayer Player =>
            new RankingPlayer(PlayerPrefs.GetString(NameKey, DefaultName), PlayerPrefs.GetInt(ColorKey, 0));

        /// <summary>서버를 연결한다. UGS는 패키지를 설치하면 스스로 연결된다.</summary>
        public static void Use(IRankingService service) => server = service;

        /// <summary>한 판이 끝나면 한 번 부른다. 보내지 못한 기록은 다음에 다시 보낸다.</summary>
        public static UniTask Submit(RunRecord record)
        {
            Local.Submit(record).Forget();
            if (server == null) return UniTask.CompletedTask;
            unsent = unsent is { } waiting ? RunRecord.Best(waiting, record) : record;
            return SendUnsent();
        }

        /// <summary>서버에서 받지 못하면 이 PC의 기록을 돌려준다.</summary>
        public static async UniTask<RankingPage> Load(RankingKind kind, int count)
        {
            if (server != null)
            {
                try
                {
                    // 방금 끝난 판이 순위에 들어간 뒤에 받는다.
                    await SendUnsent();
                    return await server.Load(kind, count);
                }
                catch (Exception error)
                {
                    Warn("순위를 받지 못해 이 PC의 기록을 보여 줍니다", error);
                }
            }
            return await Local.Load(kind, count);
        }

        /// <summary>내 이름과 색을 바꾼다. 이름에서 쓸 수 없는 글자는 빼고, 남는 글자가 없으면 앞의 이름을 그대로 쓴다.</summary>
        public static UniTask ChangePlayer(string name, int color)
        {
            name = Clean(name);
            var player = new RankingPlayer(name.Length > 0 ? name : Player.Name, Math.Max(0, color));
            if (player.Equals(Player)) return UniTask.CompletedTask;
            PlayerPrefs.SetString(NameKey, player.Name);
            PlayerPrefs.SetInt(ColorKey, player.Color);
            Local.ChangePlayer(player).Forget();
            return server == null || sendingPlayer ? UniTask.CompletedTask : SendPlayer();
        }

        /// <summary>공백과 TMP 태그 글자, 서버가 이름 뒤에 붙이는 #을 뺀다.</summary>
        internal static string Clean(string name)
        {
            var clean = new StringBuilder();
            foreach (var letter in name ?? "")
            {
                if (clean.Length == MaxNameLength) break;
                if (char.IsLetterOrDigit(letter) || letter is '_' or '-' or '.') clean.Append(letter);
            }
            return clean.ToString();
        }

        // 색을 빠르게 여러 번 바꿔도 하나씩 보내고, 마지막에 고른 것이 서버에 남는다.
        private static async UniTask SendPlayer()
        {
            sendingPlayer = true;
            try
            {
                RankingPlayer sent;
                do
                {
                    sent = Player;
                    await server.ChangePlayer(sent);
                } while (!sent.Equals(Player));
            }
            catch (Exception error)
            {
                Warn("이름과 색을 서버에 보내지 못했습니다", error);
            }
            finally
            {
                sendingPlayer = false;
            }
        }

        private static UniTask SendUnsent()
        {
            if (sending.Status == UniTaskStatus.Pending) return sending;
            if (unsent == null) return UniTask.CompletedTask;
            // 결과 화면과 랭킹 화면이 함께 기다릴 수 있게 한다.
            sending = Send().Preserve();
            return sending;
        }

        private static async UniTask Send()
        {
            while (unsent is { } record)
            {
                unsent = null;
                try
                {
                    await server.Submit(record);
                }
                catch (Exception error)
                {
                    unsent = unsent is { } newer ? RunRecord.Best(record, newer) : record;
                    Warn("기록을 보내지 못했습니다. 다음에 다시 보냅니다", error);
                    return;
                }
            }
        }

        private static void Warn(string message, Exception error) => Debug.LogWarning($"랭킹: {message}. {error.Message}");

        // Domain Reload가 꺼져 있어 이전 플레이의 상태가 남으므로 직접 비운다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Reset(null);

        /// <param name="storage">테스트가 실제 기록을 건드리지 않게 다른 곳에 저장할 때 넣는다</param>
        internal static void Reset(IRankingService storage)
        {
            local = storage;
            server = null;
            unsent = null;
            sending = UniTask.CompletedTask;
            sendingPlayer = false;
        }
    }
}
