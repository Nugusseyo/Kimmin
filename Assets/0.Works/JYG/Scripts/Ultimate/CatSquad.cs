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
        private HelperCat _bigCat;
        private float _endTime;

        /// <summary>시간이 다 되어 돌아갈 때 발생한다. 머물던 고양이의 비율(0~1)을 함께 넘긴다.</summary>
        public event System.Action<float> Left;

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
        /// <param name="perks">무기를 강화해서 붙은 효과. 이미 와 있는 고양이는 머무는 시간만 늘어난다</param>
        public void Call(int count, float damage, UltimatePerks perks)
        {
            _endTime = Time.time + _data.Duration + _data.DurationPerStage * perks.Stage
                + (perks.Has(UltimatePerk.LongStay) ? _data.LongStayTime : 0f);
            float interval = _data.FireInterval * (perks.Has(UltimatePerk.QuickCats) ? _data.QuickInterval : 1f);
            List<Material> coats = GetFreeCoats();

            for (int i = 0; i < _cats.Length && count > 0; i++)
            {
                if (_cats[i] != null) continue;

                int coat = Random.Range(0, coats.Count);
                _cats[i] = Instantiate(_data.CatPrefab, transform);
                // 여러 마리가 한꺼번에 쏘지 않도록 자리마다 쏘는 때를 고르게 나눈다.
                _cats[i].Join(_data.Spots[i], coats[coat], _data, damage, interval, interval * i / _cats.Length);
                if (_bigCat == null && perks.Has(UltimatePerk.BigCat))
                {
                    _bigCat = _cats[i];
                    _bigCat.Grow(_data.BigCatScale, _data.BigCatDamage);
                }
                coats.RemoveAt(coat);
                count--;
            }
        }

        /// <summary>늦어도 seconds초 뒤에는 돌아가게 한다. 이미 더 적게 남았으면 그대로 둔다.</summary>
        public void Shorten(float seconds) => _endTime = Mathf.Min(_endTime, Time.time + seconds);

        private void Update()
        {
            if (Time.time < _endTime) return;

            int count = Count;
            if (count == 0) return;

            for (int i = 0; i < _cats.Length; i++)
            {
                if (_cats[i] != null) _cats[i].Leave();
                _cats[i] = null;
            }

            _bigCat = null;
            Left?.Invoke((float)count / _cats.Length);
        }

        private List<Material> GetFreeCoats() =>
            _data.Coats.Where(coat => _cats.All(cat => cat == null || cat.Coat != coat)).ToList();
    }
}
