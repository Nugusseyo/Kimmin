using System;
using JCJ;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>궁극기의 소리가 날 플레이어 체력의 조건.</summary>
    public enum HealthCondition
    {
        [InspectorName("언제나")] Any,
        [InspectorName("체력이 Health Line 이상일 때")] High,
        [InspectorName("체력이 Health Line보다 적을 때")] Low,
    }

    /// <summary>궁극기를 쓸 때 나는 소리 하나.</summary>
    [Serializable]
    public class UltimateSound
    {
        [field: SerializeField] public SoundCue Cue { get; private set; } = new();
        [field: Tooltip("궁극기를 쓰고 나서 소리가 날 때까지의 시간(초)")]
        [field: SerializeField, Min(0f)] public float Delay { get; private set; }
        [field: Tooltip("쓰는 순간의 플레이어 체력에 따라 소리를 고를 때 쓴다")]
        [field: SerializeField] public HealthCondition Health { get; private set; }
    }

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
        [field: Tooltip("쓰는 순간 화면이 흔들리는 세기. 0이면 흔들리지 않고, 1이면 보스가 착지할 때만큼 흔들린다")]
        [field: SerializeField, Range(0f, 1f)] public float Shake { get; private set; }
        [field: Tooltip("쓸 때 나는 소리. 소리마다 나는 시각을 따로 정한다. 비워 두면 나지 않는다")]
        [field: SerializeField] public UltimateSound[] Sounds { get; private set; } = Array.Empty<UltimateSound>();

        [field: Tooltip("소리의 Health 조건을 가르는 체력의 비율. 0.8이면 80% 이상과 80% 미만으로 나눈다")]
        [field: SerializeField, Range(0f, 1f)] public float HealthLine { get; private set; } = 0.8f;

        [field: Header("게이지")]
        [field: Tooltip("게이지를 끊어 쓰는 단위(비율). 0.5면 50%나 100%만 쓰고 나머지는 남긴다. 0이면 모은 만큼 모두 쓴다")]
        [field: SerializeField, Range(0f, 1f)] public float GaugeStep { get; private set; }
    }
}
