using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace JYG.Weapons
{
    /// <summary>현재 무기의 종류와 총알, 보관하거나 대기 중인 무기의 상태를 표시한다.</summary>
    public class WeaponHUD : MonoBehaviour
    {
        [SerializeField] private WeaponController weaponController;
        [SerializeField] private Text currentWeaponText;
        [SerializeField] private Text otherWeaponsText;

        private readonly StringBuilder _builder = new();

        private void OnEnable()
        {
            weaponController.Changed += Refresh;
        }

        private void Start()
        {
            Refresh();
        }

        private void OnDisable()
        {
            weaponController.Changed -= Refresh;
        }

        private void Refresh()
        {
            Weapon current = weaponController.CurrentWeapon;
            if (current == null) return;

            string reloadState = current.IsReloading ? "장전 중..." : $"남은 장전 {current.RemainingReloads}회";
            currentWeaponText.text =
                $"{current.Data.DisplayName}\n<size=64>{GetAmmo(current)}</size>\n<size=28>{reloadState}</size>";

            otherWeaponsText.text = GetOtherWeapons();
        }

        /// <summary>대기열을 순서대로 적고, 보관한 무기를 맨 아래(현재 무기 바로 위)에 적는다.</summary>
        private string GetOtherWeapons()
        {
            _builder.Clear();

            foreach (Weapon weapon in weaponController.WaitingWeapons)
                AppendWeapon("대기", weapon);

            if (weaponController.StoredWeapon != null)
                AppendWeapon("보관", weaponController.StoredWeapon);

            return _builder.ToString();
        }

        private void AppendWeapon(string label, Weapon weapon)
        {
            if (_builder.Length > 0) _builder.Append('\n');
            string reloadState = weapon.IsReloading ? "장전 중..." : $"장전 {weapon.RemainingReloads}회";
            _builder.Append($"{label}  {weapon.Data.DisplayName}  {GetAmmo(weapon)}  ({reloadState})");
        }

        private static string GetAmmo(Weapon weapon) =>
            weapon.IsAmmoFree ? "무한" : $"{weapon.CurrentAmmo} / {weapon.MagazineSize}";
    }
}
