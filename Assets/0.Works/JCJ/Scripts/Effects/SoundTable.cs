using System;
using System.Collections.Generic;
using UnityEngine;

namespace JCJ
{
    /// <summary>효과음의 타입. 위에 있을수록 중요하다. 크기와 우선순위는 타입이 정한다.</summary>
    public enum SoundKind
    {
        [InspectorName("결정적 순간 (궁극기, 보스 사망, 승패)")] Climax,
        [InspectorName("위험 (보스 예고와 공격, 플레이어 피격, 바리케이드 파괴)")] Danger,
        [InspectorName("성과 (약점 파괴, 정예 보상, 웨이브 시작)")] Highlight,
        [InspectorName("내 공격 (발사음, 폭발)")] Attack,
        [InspectorName("결과 (약점 명중, 처치, 격추, 바리케이드 피격)")] Result,
        [InspectorName("적의 공격 (외침, 휘두르기, 발사)")] EnemyAttack,
        [InspectorName("손동작 (장전, 교체, 빈 총)")] Handling,
        [InspectorName("잦은 소리 (몸과 쉴드에 맞는 소리)")] Frequent,
    }

    /// <summary>
    /// 소리 크기의 기준표. 타입마다의 목표 크기와, 클립마다 잰 크기가 들어 있다.
    /// 둘의 차이만큼 볼륨을 낮춰서, 원본 크기가 제각각이어도 같은 타입은 비슷하게 들린다.
    /// </summary>
    public sealed class SoundTable : ScriptableObject
    {
        // 재지 않은 클립은 크게 녹음되었다고 보고 작게 낸다. 갑자기 큰 소리가 나는 것보다 낫다.
        private const float UnknownLoudness = -8f;
        // AudioSource는 원본보다 크게 낼 수 없다. 모두 이만큼 작게 내고 믹서에서 되돌려, 작게 녹음된 소리도 이만큼은 키울 수 있게 한다.
        // 믹서 SFX에 있는 Duck Volume의 Make-up Gain과 같아야 한다.
        internal const float Headroom = 14f;

        [Serializable]
        public struct Level
        {
            public SoundKind kind;
            [Tooltip("목표 크기(LUFS). 0에 가까울수록 크다. 2쯤 차이 나면 살짝 크게 들린다")]
            [Range(-40, 0)] public float loudness;
            [Tooltip("자리가 모자랄 때와, 다른 소리를 줄일 때 따지는 중요도")]
            public SoundPriority priority;
        }

        [Serializable]
        public struct Clip
        {
            public AudioClip clip;
            [Tooltip("잰 크기(LUFS). 가장 큰 0.2초의 크기다")]
            public float loudness;
            [Tooltip("앞의 빈 시간(초). 건너뛰고 낸다")]
            public float lead;
        }

        [Tooltip("타입의 순서대로 적는다")]
        [SerializeField] internal Level[] levels = Array.Empty<Level>();
        [Tooltip("메뉴 JCJ/소리 크기 재기가 채운다. 손으로 고치지 않는다")]
        [SerializeField] internal Clip[] clips = Array.Empty<Clip>();

        private static SoundTable current;
        private Dictionary<AudioClip, Clip> byClip;

        public static SoundTable Current => current ? current : current = Resources.Load<SoundTable>(nameof(SoundTable));

        public SoundPriority PriorityOf(SoundKind kind) => levels[(int)kind].priority;

        /// <summary>이 클립을 타입의 목표 크기로 내는 볼륨. 원본이 목표보다 Headroom 넘게 작으면 목표에 못 미친다.</summary>
        /// <param name="trim">목표에서 더하거나 뺄 크기(dB)</param>
        public float VolumeOf(SoundKind kind, AudioClip clip, float trim)
        {
            var loudness = TryFind(clip, out var info) ? info.loudness : UnknownLoudness;
            return Mathf.Min(1f, ToVolume(levels[(int)kind].loudness + trim - loudness - Headroom));
        }

        public float LeadOf(AudioClip clip) => TryFind(clip, out var info) ? info.lead : 0f;

        internal void SetClips(Clip[] measured)
        {
            clips = measured;
            byClip = null;
        }

        internal static float ToVolume(float decibel) => Mathf.Pow(10f, decibel / 20f);

        internal bool TryFind(AudioClip clip, out Clip info)
        {
            if (byClip == null)
            {
                byClip = new Dictionary<AudioClip, Clip>();
                foreach (var item in clips)
                    if (item.clip) byClip[item.clip] = item;
            }
            if (byClip.TryGetValue(clip, out info)) return true;
#if UNITY_EDITOR
            Debug.LogWarning($"{clip.name}: 크기를 재지 않은 소리다. 메뉴 JCJ/소리 크기 재기를 누른다.", clip);
            byClip[clip] = new Clip { clip = clip, loudness = UnknownLoudness };
#endif
            return false;
        }

        // 표가 바뀌면 다시 찾는다.
        private void OnValidate() => byClip = null;
        private void OnEnable() => byClip = null;
    }
}
