using GigaCoffee.Data;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GigaCoffee
{
    /// <summary>
    /// 카메라가 키오스크 화면에 가까워질수록 배경을 흐리게 하는 피사계 심도(DOF).
    /// 초점은 언제나 키오스크 화면이고, 화면보다 조금 뒤부터 흐려진다 (가우시안: 웹/모바일에서 가벼움).
    /// 카메라와 화면 거리가 멀면 효과 0, 가까우면 1로 볼륨 가중치를 부드럽게 바꾼다.
    /// 시네머신이 카메라를 옮긴 뒤(렌더 직전)에 계산해 한 프레임 늦지 않는다.
    /// </summary>
    [RequireComponent(typeof(Volume))]
    public class KioskFocusDof : MonoBehaviour
    {
        [SerializeField] private KioskIntroSettings settings;
        [SerializeField] private Camera outputCamera;
        [SerializeField] private ScreenSurface focusTarget;

        private Volume volume;
        private DepthOfField dof;

        /// <summary>빌더에서 참조를 연결할 때 사용.</summary>
        public void Configure(KioskIntroSettings introSettings, Camera output, ScreenSurface target)
        {
            settings = introSettings;
            outputCamera = output;
            focusTarget = target;
        }

        private void Awake()
        {
            volume = GetComponent<Volume>();
            // 실행 중에는 프로필 사본을 고친다 (원본 에셋은 그대로).
            if (!volume.profile.TryGet(out dof))
                Debug.LogWarning("[KioskFocusDof] 볼륨 프로필에 Depth Of Field가 없습니다.");
            volume.weight = 0f;
        }

        private void OnEnable() => RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        private void OnDisable() => RenderPipelineManager.beginCameraRendering -= OnBeginCamera;

        private void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam != outputCamera || dof == null) return;

            float distance = Vector3.Distance(cam.transform.position, focusTarget.transform.position);
            // 멀리(효과 시작 거리) 0 → 가까이(최대 효과 거리) 1, 부드럽게
            float t = Mathf.InverseLerp(settings.DofStartDistance, settings.DofFullDistance, distance);
            volume.weight = Mathf.SmoothStep(0f, 1f, t);

            float start = distance + settings.DofBlurStartOffset;
            dof.gaussianStart.value = start;
            dof.gaussianEnd.value = start + settings.DofBlurFalloff;
        }
    }
}
