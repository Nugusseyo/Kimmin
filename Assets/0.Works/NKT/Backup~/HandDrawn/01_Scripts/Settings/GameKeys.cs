using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kimmin.Settings
{
    /// <summary>
    /// 바꿀 수 있는 조작키 모음. 세팅 화면이 열려 있는 동안에는 눌리지 않은 것으로 처리된다.
    /// 예) if (GameKeys.Reload.WasPressed) ...   if (GameKeys.Fire.IsHeld) ...
    /// </summary>
    public static class GameKeys
    {
        public static readonly GameKey Fire = new("fire", "발사", "<Mouse>/leftButton");
        public static readonly GameKey Aim = new("aim", "조준", "<Mouse>/rightButton");
        public static readonly GameKey Reload = new("reload", "재장전", "<Keyboard>/r");
        public static readonly GameKey[] Weapons =
        {
            new("weapon1", "무기 1", "<Keyboard>/1"),
            new("weapon2", "무기 2", "<Keyboard>/2"),
            new("weapon3", "무기 3", "<Keyboard>/3"),
            new("weapon4", "무기 4", "<Keyboard>/4"),
            new("weapon5", "무기 5", "<Keyboard>/5"),
            new("weapon6", "무기 6", "<Keyboard>/6"),
        };

        /// <summary>세팅 화면에 나오는 순서. 키를 새로 만들면 여기에도 넣는다.</summary>
        public static readonly IReadOnlyList<GameKey> All = new[]
        {
            Fire, Aim, Reload, Weapons[0], Weapons[1], Weapons[2], Weapons[3], Weapons[4], Weapons[5],
        };

        /// <summary>어느 키든 바뀌면 불린다.</summary>
        public static event Action Changed;

        // 도메인 리로드를 꺼 두면 지난 플레이의 입력 상태가 남으므로 시작할 때마다 새로 만든다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            Changed = null;
            foreach (GameKey key in All) key.Load();
            // 업데이트로 기본 키가 바뀌면 저장해 둔 키와 겹칠 수 있다
            HashSet<string> used = new();
            foreach (GameKey key in All)
            {
                if (used.Add(key.Path)) continue;
                foreach (GameKey each in All) each.SetPath(each.DefaultPath);
                break;
            }
            SetEnabled(true);
        }

        public static void SetEnabled(bool value)
        {
            foreach (GameKey key in All) key.SetEnabled(value);
        }

        /// <summary>키를 바꾼다. 다른 조작이 쓰던 키면 서로 맞바꾸고 그 조작을 돌려준다.</summary>
        public static GameKey Rebind(GameKey target, string path)
        {
            if (path == target.Path) return null;
            GameKey other = null;
            foreach (GameKey key in All)
                if (key != target && key.Path == path) other = key;
            other?.SetPath(target.Path);
            target.SetPath(path);
            Changed?.Invoke();
            return other;
        }

        public static void ResetAll()
        {
            foreach (GameKey key in All) key.SetPath(key.DefaultPath);
            Changed?.Invoke();
        }
    }

    /// <summary>조작 하나와 거기에 물린 키.</summary>
    public sealed class GameKey
    {
        private readonly string saveKey;
        private InputAction action;

        public string Label { get; }
        public string DefaultPath { get; }
        public string Path { get; private set; }

        public bool WasPressed => action != null && action.WasPressedThisFrame();
        public bool WasReleased => action != null && action.WasReleasedThisFrame();
        public bool IsHeld => action != null && action.IsPressed();

        public GameKey(string id, string label, string defaultPath)
        {
            saveKey = "settings.key." + id;
            Label = label;
            Path = DefaultPath = defaultPath;
        }

        internal void Load()
        {
            action?.Dispose();
            string saved = PlayerPrefs.GetString(saveKey, DefaultPath);
            Path = KeyNames.IsBindable(saved) ? saved : DefaultPath;
            action = new InputAction(Label, InputActionType.Button, Path);
        }

        internal void SetEnabled(bool value)
        {
            if (value) action.Enable();
            else action.Disable();
        }

        internal void SetPath(string path)
        {
            if (path == Path) return;
            Path = path;
            action.ApplyBindingOverride(0, path);
            PlayerPrefs.SetString(saveKey, path);
        }
    }
}
