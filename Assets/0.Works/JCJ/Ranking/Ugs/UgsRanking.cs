using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Exceptions;
using Unity.Services.Leaderboards.Models;
using UnityEngine;
using UnityEngine.Scripting;

// 아무도 직접 참조하지 않으므로, 빌드할 때 안 쓰는 코드로 보고 빼지 않게 한다.
[assembly: AlwaysLinkAssembly]

namespace JCJ.Ranking
{
    /// <summary>
    /// UGS Leaderboards에 기록을 보내고 받는다. Leaderboards와 Authentication 패키지를 설치하면 컴파일되고 스스로 연결된다.
    /// 리더보드 설정은 옆의 .lb 파일 네 개에 있고 파일 이름이 ID다. 바꾸면 Deployment 창에서 다시 올린다.
    /// </summary>
    internal sealed class UgsRanking : IRankingService
    {
        private const string SurvivalId = "survival_time";
        private const string GoldId = "gold_earned";
        private const string DamageId = "damage_dealt";
        private const string KillsId = "kill_count";

        private Task signIn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Connect() => Rankings.Use(new UgsRanking());

        public async UniTask Submit(RunRecord record)
        {
            await SignIn();
            var sends = new List<Task>();
            foreach (RankingKind kind in Enum.GetValues(typeof(RankingKind)))
                if (record[kind] > 0) sends.Add(LeaderboardsService.Instance.AddPlayerScoreAsync(IdOf(kind), record[kind]));
            await Task.WhenAll(sends);
        }

        public async UniTask<RankingPage> Load(RankingKind kind, int count)
        {
            await SignIn();
            var id = IdOf(kind);
            var top = LeaderboardsService.Instance.GetScoresAsync(id, new GetScoresOptions { Limit = count });
            var mine = LoadMine(id);
            await Task.WhenAll(top, mine);
            return new RankingPage(top.Result.Results.ConvertAll(ToEntry), mine.Result, true);
        }

        public async UniTask ChangePlayer(RankingPlayer player)
        {
            await SignIn();
            await AuthenticationService.Instance.UpdatePlayerNameAsync(ToUgsName(player));
        }

        private static async Task<RankingEntry?> LoadMine(string id)
        {
            try
            {
                return ToEntry(await LeaderboardsService.Instance.GetPlayerScoreAsync(id));
            }
            catch (LeaderboardsException error) when (error.Reason == LeaderboardsExceptionReason.EntryNotFound)
            {
                return null;
            }
        }

        // 여러 곳에서 한꺼번에 불러도 로그인은 한 번만 한다. 실패했으면 다음에 다시 한다.
        private Task SignIn()
        {
            if (signIn == null || signIn.IsFaulted || signIn.IsCanceled) signIn = SignInOnce();
            return signIn;
        }

        private static async Task SignInOnce()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
            var player = AuthenticationService.Instance;
            if (!player.IsSignedIn) await player.SignInAnonymouslyAsync();
            if (!ToPlayer(player.PlayerName).Equals(Rankings.Player))
                await player.UpdatePlayerNameAsync(ToUgsName(Rankings.Player));
        }

        private static RankingEntry ToEntry(LeaderboardEntry entry)
        {
            var isMine = entry.PlayerId == AuthenticationService.Instance.PlayerId;
            return new RankingEntry(entry.Rank + 1, isMine ? Rankings.Player : ToPlayer(entry.PlayerName), entry.Score, isMine);
        }

        // 색은 이름 뒤에 붙여 보낸다(냥이_3). 점수의 메타데이터는 점수를 보낼 때만 실려서, 나중에 색만 바꿀 수 없다.
        private static string ToUgsName(RankingPlayer player) => $"{player.Name}_{player.Color}";

        // UGS는 같은 이름을 가르려고 뒤에 #12345를 붙인다.
        private static RankingPlayer ToPlayer(string ugsName)
        {
            var name = (ugsName ?? "").Split('#')[0];
            var mark = name.LastIndexOf('_');
            return mark >= 0 && int.TryParse(name.Substring(mark + 1), out var color)
                ? new RankingPlayer(name.Substring(0, mark), color)
                : new RankingPlayer(name, 0);
        }

        private static string IdOf(RankingKind kind) => kind switch
        {
            RankingKind.Survival => SurvivalId,
            RankingKind.Gold => GoldId,
            RankingKind.Damage => DamageId,
            RankingKind.Kills => KillsId,
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
    }
}
