using UnityEngine;
using UnityEngine.InputSystem;

namespace JYG.Weapons
{
    /// <summary>임시 입력. K를 누르면 스킬 게이지가 찬다. 총 적중으로 게이지를 채우게 되면 삭제한다.</summary>
    [RequireComponent(typeof(SkillGauge))]
    public class SkillGaugeTestInput : MonoBehaviour
    {
        [SerializeField] private float amountPerPress = 25f;

        private SkillGauge _gauge;

        private void Awake()
        {
            _gauge = GetComponent<SkillGauge>();
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame)
                _gauge.Add(amountPerPress);
        }
    }
}
