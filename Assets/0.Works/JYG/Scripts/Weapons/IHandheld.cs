using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>캐릭터가 손에 드는 것. 손잡이가 없는(null) 손은 애니메이션 자세 그대로 둔다.</summary>
    public interface IHandheld
    {
        Transform RightGrip { get; }
        Transform LeftGrip { get; }
        /// <summary>이것을 들 때 캐릭터가 서는 위치를 옮기는 양 (오른쪽, 앞).</summary>
        Vector2 StandOffset { get; }
    }
}
