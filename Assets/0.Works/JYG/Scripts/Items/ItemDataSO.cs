using UnityEngine;

namespace JYG.Items
{
    /// <summary>
    /// 한 번 쓰면 없어지는 아이템. 누르면 바로 효과가 나는 InstantItemDataSO와 손에 들었다가 던지는 ThrownItemDataSO로 나뉜다.
    /// 아이템마다 다른 수치는 이들을 상속한 SO에 둔다.
    /// </summary>
    public abstract class ItemDataSO : ScriptableObject
    {
        [field: Header("표시")]
        [field: Tooltip("사용 알림에 적히는 이름")]
        [field: SerializeField] public string DisplayName { get; private set; }
        [field: Tooltip("아이템 칸과 사용 알림에 나오는 그림")]
        [field: SerializeField] public Sprite Icon { get; private set; }
    }
}
