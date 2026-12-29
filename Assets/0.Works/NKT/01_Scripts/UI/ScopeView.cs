using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Kimmin.UI
{
    /// <summary>
    /// 조준경 안의 확대 화면. 켜져 있는 동안 카메라를 하나 더 써서 조준점 둘레만 크게 그린다.
    /// 조준점과 메인 카메라가 움직인 뒤에 따라가야 하므로 실행 순서를 늦춘다.
    /// </summary>
    [DefaultExecutionOrder(1100)]
    [RequireComponent(typeof(RawImage))]
    public class ScopeView : MonoBehaviour
    {
        [SerializeField, Range(1.2f, 6f), Tooltip("확대 배율")] private float zoom = 2.3f;
        [SerializeField, Tooltip("바깥에만 입힐 후처리의 레이어. 슬로우 모션의 빛바랜 색이 조준경 안에는 들지 않는다")] private LayerMask outsideVolumes = 1 << 1;

        private RawImage image;
        private Canvas canvas;
        private Camera main, scope;
        private RenderTexture target;

        /// <summary>확대 배율.</summary>
        public float Zoom => zoom;
        /// <summary>조준경 가운데의 화면 좌표(픽셀).</summary>
        public Vector2 Center => transform.position;
        /// <summary>조준경의 반지름(픽셀).</summary>
        public float Radius => Diameter * 0.5f;

        private float Diameter => image.rectTransform.rect.width * canvas.scaleFactor;

        private void Awake()
        {
            image = GetComponent<RawImage>();
            canvas = image.canvas.rootCanvas;
        }

        private void OnEnable()
        {
            main = Camera.main;
            if (main == null) return;
            FitTarget();
            if (scope == null) CreateCamera();
            scope.enabled = true;
            Follow();
        }

        private void OnDisable()
        {
            if (scope != null) scope.enabled = false;
        }

        private void OnDestroy()
        {
            if (scope != null) Destroy(scope.gameObject);
            ReleaseTarget();
        }

        private void LateUpdate()
        {
            if (main == null || scope == null) return;
            FitTarget();
            Follow();
        }

        private void CreateCamera()
        {
            scope = new GameObject("Scope Camera").AddComponent<Camera>();
            scope.CopyFrom(main);
            scope.depth = main.depth - 1f; // 같은 프레임에 보이도록 먼저 그린다
            scope.targetTexture = target;

            UniversalAdditionalCameraData from = main.GetUniversalAdditionalCameraData();
            UniversalAdditionalCameraData to = scope.GetUniversalAdditionalCameraData();
            to.renderPostProcessing = from.renderPostProcessing; // 색이 바깥과 이어지게 한다
            to.volumeLayerMask = from.volumeLayerMask & ~outsideVolumes;
            to.volumeTrigger = main.transform;
            to.renderShadows = from.renderShadows;
            to.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        }

        // 메인 화면에서 조준점 둘레의 작은 사각형만 잘라 화면 가득 펼친다. 가운데가 어긋나지 않아 맞는 곳이 그대로 보인다.
        private void Follow()
        {
            Transform eye = main.transform;
            scope.transform.SetPositionAndRotation(eye.position, eye.rotation);
            Rect screen = main.pixelRect;
            Vector2 center = Center;
            float x = (center.x - screen.x) / screen.width * 2f - 1f;
            float y = (center.y - screen.y) / screen.height * 2f - 1f;
            float scaleX = screen.width * zoom / Diameter;
            float scaleY = screen.height * zoom / Diameter;

            Matrix4x4 crop = Matrix4x4.identity;
            crop.m00 = scaleX;
            crop.m11 = scaleY;
            crop.m03 = -x * scaleX;
            crop.m13 = -y * scaleY;
            scope.projectionMatrix = crop * main.projectionMatrix;
        }

        private void FitTarget()
        {
            int size = Mathf.Clamp(Mathf.RoundToInt(Diameter), 64, 1024);
            if (target != null && target.width == size) return;
            ReleaseTarget();
            target = new RenderTexture(size, size, 24) { name = "Scope View" };
            image.texture = target;
            if (scope != null) scope.targetTexture = target;
        }

        private void ReleaseTarget()
        {
            if (target == null) return;
            if (scope != null) scope.targetTexture = null;
            target.Release();
            Destroy(target);
            target = null;
        }
    }
}
