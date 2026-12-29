using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kimmin.Settings
{
    /// <summary>
    /// 바꿀 수 있는 조작키 모음. 세팅 화면이 열려 있는 동안에는 눌리지 않은 것으로 처리된다.
    /// 예) if (GameKeys.Swap.WasPressed) ...   if (GameKeys.Fire.IsHeld) ...
    /// </summary>
    public static class GameKeys
    {
        public static readonly GameKey Fire = new("fire", "발사", "<Mouse>/leftButton");
        public static readonly GameKey Aim = new("aim", "궁극기", "<Mouse>/rightButton");
        public static readonly GameKey Swap = new("swap", "무기 교체", "<Keyboard>/q");
        public static readonly GameKey Cover = new("cover", "엄폐", "<Keyboard>/space");
        public static readonly GameKey Shop = new("shop", "상점", "<Keyboard>/tab");

        /// <summary>아이템 칸 순서.</summary>
        public static readonly IReadOnlyList<GameKey> Items = new GameKey[]
        {
            new("item1", "아이템 1", "<Keyboard>/1"), new("item2", "아이템 2", "<Keyboard>/2"),
            new("item3", "아이템 3", "<Keyboard>/3"), new("item4", "아이템 4", "<Keyboard>/4"),
        };

        /// <summary>세팅 화면에 나오는 순서. 키를 새로 만들면 여기에도 넣는다.</summary>
        public static readonly IReadOnlyList<GameKey> All = new[] { Fire, Aim, Swap, Cover, Shop, Items[0], Items[1], Items[2], Items[3] };

        /// <summary>어느 키든 바뀌면 불린다.</summary>
        public static event Action Changed;

        // 도메인 리로드를 꺼 두면 지난 플레이의 입력 상태가 남으므로 시작할 때마다 새로 만든다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            Changed = null;
            foreach (GameKey key in All) key.Load();
            // 키가 새로 생기면 저장해 둔 키와 겹칠 수 있다. 바꿔 둔 키는 두고 겹친 쪽만 남는 기본 키로 옮긴다
            HashSet<string> used = new();
            foreach (GameKey key in All)
            {
                if (used.Add(key.Path)) continue;
                key.SetPath(All.Select(each => each.DefaultPath).First(path => All.All(each => each.Path != path)));
                used.Add(key.Path);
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
