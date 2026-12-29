using JYG.Weapons;
using UnityEngine;

namespace Kimmin.VFX
{
    /// <summary>
    /// 무기가 쏘는 순간마다 총구에서 파티클을 터뜨린다. 총구(FirePoint)의 자식으로 둔다.
    /// 한 번에 나오는 개수는 각 파티클의 Emission에 있는 첫 Burst를 따른다.
    /// </summary>
    public sealed class MuzzleEffect : MonoBehaviour
    {
        private Weapon _weapon;
        private ParticleSystem[] _systems;
        private int[] _counts;

        private void Awake()
        {
            _weapon = GetComponentInParent<Weapon>(true);
            _systems = GetComponentsInChildren<ParticleSystem>(true);
            _counts = new int[_systems.Length];

            for (int i = 0; i < _systems.Length; i++)
            {
                ParticleSystem.EmissionModule emission = _systems[i].emission;
                _counts[i] = emission.burstCount > 0 ? Mathf.RoundToInt(emission.GetBurst(0).count.constantMax) : 0;
                // 연사하면 앞서 나온 것이 남아 있어 다시 재생할 수 없으므로, 재생하는 대신 개수만큼 직접 내보낸다.
                emission.enabled = false;
            }
        }

        private void OnEnable()
        {
            if (_weapon != null) _weapon.Fired += HandleFired;
        }

        // 쏘자마자 다른 무기로 바꾸면 총구가 보이지 않으므로 터뜨리지 않는다.
        private void OnDisable()
        {
            if (_weapon != null) _weapon.Fired -= HandleFired;
        }

        private void HandleFired(Weapon weapon)
        {
            for (int i = 0; i < _systems.Length; i++)
                _systems[i].Emit(_counts[i]);
        }
    }
}
