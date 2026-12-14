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
        [Tooltip("결제를 마치면 카메라가 곧장 영수증 출력기로 간다. 이 시간(초) 안에 영수증 소식이 없으면 (미션 실패 등) 화면으로 돌아간다")]
        [SerializeField] private float receiptWaitSeconds = 4f;
        [Tooltip("영수증이 출력기에서 끝까지 나오는 시간 (초)")]
        [SerializeField] private float receiptPrintSeconds = 2.5f;
        [Tooltip("영수증을 종이 길이의 이 비율만큼 끌어 올리면 뽑은 것으로 본다")]
        [SerializeField, Range(0.05f, 1f)] private float receiptTakeFraction = 0.35f;
        [Tooltip("뽑은 영수증이 멈추는 높이 = 다 나온 자리에서 종이 길이의 이 비율만큼 위. 유령 안내도 여기까지 당겨 보인다")]
        [SerializeField, Range(0.05f, 1f)] private float receiptPulledFraction = 0.5f;
        [Tooltip("뽑은 영수증이 위 높이까지 올라가 공중에 멈추기까지 (초)")]
        [SerializeField] private float receiptTakeSeconds = 0.3f;
        [Tooltip("공중에 잠깐 멈춰 있는 시간 (초)")]
        [SerializeField] private float receiptHangSeconds = 0.3f;
        [Tooltip("공중에서 사용자 쪽으로 당겨져 화면 밖으로 사라지는 시간 (초). 그다음 카메라가 키오스크 화면으로 돌아간다")]
        [SerializeField] private float receiptToPlayerSeconds = 0.45f;
        [Tooltip("사용자 쪽으로 당길 때 카메라보다 이만큼(미터) 아래를 겨눈다. 손으로 받아 내리는 느낌")]
        [SerializeField] private float receiptToPlayerDrop = 0.35f;
        [Tooltip("덜 뽑고 손을 떼면 종이가 출력기 쪽으로 돌아가는 시간 (초)")]
        [SerializeField] private float receiptReturnSeconds = 0.2f;

        [Header("Payment Minigame (카드 꽂기 / 바코드 대기 연습)")]
        [Tooltip("끌고 있는 카드/휴대폰이 투입구·스캐너에서 이 거리(미터) 안에 들어오면 알아서 맞춰 넣는다. 넉넉할수록 쉽다")]
        [SerializeField] private float paymentSnapDistance = 0.07f;
        [Tooltip("카드가 처음 놓이는 자리: 투입구 앞 맞춤 자리에서 얼마나 떨어져 있는지 (카드 결제기 로컬, 오른쪽/위/앞(-))")]
        [SerializeField] private Vector3 paymentCardHomeOffset = new Vector3(0f, 0.05f, -0.09f);
        [Tooltip("휴대폰이 처음 놓이는 자리: 스캐너 위 맞춤 자리에서 얼마나 떨어져 있는지 (스캐너 로컬)")]
        [SerializeField] private Vector3 paymentPhoneHomeOffset = new Vector3(0f, 0.02f, -0.17f);
        [Tooltip("휴대폰이 처음 놓일 때 화면이 위를 보도록 뒤로 젖히는 각도 (도, 선반 기준). 위에서 보는 카메라가 바코드를 잘 보게")]
        [SerializeField] private float paymentPhoneHomeTilt = 65f;
        [Tooltip("카드가 처음에 맞는 방향(칩이 투입구 쪽)에서 90도씩 몇 칸 돌아가 나오는지. 1 = 옆으로 누운 채")]
        [SerializeField] private int paymentCardStartTurns = 1;
        [Tooltip("휴대폰이 처음에 맞는 방향(화면이 스캐너 쪽)에서 180도씩 몇 칸 돌아가 나오는지. 1 = 화면이 사용자 쪽")]
        [SerializeField] private int paymentPhoneStartTurns = 1;
        [Tooltip("카드 돌리기: 카드 가운데에서 이 거리(화면 높이 비율) 안쪽 손가락 움직임은 무시 (각도가 튀지 않게)")]
        [SerializeField] private float paymentTwistDeadZone = 0.03f;
        [Tooltip("휴대폰 뒤집기: 화면 높이만큼 쓸었을 때 도는 각도 (도). 클수록 조금만 쓸어도 뒤집힌다")]
        [SerializeField] private float paymentFlipDegreesPerScreen = 600f;
        [Tooltip("돌리다 손을 떼면 가까운 칸으로 맞춰지는 시간 (초)")]
        [SerializeField] private float paymentTurnSettleSeconds = 0.2f;
        [Tooltip("맞춤 자리로 붙는 시간 (초)")]
        [SerializeField] private float paymentSnapSeconds = 0.25f;
        [Tooltip("카드가 투입구로 들어가거나 휴대폰이 스캐너 위로 내려가는 시간 (초)")]
        [SerializeField] private float paymentFinishSeconds = 0.6f;
        [Tooltip("다 넣은 뒤 결제 중으로 기다리는 시간 (초). 이동안 스캐너 불빛이 깜빡인다")]
        [SerializeField] private float paymentHoldSeconds = 1f;
        [Tooltip("놓쳤을 때 처음 자리로 돌아가는 시간 (초)")]
        [SerializeField] private float paymentReturnSeconds = 0.3f;
        [Tooltip("스캐너 불빛 깜빡임 간격 (초)")]
        [SerializeField] private float paymentFlashInterval = 0.12f;

        [Header("Action Hint (할 동작 안내: 반투명 유령 물건)")]
        [Tooltip("유령이 스르르 나타나고 사라지는 시간 (초)")]
        [SerializeField] private float hintFadeSeconds = 0.3f;
        [Tooltip("유령 물건이 시작 자세에서 끝 자세로 움직이는 시간 (초)")]
        [SerializeField] private float hintMoveSeconds = 1.2f;
        [Tooltip("사라진 뒤 다시 나타나기까지 쉬는 시간 (초)")]
        [SerializeField] private float hintPauseSeconds = 0.4f;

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
        public float ReceiptWaitSeconds => receiptWaitSeconds;
        public float ReceiptPrintSeconds => receiptPrintSeconds;
        public float ReceiptTakeFraction => receiptTakeFraction;
        public float ReceiptPulledFraction => receiptPulledFraction;
        public float ReceiptTakeSeconds => receiptTakeSeconds;
        public float ReceiptHangSeconds => receiptHangSeconds;
        public float ReceiptToPlayerSeconds => receiptToPlayerSeconds;
        public float ReceiptToPlayerDrop => receiptToPlayerDrop;
        public float ReceiptReturnSeconds => receiptReturnSeconds;
        public float PaymentSnapDistance => paymentSnapDistance;
        public Vector3 PaymentCardHomeOffset => paymentCardHomeOffset;
        public Vector3 PaymentPhoneHomeOffset => paymentPhoneHomeOffset;
        public float PaymentPhoneHomeTilt => paymentPhoneHomeTilt;
        public int PaymentCardStartTurns => paymentCardStartTurns;
        public int PaymentPhoneStartTurns => paymentPhoneStartTurns;
        public float PaymentTwistDeadZone => paymentTwistDeadZone;
        public float PaymentFlipDegreesPerScreen => paymentFlipDegreesPerScreen;
        public float PaymentTurnSettleSeconds => paymentTurnSettleSeconds;
        public float PaymentSnapSeconds => paymentSnapSeconds;
        public float PaymentFinishSeconds => paymentFinishSeconds;
        public float PaymentHoldSeconds => paymentHoldSeconds;
        public float PaymentReturnSeconds => paymentReturnSeconds;
        public float PaymentFlashInterval => paymentFlashInterval;
        public float HintFadeSeconds => hintFadeSeconds;
        public float HintMoveSeconds => hintMoveSeconds;
        public float HintPauseSeconds => hintPauseSeconds;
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
