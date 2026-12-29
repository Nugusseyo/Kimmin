using System;
using System.Collections.Generic;

namespace JCJ.Ranking
{
    public enum RankingKind
    {
        /// <summary>최장 생존 시간(초).</summary>
        Survival,
        /// <summary>한 판에 번 골드. 쓴 골드도 빼지 않는다.</summary>
        Gold,
        /// <summary>한 판에 적에게 준 피해.</summary>
        Damage,
        /// <summary>한 판에 처치한 적. 물러난 적은 세지 않는다.</summary>
        Kills,
    }

    /// <summary>한 판의 기록.</summary>
    public readonly struct RunRecord
    {
        public readonly double Seconds;
        public readonly double Gold;
        public readonly double Damage;
        public readonly double Kills;

        public RunRecord(double seconds, double gold, double damage, double kills)
        {
            Seconds = seconds;
            Gold = gold;
            Damage = damage;
            Kills = kills;
        }

        public double this[RankingKind kind] => kind switch
        {
            RankingKind.Survival => Seconds,
            RankingKind.Gold => Gold,
            RankingKind.Damage => Damage,
            RankingKind.Kills => Kills,
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };

        /// <summary>종류마다 더 높은 값만 모은다.</summary>
        public static RunRecord Best(in RunRecord a, in RunRecord b) =>
            new RunRecord(Math.Max(a.Seconds, b.Seconds), Math.Max(a.Gold, b.Gold), Math.Max(a.Damage, b.Damage),
                Math.Max(a.Kills, b.Kills));
    }

    /// <summary>랭킹에 나오는 이름과 색.</summary>
    public readonly struct RankingPlayer : IEquatable<RankingPlayer>
    {
        public readonly string Name;
        /// <summary>랭킹 화면의 색 목록에서 몇 번째인지. 0부터 시작한다.</summary>
        public readonly int Color;

        public RankingPlayer(string name, int color)
        {
            Name = name;
            Color = color;
        }

        public bool Equals(RankingPlayer other) => Name == other.Name && Color == other.Color;
        public override bool Equals(object other) => other is RankingPlayer player && Equals(player);
        public override int GetHashCode() => (Name, Color).GetHashCode();
    }

    /// <summary>랭킹 한 줄.</summary>
    public readonly struct RankingEntry
    {
        /// <summary>1부터 시작한다.</summary>
        public readonly int Rank;
        public readonly RankingPlayer Player;
        public readonly double Score;
        public readonly bool IsMine;

        public RankingEntry(int rank, RankingPlayer player, double score, bool isMine)
        {
            Rank = rank;
            Player = player;
            Score = score;
            IsMine = isMine;
        }
    }

    /// <summary>랭킹 한 종류의 윗부분과 내 기록.</summary>
    public sealed class RankingPage
    {
        /// <summary>1위부터 순서대로.</summary>
        public readonly IReadOnlyList<RankingEntry> Top;
        /// <summary>순위권 밖이어도 들어 있다. 기록이 없으면 null.</summary>
        public readonly RankingEntry? Mine;
        /// <summary>서버에서 받았는지. false면 이 PC에 저장된 기록이다.</summary>
        public readonly bool IsOnline;

        public RankingPage(IReadOnlyList<RankingEntry> top, RankingEntry? mine, bool isOnline)
        {
            Top = top;
            Mine = mine;
            IsOnline = isOnline;
        }
    }
}
