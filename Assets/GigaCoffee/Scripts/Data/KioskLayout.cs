using System;
using UnityEngine;

namespace GigaCoffee.Data
{
    /// <summary>
    /// 바닥에 세우는 주문 키오스크의 치수 (단위 m). 키오스크 기준점은 바닥 가운데, 앞면은 -z.
    /// 아래부터: 받침대 → 하부 캐비닛(문, 통풍구, 로고) → 기울어진 결제 선반(카드 결제기, 영수증 출력기,
    /// 바코드 스캐너) → 화면 머리(검은 유리, 화면 자리, 카메라, 스피커) → 빨간 상단 캡(로고, 안내 문구).
    /// </summary>
    [Serializable]
    public class KioskLayout
    {
        [Header("Placement")]
        [Tooltip("보도 위 위치 (x, z). 매장 앞면은 z = 0 쪽")]
        [SerializeField] private Vector2 position = new Vector2(1.75f, -1.0f);
        [SerializeField] private float rotationY = 0f;
        [Tooltip("키오스크 전체 크기 배수 (아래 치수는 배수 1 기준). 1.5면 입간판과 비슷한 높이")]
        [SerializeField] private float scale = 1.7f;

        [Header("Shape")]
        [Tooltip("모든 몸체 모서리의 둥근 반지름")]
        [SerializeField] private float cornerRadius = 0.018f;
        [Tooltip("둥근 모서리 분할 수 (클수록 매끈, 메쉬 증가)")]
        [SerializeField, Range(1, 8)] private int cornerSegments = 4;
        [SerializeField] private Vector3 baseSize = new Vector3(0.52f, 0.05f, 0.42f);
        [SerializeField] private Vector3 cabinetSize = new Vector3(0.46f, 0.75f, 0.30f);
        [Tooltip("캐비닛 양옆 짙은색 측면 패널 두께")]
        [SerializeField] private float sidePanelThickness = 0.012f;
        [SerializeField] private Vector3 headSize = new Vector3(0.50f, 0.82f, 0.10f);
        [Tooltip("화면 머리 중심 z (캐비닛 중심 기준, 음수면 앞으로)")]
        [SerializeField] private float headCenterZ = -0.06f;
        [SerializeField] private float capHeight = 0.10f;

        [Header("Screen")]
        [Tooltip("머리 앞면 가장자리에서 검은 유리까지 여백")]
        [SerializeField] private float glassMargin = 0.012f;
        [Tooltip("화면 자리 크기 (iframe이 겹칠 사각형)")]
        [SerializeField] private Vector2 displaySize = new Vector2(0.40f, 0.64f);
        [Tooltip("화면 중심의 머리 중심 대비 높이 (아래 스피커 자리를 넓게)")]
        [SerializeField] private float displayOffsetY = 0.04f;
        [SerializeField] private float cameraRadius = 0.006f;
        [Tooltip("스피커 구멍 격자 (열, 행)")]
        [SerializeField] private Vector2Int speakerGrid = new Vector2Int(8, 3);
        [SerializeField] private float speakerDotSize = 0.004f;
        [SerializeField] private float speakerDotSpacing = 0.009f;

        [Header("Payment Shelf")]
        [Tooltip("결제 선반 (폭, 두께, 앞으로 나온 길이)")]
        [SerializeField] private Vector3 shelfSize = new Vector3(0.46f, 0.035f, 0.17f);
        [Tooltip("결제 선반이 앞쪽으로 내려가는 각도 (도)")]
        [SerializeField] private float shelfTilt = 28f;
        [Tooltip("선반 위 세 부품(카드 결제기, 영수증 출력기, 스캐너)의 가로 간격")]
        [SerializeField] private float shelfItemSpacing = 0.15f;
        [Tooltip("카드 결제기: 윗면에 카드를 대고, 앞면 틈에 카드를 꽂는다")]
        [SerializeField] private Vector3 cardTerminalSize = new Vector3(0.12f, 0.04f, 0.075f);
        [SerializeField] private Vector2 cardSlotSize = new Vector2(0.085f, 0.006f);
        [Tooltip("영수증 출력기 몸체")]
        [SerializeField] private Vector3 receiptPrinterSize = new Vector3(0.12f, 0.035f, 0.07f);
        [Tooltip("인쇄되어 나오는 영수증 종이 (폭, 길이)")]
        [SerializeField] private Vector2 receiptPaperSize = new Vector2(0.075f, 0.11f);
        [Tooltip("영수증 종이가 선반 면에서 앞(+)/뒤(-)로 기운 각도 (도). 선반이 앞으로 기울어 있으므로 음수면 종이가 세워져 위에서 글자가 잘 보인다")]
        [SerializeField] private float receiptPaperLean = -38f;
        [SerializeField] private Vector3 scannerSize = new Vector3(0.075f, 0.02f, 0.055f);

