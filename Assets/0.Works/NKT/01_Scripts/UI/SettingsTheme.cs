using System;
using UnityEngine;

namespace Kimmin.UI
{
    /// <summary>세팅 화면 탭 하나의 색.</summary>
    [Serializable]
    public class SettingsTheme
    {
        [Tooltip("오른쪽 배경")] public Sprite slab;
        [Tooltip("고른 탭과 켜진 버튼")] public Sprite card;
        [Tooltip("채워진 게이지 칸")] public Sprite block;
        [Tooltip("card 위에 쓰는 글자색")] public Color cardText = Color.white;
        [Tooltip("발톱 자국, 고른 키와 목록 칸")] public Color accent = Color.red;
    }
}
