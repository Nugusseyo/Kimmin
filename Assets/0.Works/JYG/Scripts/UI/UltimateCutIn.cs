using System.Threading;
using Cysharp.Threading.Tasks;
using JCJ;
using UnityEngine;
using UnityEngine.UI;

namespace JYG.Weapons
{
    /// <summary>
    /// 궁극기를 쓰는 순간의 연출. 게이지를 많이 모아 썼으면 시간을 잠깐 늦추며 동물 얼굴이 지나가는 컷인을 띄우고,
    /// 적게 모아 썼으면 이름만 지나간다. 움직임과 확대는 애니메이션 클립이 정한다.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public class UltimateCutIn : MonoBehaviour
    {
        private static readonly int CutInState = Animator.StringToHash("CutIn");
        private static readonly int NameState = Animator.StringToHash("Name");

        [SerializeField] private UltimateSkill ultimateSkill;
        [Tooltip("컷인을 띄울 때 확대할 카메라")]
        [SerializeField] private Camera view;

        [Header("화면 요소")]
        [Tooltip("궁극기 색으로 물드는 띠")]
        [SerializeField] private Graphic band;
        [SerializeField] private Image portrait;
        [SerializeField] private Text title;

        [Header("컷인")]
        [Tooltip("쓴 게이지가 이 비율 이상이면 컷인을 띄운다. 그보다 적으면 이름만 지나간다")]
        [SerializeField, Range(0f, 1f)] private float cutInPower = 0.7f;
        [Tooltip("느려진 동안의 시간 배속")]
        [SerializeField, Range(0.01f, 1f)] private float slowTimeScale = 0.15f;
        [Tooltip("느려져 있는 시간. 실제로 흐르는 시간(초)이다")]
        [SerializeField, Min(0f)] private float slowTime = 0.3f;
        [Tooltip("가장 크게 확대했을 때 시야각이 줄어드는 비율")]
        [SerializeField, Range(0f, 0.9f)] private float zoomAmount = 0.12f;
        [Tooltip("지금 확대한 정도(0~1). 애니메이션 클립이 바꾼다")]
        [SerializeField, Range(0f, 1f)] private float zoom;

        private Animator _animator;
        private float _fieldOfView;
        private float _appliedZoom;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
        }

        private void OnEnable()
        {
            ultimateSkill.Used += HandleUsed;
        }

        private void OnDisable()
        {
            ultimateSkill.Used -= HandleUsed;

            // 확대한 채로 꺼져도 시야각을 되돌린다. 씬이 닫힐 때는 카메라가 먼저 사라졌을 수 있다.
            if (_appliedZoom != 0f && view != null) view.fieldOfView = _fieldOfView;
            _appliedZoom = zoom = 0f;
        }

        private void LateUpdate()
        {
            ApplyZoom();
        }

        private void HandleUsed(UltimateDataSO ultimate, float power)
        {
            band.color = ultimate.Color;
            portrait.sprite = ultimate.Portrait;
            portrait.enabled = ultimate.Portrait != null;
            title.text = ultimate.DisplayName;

            bool isCutIn = power >= cutInPower;
            _animator.Play(isCutIn ? CutInState : NameState, 0, 0f);
            if (isCutIn) SlowTimeAsync(destroyCancellationToken).Forget();
        }

        // 상점과 설정, 결과 화면, 적의 히트스톱도 시간 배속을 바꾼다. 아무도 바꾸지 않았을 때만 시작하고, 자기가 넣은 배속만 되돌린다.
        private async UniTaskVoid SlowTimeAsync(CancellationToken token)
        {
            if (Time.timeScale != SlowMotion.Scale) return;

            Time.timeScale = slowTimeScale;
            try
            {
                await UniTask.WaitForSeconds(slowTime, ignoreTimeScale: true, cancellationToken: token);
                // 설정 화면은 닫힐 때 열리기 전의 배속(여기서 넣은 값)을 되돌려 놓으므로, 멈춘 동안은 기다린다.
                await UniTask.WaitWhile(() => Time.timeScale == 0f, cancellationToken: token);
            }
            finally
            {
                if (Time.timeScale == slowTimeScale) Time.timeScale = SlowMotion.Scale;
            }
        }

        private void ApplyZoom()
        {
            if (zoom == _appliedZoom) return;

            // 확대하지 않는 동안에는 시야각을 건드리지 않고, 확대를 시작할 때의 값으로 돌아간다.
            if (_appliedZoom == 0f) _fieldOfView = view.fieldOfView;
            _appliedZoom = zoom;
            view.fieldOfView = _fieldOfView * (1f - zoomAmount * zoom);
        }
    }
}
