using JYG.Items;
using UnityEngine;

namespace JYG.Weapons
{
    /// <summary>
    /// 캐릭터를 무기 뒤에 세워 조준 방향으로 돌리고, 양손이 들고 있는 무기나 아이템의 손잡이를 잡게 한다. 엄폐하면 쪼그려 앉힌다.
    /// </summary>
    public class CharacterWeaponIK : MonoBehaviour
    {
        // 무기를 꺼내는 애니메이션처럼 총이 멀리 있을 때까지 끌어오지는 않는다.
        private const float MaxGunPull = 0.1f;
        // 무기를 바꿀 때 몸이 순간 이동하지 않게 한다. 클수록 새 자리로 빨리 옮겨 선다.
        private const float StanceSpeed = 12f;

        [SerializeField] private WeaponController weaponController;
        [SerializeField] private Transform weaponHolder;
        [Tooltip("쏠 때 몸이 출렁이는 효과. 비워 두면 출렁이지 않는다")]
        [SerializeField] private JellyRecoil recoil;
        [Tooltip("무기를 내려놓은 동안 던질 아이템을 드는 손. 비워 두면 그동안 빈손이 된다")]
        [SerializeField] private ItemHand itemHand;

        [Header("몸")]
        [Tooltip("무기를 기준으로 캐릭터가 설 위치. 높이는 플레이어의 발 위치를 따른다")]
        [SerializeField] private Vector2 standOffset;
        [Tooltip("조준 방향에서 몸을 옆으로 트는 각도")]
        [SerializeField] private float bodyYaw;
        [SerializeField] private Transform hips;
        [SerializeField] private Transform spine;
        [SerializeField] private Transform head;
        [Tooltip("위아래로 조준할 때 상체가 따라 기울어지는 정도")]
        [SerializeField, Range(0f, 1f)] private float spinePitch = 1f;

        [Header("엄폐")]
        [Tooltip("다 숨었을 때 골반이 내려가는 깊이(m)")]
        [SerializeField, Min(0f)] private float crouchDepth = 0.72f;
        [Tooltip("다 숨었을 때 상체를 앞으로 숙이는 각도")]
        [SerializeField, Range(0f, 90f)] private float crouchLean = 55f;

        [Header("팔")]
        [SerializeField] private LimbIK rightArm;
        [SerializeField] private LimbIK leftArm;

        [Header("다리")]
        [SerializeField] private LimbIK rightLeg;
        [SerializeField] private LimbIK leftLeg;

        private Transform[] _bones;
        private Vector3[] _positions;
        private Quaternion[] _rotations;
        private Vector2 _standOffset;
        private PlayerCover _cover;

        private void Awake()
        {
            _bones = GetComponentsInChildren<Transform>(true);
            // 첫 번째는 캐릭터 자신이다. 위치를 매번 새로 정하므로 되돌리지 않는다.
            _bones = _bones[1..];
            _positions = new Vector3[_bones.Length];
            _rotations = new Quaternion[_bones.Length];
            _standOffset = standOffset;
            _cover = weaponController.GetComponent<PlayerCover>();
            SavePose();
        }

        // 애니메이션이 재생되지 않는 프레임에도 움직임이 쌓이지 않도록, 지난 프레임의 IK를 되돌려 둔다.
        private void Update()
        {
            for (int i = 0; i < _bones.Length; i++)
                _bones[i].SetLocalPositionAndRotation(_positions[i], _rotations[i]);
        }

        // 조준(Update)과 애니메이션이 끝난 뒤의 무기와 뼈 위치를 써야 하므로 LateUpdate에서 처리한다.
        private void LateUpdate()
        {
            SavePose();

            Weapon weapon = weaponController.IsHolstered ? null : weaponController.CurrentWeapon;
            IHandheld held = weapon != null ? weapon : itemHand;
            UpdateStance(held);

            Vector3 aim = weaponHolder.forward;
            Quaternion aimYaw = Quaternion.LookRotation(Vector3.ProjectOnPlane(aim, Vector3.up));
            Quaternion bodyRotation = aimYaw * Quaternion.Euler(0f, bodyYaw, 0f);

            Vector3 position = weaponHolder.position + aimYaw * new Vector3(_standOffset.x, 0f, _standOffset.y);
            position.y = weaponController.transform.position.y;
            transform.SetPositionAndRotation(position, bodyRotation);

            float crouch = _cover != null ? _cover.Amount : 0f;
            float pitch = Vector3.SignedAngle(aimYaw * Vector3.forward, aim, aimYaw * Vector3.right) * spinePitch;
            spine.rotation = Quaternion.AngleAxis(Mathf.Lerp(pitch, crouchLean, crouch), aimYaw * Vector3.right) * spine.rotation;
            // 몸을 튼 만큼 머리를 되돌려 조준 방향을 보게 한다.
            head.rotation = Quaternion.AngleAxis(-bodyYaw, Vector3.up) * head.rotation;

            // 몸을 낮추거나 몸이 출렁여도 발은 원래 디딘 자리에 둔다.
            Pose rightFoot = GetWorldPose(rightLeg.End);
            Pose leftFoot = GetWorldPose(leftLeg.End);
            hips.position += Vector3.down * (crouchDepth * crouch);

            Quaternion limbRotation = bodyRotation;
            if (recoil != null)
            {
                recoil.ApplyBody(aimYaw);
                limbRotation = aimYaw * recoil.LimbSway * Quaternion.Inverse(aimYaw) * bodyRotation;
            }

            // 몸이 밀려나 다리가 닿지 않으면, 발을 떼는 대신 골반을 당긴다.
            hips.position += rightLeg.GetShortfall(rightFoot.position);
            hips.position += leftLeg.GetShortfall(leftFoot.position);
            PlantFoot(rightLeg, rightFoot, limbRotation);
            PlantFoot(leftLeg, leftFoot, limbRotation);

            if (recoil != null)
            {
                recoil.ApplyGun();
                // 팔이 닿지 않으면 손이 떨어지는 대신 총을 당긴다. 총은 recoil이 다음 프레임에 되돌린다.
                if (recoil.isActiveAndEnabled && weapon != null && weapon.RightGrip != null)
                    weapon.transform.position -= Vector3.ClampMagnitude(rightArm.GetShortfall(weapon.RightGrip.position), MaxGunPull);
            }

            if (held == null) return;

            if (held.RightGrip != null) rightArm.Grip(held.RightGrip, limbRotation);
            if (held.LeftGrip != null) leftArm.Grip(held.LeftGrip, limbRotation);
        }

        // 무기마다 크기와 손잡이 위치가 달라서, 팔이 편하게 닿는 자리로 옮겨 선다.
        private void UpdateStance(IHandheld held)
        {
            Vector2 offset = standOffset + (held != null ? held.StandOffset : Vector2.zero);
            _standOffset = Vector2.Lerp(_standOffset, offset, 1f - Mathf.Exp(-StanceSpeed * Time.deltaTime));
        }

        private static Pose GetWorldPose(Transform bone) => new(bone.position, bone.rotation);

        private static void PlantFoot(LimbIK leg, Pose foot, Quaternion bodyRotation)
        {
            leg.Solve(foot.position, bodyRotation);
            leg.End.rotation = foot.rotation;
        }

        private void SavePose()
        {
            for (int i = 0; i < _bones.Length; i++)
                _bones[i].GetLocalPositionAndRotation(out _positions[i], out _rotations[i]);
        }
    }
}
