using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>총구에서 맞은 곳까지 이어지는 선. 잠깐 보였다가 가늘어지며 사라진다.</summary>
    [RequireComponent(typeof(LineRenderer))]
    public class Tracer : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float duration = 0.08f;

        private LineRenderer _line;
        private float _startWidth;
        private float _elapsed;

        public void Init(Vector3 start, Vector3 end)
        {
            _line = GetComponent<LineRenderer>();
            _line.SetPosition(0, start);
            _line.SetPosition(1, end);
            _startWidth = _line.widthMultiplier;
            Destroy(gameObject, duration);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            _line.widthMultiplier = _startWidth * Mathf.Clamp01(1f - _elapsed / duration);
        }
    }
}
