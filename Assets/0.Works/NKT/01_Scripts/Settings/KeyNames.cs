using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Kimmin.Settings
{
    /// <summary>키 경로를 화면에 쓸 이름으로 바꾸고, 지금 눌린 키를 찾는다.</summary>
    public static class KeyNames
    {
        private const string KeyboardPrefix = "<Keyboard>/", MousePrefix = "<Mouse>/";

        private static readonly Dictionary<string, string> names = new()
        {
            [MousePrefix + "leftButton"] = "왼쪽 클릭", [MousePrefix + "rightButton"] = "오른쪽 클릭", [MousePrefix + "middleButton"] = "휠 클릭",
            [MousePrefix + "forwardButton"] = "앞 버튼", [MousePrefix + "backButton"] = "뒤 버튼",
            [KeyboardPrefix + "space"] = "Space", [KeyboardPrefix + "enter"] = "Enter", [KeyboardPrefix + "tab"] = "Tab",
            [KeyboardPrefix + "backspace"] = "지우기", [KeyboardPrefix + "capsLock"] = "Caps",
            [KeyboardPrefix + "leftShift"] = "Shift", [KeyboardPrefix + "rightShift"] = "오른 Shift",
            [KeyboardPrefix + "leftCtrl"] = "Ctrl", [KeyboardPrefix + "rightCtrl"] = "오른 Ctrl",
            [KeyboardPrefix + "leftAlt"] = "Alt", [KeyboardPrefix + "rightAlt"] = "오른 Alt",
            [KeyboardPrefix + "upArrow"] = "위쪽", [KeyboardPrefix + "downArrow"] = "아래쪽",
            [KeyboardPrefix + "leftArrow"] = "왼쪽", [KeyboardPrefix + "rightArrow"] = "오른쪽",
        };

        // 좁은 자리에 쓰는 이름
        private static readonly Dictionary<string, string> shortNames = new()
        {
            [MousePrefix + "leftButton"] = "좌", [MousePrefix + "rightButton"] = "우", [MousePrefix + "middleButton"] = "휠",
            [MousePrefix + "forwardButton"] = "앞", [MousePrefix + "backButton"] = "뒤",
            [KeyboardPrefix + "rightShift"] = "RShift", [KeyboardPrefix + "rightCtrl"] = "RCtrl", [KeyboardPrefix + "rightAlt"] = "RAlt",
        };

        public static string Of(string path)
        {
            if (names.TryGetValue(path, out string name)) return name;
            string key = path[(path.IndexOf('/') + 1)..];
            if (key.Length == 1) return key.ToUpperInvariant();
            // 기호 키나 F1 같은 나머지는 키보드가 알려주는 이름을 쓴다
            string shown = InputSystem.FindControl(path)?.displayName;
            return string.IsNullOrEmpty(shown) ? key : shown;
        }

        /// <summary>좁은 칸에서 두 줄로 나뉘지 않게 띄어쓰기도 뺀다.</summary>
        public static string ShortOf(string path) => shortNames.TryGetValue(path, out string name) ? name : Of(path).Replace(" ", "");

        public static bool IsBindable(string path) =>
            path.Length > KeyboardPrefix.Length && path.StartsWith(KeyboardPrefix, StringComparison.Ordinal) && path != KeyboardPrefix + "escape"
            || path.StartsWith(MousePrefix, StringComparison.Ordinal) && names.ContainsKey(path);

        /// <summary>이번 프레임에 새로 눌린 키나 마우스 버튼의 경로. 없으면 null. Esc는 취소용이라 빼놓는다.</summary>
        public static string PressedThisFrame()
        {
            if (Keyboard.current != null)
                foreach (KeyControl key in Keyboard.current.allKeys)
                    if (key != null && key.wasPressedThisFrame && key.keyCode != Key.Escape && key.keyCode != Key.IMESelected)
                        return KeyboardPrefix + key.name;

            Mouse mouse = Mouse.current;
            if (mouse == null) return null;
            foreach (ButtonControl button in new[] { mouse.leftButton, mouse.rightButton, mouse.middleButton, mouse.forwardButton, mouse.backButton })
                if (button.wasPressedThisFrame) return MousePrefix + button.name;
            return null;
        }
    }
}
