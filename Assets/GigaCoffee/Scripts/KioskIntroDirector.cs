using System;
using System.Collections;
using GigaCoffee.Data;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Events;

namespace GigaCoffee
{
    /// <summary>
    /// 시작 연출: 매장 전체 샷을 잠시 보여 준 뒤 키오스크 화면 샷으로 시네머신 블렌드하고,
    /// 카메라가 다 도착하면 키오스크 화면 위에 iframe을 띄운다.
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

            yield return new WaitForSeconds(settings.StartDelay);

            // 키오스크 샷 우선순위를 올리면 브레인이 설정된 블렌드로 카메라를 옮긴다.
            kioskShot.Priority = settings.StoreShotPriority + 1;
            yield return null;
            while (brain.IsBlending || !ReferenceEquals(brain.ActiveVirtualCamera, kioskShot)) yield return null;

            screen.Show(settings.ScreenUrl, settings.ScreenCssWidth, settings.ScreenFadeSeconds, settings.ScreenCornerRadius);
            onArrived?.Invoke();
            Arrived?.Invoke();
        }
    }
}
