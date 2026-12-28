using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kimmin.UI
{
    /// <summary>
    /// 전투 로직이 붙기 전까지 HUD를 눌러 보는 용도. 실제 게임 연결 후 이 컴포넌트는 지운다.
    /// 1~6 무기, 좌클릭 발사, R 재장전, H 플레이어 피격, B 바리케이드 피격, F 사료 획득, G 무기 획득
    /// </summary>
    public class CombatHudDemo : MonoBehaviour
    {
        [Serializable]
        public struct Ammo
        {
            public int magazine;
            public int size;
            public int reserve;
        }

        [SerializeField] private CombatHud hud;
        [SerializeField] private Ammo[] ammo;
        [SerializeField] private int ownedAtStart = 4;
        [SerializeField] private int startWeapon = 3;

        private float health = 84f, baseHealth = 74f, timeLeft = 42f;
        private int feed = 1240, wave = 7;

        private void Start()
        {
            for (int i = 0; i < hud.WeaponCount; i++) hud.SetWeaponOwned(i, i < ownedAtStart);
            hud.SetHealth(health, 100f);
            hud.SetBaseHealth(baseHealth, 100f);
            ShowWave();
            hud.SetFeed(feed);
            Select(startWeapon);
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return; // 세팅 화면이 열려 있다

            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f)
            {
                timeLeft = 42f;
                wave++;
                ShowWave();
            }
            hud.SetTimeLeft(timeLeft);

            Keyboard keys = Keyboard.current;
            if (keys != null)
            {
                for (int i = 0; i < hud.WeaponCount; i++)
                    if (keys[Key.Digit1 + i].wasPressedThisFrame) Select(i);
                if (keys.rKey.wasPressedThisFrame) Reload();
                if (keys.hKey.wasPressedThisFrame) hud.SetHealth(health = health > 0f ? health - 12f : 100f, 100f);
                if (keys.bKey.wasPressedThisFrame) hud.SetBaseHealth(baseHealth = baseHealth > 0f ? baseHealth - 6f : 100f, 100f);
                if (keys.fKey.wasPressedThisFrame) hud.SetFeed(feed += 50);
                if (keys.gKey.wasPressedThisFrame) UnlockNext();
            }
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) Fire();
        }

        public void Select(int index)
        {
            if (hud.SelectWeapon(index)) ShowAmmo();
        }

        public void Fire()
        {
            int i = hud.SelectedWeapon;
            if (i < 0 || ammo[i].magazine <= 0) return;
            ammo[i].magazine--;
            hud.PlayFire();
            ShowAmmo();
        }

        public void Reload()
        {
            int i = hud.SelectedWeapon;
            if (i < 0) return;
            int take = Mathf.Min(ammo[i].size - ammo[i].magazine, ammo[i].reserve);
            ammo[i].magazine += take;
            ammo[i].reserve -= take;
            ShowAmmo();
        }

        public void UnlockNext()
        {
            for (int i = 0; i < hud.WeaponCount; i++)
            {
                if (hud.IsWeaponOwned(i)) continue;
                hud.SetWeaponOwned(i, true);
                return;
            }
        }

        private void ShowWave()
        {
            hud.SetWave(wave);
            hud.SetBossProgress(((wave - 1) % 10 + 1) / 10f); // 10웨이브마다 보스라고 가정
        }

        private void ShowAmmo()
        {
            Ammo a = ammo[hud.SelectedWeapon];
            hud.SetAmmo(a.magazine, a.size, a.reserve);
        }
    }
}
