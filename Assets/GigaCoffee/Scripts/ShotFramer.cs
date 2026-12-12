using Unity.Cinemachine;
using UnityEngine;

namespace GigaCoffee
{
    /// <summary>
    /// 시네머신 카메라(샷)를 화면 비율과 상관없이 지정한 영역이 꽉 차게 보이는 거리에 둔다.
    /// - 영역 모드: frameCenter/frameSize 영역을 현재 회전 방향에서 담는다. (매장 전체 샷)
    /// - 화면 모드: target 화면(ScreenSurface)을 정면에서 여백과 함께 담는다. (키오스크 화면 샷)
    /// 브라우저 창 크기가 바뀌어도 매 프레임 다시 맞춘다. 에디터에서도 동작해 씬 뷰에서 확인할 수 있다.
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(-100)] // 시네머신 브레인보다 먼저 샷 위치를 정한다.
    [RequireComponent(typeof(CinemachineCamera))]
    public class ShotFramer : MonoBehaviour
    {
        [Tooltip("화면 비율을 읽을 실제 카메라")]
        [SerializeField] private Camera outputCamera;
        [Tooltip("비어 있으면 영역 모드, 있으면 이 화면을 정면에서 담는다")]
        [SerializeField] private ScreenSurface target;
        [Tooltip("화면 모드: 화면 둘레 여백 (화면 크기 대비 비율)")]
        [SerializeField] private float targetMargin = 0.12f;
        [Tooltip("화면 모드: 담는 영역 중심을 위아래로 옮김 (화면 높이 대비 비율, 음수 = 아래). 카메라는 계속 화면 정면을 본다")]
        [SerializeField] private float targetOffsetY;
        [Tooltip("영역 모드: 담을 영역 중심")]
        [SerializeField] private Vector3 frameCenter = new Vector3(0f, 4.3f, 0f);
        [Tooltip("영역 모드: 담을 영역 가로/세로")]
        [SerializeField] private Vector2 frameSize = new Vector2(8.6f, 9.2f);

        private CinemachineCamera vcam;

        /// <summary>영역 모드로 설정 (빌더에서 사용).</summary>
        public void ConfigureArea(Camera output, Vector3 center, Vector2 size)
        {
            outputCamera = output;
            target = null;
            frameCenter = center;
            frameSize = size;
            Frame();
        }

        /// <summary>화면 모드로 설정 (빌더에서 사용).</summary>
        public void ConfigureTarget(Camera output, ScreenSurface surface, float margin, float offsetY)
        {
            outputCamera = output;
            target = surface;
            targetMargin = margin;
            targetOffsetY = offsetY;
            Frame();
        }

        private void Update() => Frame();

        /// <summary>세로/가로 중 더 빡빡한 쪽 기준으로 필요한 거리를 계산해 샷을 배치한다.</summary>
        private void Frame()
        {
            if (vcam == null && !TryGetComponent(out vcam)) return;
            if (outputCamera == null) return;

            Vector3 center;
            Vector2 size;
            if (target != null)
            {
                // 화면은 로컬 -z를 바라보므로, 카메라는 화면의 +z 방향을 보며 앞쪽에 선다.
                transform.rotation = target.transform.rotation;
                Vector2 screenSize = Vector2.Scale(target.Size, target.transform.lossyScale);
                center = target.transform.position + target.transform.up * (screenSize.y * targetOffsetY);
                size = screenSize * (1f + targetMargin);
            }
            else
            {
                center = frameCenter;
                size = frameSize;
            }

            float tanHalf = Mathf.Tan(vcam.Lens.FieldOfView * 0.5f * Mathf.Deg2Rad);
            float byHeight = size.y * 0.5f / tanHalf;
            float byWidth = size.x * 0.5f / (tanHalf * outputCamera.aspect);
            transform.position = center - transform.forward * Mathf.Max(byHeight, byWidth);
        }
    }
}
