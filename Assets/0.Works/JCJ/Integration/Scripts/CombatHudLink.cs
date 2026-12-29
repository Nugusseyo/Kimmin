using System.Collections.Generic;
using DG.Tweening;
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
        [Tooltip("장전하는 동안 도는 가운데 조준점. 둘레의 탄약 조각은 돌지 않는다")]
        [SerializeField] private RectTransform crosshair;
        [SerializeField] private WeakPointHud enemyHud;

        [SerializeField] private SurvivalDirector director;
        [SerializeField] private PlayerHealth player;
        [SerializeField] private BarricadeHealth barricade;

        [SerializeField] private WeaponController weapons;
        [SerializeField] private WeaponAim aim;
        [SerializeField] private WeaponUpgrades upgrades;
        [SerializeField] private PlayerControls controls;

        private PlayerCover cover;
        private readonly List<int> order = new List<int>();
        private bool weaponsChanged = true;
        private int shownAmmo = -1, shownOffhand = -1;

        private void Awake() => cover = controls.GetComponent<PlayerCover>();

        private void OnEnable()
        {
            director.WaveChanged += hud.SetWave;
            director.RestStarted += OnRestStarted;
            player.Changed += ShowPlayer;
            barricade.Damaged += ShowBarricade;
            barricade.Repaired += ShowBarricade;
            weapons.Changed += MarkWeapons;
            controls.Fired += OnFired;
            controls.DryFired += OnDryFired;
            controls.CoverDenied += OnDryFired;
            EnemyEvents.BossMoment += OnBossMoment;
        }

        private void OnDisable()
        {
            director.WaveChanged -= hud.SetWave;
            director.RestStarted -= OnRestStarted;
            player.Changed -= ShowPlayer;
            barricade.Damaged -= ShowBarricade;
            barricade.Repaired -= ShowBarricade;
            weapons.Changed -= MarkWeapons;
            controls.Fired -= OnFired;
            controls.DryFired -= OnDryFired;
            controls.CoverDenied -= OnDryFired;
            EnemyEvents.BossMoment -= OnBossMoment;
        }

        private void Start()
        {
            ShowPlayer();
            ShowBarricade();
        }

        private void LateUpdate()
        {
            hud.SetElapsed(director.Elapsed);
            hud.SetBossProgress(director.BossProgress);
            hud.SetCover(cover.CanHide, cover.IsHiding);
            aimGroup.position = aim.ScreenPosition;
            enemyHud.AimScreenPoint = aim.ScreenPosition;
            TurnCrosshair();
            if (weaponsChanged) ShowWeapons();
            ShowMeters();
        }

        // 차징과 게이지는 계속 변하므로 매 프레임 본다. 보관한 무기의 게이지도 차오를 수 있다.
        private void ShowMeters()
        {
            var weapon = weapons.CurrentWeapon;
            if (weapon is IChargeWeapon charge) hud.SetCharge(charge.ChargeRatio, charge.MaxChargeRatio);
            else hud.SetCharge(0f);
            if (weapon is IGaugeWeapon gauge) hud.SetGauge(gauge.Gauge, gauge.GaugeMax, gauge.GaugeMin);
            else hud.HideGauge();
            if (AmmoOf(weapon) != shownAmmo || AmmoOf(weapons.StoredWeapon) != shownOffhand) ShowAmmo();
        }

        private void ShowAmmo()
        {
            var weapon = weapons.CurrentWeapon;
            if (!weapon) return;
            shownAmmo = AmmoOf(weapon);
            shownOffhand = AmmoOf(weapons.StoredWeapon);
            hud.SetAmmo(shownAmmo, weapon is IGaugeWeapon ? 0 : weapon.MagazineSize, shownOffhand);
            ShowMagazines(weapon);
        }

        // 빈 탄창은 세지 않는다. 장전 횟수는 장전이 끝날 때 줄어들므로 장전하는 동안에도 수가 맞는다.
        private void ShowMagazines(Weapon weapon) =>
            hud.SetMagazines(weapon.RemainingReloads + (weapon.CurrentAmmo > 0 ? 1 : 0), weapon.ReloadCount + 1);

        private static int AmmoOf(Weapon weapon) =>
            weapon is IGaugeWeapon gauge ? Mathf.CeilToInt(gauge.Gauge) : weapon != null ? weapon.CurrentAmmo : 0;

        // 장전하는 동안 조준점이 한 바퀴 돈다. HUD에는 장전 중이라는 표시가 따로 없다.
        private void TurnCrosshair()
        {
            var weapon = weapons.CurrentWeapon;
            if (weapon && weapon.IsReloading) crosshair.Rotate(0f, 0f, -360f * Time.deltaTime / Mathf.Max(0.1f, weapon.ReloadTime));
            else crosshair.localRotation = Quaternion.identity;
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
            ShowAmmo();
        }

        private void ShowPlayer() => hud.SetHealth(player.Current, player.Max);
        private void ShowBarricade() => hud.SetBaseHealth(barricade.Current, barricade.Max);

        private void OnBossMoment(BossMomentInfo info)
        {
            if (info.Moment == BossMoment.Incoming) hud.ShowBoss();
        }

        private void OnRestStarted()
        {
            if (!director.IsBossRest)
                hud.ShowCallout($"{director.Wave}웨이브 Clear", director.WaveGold > 0 ? $"골드 +{director.WaveGold}" : null);
        }

        private void OnFired(Weapon weapon) => hud.PlayFire();

        // 쏠 때는 벌어지고, 쏘거나 숨을 수 없을 때는 움츠러든다.
        private void OnDryFired()
        {
            aimGroup.DOKill(true);
            aimGroup.DOPunchScale(Vector3.one * -0.25f, 0.2f, 8, 0.6f).SetLink(aimGroup.gameObject);
        }
    }
}
