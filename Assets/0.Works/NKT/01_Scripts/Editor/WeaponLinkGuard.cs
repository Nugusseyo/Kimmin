using System;
using System.Linq;
using JYG.Weapons;
using UnityEditor;
using UnityEngine;

namespace Kimmin.EditorTools
{
    /// <summary>
    /// 깃을 받은 뒤 무기가 빠지는 것을 막는다.
    /// 프리팹에 붙은 스크립트의 종류가 바뀌어 들어오면, 그 프리팹을 가리키던 무기 데이터가 옛 종류를 붙들고 비어 버린다.
    /// 파일은 멀쩡하므로 스크립트를 다시 읽으면 풀린다.
    /// </summary>
    public sealed class WeaponLinkGuard : AssetPostprocessor
    {
        // 다시 읽어도 안 풀리면 플레이를 계속 막지 않도록 한 번만 시도한다.
        private const string TriedKey = "Kimmin.WeaponLinkGuard.Tried";

        [InitializeOnLoadMethod]
        private static void WatchPlay() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (!imported.Any(path => path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))) return;
            SessionState.EraseBool(TriedKey);
            EditorApplication.delayCall -= Repair;
            EditorApplication.delayCall += Repair;
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.ExitingEditMode) return;
            if (!HasBrokenLink())
            {
                SessionState.EraseBool(TriedKey);
                return;
            }
            if (SessionState.GetBool(TriedKey, false))
            {
                Debug.LogError("[WeaponLinkGuard] 다시 읽어도 무기 연결이 비어 있습니다. 무기 데이터의 프리팹 칸을 확인해 주세요.");
                return;
            }
            EditorApplication.isPlaying = false;
            Reload("플레이를 멈췄습니다. 잠시 뒤 다시 눌러 주세요.");
        }

        private static void Repair()
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && HasBrokenLink()) Reload("잠시 뒤 저절로 풀립니다.");
        }

        private static void Reload(string message)
        {
            Debug.Log($"[WeaponLinkGuard] 무기 연결이 끊겨 스크립트를 다시 읽습니다. {message}");
            SessionState.SetBool(TriedKey, true);
            EditorUtility.RequestScriptReload();
        }

        private static bool HasBrokenLink() => AssetDatabase.FindAssets($"t:{nameof(WeaponDataSO)}")
            .Select(guid => AssetDatabase.LoadAssetAtPath<WeaponDataSO>(AssetDatabase.GUIDToAssetPath(guid)))
            .Any(data => data && (IsBroken(data, data.WeaponPrefab, nameof(WeaponDataSO.WeaponPrefab))
                || IsBroken(data, data.ProjectilePrefab, nameof(WeaponDataSO.ProjectilePrefab))));

        // 일부러 비워 둔 칸은 저장된 값도 비어 있다.
        private static bool IsBroken(WeaponDataSO data, Component link, string property) => !link
            && new SerializedObject(data).FindProperty($"<{property}>k__BackingField").objectReferenceValue;
    }
}
