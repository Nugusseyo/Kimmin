using JCJ;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace JJM.UI
{
    public sealed class SceneMusic : MonoBehaviour
    {
        public AudioMixerGroup output;
        public AudioClip menu, field, boss, gameOver;
        [Range(0,1)] public float gameOverLevel = .2f;
        [Min(0)] public float gameOverDelay = 2.45f;
        float defeatDelayLeft;
        [Range(0,1)] public float menuLevel = .15f, fieldLevel = .13f, bossLevel = .24f;
        [Min(.1f)] public float fadeOut = 3f, fadeIn = 1.4f;

        SurvivalDirector director;
        AudioSource player;
        AudioClip target;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            SceneManager.sceneLoaded -= Connect;
            SceneManager.sceneLoaded += Connect;
        }

        static void Connect(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Title" && scene.name != "Game") return;
            var prefab = Resources.Load<SceneMusic>("JJMSceneMusic");
            if (!prefab) return;
            var music = Instantiate(prefab);
            SceneManager.MoveGameObjectToScene(music.gameObject, scene);
            if (scene.name == "Game")
            {
                foreach (var root in scene.GetRootGameObjects())
                {
                    music.director = root.GetComponentInChildren<SurvivalDirector>(true);
                    if (music.director) break;
                }
            }
            music.Initialize(scene.name == "Title");
        }

        void Initialize(bool title)
        {
            player = gameObject.AddComponent<AudioSource>();
            player.playOnAwake = false;
            player.loop = true;
            player.spatialBlend = 0;
            player.priority = 32;
            player.outputAudioMixerGroup = output;
            player.volume = 0;
            target = title ? menu : field;
            if (director)
            {
                director.RestStarted += OnRest;
                director.BossSpawned += OnBoss;
                director.Failed += OnFailed;
            }
            Advance(0);
        }

        void OnDestroy()
        {
            if (!director) return;
            director.RestStarted -= OnRest;
            director.BossSpawned -= OnBoss;
            director.Failed -= OnFailed;
        }

        void OnRest()
        {
            // Wave rest starts only once the last enemy is gone.
            if (director.IsBossRest) target = field;
            else if (director.IsBossWavePending) target = boss;
        }

        void OnBoss(Enemy enemy) => target = boss;
        void OnFailed()
        {
            // Leave room for the player falling and the delayed defeat cue.
            target = gameOver;
            defeatDelayLeft = gameOverDelay;
        }
        void Update() => Advance(Time.unscaledDeltaTime);

        float Level(AudioClip clip)
        {
            if (clip == gameOver) return gameOverLevel;
            if (clip == menu) return menuLevel;
            return clip == boss ? bossLevel : fieldLevel;
        }

        void Advance(float dt)
        {
            if (!player) return;
            bool defeated = target && target == gameOver;
            if (defeated) defeatDelayLeft -= dt;
            if (player.clip != target)
            {
                if (player.clip && player.volume > 0)
                {
                    player.volume = Mathf.MoveTowards(player.volume, 0, dt * Level(player.clip) / (defeated ? .65f : fadeOut));
                    if (player.volume > 0) return;
                }
                if (defeated && defeatDelayLeft > 0) return;
                player.Stop();
                player.clip = target;
                if (target) player.Play();
                return;
            }
            if (!target) return;
            float level = Level(target);
            player.volume = Mathf.MoveTowards(player.volume, level, dt * level / (defeated ? .35f : fadeIn));
        }
    }
}
