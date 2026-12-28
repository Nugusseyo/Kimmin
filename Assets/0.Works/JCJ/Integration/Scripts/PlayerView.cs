using System;
using DG.Tweening;
using JYG.Weapons;
using UnityEngine;

namespace JCJ.Integration
{
    /// <summary>
    /// 플레이어 고양이의 몸짓. 조준 방향으로 몸과 머리를 돌리고 두 손으로 총을 잡으며, 발사와 피격, 쓰러짐과 생존 성공을 보여준다.
    /// 뼈대 없이 부위마다 회전시킨다. 참조가 비어 있으면 숨쉬기와 꼬리 흔들기만 한다.
    /// </summary>
    public sealed class PlayerView : MonoBehaviour
    {
        [Serializable]
        private struct Arm
        {
            public Transform shoulder;
            [Tooltip("총의 자리(weaponHolder)를 기준으로 손이 잡는 곳")]
            public Vector3 grip;
            [Tooltip("메시의 어깨에서 손까지 거리. 총까지 모자라거나 남으면 팔을 늘이고 줄인다")]
            public float reach;
        }

        private const float TurnSpeed = 14f;
        private const float RecoilTime = 0.18f;
        private const float FlinchTime = 0.45f;

        [Header("게임")]
        [SerializeField] private PlayerControls controls;
        [SerializeField] private DefenseHealth health;
        [SerializeField] private SurvivalDirector director;
        [SerializeField] private Transform weaponHolder;

        [Header("부위")]
        [SerializeField] private Transform visual;
        [SerializeField] private Transform body;
        [SerializeField] private Transform head;
        [SerializeField] private Transform ears;
        [SerializeField] private Transform[] tail;
        [SerializeField] private Arm rightArm;
        [SerializeField] private Arm leftArm;

        [Header("조준")]
        [SerializeField, Range(0, 60)] private float maxYaw = 40f;
        [SerializeField, Range(0, 40)] private float maxPitch = 20f;

        private Vector2 look;
        private float recoil;
        private float flinch;
        private bool cheering;

        private void OnEnable()
        {
            if (controls) controls.Fired += OnFired;
            if (health) health.Damaged += OnDamaged;
            if (director) director.Cleared += Cheer;
        }

        private void OnDisable()
        {
            if (controls) controls.Fired -= OnFired;
            if (health) health.Damaged -= OnDamaged;
            if (director) director.Cleared -= Cheer;
        }

        private void OnFired(Weapon weapon) => recoil = 1f;

        private void OnDamaged()
        {
            if (!health.IsAlive) Fall();
            // 연달아 맞아도 웅크린 채 굳지 않게, 거의 풀린 뒤에만 다시 움찔한다.
            else if (flinch < 0.3f) flinch = 1f;
        }

        // PlayerControls가 Update에서 총을 놓은 다음에 손을 맞춘다.
        private void LateUpdate()
        {
            look = Vector2.Lerp(look, AimAngles(), 1f - Mathf.Exp(-TurnSpeed * Time.deltaTime));
            recoil = Mathf.MoveTowards(recoil, 0f, Time.deltaTime / RecoilTime);
            flinch = Mathf.MoveTowards(flinch, 0f, Time.deltaTime / FlinchTime);

            var breath = Mathf.Sin(Time.time * 2.4f);
            body.localRotation = Quaternion.Euler(look.x * 0.3f + flinch * 13f - recoil * 9f, look.y * 0.6f, 0f);
            body.localScale = new Vector3(1f, 1f + breath * 0.012f - flinch * 0.07f, 1f);
            head.localRotation = Quaternion.Euler(look.x * 0.7f + flinch * 12f - recoil * 5f, look.y * 0.4f, breath);
            ears.localRotation = Quaternion.Euler(-flinch * 40f - recoil * 12f, 0f, 0f);
            SwayTail();
            if (!weaponHolder) return;
            Hold(rightArm);
            if (!cheering) Hold(leftArm);
        }

