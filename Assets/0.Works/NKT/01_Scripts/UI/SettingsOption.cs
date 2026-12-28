using System;
using Kimmin.Settings;

namespace Kimmin.UI
{
    public enum SettingsOptionKind { Gauge, Toggle, Choice, List }

    /// <summary>세팅 화면 한 줄의 내용. 값을 읽고 쓰는 방법만 알고, 그리는 일은 <see cref="SettingsRow"/>가 한다.</summary>
    public sealed class SettingsOption
    {
        private readonly Func<int> get;
        private readonly Action<int> set;
        private readonly Func<int, string> format;
        private readonly int min, max, defaultValue;
        private readonly Action preview;

        public string Label { get; }
        public SettingsOptionKind Kind { get; }

        public int Value => get();
        public int Count => max - min + 1;
        public string Text => format != null ? TextAt(Value) : Kind == SettingsOptionKind.Toggle ? (Value != 0 ? "켬" : "끔") : (Value * 10).ToString();

        /// <summary>저장되는 설정. 0~1이면 켬/끔, 아니면 10칸 게이지가 된다.</summary>
        /// <param name="preview">값을 바꾼 순간 세기를 확인시켜 주는 동작</param>
        public SettingsOption(string label, SettingValue value, Action preview = null)
            : this(label, value.Min == 0 && value.Max == 1 ? SettingsOptionKind.Toggle : SettingsOptionKind.Gauge,
                value.Min, value.Max, value.Default, () => value.Value, v => value.Value = v, null) => this.preview = preview;

        /// <summary>여러 개 중 하나를 고르는 설정. Choice는 하나씩 넘기고 List는 전부 펼쳐 보여준다.</summary>
        public SettingsOption(string label, SettingsOptionKind kind, int count, int defaultIndex, Func<int> get, Action<int> set, Func<int, string> format)
            : this(label, kind, 0, count - 1, defaultIndex, get, set, format) { }

        private SettingsOption(string label, SettingsOptionKind kind, int min, int max, int defaultValue,
            Func<int> get, Action<int> set, Func<int, string> format)
        {
            Label = label;
            Kind = kind;
            this.min = min;
            this.max = max;
            this.defaultValue = defaultValue;
            this.get = get;
            this.set = set;
            this.format = format;
        }

        public string TextAt(int index) => format(index);

        /// <summary>한 칸 옮긴다. 게이지는 끝에서 멈추고 나머지는 처음으로 돌아간다. 바뀌었으면 true.</summary>
        public bool Step(int direction)
        {
            int next = Value + direction;
            if (Kind != SettingsOptionKind.Gauge) next = next > max ? min : next < min ? max : next;
            return SetValue(next);
        }

        public bool SetValue(int next)
        {
            next = Math.Clamp(next, min, max);
            if (next == Value) return false;
            set(next);
            return true;
        }

        public void Preview() => preview?.Invoke();

        public void Reset() => SetValue(defaultValue);
    }
}
