using System;
using Kimmin.Settings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Kimmin.UI
{
    /// <summary>
    /// 전투 로직이 붙기 전까지 HUD를 눌러 보는 용도. 실제 게임 연결 후 이 컴포넌트는 지운다.
    /// 발사와 무기 교체는 세팅의 키 설정을 따른다. H 플레이어 피격, B 바리케이드 피격, G 골드 획득.
    /// 플레이어나 바리케이드 체력이 0이 되면 게임 오버 화면이 뜬다
    /// </summary>
    public class CombatHudDemo : MonoBehaviour
    {
        [Serializable]
        public struct Ammo
        {
            public int left;
            public int max;
        }

        [SerializeField] private CombatHud hud;
        [SerializeField] private GameOverScreen gameOver;
        [SerializeField, Tooltip("무기 번호 순서")] private Ammo[] ammo;
        [SerializeField, Tooltip("든 무기, 바꿔 들 무기, 대기 순서")] private int[] order = { 0, 1, 2, 3, 4 };

        private float health = 84f, baseHealth = 74f, timeLeft = 42f, playTime;
        private int gold = 1240, wave = 7, kills = 214;

        private void Start()
        {
            hud.SetHealth(health, 100f);
            hud.SetBaseHealth(baseHealth, 100f);
            ShowWave();
            hud.SetGold(gold);
            ShowWeapons();
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return; // 세팅 화면이 열려 있다

            playTime += Time.deltaTime;
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f)
            {
                timeLeft = 42f;
                wave++;
                ShowWave();
            }
            hud.SetTimeLeft(timeLeft);

            if (GameKeys.Swap.WasPressed) Swap();
            // 톱니 같은 버튼을 누를 때는 쏘지 않는다
            if (GameKeys.Fire.WasPressed && !EventSystem.current.IsPointerOverGameObject()) Fire();

            Keyboard keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.hKey.wasPressedThisFrame) hud.SetHealth(health -= 12f, 100f);
                if (keys.bKey.wasPressedThisFrame) hud.SetBaseHealth(baseHealth -= 6f, 100f);
                if (keys.gKey.wasPressedThisFrame) hud.SetGold(gold += 50);
            }
            if (health <= 0f || baseHealth <= 0f) gameOver.Show(new RunResult(wave, playTime, kills, gold));
        }

        public void Swap()
        {
            (order[0], order[1]) = (order[1], order[0]);
            ShowWeapons();
        }

        /// <summary>다 쓴 무기는 탄약을 채워 맨 뒤로 보내고 첫 번째 대기 무기를 든다.</summary>
        public void Fire()
        {
            int weapon = order[0];
            hud.PlayFire();
            kills++;
            if (--ammo[weapon].left > 0)
            {
                ShowAmmo();
                return;
            }
            ammo[weapon].left = ammo[weapon].max;
            order[0] = order[2];
            for (int i = 2; i < order.Length - 1; i++) order[i] = order[i + 1];
            order[^1] = weapon;
            ShowWeapons();
        }

        private void ShowWave()
        {
            hud.SetWave(wave);
            hud.SetBossProgress(((wave - 1) % 10 + 1) / 10f); // 10웨이브마다 보스라고 가정
        }

        private void ShowWeapons()
        {
            hud.SetWeapons(order);
            ShowAmmo();
        }

        private void ShowAmmo()
        {
            Ammo main = ammo[order[0]];
            hud.SetAmmo(main.left, main.max, ammo[order[1]].left);
        }
    }
}
