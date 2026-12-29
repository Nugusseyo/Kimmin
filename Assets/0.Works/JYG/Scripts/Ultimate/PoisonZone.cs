using System.Collections.Generic;
using JCJ;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 맵 바닥에 깔리는 독 안개. 깔려 있는 동안 맵의 모든 적을 한 번씩 중독시킨다.
    /// 그사이 새로 나타난 적도 중독되고, 쉴드가 있어도 체력이 바로 깎인다. 안개가 덮는 범위는 프리팹에서 맵의 바닥에 맞춘다.
    /// </summary>
    public class PoisonZone : MonoBehaviour
    {
        private static readonly int OriginProperty = Shader.PropertyToID("_Origin");
        private static readonly int RadiusProperty = Shader.PropertyToID("_Radius");
        private static readonly int DensityProperty = Shader.PropertyToID("_Density");

        [SerializeField] private PoisonEffect poisonPrefab;

        [Header("안개")]
        [Tooltip("바닥을 덮는 안개. 이것이 덮는 범위가 곧 독 영역이 보이는 범위다")]
        [SerializeField] private Renderer mist;
        [Tooltip("솟았다가 금방 사라지는 작은 구름")]
        [SerializeField] private ParticleSystem puffs;
        [Tooltip("안개가 퍼져 나가는 물결을 따라 맵 전체에서 솟는 구름의 수. 게이지를 적게 쓰면 줄어든다")]
        [SerializeField, Min(0)] private int puffCount = 90;
        [Tooltip("안개에서 튀는 방울")]
        [SerializeField] private ParticleSystem bubbles;
        [Tooltip("맵 끝까지 퍼지는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float spreadTime = 0.8f;
        [Tooltip("걷히는 데 걸리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float fadeTime = 1f;
        [Tooltip("게이지를 가장 적게 썼을 때의 진하기. 다 썼을 때가 1이다")]
        [SerializeField, Range(0f, 1f)] private float minDensity = 0.5f;

        private readonly List<Vector3> _puffPoints = new();
        private PoisonZoneDataSO _data;
        private UltimatePerks _perks;
        private float _power;
        private Vector3 _origin;
        private float _spreadDistance;
        private float _elapsed;
        private bool _isFading;
        private EnemySpawner _spawner;
        private MaterialPropertyBlock _properties;

        private float Density => Mathf.Lerp(minDensity, 1f, _power);

        /// <param name="perks">무기를 강화해서 붙은 효과</param>
        /// <param name="power">소모한 게이지의 비율(0~1). 독의 피해에 곱한다</param>
        /// <param name="origin">안개가 퍼지기 시작하는 곳</param>
        public void Init(PoisonZoneDataSO data, UltimatePerks perks, float power, Vector3 origin)
        {
            _data = data;
            _perks = perks;
            _power = power;
            _origin = new Vector3(origin.x, mist.bounds.center.y, origin.z);
            _spreadDistance = GetFarthestDistance(mist.bounds);
            _spawner = FindAnyObjectByType<EnemySpawner>();
            _properties = new MaterialPropertyBlock();
            _properties.SetVector(OriginProperty, _origin);

            ScatterPuffPoints(mist.bounds);
            UpdateMist();
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            UpdateMist();
            if (_isFading) return;

            PoisonAll();
            if (_elapsed >= _data.ZoneDuration) Fade();
        }

        private void PoisonAll()
        {
            if (_spawner == null) return;

            // 뒤 웨이브의 적은 체력이 많으므로, 모자란 피해를 채워 주는 최솟값도 함께 커진다.
            float minDamage = _data.MinDamage * _spawner.Difficulty.Health * _data.GetStretch(_perks);
            float duration = _data.GetDuration(_perks);
            foreach (Enemy enemy in _spawner.ActiveEnemies)
            {
                // 나타나는 중인 적은 아직 맞지 않는다. 보스는 이때 하늘에서 떨어지고 있다.
                if (!enemy.IsAlive || enemy.State == EnemyState.Spawning) continue;

                float damage = Mathf.Max(enemy.Health.Max * _data.GetPercent(_perks, enemy.Data.IsBoss) * 0.01f, minDamage) * _power;
                PoisonEffect.ApplyOnce(poisonPrefab, enemy, this, damage / duration, duration, ShieldRule.Ignore);
            }
        }

        private void Fade()
        {
            _isFading = true;
            puffs.Stop();
            bubbles.Stop();
            Destroy(gameObject, Mathf.Max(fadeTime, puffs.main.startLifetime.constantMax, bubbles.main.startLifetime.constantMax));
        }

        private void UpdateMist()
        {
            // 처음에 빠르게 퍼지고 끝으로 갈수록 느려진다.
            float rest = 1f - Mathf.Clamp01(_elapsed / spreadTime);
            float radius = (1f - rest * rest) * _spreadDistance;
            float fade = 1f - Mathf.Clamp01((_elapsed - _data.ZoneDuration) / fadeTime);

            _properties.SetFloat(RadiusProperty, radius);
            _properties.SetFloat(DensityProperty, Density * fade);
            mist.SetPropertyBlock(_properties);

            EmitPuffs(radius);
        }

        // 안개가 퍼지면서 가까운 곳부터 차례로 솟도록, 먼 곳을 앞에 두고 뒤에서부터 꺼내 쓴다.
        private void ScatterPuffPoints(Bounds area)
        {
            int count = Mathf.RoundToInt(puffCount * Density);
            for (int i = 0; i < count; i++)
            {
                // 먼 곳의 구름은 화면에서 서로 겹쳐 보이므로, 가까운 곳일수록 촘촘하게 흩뿌린다.
                var point = new Vector3(Random.Range(area.min.x, area.max.x), area.center.y, Random.Range(area.min.z, area.max.z));
                _puffPoints.Add(Vector3.Lerp(_origin, point, Random.Range(0.1f, 1f)));
            }

            _puffPoints.Sort((a, b) => (b - _origin).sqrMagnitude.CompareTo((a - _origin).sqrMagnitude));
        }

        /// <summary>안개가 새로 덮은 곳에 구름을 띄운다.</summary>
        private void EmitPuffs(float radius)
        {
            for (int i = _puffPoints.Count - 1; i >= 0; i--)
            {
                if (Vector3.Distance(_puffPoints[i], _origin) > radius) return;

                puffs.Emit(new ParticleSystem.EmitParams { position = _puffPoints[i] }, 1);
                _puffPoints.RemoveAt(i);
            }
        }

        private float GetFarthestDistance(Bounds area)
        {
            float x = Mathf.Max(_origin.x - area.min.x, area.max.x - _origin.x);
            float z = Mathf.Max(_origin.z - area.min.z, area.max.z - _origin.z);
            return new Vector2(x, z).magnitude;
        }
    }
}
