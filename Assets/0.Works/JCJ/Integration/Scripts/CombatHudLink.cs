using System.Collections.Generic;
using JYG.Weapons;
using Kimmin.UI;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>웨이브, 시간, 체력, 무기 상태를 NKT의 전투 HUD에 보여주고 조준점을 실제 조준 위치로 옮긴다.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class CombatHudLink : MonoBehaviour
    {
        [SerializeField] private CombatHud hud;
        [Tooltip("HUD에서 조준점과 탄약 조각을 담은 묶음")]
        [SerializeField] private RectTransform aimGroup;
        [SerializeField] private WeakPointHud enemyHud;

        [SerializeField] private SurvivalDirector director;
        [SerializeField] private DefenseHealth player;
        [SerializeField] private DefenseHealth barricade;

        [SerializeField] private WeaponController weapons;
        [SerializeField] private WeaponAim aim;
        [SerializeField] private WeaponUpgrades upgrades;
        [SerializeField] private PlayerControls controls;

        private readonly List<int> order = new List<int>();
        private bool weaponsChanged = true;

        private void OnEnable()
        {
            director.WaveChanged += hud.SetWave;
            player.Damaged += ShowPlayer;
            barricade.Damaged += ShowBarricade;
            weapons.Changed += MarkWeapons;
            controls.Fired += OnFired;
        }

        private void OnDisable()
        {
            director.WaveChanged -= hud.SetWave;
            player.Damaged -= ShowPlayer;
            barricade.Damaged -= ShowBarricade;
            weapons.Changed -= MarkWeapons;
            controls.Fired -= OnFired;
        }

        private void Start()
        {
            ShowPlayer();
            ShowBarricade();
        }

        private void LateUpdate()
        {
            hud.SetTimeLeft(director.Remaining);
            hud.SetBossProgress(director.BossProgress);
            aimGroup.position = aim.ScreenPosition;
            enemyHud.AimScreenPoint = aim.ScreenPosition;
            if (weaponsChanged) ShowWeapons();
        }

        // 무기를 바꾸는 도중에도 알림이 와서 같은 무기가 두 곳에 들어 있을 수 있다. 다 바뀐 뒤에 그린다.
        private void MarkWeapons() => weaponsChanged = true;

        private void ShowWeapons()
        {
            weaponsChanged = false;
            order.Clear();
            order.Add(upgrades.NumberOf(weapons.CurrentWeapon));
            order.Add(upgrades.NumberOf(weapons.StoredWeapon));
            foreach (var waiting in weapons.WaitingWeapons) order.Add(upgrades.NumberOf(waiting));
            hud.SetWeapons(order);
            hud.SetAmmo(weapons.CurrentWeapon.CurrentAmmo, weapons.CurrentWeapon.MagazineSize,
                weapons.StoredWeapon.CurrentAmmo);
        }

        private void ShowPlayer() => hud.SetHealth(player.Current, player.Max);
        private void ShowBarricade() => hud.SetBaseHealth(barricade.Current, barricade.Max);
        private void OnFired(Weapon weapon) => hud.PlayFire();
    }
}
