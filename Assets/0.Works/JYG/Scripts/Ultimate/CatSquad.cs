using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>플레이어 곁에 모인 길고양이들. 자리와 털 무늬를 나눠 주고, 시간이 다 되면 모두 돌려보낸다.</summary>
    public class CatSquad : MonoBehaviour
    {
        private CatSquadDataSO _data;
        private HelperCat[] _cats;
        private float _endTime;

        /// <summary>곁에 머무는 고양이의 수.</summary>
        public int Count => _cats.Count(cat => cat != null);
        /// <summary>돌아갈 때까지 남은 시간(초).</summary>
        public float TimeLeft => Mathf.Max(0f, _endTime - Time.time);

        public static CatSquad Create(CatSquadDataSO data, Transform player)
        {
            var squad = new GameObject(nameof(CatSquad)).AddComponent<CatSquad>();
            squad.transform.SetParent(player, false);
            squad._data = data;
            squad._cats = new HelperCat[data.Spots.Length];
            return squad;
        }

        /// <summary>자리가 남는 만큼 count마리까지 더 부르고, 모두가 머무는 시간을 처음부터 다시 잰다.</summary>
        /// <param name="damage">한 발의 피해</param>
        public void Call(int count, float damage)
        {
            _endTime = Time.time + _data.Duration;
            List<Material> coats = GetFreeCoats();

            for (int i = 0; i < _cats.Length && count > 0; i++)
            {
                if (_cats[i] != null) continue;

                int coat = Random.Range(0, coats.Count);
                _cats[i] = Instantiate(_data.CatPrefab, transform);
                // 여러 마리가 한꺼번에 쏘지 않도록 자리마다 쏘는 때를 고르게 나눈다.
                _cats[i].Join(_data.Spots[i], coats[coat], damage, _data.FireInterval, _data.FireInterval * i / _cats.Length);
                coats.RemoveAt(coat);
                count--;
            }
        }

        private void Update()
        {
            if (Time.time < _endTime) return;

            for (int i = 0; i < _cats.Length; i++)
            {
                if (_cats[i] != null) _cats[i].Leave();
                _cats[i] = null;
            }
        }

        private List<Material> GetFreeCoats() =>
            _data.Coats.Where(coat => _cats.All(cat => cat == null || cat.Coat != coat)).ToList();
    }
}
