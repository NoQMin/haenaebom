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
        [Tooltip("시작 샷을 최소한 보여 주는 시간 (초). 화면 페이지가 이보다 늦게 로드되면 로드될 때까지 기다린다")]
        [SerializeField] private float startDelay = 1.2f;
        [Tooltip("화면 페이지 로드를 기다리는 최대 시간 (초). 넘으면 로드와 상관없이 카메라를 옮긴다")]
        [SerializeField] private float screenLoadTimeout = 15f;
        [Tooltip("시작 샷에서 키오스크 화면 샷으로 넘어가는 시네머신 블렌드 (방식, 시간)")]
        [SerializeField] private CinemachineBlendDefinition blend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 2.5f);
        [Tooltip("키오스크 샷이 화면에서 떨어진 거리 (미터). 사람이 키오스크 앞에 선 자리. 화각은 화면과 여백이 꽉 차게 자동으로 맞춘다")]
        [SerializeField] private float kioskShotDistance = 1.86f;
        [Tooltip("키오스크 샷에서 화면 둘레 여백 (화면 크기 대비 비율). 위 빨간 캡과 아래 결제 선반이 보이도록 넉넉히")]
        [SerializeField] private float screenMargin = 0.8f;
        [Tooltip("키오스크 샷 중심을 화면 중심에서 위아래로 옮김 (화면 높이 대비 비율, 음수 = 아래). 아래 결제 선반 쪽 여백을 더 준다")]
        [SerializeField] private float screenFrameOffsetY = -0.09f;
        [Tooltip("매장 샷 우선순위 (키오스크 샷은 시작 연출 때 이보다 1 높아진다)")]
        [SerializeField] private int storeShotPriority = 10;

        [Header("Device Focus (카드 결제기/영수증 출력기/스캐너를 누르면 가까이 보기)")]
        [Tooltip("부품을 볼 때 머리가 올라가는 높이 (미터, 키오스크 샷 위치 기준, 앞뒤로는 움직이지 않는다). 클수록 더 내려다본다")]
        [SerializeField] private float deviceFocusRise = 0.8f;
        [Tooltip("부품 샷에 담을 영역 크기 (가로, 세로 미터). 화각을 이 크기에 맞춘다. 클수록 덜 가깝다")]
        [SerializeField] private Vector2 deviceFocusFrameSize = new Vector2(1.1f, 0.8f);
        [Tooltip("부품 샷 중심을 부품에서 화면 위아래로 옮김 (담는 영역 세로 대비 비율, 음수 = 아래). 아래 안내 글자가 보이게 한다")]
        [SerializeField] private float deviceFocusOffsetY = -0.05f;
        [Tooltip("부품 샷으로 오가는 블렌드 (방식, 시간)")]
        [SerializeField] private CinemachineBlendDefinition deviceFocusBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1f);

        [Header("Receipt (미션 성공 후 영수증 인쇄)")]
        [Tooltip("영수증이 출력기에서 끝까지 나오는 시간 (초)")]
        [SerializeField] private float receiptPrintSeconds = 2.5f;
        [Tooltip("다 나온 영수증을 보여 준 뒤 키오스크 화면으로 돌아가기까지 (초)")]
        [SerializeField] private float receiptHoldSeconds = 3f;
        [Tooltip("영수증 샷에 담을 영역 크기 (가로, 세로 미터)")]
        [SerializeField] private Vector2 receiptShotFrameSize = new Vector2(0.4f, 0.3f);
        [Tooltip("영수증 샷 중심을 위아래로 옮김 (담는 영역 세로 대비 비율, 음수 = 아래)")]
        [SerializeField] private float receiptShotOffsetY = 0.1f;

        [Header("Depth Of Field (키오스크에 다가갈수록 배경 흐림)")]
        [Tooltip("카메라-키오스크 화면 거리가 이보다 멀면 흐림 없음 (미터)")]
        [SerializeField] private float dofStartDistance = 8f;
        [Tooltip("이 거리 이하로 가까우면 흐림 최대 (미터)")]
        [SerializeField] private float dofFullDistance = 3f;
        [Tooltip("키오스크 화면보다 이만큼 뒤부터 흐려지기 시작 (미터)")]
        [SerializeField] private float dofBlurStartOffset = 0.2f;
        [Tooltip("흐림이 최대가 되기까지 거리 (미터)")]
        [SerializeField] private float dofBlurFalloff = 1.5f;
        [Tooltip("최대 흐림 반경 (가우시안, 0.5~1.5)")]
        [SerializeField, Range(0.5f, 1.5f)] private float dofMaxRadius = 1.5f;

        [Header("Screen (iframe)")]
        [Tooltip("키오스크 화면에 띄울 페이지 주소 (웹 빌드 index.html 기준 상대 경로 가능)")]
        [SerializeField] private string screenUrl = "https://haenaebom.vercel.app";
        [Tooltip("페이지가 배치될 iframe 가로 크기 (CSS px). 세로는 화면 비율로 정해진다. 작을수록 글자가 크게 보인다")]
        [SerializeField] private float screenCssWidth = 1080f;
        [Tooltip("iframe이 나타나는 페이드 시간 (초)")]
        [SerializeField] private float screenFadeSeconds = 0.6f;
        [Tooltip("iframe 모서리 둥글기 (CSS px)")]
        [SerializeField] private float screenCornerRadius = 0f;

        public Vector3 StartPosition => startPosition;
        public Vector3 StartEuler => startEuler;
        public float StartFieldOfView => startFieldOfView;
        public float StartDelay => startDelay;
        public float ScreenLoadTimeout => screenLoadTimeout;
        public CinemachineBlendDefinition Blend => blend;
        public float KioskShotDistance => kioskShotDistance;
        public float ScreenMargin => screenMargin;
        public float ScreenFrameOffsetY => screenFrameOffsetY;
        public int StoreShotPriority => storeShotPriority;
        public Vector2 DeviceFocusFrameSize => deviceFocusFrameSize;
        public float DeviceFocusOffsetY => deviceFocusOffsetY;
        public float DeviceFocusRise => deviceFocusRise;
        public CinemachineBlendDefinition DeviceFocusBlend => deviceFocusBlend;
        public float ReceiptPrintSeconds => receiptPrintSeconds;
        public float ReceiptHoldSeconds => receiptHoldSeconds;
        public Vector2 ReceiptShotFrameSize => receiptShotFrameSize;
        public float ReceiptShotOffsetY => receiptShotOffsetY;
        public float DofStartDistance => dofStartDistance;
        public float DofFullDistance => dofFullDistance;
        public float DofBlurStartOffset => dofBlurStartOffset;
        public float DofBlurFalloff => dofBlurFalloff;
        public float DofMaxRadius => dofMaxRadius;
        public string ScreenUrl => screenUrl;
        public float ScreenCssWidth => screenCssWidth;
        public float ScreenFadeSeconds => screenFadeSeconds;
        public float ScreenCornerRadius => screenCornerRadius;
    }
}
