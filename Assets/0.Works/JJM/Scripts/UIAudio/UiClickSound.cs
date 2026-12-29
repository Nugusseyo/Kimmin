using JCJ.Integration;
using Kimmin.UI;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace JJM.UI
{
    // One shared player survives a menu closing or changing scene during a click.
    public sealed class UiClickSound : ScriptableObject
    {
        public AudioMixerGroup output;
        public AudioClip click, confirm;
        [Range(0f,1f)] public float volume = .58f;
        static UiClickSound bank;
        static AudioSource source, hoverSource;
        static float lastHover;
        static int lastFrame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            lastFrame = -1;
            lastHover = -1f;
            SceneManager.sceneLoaded -= ConnectScene;
            SceneManager.sceneLoaded += ConnectScene;
        }

        static void ConnectScene(Scene scene, LoadSceneMode mode)
        {
            foreach (var root in scene.GetRootGameObjects()) Connect(root);
        }

        public static void Connect(GameObject root)
        {
            foreach (var b in root.GetComponentsInChildren<Button>(true))
            {
                UiHoverRelay.Attach(b);
                b.onClick.RemoveListener(Click);
                b.onClick.RemoveListener(Confirm);
                if (b.name is "Buy" or "Reroll") b.onClick.AddListener(Confirm);
                else b.onClick.AddListener(Click);
            }
            // Existing custom controls use either release or press, never both.
            foreach (var control in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!control || control is Button) continue;
                if (control is SettingsExitButton or SettingsOpenButton or SettingsListItem
                    or SettingsKeyCell or SettingsRow or RankingButton or Shop.ShopHighlight or Shop.ShopItemHover)
                    UiHoverRelay.Attach(control);
                if (control is MenuButton or SettingsExitButton or SettingsOpenButton
                    or SettingsListItem or RankingButton)
                {
                    if (!control.TryGetComponent<UiClickRelay>(out _))
                        control.gameObject.AddComponent<UiClickRelay>();
                }
                else if (control is SettingsKeyCell or SettingsRow or SettingsTab or RankingTab or RankingSwatch)
                {
                    if (!control.TryGetComponent<UiPressRelay>(out _))
                        control.gameObject.AddComponent<UiPressRelay>();
                }
            }
        }

        public static void Hover()
        {
            if (!Application.isPlaying || Time.unscaledTime - lastHover < .045f) return;
            if (!bank) bank = Resources.Load<UiClickSound>("JJMUiClicks");
            if (!bank || !bank.click) return;
            if (!hoverSource)
            {
                hoverSource = CreateSource("UI Hover");
                hoverSource.pitch = 1.38f;
            }
            lastHover = Time.unscaledTime;
            hoverSource.PlayOneShot(bank.click, bank.volume * .5f);
        }

        static AudioSource CreateSource(string label)
        {
            var player = new GameObject(label).AddComponent<AudioSource>();
            DontDestroyOnLoad(player.gameObject);
            player.playOnAwake = false;
            player.spatialBlend = 0;
            player.ignoreListenerPause = true;
            player.outputAudioMixerGroup = bank.output;
            player.priority = 48;
            return player;
        }

        public static void Click() => Play(false);
        static void Confirm() => Play(true);

        static void Play(bool confirm)
        {
            if (!Application.isPlaying || lastFrame == Time.frameCount) return;
            if (!bank) bank = Resources.Load<UiClickSound>("JJMUiClicks");
            if (!bank) return;
            if (!source) source = CreateSource("UI Clicks");
            lastFrame = Time.frameCount;
            source.PlayOneShot(confirm ? bank.confirm : bank.click, bank.volume);
        }
    }
}
