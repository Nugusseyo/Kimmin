using DG.Tweening;
using JYG.Items;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 플레이어가 죽으면 캐릭터를 쓰러뜨리고 총을 떨어뜨린다. 쓰러지는 모습은 Animation에 넣은 클립이 정한다.
    /// 죽는 순간의 자세에서 이어지도록 처음에는 그 자세와 클립을 섞는다.
    /// </summary>
    // 죽는 순간의 자세를 이어받아야 하므로 CharacterWeaponIK보다 늦게, 살이 따라오게 JellyMesh보다 먼저 실행한다.
    [DefaultExecutionOrder(50)]
    [RequireComponent(typeof(Animation), typeof(CharacterWeaponIK), typeof(JellyRecoil))]
    public class PlayerFall : MonoBehaviour
    {
        [SerializeField] private PlayerHealth health;
        [SerializeField] private Transform weaponHolder;
        [Tooltip("죽는 순간의 자세에서 클립으로 넘어가는 시간(초)")]
        [SerializeField, Min(0.01f)] private float blendTime = 0.16f;
        [Tooltip("어디를 조준하다 죽든 같은 쪽으로 쓰러지도록 몸을 앞으로 돌리는 시간(초)")]
        [SerializeField, Min(0.01f)] private float turnTime = 0.6f;

        [Header("떨어뜨리는 총")]
        [Tooltip("총이 떨어지는 자리. 캐릭터의 발밑이 기준이고 높이는 총 크기에 맞춘다")]
        [SerializeField] private Vector2 dropPosition = new(-0.5f, 0.75f);
        [SerializeField] private Vector3 dropAngles = new(0f, -60f, 88f);
        [SerializeField, Min(0.01f)] private float dropTime = 0.5f;

        private Animation _animation;
        private Transform[] _bones;
        private Vector3[] _positions;
        private Quaternion[] _rotations;
        private Quaternion _startRotation;
        private float _age;
        private bool _isDead;
        private bool _isFalling;

        private void Awake()
        {
            _animation = GetComponent<Animation>();
            _bones = GetComponentsInChildren<Transform>(true)[1..];
        }

        private void OnEnable() => health.Died += OnDied;
        private void OnDisable() => health.Died -= OnDied;

        private void OnDied() => _isDead = true;

        private void LateUpdate()
        {
            if (!_isDead) return;
            if (!_isFalling)
            {
                Begin();
                return;
            }

            _age += Time.deltaTime;
            transform.rotation = Quaternion.Slerp(_startRotation, health.transform.rotation, Mathf.SmoothStep(0f, 1f, _age / turnTime));
            if (_age >= blendTime) return;

            float ratio = Mathf.SmoothStep(0f, 1f, _age / blendTime);
            for (int i = 0; i < _bones.Length; i++)
            {
                _bones[i].GetLocalPositionAndRotation(out Vector3 position, out Quaternion rotation);
                _bones[i].SetLocalPositionAndRotation(
                    Vector3.Lerp(_positions[i], position, ratio), Quaternion.Slerp(_rotations[i], rotation, ratio));
            }
        }

        private void Begin()
        {
            _isFalling = true;
            _startRotation = transform.rotation;
            _positions = new Vector3[_bones.Length];
            _rotations = new Quaternion[_bones.Length];
            for (int i = 0; i < _bones.Length; i++)
                _bones[i].GetLocalPositionAndRotation(out _positions[i], out _rotations[i]);

            // 자세와 총을 매 프레임 되돌려 놓는 것들을 멈춘다.
            GetComponent<CharacterWeaponIK>().enabled = false;
            GetComponent<JellyRecoil>().enabled = false;
            if (health.TryGetComponent(out PlayerCover cover)) cover.enabled = false;

            _animation.Play();
            DropWeapon();
        }

        private void DropWeapon()
        {
            // 던질 아이템을 든 채 죽어도 떨어지는 것은 총이다.
            if (health.TryGetComponent(out ItemUser items)) items.PutAway();
            if (health.TryGetComponent(out WeaponController weapons))
            {
                weapons.SetHolstered(false);
                // 스스로 쏘는 궁극기가 이어지고 있어도 떨어진 총은 쏘지 않는다.
                weapons.SetLowered(true);
            }

            Transform player = health.transform;
            Vector3 ground = new Vector3(transform.position.x, player.position.y, transform.position.z)
                + player.rotation * new Vector3(dropPosition.x, 0f, dropPosition.y);
            Quaternion rotation = player.rotation * Quaternion.Euler(dropAngles);
            ground.y += GetRestHeight(rotation);

            weaponHolder.DOJump(ground, 0.25f, 1, dropTime).SetEase(Ease.InQuad).SetLink(weaponHolder.gameObject);
            weaponHolder.DORotateQuaternion(rotation, dropTime).SetEase(Ease.InQuad).SetLink(weaponHolder.gameObject);
        }

        /// <summary>rotation으로 누였을 때 총의 가장 낮은 곳이 바닥에 닿는 높이를 구한다.</summary>
        private float GetRestHeight(Quaternion rotation)
        {
            Quaternion held = weaponHolder.rotation;
            weaponHolder.rotation = rotation;
            float height = 0f;
            foreach (Renderer part in weaponHolder.GetComponentsInChildren<Renderer>())
            {
                // 총구 불꽃 같은 효과는 총의 크기로 치지 않는다.
                if (part is not (MeshRenderer or SkinnedMeshRenderer)) continue;
                height = Mathf.Max(height, weaponHolder.position.y - part.bounds.min.y);
            }
            weaponHolder.rotation = held;
            return height;
        }
    }
}
