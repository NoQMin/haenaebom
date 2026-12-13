using System;
using System.Collections;
using GigaCoffee.Data;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;

namespace GigaCoffee
{
    /// <summary>
    /// 시작 연출: 시작하자마자 키오스크 화면 iframe을 안 보이게 로드하고, 로드가 끝나면
    /// 매장 샷에서 키오스크 화면 샷으로 시네머신 블렌드한 뒤, 도착하면 iframe을 나타나게 한다.
    /// </summary>
    public class KioskIntroDirector : MonoBehaviour
    {
        [SerializeField] private KioskIntroSettings settings;
        [SerializeField] private CinemachineBrain brain;
        [SerializeField] private CinemachineCamera storeShot;
        [SerializeField] private CinemachineCamera kioskShot;
        [SerializeField] private ScreenIframe screen;
        [Tooltip("카메라가 키오스크 화면에 도착했을 때 (인스펙터 연결용)")]
        [SerializeField] private UnityEvent onArrived;

        /// <summary>카메라가 키오스크 화면에 도착했을 때 (코드 연결용).</summary>
        public event Action Arrived;

        /// <summary>빌더에서 참조를 연결할 때 사용.</summary>
        public void Configure(KioskIntroSettings introSettings, CinemachineBrain cameraBrain,
            CinemachineCamera store, CinemachineCamera kiosk, ScreenIframe kioskScreen)
        {
            settings = introSettings;
            brain = cameraBrain;
            storeShot = store;
            kioskShot = kiosk;
            screen = kioskScreen;
        }

        private IEnumerator Start()
        {
            brain.DefaultBlend = settings.Blend;
            storeShot.Priority = settings.StoreShotPriority;
            kioskShot.Priority = settings.StoreShotPriority - 1;

            // 화면 페이지를 처음부터 안 보이게 로드해 두고, 로드가 끝나야 카메라를 옮긴다.
            // (시작 샷은 최소 StartDelay 동안 보여 주고, 로드가 너무 늦으면 ScreenLoadTimeout 뒤에 그냥 옮긴다)
            screen.Load(settings.ScreenUrl, settings.ScreenCssWidth, settings.ScreenCornerRadius);
            float started = Time.unscaledTime;
            while (Time.unscaledTime - started < settings.StartDelay
                   || (!screen.IsLoaded && Time.unscaledTime - started < settings.ScreenLoadTimeout))
                yield return null;

            // 키오스크 샷 우선순위를 올리면 브레인이 설정된 블렌드로 카메라를 옮긴다.
            kioskShot.Priority = settings.StoreShotPriority + 1;
            yield return null;
            while (brain.IsBlending || !ReferenceEquals(brain.ActiveVirtualCamera, kioskShot)) yield return null;

            screen.Reveal(settings.ScreenFadeSeconds);
            onArrived?.Invoke();
            Arrived?.Invoke();
        }
    }
}
