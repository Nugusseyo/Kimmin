using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>임시 조준점. Screen Space - Overlay 캔버스에서 현재 조준 좌표를 따라간다.</summary>
    public class Crosshair : MonoBehaviour
    {
        [SerializeField] private WeaponAim weaponAim;

        private void LateUpdate()
        {
            transform.position = weaponAim.ScreenPosition;
        }
    }
}
