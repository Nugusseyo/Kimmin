using System.Collections.Generic;
using UnityEngine;

namespace JCJ
{
    /// <summary>
    /// 피격, 기절, 예고, 분노 색을 외형 위에 덧입힌다. 앞에 적은 것이 우선한다.
    /// 머티리얼을 복제하지 않도록 PropertyBlock만 쓴다.
    /// </summary>
    internal sealed class EnemyTint
    {
        private const float FlashDuration = 0.08f;
        // 연사로 맞아도 번쩍임 사이에 원래 색이 보이게 하는 최소 간격.
        private const float FlashInterval = 0.2f;
        private const float FlashAmount = 0.8f;
        private const float StunAmount = 0.4f;
        private const float EnrageAmount = 0.25f;
        private const float TelegraphMin = 0.1f;
        private const float TelegraphMax = 0.5f;

        private static readonly Color FlashColor = new Color(1.5f, 1.5f, 1.5f);
        private static readonly Color StunColor = new Color(0.3f, 0.6f, 1f);
        private static readonly Color EnrageColor = new Color(1f, 0.1f, 0.05f);
        // JCJ/Toon 셰이더는 음영과 무늬를 남긴 채 _Overlay를 덧칠한다. 다른 셰이더는 기본색을 섞는다.
        private static readonly int Overlay = Shader.PropertyToID("_Overlay");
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
        private bool tinted;

        internal bool Stunned { get; set; }
        internal bool Enraged { get; set; }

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
            Stunned = Enraged = false;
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
            if (flashTimer > 0f) Apply(FlashColor, FlashAmount * flashTimer / FlashDuration);
            else if (Stunned) Apply(StunColor, StunAmount);
            else if (telegraphDuration > 0f) Apply(telegraphColor, TelegraphAmount());
            else if (Enraged) Apply(EnrageColor, EnrageAmount);
            else Clear();
        }

        // 맞는 순간이 가까워질수록 빨리 깜빡인다(초당 1.5번에서 7.5번까지).
        private float TelegraphAmount()
        {
            var progress = Mathf.Clamp01(telegraphTime / telegraphDuration);
            var cycles = telegraphDuration * progress * (1.5f + 3f * progress);
            return Mathf.Lerp(TelegraphMin, TelegraphMax, 0.5f - 0.5f * Mathf.Cos(cycles * 2f * Mathf.PI));
        }

        private void Apply(Color color, float amount)
        {
            tinted = true;
            foreach (var slot in slots)
            {
                if (!slot.Renderer) continue;
                block.Clear();
                if (slot.Base is { } original) block.SetColor(BaseColor, Color.Lerp(original, color, amount));
                else block.SetColor(Overlay, new Color(color.r, color.g, color.b, amount));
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
