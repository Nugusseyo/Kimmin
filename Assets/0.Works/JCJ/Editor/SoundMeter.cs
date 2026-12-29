using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace JCJ.Editor
{
    /// <summary>
    /// 게임에서 쓰는 모든 효과음의 크기를 재서 SoundTable에 적는다. 소리 파일은 바꾸지 않는다.
    /// 사람 귀의 민감도를 반영하는 방송 표준(ITU-R BS.1770)의 필터를 쓰고, 짧은 효과음에 맞게 가장 큰 0.2초를 잰다.
    /// </summary>
    internal static class SoundMeter
    {
        internal const string TablePath = "Assets/0.Works/JCJ/Resources/SoundTable.asset";
        private const string Root = "Assets/0.Works";
        private const string MenuPath = "JCJ/소리 크기 재기";

        private const float Window = 0.2f;
        // 목표보다 이만큼 넘게 작은 원본은 알려 준다.
        private const float Shortage = 1f;
        // mp3로 바꾸면 앞에 이 정도의 빈 시간이 생긴다. 이보다 길면 일부러 비운 것으로 본다.
        private const float MaxLead = 0.05f;
        private const float Silence = 0.001f;

        [MenuItem(MenuPath)]
        private static void MeasureAll()
        {
            var table = AssetDatabase.LoadAssetAtPath<SoundTable>(TablePath);
            Undo.RecordObject(table, "소리 크기 재기");
            table.SetClips(FindCues().SelectMany(cue => cue.Clips).Distinct()
                .OrderBy(AssetDatabase.GetAssetPath, StringComparer.Ordinal).Select(Measure).ToArray());
            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssetIfDirty(table);
            Debug.Log(Report());
        }

        /// <summary>타입마다 어떤 소리가 얼마로 나는지, 원본이 작아 목표에 못 미치는 것이 무엇인지 적는다.</summary>
        internal static string Report()
        {
            var table = AssetDatabase.LoadAssetAtPath<SoundTable>(TablePath);
            var text = new StringBuilder("소리 크기를 쟀다.\n");
            foreach (var group in FindCues().Where(cue => cue.Clips.Length > 0).GroupBy(cue => cue.Kind).OrderBy(group => group.Key))
            {
                text.AppendLine($"[{group.Key}] 목표 {table.levels[(int)group.Key].loudness:F1}");
                foreach (var cue in group)
                foreach (var clip in cue.Clips)
                {
                    var target = table.levels[(int)group.Key].loudness + cue.Trim;
                    var actual = PlayedLoudness(table, cue, clip);
                    var note = target - actual > Shortage ? "  <- 원본이 작다" : "";
                    text.AppendLine($"  {actual,6:F1}  {clip.name} ({cue.Name}, 조정 {cue.Trim:+0.0;-0.0;0}){note}");
                }
            }
            return text.ToString();
        }

        internal static float PlayedLoudness(SoundTable table, Cue cue, AudioClip clip)
        {
            table.TryFind(clip, out var info);
            return info.loudness + 20f * Mathf.Log10(table.VolumeOf(cue.Kind, clip, cue.Trim)) + SoundTable.Headroom;
        }

        internal readonly struct Cue
        {
            public readonly string Name;
            public readonly SoundKind Kind;
            public readonly float Trim;
            public readonly AudioClip[] Clips;

            public Cue(string name, SerializedProperty property)
            {
                Name = name;
                Kind = (SoundKind)property.FindPropertyRelative(nameof(SoundCue.kind)).enumValueIndex;
                Trim = property.FindPropertyRelative(nameof(SoundCue.trim)).floatValue;
                var clips = property.FindPropertyRelative(nameof(SoundCue.clips));
                Clips = Enumerable.Range(0, clips.arraySize)
                    .Select(i => clips.GetArrayElementAtIndex(i).objectReferenceValue as AudioClip).Where(clip => clip).ToArray();
            }
        }

        /// <summary>프리팹과 데이터에 든 모든 SoundCue.</summary>
        internal static List<Cue> FindCues()
        {
            var cues = new List<Cue>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab t:ScriptableObject", new[] { Root }).Distinct())
            {
                var asset = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                var owners = asset is GameObject prefab ? prefab.GetComponentsInChildren<MonoBehaviour>(true) : new[] { asset };
                foreach (var owner in owners)
                {
                    if (!owner) continue;
                    // 프리팹 안에 놓인 다른 프리팹은 원본에서 센다.
                    if (PrefabUtility.IsPartOfPrefabInstance(owner)) continue;
                    AddCues(owner, cues);
                }
            }
            return cues;
        }

        private static void AddCues(Object owner, List<Cue> cues)
        {
            using var serialized = new SerializedObject(owner);
            var property = serialized.GetIterator();
            while (property.Next(true))
                if (property.propertyType == SerializedPropertyType.Generic && !property.isArray && property.type == nameof(SoundCue))
                    cues.Add(new Cue($"{owner.name}/{property.propertyPath}", property));
        }

        internal static SoundTable.Clip Measure(AudioClip clip)
        {
            clip.LoadAudioData();
            var samples = new float[clip.samples * clip.channels];
            if (!clip.GetData(samples, 0)) throw new InvalidOperationException($"{clip.name}: 소리를 읽을 수 없다. Load Type을 Decompress On Load로 바꾼다.");

            var power = new double[clip.samples];
            for (var channel = 0; channel < clip.channels; channel++)
            {
                var wave = new double[clip.samples];
                for (var i = 0; i < wave.Length; i++) wave[i] = samples[i * clip.channels + channel];
                wave = FilterLikeEar(wave, clip.frequency);
                // 모노는 유니티가 양쪽 스피커에 3dB씩 줄여 나누므로, 합치면 한 채널의 크기와 같다.
                for (var i = 0; i < wave.Length; i++) power[i] += wave[i] * wave[i];
            }

            return new SoundTable.Clip { clip = clip, loudness = Loudest(power, (int)(Window * clip.frequency)), lead = FindLead(clip, samples) };
        }

        private static float Loudest(double[] power, int window)
        {
            double sum = 0, loudest = 0;
            for (var i = 0; i < power.Length; i++)
            {
                sum += power[i];
                if (i >= window) sum -= power[i - window];
                loudest = Math.Max(loudest, sum);
            }
            return (float)Math.Round(-0.691 + 10 * Math.Log10(Math.Max(loudest / window, 1e-10)), 1);
        }

        private static float FindLead(AudioClip clip, float[] samples)
        {
            if (!AssetDatabase.GetAssetPath(clip).EndsWith(".mp3", StringComparison.OrdinalIgnoreCase)) return 0f;

            var first = Array.FindIndex(samples, sample => Mathf.Abs(sample) > Silence) / clip.channels;
            var lead = (float)first / clip.frequency;
            return first < 0 || lead > MaxLead ? 0f : (float)Math.Round(lead, 3);
        }

        // BS.1770의 두 필터: 머리에서 생기는 고음 강조, 저음 줄이기.
        private static double[] FilterLikeEar(double[] wave, double rate)
        {
            const double Gain = 3.999843853973347, ShelfQ = 0.7071752369554196, PassQ = 0.5003270373238773;
            var k = Math.Tan(Math.PI * 1681.974450955533 / rate);
            var high = Math.Pow(10, Gain / 20);
            var band = Math.Pow(high, 0.4996667741545416);
            var a0 = 1 + k / ShelfQ + k * k;
            wave = Biquad(wave, (high + band * k / ShelfQ + k * k) / a0, 2 * (k * k - high) / a0,
                (high - band * k / ShelfQ + k * k) / a0, 2 * (k * k - 1) / a0, (1 - k / ShelfQ + k * k) / a0);

            k = Math.Tan(Math.PI * 38.13547087602444 / rate);
            a0 = 1 + k / PassQ + k * k;
            return Biquad(wave, 1, -2, 1, 2 * (k * k - 1) / a0, (1 - k / PassQ + k * k) / a0);
        }

        private static double[] Biquad(double[] wave, double b0, double b1, double b2, double a1, double a2)
        {
            var result = new double[wave.Length];
            double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            for (var i = 0; i < wave.Length; i++)
            {
                var y = b0 * wave[i] + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1;
                x1 = wave[i];
                y2 = y1;
                y1 = y;
                result[i] = y;
            }
            return result;
        }
    }
}
