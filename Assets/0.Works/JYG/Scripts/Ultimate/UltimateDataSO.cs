using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>궁극기의 이름과 연출. 궁극기마다 다른 수치는 이를 상속한 SO에 둔다.</summary>
    public abstract class UltimateDataSO : ScriptableObject
    {
        [field: Header("연출")]
        [field: Tooltip("화면에 지나가고 게이지에 적히는 이름")]
        [field: SerializeField] public string DisplayName { get; private set; }
        [field: Tooltip("컷인에 나오는 동물 얼굴")]
        [field: SerializeField] public Sprite Portrait { get; private set; }
        [field: Tooltip("게이지 옆 카드에 넣는 작은 얼굴 그림")]
        [field: SerializeField] public Sprite Icon { get; private set; }
        [field: Tooltip("컷인과 게이지의 색")]
        [field: SerializeField] public Color Color { get; private set; } = Color.white;
        [field: Tooltip("쓰는 순간 나는 소리. 비워 두면 나지 않는다")]
        [field: SerializeField] public AudioClip Sound { get; private set; }
    }
}
