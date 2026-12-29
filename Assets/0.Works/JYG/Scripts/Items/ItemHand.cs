using JYG.Weapons;
using UnityEngine;

namespace JYG.Items
{
    /// <summary>던질 아이템을 든 손. 무기를 내려놓은 동안 무기 자리에 나타나고, 던지면 빈손을 앞으로 휘두른다.</summary>
    public class ItemHand : MonoBehaviour, IHandheld
    {
        [Tooltip("오른손이 아이템을 잡을 곳. 손끝이 이 위치에 닿고, 손은 앞(파란 축)을 향한다")]
        [SerializeField] private Transform rightGrip;
        [Tooltip("아이템을 들 때 캐릭터가 서는 위치를 옮기는 양 (오른쪽, 앞)")]
        [SerializeField] private Vector2 standOffset;

        [Header("움직임 (무기 자리 기준)")]
        [Tooltip("던지기를 기다리는 위치")]
        [SerializeField] private Vector3 readyPosition = new(0f, 0.12f, -0.15f);
        [Tooltip("꺼내기 시작하는 위치")]
        [SerializeField] private Vector3 drawPosition = new(0f, -0.35f, -0.1f);
        [Tooltip("던지면서 손을 뻗는 위치")]
        [SerializeField] private Vector3 swingPosition = new(0f, -0.1f, 0.4f);
        [Tooltip("움직이는 빠르기. 클수록 빠르다")]
        [SerializeField, Min(0f)] private float moveSpeed = 18f;

        private GameObject _model;

        public Transform RightGrip => rightGrip;
        public Transform LeftGrip => null;
        public Vector2 StandOffset => standOffset;
        /// <summary>아이템이 손에서 떠나는 위치.</summary>
        public Vector3 ItemPosition => transform.position;

        /// <summary>아이템을 꺼내 든다. 다른 것을 들고 있었으면 바꿔 든다.</summary>
        public void Show(GameObject modelPrefab)
        {
            RemoveModel();
            _model = Instantiate(modelPrefab, transform);
            transform.localPosition = drawPosition;
            gameObject.SetActive(true);
        }

        /// <summary>아이템을 놓고 빈손을 휘두른다.</summary>
        public void Release()
        {
            RemoveModel();
        }

        public void Hide()
        {
            RemoveModel();
            gameObject.SetActive(false);
        }

        private void Update()
        {
            Vector3 target = _model != null ? readyPosition : swingPosition;
            transform.localPosition = Vector3.Lerp(transform.localPosition, target, 1f - Mathf.Exp(-moveSpeed * Time.deltaTime));
        }

        private void RemoveModel()
        {
            if (_model != null) Destroy(_model);
            _model = null;
        }
    }
}
