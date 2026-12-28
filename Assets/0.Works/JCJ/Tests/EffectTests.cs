using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace JCJ.Tests
{
    /// <summary>피격 번쩍임과 효과음.</summary>
    public sealed class EffectTests : EnemyTestBase
    {
        [Test]
        public void HitFlash_ShowsOriginalColorDuringRapidFire()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/0.Works/JCJ/Prefabs/Enemy_Tank.prefab");
            var view = Track(Object.Instantiate(prefab)).GetComponent<EnemyView>();
            var renderer = view.GetComponentInChildren<SkinnedMeshRenderer>();
            view.PlaySpawn(0f);

            var tinted = 0;
            for (var frame = 0; frame < 200; frame++)
            {
                if (frame % 5 == 0) view.PlayHit();
                view.TickTint(0.01f);
                if (renderer.HasPropertyBlock()) tinted++;
            }
            Assert.That(tinted, Is.InRange(40, 100), "계속 맞아도 절반 넘게는 원래 색이 보인다");

            for (var frame = 0; frame < 10; frame++) view.TickTint(0.01f);
            Assert.IsFalse(renderer.HasPropertyBlock());
        }

        [Test]
        public void SoundCue_LimitsRateAndAvoidsRepeats()
        {
            var clips = new AudioClip[3];
            for (var i = 0; i < clips.Length; i++) clips[i] = Track(AudioClip.Create($"c{i}", 16, 1, 44100, false));
            var cue = new SoundCue { clips = clips, minInterval = 0.1f };

            Assert.IsTrue(cue.TryNext(1f, out var last, out _));
            Assert.IsFalse(cue.TryNext(1.05f, out _, out _));
            for (var i = 2; i < 30; i++)
            {
                Assert.IsTrue(cue.TryNext(i, out var clip, out _));
                Assert.AreNotSame(last, clip);
                last = clip;
            }
        }

        [Test]
        public void SoundPrefabs_AreFullyWired()
        {
            var sounds = AssetDatabase.LoadAssetAtPath<EnemySounds>("Assets/0.Works/JCJ/Prefabs/EnemySounds.prefab");
            foreach (var cue in new[] { sounds.land, sounds.footstep, sounds.bossShout, sounds.bossWarning,
                         sounds.bossEnrage, sounds.chargeStart, sounds.chargeBlast, sounds.chargeStopped, sounds.shout,
                         sounds.swing, sounds.slam, sounds.blaster, sounds.bodyHit, sounds.shieldHit,
                         sounds.weakPointHit, sounds.weakPointBreak, sounds.shotDown, sounds.kill })
            {
                Assert.IsNotEmpty(cue.clips);
                CollectionAssert.AllItemsAreNotNull(cue.clips);
            }
        }
    }
}
