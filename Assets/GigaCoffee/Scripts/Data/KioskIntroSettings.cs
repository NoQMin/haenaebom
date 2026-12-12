using Unity.Cinemachine;
using UnityEngine;

namespace GigaCoffee.Data
{
    /// <summary>
    /// 시작 연출 설정: 시작 샷(고정 위치) → (시네머신 블렌드) → 키오스크 화면 샷 → 화면 위에 iframe 표시.
    /// </summary>
    [CreateAssetMenu(fileName = "KioskIntroSettings", menuName = "Giga Coffee/Kiosk Intro Settings")]
    public class KioskIntroSettings : ScriptableObject
    {
        [Header("Start Shot")]
        [Tooltip("시작 카메라 위치 (에디터 씬 뷰에서 잡은 위치)")]
        [SerializeField] private Vector3 startPosition = new Vector3(-3.481f, 5.009f, -10.654f);
        [Tooltip("시작 카메라 회전 (오일러 각)")]
        [SerializeField] private Vector3 startEuler = new Vector3(23.24f, 4.06f, 0f);
        [Tooltip("시작 카메라 화각 (세로, 도)")]
        [SerializeField] private float startFieldOfView = 60f;

        [Header("Camera Move")]
        [Tooltip("시작 샷을 보여 주는 시간 (초)")]
        [SerializeField] private float startDelay = 1.2f;
        [Tooltip("시작 샷에서 키오스크 화면 샷으로 넘어가는 시네머신 블렌드 (방식, 시간)")]
        [SerializeField] private CinemachineBlendDefinition blend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 2.5f);
        [Tooltip("키오스크 샷 화각 (세로, 도). 작을수록 망원 느낌")]
        [SerializeField] private float kioskShotFieldOfView = 30f;
        [Tooltip("키오스크 샷에서 화면 둘레 여백 (화면 크기 대비 비율)")]
        [SerializeField] private float screenMargin = 0.12f;
        [Tooltip("매장 샷 우선순위 (키오스크 샷은 시작 연출 때 이보다 1 높아진다)")]
        [SerializeField] private int storeShotPriority = 10;

        [Header("Screen (iframe)")]
        [Tooltip("키오스크 화면에 띄울 페이지 주소 (웹 빌드 index.html 기준 상대 경로 가능)")]
        [SerializeField] private string screenUrl = "https://haenaebom.vercel.app";
        [Tooltip("페이지가 배치될 iframe 가로 크기 (CSS px). 세로는 화면 비율로 정해진다. 작을수록 글자가 크게 보인다")]
        [SerializeField] private float screenCssWidth = 400f;
        [Tooltip("iframe이 나타나는 페이드 시간 (초)")]
        [SerializeField] private float screenFadeSeconds = 0.6f;
        [Tooltip("iframe 모서리 둥글기 (CSS px)")]
        [SerializeField] private float screenCornerRadius = 0f;

        public Vector3 StartPosition => startPosition;
        public Vector3 StartEuler => startEuler;
        public float StartFieldOfView => startFieldOfView;
        public float StartDelay => startDelay;
        public CinemachineBlendDefinition Blend => blend;
        public float KioskShotFieldOfView => kioskShotFieldOfView;
        public float ScreenMargin => screenMargin;
        public int StoreShotPriority => storeShotPriority;
        public string ScreenUrl => screenUrl;
        public float ScreenCssWidth => screenCssWidth;
        public float ScreenFadeSeconds => screenFadeSeconds;
        public float ScreenCornerRadius => screenCornerRadius;
    }
}