        [Header("Payment Items (결제 연습용 체크카드, 휴대폰)")]
        [Tooltip("체크카드 (짧은 변 폭, 두께, 긴 변). 짧은 변부터 투입구에 꽂는다")]
        [SerializeField] private Vector3 paymentCardSize = new Vector3(0.054f, 0.0012f, 0.0856f);
        [Tooltip("카드 IC 칩 (폭, 길이)")]
        [SerializeField] private Vector2 paymentCardChipSize = new Vector2(0.011f, 0.009f);
        [Tooltip("휴대폰 (폭, 높이, 두께)")]
        [SerializeField] private Vector3 phoneSize = new Vector3(0.072f, 0.15f, 0.008f);
        [Tooltip("휴대폰 화면 테두리 폭")]
        [SerializeField] private float phoneBezel = 0.004f;
        [Tooltip("휴대폰 화면 속 결제 바코드 영역 (폭, 높이)")]
        [SerializeField] private Vector2 phoneBarcodeSize = new Vector2(0.056f, 0.03f);
        [Tooltip("바코드 막대 수")]
        [SerializeField, Min(4)] private int phoneBarcodeBars = 30;
        [SerializeField] private float scannerEmission = 2f;
        [Tooltip("선반 위 안내 글자 높이")]
        [SerializeField] private float shelfLabelHeight = 0.02f;

        [Header("Texture Details (홈, 구멍을 메쉬 대신 텍스처로)")]
        [Tooltip("홈/구멍 텍스처 해상도 (키오스크 크기 1배 기준, 미터당 픽셀)")]
        [SerializeField] private float detailTexelsPerMeter = 2000f;
        [Tooltip("홈 가장자리 경사 폭 (미터)")]
        [SerializeField] private float detailBevel = 0.001f;
        [Tooltip("홈 노멀맵 세기")]
        [SerializeField] private float detailBumpScale = 1f;

        [Header("Cabinet Details")]
        [Tooltip("점검 문 테두리: 캐비닛 앞면 가장자리 여백, 위/아래 높이(받침대 위 기준), 홈 폭")]
        [SerializeField] private float doorInset = 0.03f;
        [SerializeField] private Vector2 doorRange = new Vector2(0.06f, 0.56f);
        [SerializeField] private float seamWidth = 0.004f;
        [SerializeField] private float keyholeRadius = 0.008f;
        [Tooltip("통풍구 슬롯 개수, 크기, 간격, 첫 슬롯 높이(받침대 위 기준)")]
        [SerializeField] private int ventSlotCount = 6;
        [SerializeField] private Vector2 ventSlotSize = new Vector2(0.24f, 0.007f);
        [SerializeField] private float ventSlotSpacing = 0.02f;
        [SerializeField] private float ventBottom = 0.10f;
        [SerializeField] private float doorLogoHeight = 0.16f;
        [Tooltip("문 로고 중심 높이 (받침대 위 기준)")]
        [SerializeField] private float doorLogoY = 0.40f;

        [Header("Cap")]
        [SerializeField] private float capLogoHeight = 0.075f;
        [SerializeField] private Vector2 capTextSize = new Vector2(0.30f, 0.05f);

        public Vector2 Position => position;
        public float RotationY => rotationY;
        public float Scale => scale;
        public float CornerRadius => cornerRadius;
        public int CornerSegments => cornerSegments;
        public Vector3 BaseSize => baseSize;
        public Vector3 CabinetSize => cabinetSize;
        public float SidePanelThickness => sidePanelThickness;
        public Vector3 HeadSize => headSize;
        public float HeadCenterZ => headCenterZ;
        public float CapHeight => capHeight;
        public float GlassMargin => glassMargin;
        public Vector2 DisplaySize => displaySize;
        public float DisplayOffsetY => displayOffsetY;
        public float CameraRadius => cameraRadius;
        public Vector2Int SpeakerGrid => speakerGrid;
        public float SpeakerDotSize => speakerDotSize;
        public float SpeakerDotSpacing => speakerDotSpacing;
        public Vector3 ShelfSize => shelfSize;
        public float ShelfTilt => shelfTilt;
        public float ShelfItemSpacing => shelfItemSpacing;
        public Vector3 CardTerminalSize => cardTerminalSize;
        public Vector2 CardSlotSize => cardSlotSize;
        public Vector3 ReceiptPrinterSize => receiptPrinterSize;
        public Vector2 ReceiptPaperSize => receiptPaperSize;
        public float ReceiptPaperLean => receiptPaperLean;
        public Vector3 ScannerSize => scannerSize;
        public Vector3 PaymentCardSize => paymentCardSize;
        public Vector2 PaymentCardChipSize => paymentCardChipSize;
        public Vector3 PhoneSize => phoneSize;
        public float PhoneBezel => phoneBezel;
        public Vector2 PhoneBarcodeSize => phoneBarcodeSize;
        public int PhoneBarcodeBars => phoneBarcodeBars;
        public float ScannerEmission => scannerEmission;
        public float ShelfLabelHeight => shelfLabelHeight;
        public float DoorInset => doorInset;
        public Vector2 DoorRange => doorRange;
        public float DetailTexelsPerMeter => detailTexelsPerMeter;
        public float DetailBevel => detailBevel;
        public float DetailBumpScale => detailBumpScale;
        public float SeamWidth => seamWidth;
        public float KeyholeRadius => keyholeRadius;
        public int VentSlotCount => ventSlotCount;
        public Vector2 VentSlotSize => ventSlotSize;
        public float VentSlotSpacing => ventSlotSpacing;
        public float VentBottom => ventBottom;
        public float DoorLogoHeight => doorLogoHeight;
        public float DoorLogoY => doorLogoY;
        public float CapLogoHeight => capLogoHeight;
        public Vector2 CapTextSize => capTextSize;
    }
}
