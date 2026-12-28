using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>무기 회전판. 무기마다 말이 하나씩 있고, 순서가 바뀌면 새 자리로 돌아간다.</summary>
    public class WeaponWheel : MonoBehaviour
    {
        [Serializable]
        public class Place
        {
            public Vector2 position;
            public float size = 80f;
            public Sprite card;
            public Color headTint = Color.white;
        }

        [Serializable]
        public class Piece
        {
            public RectTransform root;
            public Image card;
            public Image head;
        }

        private struct Pose
        {
            public Vector2 position;
            public float scale;
            public Color tint;
        }

        [SerializeField, Tooltip("든 무기, 바꿔 들 무기, 그다음부터 대기 순서")] private Place[] places;
        [SerializeField, Tooltip("무기 번호 순서")] private Piece[] pieces;
        [SerializeField, Tooltip("판과 함께 도는 점선")] private RectTransform ring;
        [SerializeField, Min(0.01f)] private float turnTime = 0.38f;
        [SerializeField, Tooltip("옮겨 갈 때 옆으로 휘는 정도. 0이면 곧게 간다")] private float bulge = 0.35f;
        [SerializeField, Tooltip("한 번 바뀔 때 점선이 도는 각도")] private float ringTurn = 72f;

        private int[] order; // 자리 → 무기 번호
        private Pose[] from;
        private Tween turn;
        private float ringFrom, ringAngle;
        private bool dressed;

        public RectTransform HeadOf(int weapon) => pieces[weapon].head.rectTransform;

        /// <summary>순서대로 자리에 놓는다. 자리마다 다른 무기가 하나씩 있어야 하고, 자리에 들지 못한 무기는 차례가 올 때까지 숨긴다.</summary>
        public bool Show(IReadOnlyList<int> next)
        {
            if (!IsValid(next))
            {
                Debug.LogWarning($"[WeaponWheel] 무기가 {places.Length}개 이상, 겹치지 않게 들어 있어야 한다: {(next == null ? "null" : string.Join(", ", next))}", this);
                return false;
            }

            bool first = order == null;
            if (first)
            {
                order = new int[places.Length];
                from = new Pose[places.Length];
            }
            else if (IsSame(next)) return true;

            if (!first && !dressed) Dress(); // 연타로 회전이 끊겨도 카드는 따라가게 한다
            for (int i = 0; i < order.Length; i++) order[i] = next[i];
            for (int weapon = 0; weapon < pieces.Length; weapon++) ShowPiece(pieces[weapon].root, Array.IndexOf(order, weapon) >= 0);
            turn?.Kill();
            if (first)
            {
                Dress();
                Pull(1f);
                return true;
            }

            for (int i = 0; i < order.Length; i++)
            {
                Piece piece = pieces[order[i]];
                from[i] = new Pose { position = piece.root.anchoredPosition, scale = piece.root.localScale.x, tint = piece.head.color };
            }
            ringFrom = ringAngle;
            dressed = false;
            turn = DOVirtual.Float(0f, 1f, turnTime, Pull).SetEase(Ease.InOutCubic).SetLink(gameObject);
            return true;
        }

        // 숨어 있던 말은 마지막 자리에서 커지며 나온다
        private void ShowPiece(RectTransform root, bool visible)
        {
            if (root.gameObject.activeSelf == visible) return;
            root.gameObject.SetActive(visible);
            if (!visible) return;
            root.anchoredPosition = places[^1].position;
            root.localScale = Vector3.zero;
        }

        private void Pull(float t)
        {
            if (!dressed && t >= 0.5f) Dress(); // 겹쳐 지나가는 순간에 카드와 앞뒤를 바꾼다
            float side = Mathf.Sin(t * Mathf.PI) * bulge;
            for (int i = 0; i < order.Length; i++)
            {
                Piece piece = pieces[order[i]];
                Place to = places[i];
                Vector2 way = to.position - from[i].position;
                piece.root.anchoredPosition = from[i].position + way * t + new Vector2(way.y, -way.x) * side;
                piece.root.localScale = Vector3.one * Mathf.Lerp(from[i].scale, to.size / piece.root.rect.width, t);
                piece.head.color = Color.Lerp(from[i].tint, to.headTint, t);
            }
            ringAngle = ringFrom + ringTurn * t;
            ring.localEulerAngles = new Vector3(0f, 0f, ringAngle);
        }

        private void Dress()
        {
            dressed = true;
            for (int i = order.Length - 1; i >= 0; i--) // 든 무기가 맨 앞에 온다
            {
                Piece piece = pieces[order[i]];
                piece.card.sprite = places[i].card;
                piece.root.SetAsLastSibling();
            }
        }

        private bool IsSame(IReadOnlyList<int> next)
        {
            for (int i = 0; i < order.Length; i++)
                if (order[i] != next[i]) return false;
            return true;
        }

        private bool IsValid(IReadOnlyList<int> next)
        {
            if (next == null || next.Count < places.Length) return false;
            for (int i = 0; i < next.Count; i++)
            {
                if (next[i] < 0 || next[i] >= pieces.Length) return false;
                for (int k = 0; k < i; k++)
                    if (next[k] == next[i]) return false;
            }
            return true;
        }
    }
}
