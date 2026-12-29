using System.Collections.Generic;
using UnityEngine;

namespace JCJ
{
    /// <summary>적이 공격하거나 쓰러질 때 가끔 한마디를 말풍선으로 띄운다. 보스의 말은 빠뜨리지 않는다.</summary>
    [DefaultExecutionOrder(1001)]
    [RequireComponent(typeof(WeakPointHud))]
    public sealed class SpeechHud : MonoBehaviour
    {
        [SerializeField] internal SpeechBubble bubblePrefab;
        [SerializeField, Min(1)] internal int maxBubbles = 3;
        [Tooltip("공격할 때 외칠 확률")]
        [SerializeField, Range(0, 1)] internal float shoutChance = 0.2f;
        [Tooltip("쓰러질 때 한마디 남길 확률")]
        [SerializeField, Range(0, 1)] internal float lastWordsChance = 0.35f;
        [Tooltip("이미 말하는 적과 화면에서 가로세로 모두 이보다 가까우면 말하지 않는다(1080p 기준 픽셀)")]
        [SerializeField] private Vector2 minGap = new Vector2(230f, 70f);

        private readonly List<SpeechBubble> bubbles = new List<SpeechBubble>();
        private PrefabPool<SpeechBubble> pool;
        private WeakPointHud hud;
        private Enemy lastSpeaker;
        private string lastLine;

        internal IReadOnlyList<SpeechBubble> Bubbles => bubbles;

        private void Awake()
        {
            hud = GetComponent<WeakPointHud>();
            pool = new PrefabPool<SpeechBubble>(hud.worldLayer, maxBubbles);
        }

        private void OnEnable()
        {
            EnemyEvents.Attacked += OnAttacked;
            EnemyEvents.Killed += OnKilled;
        }

        private void OnDisable()
        {
            EnemyEvents.Attacked -= OnAttacked;
            EnemyEvents.Killed -= OnKilled;
            Clear();
        }

        private void OnDestroy() => pool.Dispose();

        private void OnAttacked(EnemyAttackInfo info)
        {
            var speaker = info.Enemy;
            if (IsSpeaking(speaker)) return;
            var isBoss = speaker.Data.IsBoss;
            if (!isBoss && (speaker == lastSpeaker || Random.value >= shoutChance)) return;
            if (!TryAdd(speaker.Data.Shouts, speaker.HeadPosition, isBoss, out var bubble, out _)) return;
            lastSpeaker = speaker;
            bubble.Shout(speaker, lastLine);
            ChooseSide(bubble);
        }

        private void OnKilled(EnemyKilledInfo info)
        {
            var isBoss = info.Data.IsBoss;
            if (!isBoss && Random.value >= lastWordsChance) return;
            if (!TryAdd(info.Data.LastWords, info.HeadPosition, isBoss, out var bubble, out var line)) return;
            bubble.SayLastWords(info, lastLine);
            ChooseSide(bubble);
            EnemyEvents.RaiseLastWordsSaid(new LastWordsInfo(info.Data, line, info.HeadPosition));
        }

        private void LateUpdate() => Tick(Time.deltaTime);

        internal void Tick(float deltaTime)
        {
            if (hud.IsBattleOver) Clear();
            var view = hud.ViewCamera;
            if (!view) return;
            for (var i = bubbles.Count - 1; i >= 0; i--)
            {
                // 약점 마커와 체력바, 데미지 숫자가 말풍선에 가려지지 않게 맨 뒤에 그린다.
                if (bubbles[i].transform.GetSiblingIndex() >= bubbles.Count) bubbles[i].transform.SetAsFirstSibling();
                if (!bubbles[i].Tick(view, hud.AimPoint, deltaTime)) RemoveAt(i);
            }
        }

        // 적은 대개 화면 왼쪽의 손에 무기를 들고 있어 오른쪽에 띄운다. 그 자리가 막혔을 때만 왼쪽으로 옮긴다.
        private void ChooseSide(SpeechBubble bubble)
        {
            var view = hud.ViewCamera;
            if (!view || !bubble.CanTurn) return;
            bubble.Direction = Cost(bubble, view, 1f) <= Cost(bubble, view, -1f) ? 1f : -1f;
        }

        private float Cost(SpeechBubble bubble, Camera view, float direction)
        {
            var area = bubble.AreaAt(view, direction);
            var cost = 0f;
            foreach (var other in bubbles)
                if (other != bubble && other.AreaAt(view, other.Direction).Overlaps(area)) cost += 2f;
            if (area.Contains(hud.AimPoint)) cost += 1f;
            // 화면 끝에 밀려 머리 위를 덮는 쪽도 피한다.
            if (area.xMin <= 0f || area.xMax >= view.pixelWidth) cost += 1f;
            return cost;
        }

        /// <param name="mustShow">자리가 없으면 가장 오래된 말을 치우고라도 보여준다</param>
        private bool TryAdd(string[] lines, Vector3 position, bool mustShow, out SpeechBubble bubble, out int index)
        {
            bubble = null;
            index = -1;
            if (lines.Length == 0) return false;
            if (!mustShow && (bubbles.Count >= maxBubbles || IsCrowded(position))) return false;
            if (bubbles.Count >= maxBubbles) RemoveAt(0);

            index = Random.Range(0, lines.Length);
            if (lines[index] == lastLine) index = (index + 1) % lines.Length;
            lastLine = lines[index];

            bubble = pool.Get(bubblePrefab, Vector3.zero, Quaternion.identity);
            bubbles.Add(bubble);
            return true;
        }

        private bool IsSpeaking(Enemy enemy)
        {
            foreach (var bubble in bubbles)
                if (bubble.Speaker == enemy) return true;
            return false;
        }

        private bool IsCrowded(Vector3 position)
        {
            // 앞뒤로 멀리 떨어진 적도 화면에서는 겹칠 수 있다.
            var view = hud.ViewCamera;
            if (!view) return false;
            var gap = minGap * HudScale.Follow(view);
            var screen = view.WorldToScreenPoint(position);
            foreach (var bubble in bubbles)
            {
                var offset = view.WorldToScreenPoint(bubble.Position) - screen;
                if (Mathf.Abs(offset.x) < gap.x && Mathf.Abs(offset.y) < gap.y) return true;
            }
            return false;
        }

        private void RemoveAt(int index)
        {
            var bubble = bubbles[index];
            bubbles.RemoveAt(index);
            pool.Release(bubble);
        }

        private void Clear()
        {
            bubbles.Clear();
            pool.ReleaseAll();
            lastSpeaker = null;
        }
    }
}
