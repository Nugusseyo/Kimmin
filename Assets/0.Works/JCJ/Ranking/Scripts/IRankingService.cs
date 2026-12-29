using Cysharp.Threading.Tasks;

namespace JCJ.Ranking
{
    /// <summary>
    /// 기록을 저장하고 순위를 돌려주는 곳. 실패하면 예외를 던진다.
    /// 다른 서버를 쓰려면 이것을 구현해 <see cref="Rankings.Use"/>에 넣는다.
    /// </summary>
    public interface IRankingService
    {
        /// <summary>같은 사람이 여러 번 보내면 종류마다 가장 높은 값이 남아야 한다.</summary>
        UniTask Submit(RunRecord record);
        UniTask<RankingPage> Load(RankingKind kind, int count);
        /// <summary>내 이름과 색을 바꾼다. 이미 올린 기록에도 적용되어야 한다.</summary>
        UniTask ChangePlayer(RankingPlayer player);
    }
}
