using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace JYG.EditorTools
{
    /// <summary>모은 플레이 기록으로 구간마다 쉬운지, 적당한지, 어려운지 판별한다. 수치를 바꾸기 전의 판은 섞지 않는다.</summary>
    internal static class PlayReport
    {
        // 이보다 짧게 하고 끈 판은 보지 않는다.
        private const float MinPlayTime = 30f;
        private const string ReportPath = PlayRecord.Folder + "/난이도.md";

        /// <summary>적당하다고 보는 범위. 부담 1은 최대 체력만큼 맞은 것이다.</summary>
        private readonly struct Target
        {
            public readonly float MinLoad, MaxLoad, MaxDeathRate, MinSeconds, MaxSeconds;

            public Target(float minLoad, float maxLoad, float maxDeathRate, float minSeconds = 0f, float maxSeconds = 0f)
            {
                MinLoad = minLoad;
                MaxLoad = maxLoad;
                MaxDeathRate = maxDeathRate;
                MinSeconds = minSeconds;
                MaxSeconds = maxSeconds;
            }

            // 끝이 없는 판이라 뒤로 갈수록 지는 것이 정상이다. 세 번째 보스(10웨이브) 뒤부터 너그럽게 본다.
            public static Target For(PlayRecord.Segment segment)
            {
                if (segment.isBoss)
                    return segment.wave < 7 ? new Target(0.1f, 0.7f, 0.2f, 25f, 90f)
                        : segment.wave < 10 ? new Target(0.15f, 0.9f, 0.35f, 30f, 100f)
                        : new Target(0.2f, 1.2f, 0.6f, 35f, 120f);
                return segment.wave <= 3 ? new Target(0f, 0.35f, 0.1f)
                    : segment.wave < 10 ? new Target(0.05f, 0.6f, 0.25f)
                    : new Target(0.1f, 0.9f, 0.6f);
            }
        }

        [MenuItem("JYG/플레이 난이도 보기")]
        private static void Open()
        {
            string report = Build();
            if (report == null)
            {
                EditorUtility.DisplayDialog("플레이 난이도", "아직 기록이 없습니다. Game 씬을 30초 넘게 플레이하면 기록이 남습니다.", "확인");
                return;
            }
            File.WriteAllText(ReportPath, report);
            EditorUtility.OpenWithDefaultApp(ReportPath);
        }

        /// <summary>가장 최근 판과 같은 수치로 한 판들을 모아 판별한다. 쓸 기록이 없으면 null.</summary>
        public static string Build()
        {
            if (!Directory.Exists(PlayRecord.Folder)) return null;

            List<PlayRecord> all = Directory.GetFiles(PlayRecord.Folder, "*.json").OrderBy(path => path)
                .Select(path => JsonUtility.FromJson<PlayRecord>(File.ReadAllText(path)))
                .Where(record => !record.isCheated && record.playTime >= MinPlayTime).ToList();
            if (all.Count == 0) return null;

            List<PlayRecord> records = all.Where(record => record.settings == all[^1].settings).ToList();
            var text = new StringBuilder();
            text.AppendLine($"# 플레이 난이도 ({records.Count}판)\n");
            if (records.Count < 3) text.AppendLine("> 판 수가 적어 참고용입니다. 3판부터 믿을 만합니다.\n");
            foreach (PlayRecord record in records)
                text.AppendLine($"- {record.startedAt}: {record.result}, {record.endedIn}까지, 게임 시계 {record.gameTime:0}초, 플레이 {record.playTime:0}초");

            text.AppendLine("\n| 구간 | 판별 | 이유 | 판 | 진 판 | 시간 | 받은 피해 | 최저 체력 | 바리케이드 피해 | 처치 | 강화 |");
            text.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|");
            var groups = records.SelectMany(record => record.segments.Select(segment => (record, segment)))
                .GroupBy(pair => pair.segment.name)
                .OrderBy(group => group.First().segment.wave).ThenBy(group => group.First().segment.isBoss ? 0 : 1);
            foreach (var group in groups) AppendSegment(text, group.Key, group.ToList());

            AppendWeapons(text, records);
            return text.ToString();
        }

        private static void AppendSegment(StringBuilder text, string name, List<(PlayRecord record, PlayRecord.Segment segment)> plays)
        {
            int deaths = plays.Count(play => play.record.result == "패배" && play.record.endedIn == name);
            // 도중에 끈 구간은 끝까지 하지 않아 부담이 적게 나온다.
            List<PlayRecord.Segment> done = plays
                .Where(play => play.segment.isCleared || play.record.endedIn != name || play.record.result != "중단")
                .Select(play => play.segment).ToList();
            if (done.Count == 0) return;

            Target target = Target.For(done[0]);
            float load = Median(done, segment => segment.Load);
            float seconds = Median(done, segment => segment.seconds);
            float lowest = Median(done, segment => segment.lowestRatio);
            (string verdict, string reason) = Judge(target, load, seconds, (float)deaths / done.Count);
            text.AppendLine($"| {name} | **{verdict}** | {reason} | {done.Count} | {deaths} | {seconds:0}초 " +
                            $"| {Median(done, segment => segment.damageTaken):0} | {lowest * 100f:0}% " +
                            $"| {Median(done, segment => segment.barricadeDamage):0} | {Median(done, segment => segment.kills):0} " +
                            $"| {Median(done, segment => segment.upgrades):0} |");
        }

        private static (string verdict, string reason) Judge(Target target, float load, float seconds, float deathRate)
        {
            if (deathRate > target.MaxDeathRate) return ("어려움", $"{deathRate * 100f:0}%가 여기서 짐");
            if (load > target.MaxLoad) return ("어려움", "피해를 많이 받음");
            if (target.MaxSeconds > 0f && seconds > target.MaxSeconds) return ("어려움", "잡는 데 오래 걸림");
            if (deathRate > 0f) return ("적당", "가끔 짐");
            if (seconds < target.MinSeconds) return ("쉬움", "너무 빨리 잡음");
            return load < target.MinLoad ? ("쉬움", "거의 안 맞음") : ("적당", "");
        }

        private static void AppendWeapons(StringBuilder text, List<PlayRecord> records)
        {
            List<PlayRecord.WeaponUse> uses = records.SelectMany(record => record.segments)
                .SelectMany(segment => segment.weapons).ToList();
            float total = Mathf.Max(1f, uses.Sum(use => use.damage));

            text.AppendLine("\n| 무기 | 든 시간 | 초당 피해 | 피해 비중 | 궁극기 |\n|---|---|---|---|---|");
            foreach (var weapon in uses.GroupBy(use => use.name).OrderByDescending(group => group.Sum(use => use.damage)))
            {
                float seconds = weapon.Sum(use => use.seconds), damage = weapon.Sum(use => use.damage);
                text.AppendLine($"| {weapon.Key} | {seconds:0}초 | {damage / Mathf.Max(1f, seconds):0} " +
                                $"| {100f * damage / total:0}% | {weapon.Sum(use => use.ultimates)} |");
            }
        }

        private static float Median(List<PlayRecord.Segment> segments, Func<PlayRecord.Segment, float> value)
        {
            float[] values = segments.Select(value).OrderBy(x => x).ToArray();
            int middle = values.Length / 2;
            return values.Length % 2 == 1 ? values[middle] : (values[middle - 1] + values[middle]) * 0.5f;
        }
    }
}