        private Vector2 AimAngles()
        {
            if (!weaponHolder) return Vector2.zero;
            var direction = transform.InverseTransformDirection(weaponHolder.forward);
            var pitch = -Mathf.Asin(direction.y) * Mathf.Rad2Deg;
            var yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            return new Vector2(Mathf.Clamp(pitch, -maxPitch, maxPitch), Mathf.Clamp(yaw, -maxYaw, maxYaw));
        }

        private void SwayTail()
        {
            // 끝마디로 갈수록 늦고 크게 흔들린다. 놀라면 털이 선 것처럼 부푼다.
            var speed = cheering ? 9f : 2f;
            for (var i = 0; i < tail.Length; i++)
                tail[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * speed - i * 0.9f) * (3f + i * 4f));
            tail[0].localScale = Vector3.one * (1f + flinch * 0.25f);
        }

        private void Hold(in Arm arm)
        {
            var offset = weaponHolder.TransformPoint(arm.grip) - arm.shoulder.position;
            arm.shoulder.rotation = Quaternion.LookRotation(offset, transform.up);
            arm.shoulder.localScale = new Vector3(1f, 1f, offset.magnitude / arm.reach);
        }

        // 제자리에서 폴짝폴짝 뛰며 왼손을 치켜든다. 오른손은 계속 총을 잡는다.
        private void Cheer()
        {
            cheering = true;
            leftArm.shoulder.DOScale(0.85f, 0.2f).SetLink(gameObject);
            leftArm.shoulder.DOLocalRotateQuaternion(Quaternion.LookRotation(new Vector3(-0.5f, 1f, 0.1f)), 0.2f)
                .SetEase(Ease.OutBack).SetLink(gameObject);
            DOTween.Sequence().SetLink(gameObject).SetLoops(-1)
                .Append(visual.DOScale(new Vector3(1.07f, 0.88f, 1.07f), 0.1f))
                .Append(visual.DOLocalMoveY(0.32f, 0.2f).SetEase(Ease.OutQuad))
                .Join(visual.DOScale(new Vector3(0.96f, 1.06f, 0.96f), 0.12f))
                .Append(visual.DOLocalMoveY(0f, 0.18f).SetEase(Ease.InQuad))
                .Append(visual.DOScale(Vector3.one, 0.08f));
        }

        // 뒤로 휘청했다가 앞으로 털썩 엎어지고, 팔다리와 꼬리가 늘어지며 총을 떨어뜨린다.
        private void Fall()
        {
            enabled = false;
            DOTween.Sequence().SetLink(gameObject)
                .Append(visual.DOLocalRotate(new Vector3(-14f, 0f, 0f), 0.16f).SetEase(Ease.OutQuad))
                .Append(visual.DOLocalRotate(new Vector3(82f, -8f, 0f), 0.36f).SetEase(Ease.InQuad))
                .Join(visual.DOLocalMove(new Vector3(0f, 0.2f, -0.5f), 0.36f).SetEase(Ease.InQuad))
                .Append(visual.DOPunchPosition(new Vector3(0f, 0.09f, 0f), 0.3f, 3, 0.3f));
            Droop(body, Vector3.zero);
            Droop(head, new Vector3(-14f, 28f, 0f));
            Droop(ears, new Vector3(-42f, 0f, 0f));
            Droop(tail[0], new Vector3(0f, 58f, 0f));
            Droop(rightArm.shoulder, new Vector3(-48f, 58f, 0f));
            Droop(leftArm.shoulder, new Vector3(-38f, -62f, 0f));
            if (!weaponHolder) return;
            weaponHolder.DOJump(transform.TransformPoint(0.85f, 0.1f, 0.35f), 0.15f, 1, 0.5f).SetLink(weaponHolder.gameObject);
            weaponHolder.DORotate(new Vector3(0f, 65f, 95f), 0.5f).SetLink(weaponHolder.gameObject);
        }

        private void Droop(Transform part, Vector3 angles)
        {
            part.DOLocalRotate(angles, 0.4f).SetDelay(0.12f).SetEase(Ease.InOutQuad).SetLink(gameObject);
            part.DOScale(Vector3.one, 0.4f).SetLink(gameObject);
        }
    }
}
