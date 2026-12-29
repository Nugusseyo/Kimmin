using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace JYG.EditorTools
{
    /// <summary>한 판의 플레이 기록. 난이도를 판별하는 데 쓴다. Logs 폴더에 저장해 git에 올라가지 않는다.</summary>
    [Serializable]
    internal sealed class PlayRecord
    {
        public const string Folder = "Logs/PlayRecords";

        private static readonly string[] SettingPaths =
        {
            "Assets/0.Works/JCJ/Data", "Assets/0.Works/JCJ/Integration/Weapons", "Assets/0.Works/JYG/Data",
        };

        // 소리는 난이도와 상관없으므로 바꿔도 같은 수치로 본다.
        private static readonly Regex Sounds =
            new(@"^  <(Sounds|LastWordsVoice)>k__BackingField:.*\n(?:  [- ].*\n)*", RegexOptions.Multiline);

        public string startedAt;
        public string scene;
        /// <summary>적, 웨이브, 무기 수치가 같은 판끼리 묶는 값.</summary>
        public string settings;
        /// <summary>패배, 승리, 중단.</summary>
        public string result = "중단";
        /// <summary>끝났을 때 있던 구간.</summary>
        public string endedIn;
        /// <summary>테스트 키로 건너뛰거나 빨리 돌린 판. 판별에서 뺀다.</summary>
        public bool isCheated;
        public float gameTime;
        public float playTime;
        public List<Segment> segments = new();

        /// <summary>웨이브 하나 또는 보스전 하나.</summary>
        [Serializable]
        public sealed class Segment
        {
            public string name;
            public int wave;
            public bool isBoss;
            public bool isCleared;
            public float seconds;
            /// <summary>웨이브 시간이 끝난 뒤 남은 적을 잡는 데 쓴 시간.</summary>
            public float cleanupSeconds;
            public float startHealth, endHealth, maxHealth, lowestRatio = 1f;
            public float damageTaken, healed;
            public int hits;
            public float barricadeDamage, barricadeMax, barricadeEnd;
            public float hideSeconds;
            public int kills, gold, upgrades, items;
            public int mostEnemies;
            public List<WeaponUse> weapons = new();

            /// <summary>받은 부담. 1이면 최대 체력만큼 맞은 것이고, 바리케이드가 받은 피해는 절반으로 친다.</summary>
            public float Load => damageTaken / Mathf.Max(1f, maxHealth)
                                 + 0.5f * barricadeDamage / Mathf.Max(1f, barricadeMax);
        }

        [Serializable]
        public sealed class WeaponUse
        {
            public string name;
            public float seconds, damage;
            public int ultimates;
        }

        public void Save()
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText($"{Folder}/{startedAt}.json", JsonUtility.ToJson(this, true));
        }

        public static string GetSettings()
        {
            var text = new StringBuilder();
            foreach (string guid in AssetDatabase.FindAssets("t:ScriptableObject", SettingPaths))
                text.Append(Sounds.Replace(File.ReadAllText(AssetDatabase.GUIDToAssetPath(guid)).Replace("\r", ""), ""));

            using MD5 md5 = MD5.Create();
            return BitConverter.ToString(md5.ComputeHash(Encoding.UTF8.GetBytes(text.ToString())), 0, 4).Replace("-", "");
        }
    }
}
