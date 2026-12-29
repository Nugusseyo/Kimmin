using Kimmin.Settings;
using UnityEngine;
using UnityEngine.UI;

namespace JCJ.Integration
{
    /// <summary>스킬을 쓰는 키의 이름을 적는다. 설정 화면에서 키를 바꾸면 따라 바뀐다.</summary>
    [RequireComponent(typeof(Text))]
    public sealed class SkillKeyLabel : MonoBehaviour
    {
        private Text label;

        private void OnEnable()
        {
            label = GetComponent<Text>();
            GameKeys.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => GameKeys.Changed -= Refresh;

        // PlayerControls가 설정 화면의 궁극기 키로 스킬을 쓴다.
        private void Refresh()
        {
            var key = GameKeys.Aim;
            label.text = key.Path == key.DefaultPath ? "우클릭" : KeyNames.Of(key.Path);
        }
    }
}
