using System;
using UnityEngine;

namespace Kimmin.Settings
{
    /// <summary>PlayerPrefs에 저장되는 정수 설정 하나.</summary>
    public sealed class SettingValue
    {
        private readonly string key;

        public int Default { get; }
        public int Min { get; }
        public int Max { get; }

        public event Action<int> Changed;

        public SettingValue(string key, int defaultValue, int min, int max)
        {
            this.key = key;
            Default = defaultValue;
            Min = min;
            Max = max;
        }

        public int Value
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(key, Default), Min, Max);
            set
            {
                int next = Mathf.Clamp(value, Min, Max);
                if (next == Value) return;
                PlayerPrefs.SetInt(key, next);
                Changed?.Invoke(next);
            }
        }

        public bool IsOn => Value != 0;
    }
}
