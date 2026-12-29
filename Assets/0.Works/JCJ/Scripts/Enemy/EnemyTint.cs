using System.Collections.Generic;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 몸에는 피격, 기절, 예고, 분노 색을 옅게 덧입히고(앞에 적은 것이 우선), 외곽선으로는 정예와 예고를 알린다.
    /// 둘을 나눠 그려 맞거나 기절한 중에도 정예와 예고를 알아볼 수 있다.
    /// 머티리얼을 복제하지 않도록 PropertyBlock만 쓴다.
    /// </summary>
    internal sealed class EnemyTint
    {
        private const float FlashDuration = 0.08f;
        // 연사로 맞아도 번쩍임 사이에 원래 색이 보이게 하는 최소 간격.
        private const float FlashInterval = 0.2f;
        private const float FlashAmount = 0.8f;
        private const float StunAmount = 0.4f;
        private const float EnrageAmount = 0.55f;
        private const float TelegraphAmount = 0.35f;
        private const float ElitePulseSpeed = 1.2f;

        private static readonly Color FlashColor = new Color(1.5f, 1.5f, 1.5f);
        private static readonly Color StunColor = new Color(0.3f, 0.6f, 1f, StunAmount);
        private static readonly Color EnrageColor = new Color(1f, 0.1f, 0.05f, EnrageAmount);
        private static readonly Color EliteColor = new Color(1f, 0.74f, 0.08f);
        private static readonly Color RallyColor = new Color(1f, 0.22f, 0.12f);
        // JCJ/Toon 셰이더는 음영과 무늬를 남긴 채 _Overlay를 덧칠한다. 다른 셰이더는 기본색을 섞는다.
        private static readonly int Overlay = Shader.PropertyToID("_Overlay");
        private static readonly int Edge = Shader.PropertyToID("_Edge");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private readonly struct Slot
        {
            public readonly Renderer Renderer;
            public readonly int Index;
            public readonly Color? Base;

            public Slot(Renderer renderer, int index, Color? baseColor)
            {
                Renderer = renderer;
                Index = index;
                Base = baseColor;
            }
        }

        private readonly List<Slot> slots = new List<Slot>();
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private Color telegraphColor;
        private float telegraphDuration;
        private float telegraphTime;
        private float flashTimer;
        private float eliteTime;
        private bool tinted;

        internal bool Stunned { get; set; }
        internal bool Enraged { get; set; }
        internal bool Elite { get; set; }
        internal bool Rallied { get; set; }

        /// <param name="ignored">물들이지 않을 부분(기절 별 등)</param>
        internal EnemyTint(Transform visual, GameObject ignored)
        {
            foreach (var target in visual.GetComponentsInChildren<Renderer>(true))
            {
                if (ignored && target.transform.IsChildOf(ignored.transform)) continue;
                var materials = target.sharedMaterials;
                for (var i = 0; i < materials.Length; i++)
                {
                    if (!materials[i]) continue;
                    if (materials[i].HasProperty(Overlay)) slots.Add(new Slot(target, i, null));
                    else if (materials[i].HasProperty(BaseColor))
                        slots.Add(new Slot(target, i, materials[i].GetColor(BaseColor)));
                }
            }
        }

        internal void Reset()
        {
            flashTimer = -FlashInterval;
            Stunned = Enraged = Elite = Rallied = false;
            EndTelegraph();
            Clear();
        }

        internal void Flash()
        {
            if (flashTimer <= FlashDuration - FlashInterval) flashTimer = FlashDuration;
        }

        internal void BeginTelegraph(float duration, Color color)
        {
            telegraphColor = color;
            telegraphDuration = duration;
            telegraphTime = 0f;
        }

        internal void EndTelegraph() => telegraphDuration = 0f;

        internal void Tick(float deltaTime)
        {
            flashTimer -= deltaTime;
            telegraphTime += deltaTime;
            eliteTime += deltaTime;
            var blink = telegraphDuration > 0f ? Blink() : 0f;
            var body = BodyColor(blink);
            var edge = EdgeColor(blink);
            if (body.a > 0f || edge.a > 0f) Apply(body, edge);
            else Clear();
        }

        private Color BodyColor(float blink)
        {
            if (flashTimer > 0f) return Fade(FlashColor, FlashAmount * flashTimer / FlashDuration);
            if (Stunned) return StunColor;
            var calm = Enraged ? EnrageColor : Fade(telegraphColor, 0f);
            return Color.Lerp(calm, Fade(telegraphColor, TelegraphAmount), blink);
        }

        private Color EdgeColor(float blink)
        {
            if (Elite)
            {
                var gold = Fade(EliteColor, 0.85f + 0.15f * Mathf.Sin(eliteTime * ElitePulseSpeed * 2f * Mathf.PI));
                return Color.Lerp(gold, Fade(telegraphColor, 1f), blink);
            }
            if (!Rallied) return Fade(telegraphColor, blink);
            return Color.Lerp(Fade(RallyColor, 0.9f), Fade(telegraphColor, 1f), blink);
        }

        // 맞는 순간이 가까워질수록 빨리 깜빡이고(초당 1.5번에서 7.5번까지), 맞는 순간에는 가장 진하다.
        private float Blink()
        {
            var progress = Mathf.Clamp01(telegraphTime / telegraphDuration);
            var blinks = Mathf.Max(0f, Mathf.Round(telegraphDuration * 4.5f - 0.5f)) + 0.5f;
            var cycles = blinks * progress * (1f + 2f * progress) / 3f;
            return 0.5f - 0.5f * Mathf.Cos(cycles * 2f * Mathf.PI);
        }

        private static Color Fade(Color color, float amount) => new Color(color.r, color.g, color.b, amount);

        private void Apply(Color body, Color edge)
        {
            tinted = true;
            foreach (var slot in slots)
            {
                if (!slot.Renderer) continue;
                block.Clear();
                if (slot.Base is { } original) block.SetColor(BaseColor, Color.Lerp(original, body, body.a));
                else
                {
                    block.SetColor(Overlay, body);
                    block.SetColor(Edge, edge);
                }
                slot.Renderer.SetPropertyBlock(block, slot.Index);
            }
        }

        private void Clear()
        {
            if (!tinted) return;
            tinted = false;
            foreach (var slot in slots)
                if (slot.Renderer) slot.Renderer.SetPropertyBlock(null, slot.Index);
        }
    }
}
