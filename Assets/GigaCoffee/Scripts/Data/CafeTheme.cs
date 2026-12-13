using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

namespace GigaCoffee.Data
{
    /// <summary>
    /// 기가커피 브랜드 테마 데이터 (색상, 문구, 폰트).
    /// 색상은 투썸플레이스 계열(차콜 + 레드 + 화이트 + 크림)을 기본값으로 사용한다.
    /// </summary>
    [CreateAssetMenu(fileName = "CafeTheme", menuName = "Giga Coffee/Cafe Theme")]
    public class CafeTheme : ScriptableObject
    {
        [Header("Facade")]
        [SerializeField] private Color facadeColor = new Color32(0x3A, 0x3A, 0x3C, 0xFF);
        [SerializeField] private Color facadeTrimColor = new Color32(0x26, 0x26, 0x28, 0xFF);
        [Tooltip("외벽 도장 광택. 낮을수록 무광 (매끈하지만 반사 없음)")]
        [SerializeField, Range(0f, 1f)] private float facadeSmoothness = 0.12f;
        [SerializeField] private Color upperFacadeColor = new Color32(0x8E, 0x8F, 0x93, 0xFF);
        [Tooltip("윗층 유리 색 (알파 = 불투명도, 낮을수록 투명)")]
        [SerializeField] private Color upperGlassColor = new Color32(0xA9, 0xC4, 0xD6, 0x30);
        [SerializeField, Range(0f, 1f)] private float glassSmoothness = 0.95f;

        [Header("Upper Room (2층 좌석)")]
        [Tooltip("2층 외벽/방 벽: 무광 검정 도장 금속 골판")]
        [SerializeField] private Color metalCladdingColor = new Color32(0x1F, 0x20, 0x22, 0xFF);
        [SerializeField, Range(0f, 1f)] private float metalCladdingSmoothness = 0.22f;
        [SerializeField] private Color roomFloorColor = new Color32(0x6E, 0x6D, 0x6A, 0xFF);
        [Tooltip("벽 로고 글자 색 (브랜드 레드)")]
        [SerializeField] private Color roomLogoColor = new Color32(0xD2, 0x1F, 0x26, 0xFF);
        [Tooltip("의자 가죽 색 (투썸 계열 버건디)")]
        [SerializeField] private Color chairColor = new Color32(0x7B, 0x2D, 0x2A, 0xFF);
        [SerializeField, Range(0f, 1f)] private float chairSmoothness = 0.55f;
        [SerializeField] private Color plantColor = new Color32(0x3F, 0x6B, 0x3A, 0xFF);
        [SerializeField] private Color accentRed = new Color32(0xD2, 0x1F, 0x26, 0xFF);
        [SerializeField] private Color signTextColor = Color.white;

        [Header("Interior")]
        [SerializeField] private Color interiorWallColor = new Color32(0xEE, 0xE7, 0xD8, 0xFF);
        [SerializeField] private Color interiorFloorColor = new Color32(0x6B, 0x5A, 0x4B, 0xFF);
        [SerializeField] private Color woodColor = new Color32(0xA9, 0x74, 0x4F, 0xFF);
        [SerializeField] private Color metalColor = new Color32(0x9A, 0x9C, 0xA0, 0xFF);
        [SerializeField] private Color menuBoardColor = new Color32(0x2B, 0x2B, 0x2D, 0xFF);
        [SerializeField] private Color pendantLightColor = new Color32(0xFF, 0xD9, 0xA0, 0xFF);

        [Header("Kiosk")]
        [SerializeField] private Color kioskBodyColor = new Color32(0xF4, 0xF4, 0xF2, 0xFF);
        [SerializeField] private Color kioskSlotColor = new Color32(0x22, 0x22, 0x22, 0xFF);
        [Tooltip("키오스크 측면 패널, 화면 머리, 결제 선반 (짙은 회색)")]
        [SerializeField] private Color kioskTrimColor = new Color32(0x2E, 0x2E, 0x31, 0xFF);
        [Tooltip("화면 둘레 검은 유리")]
        [SerializeField] private Color kioskGlassColor = new Color32(0x0B, 0x0C, 0x0E, 0xFF);
        [SerializeField] private Color kioskSpeakerColor = new Color32(0x3A, 0x3B, 0x3F, 0xFF);
        [SerializeField] private Color kioskLabelColor = Color.white;
        [Tooltip("영수증 종이")]
        [SerializeField] private Color receiptPaperColor = new Color32(0xF7, 0xF5, 0xEE, 0xFF);
        [Tooltip("결제 연습용 체크카드 색")]
        [SerializeField] private Color paymentCardColor = new Color32(0x2D, 0x6C, 0xC9, 0xFF);
        [Tooltip("카드 IC 칩 색")]
        [SerializeField] private Color paymentCardChipColor = new Color32(0xD9, 0xB5, 0x5B, 0xFF);
        [Tooltip("휴대폰 몸체 색")]
        [SerializeField] private Color phoneBodyColor = new Color32(0x1C, 0x1D, 0x21, 0xFF);
        [Tooltip("휴대폰 화면(바코드 바탕) 색")]
        [SerializeField] private Color phoneScreenColor = Color.white;
        [Tooltip("할 동작을 보여 주는 반투명 유령 물건 색 (알파 = 비침 정도)")]
        [SerializeField] private Color hintGhostColor = new Color(0.88f, 0.95f, 1f, 0.35f);
        [Tooltip("영수증에 찍히는 글자 색")]
        [SerializeField] private Color receiptTextColor = new Color32(0x2B, 0x21, 0x19, 0xFF);

        [Header("Kiosk Text (쉬운 한국어)")]
        [SerializeField] private string kioskCapText = "여기서 주문";
        [Tooltip("카드 결제기 (꽂기/대기 한 곳) 안내")]
        [FormerlySerializedAs("kioskCardInsertLabel")]
        [SerializeField] private string kioskCardLabel = "카드";
        [SerializeField] private string kioskScannerLabel = "바코드";
        [SerializeField] private string kioskReceiptLabel = "영수증";
        [Tooltip("인쇄된 영수증 글자. {0} 자리에 연습 주문번호가 들어간다 (TextMeshPro 서식 가능).\n" +
                 "웹 앱 결과 화면의 영수증(receipt-slip)과 같은 짜임: 가게 이름 | 연습 영수증, 점선, 주문번호, 큰 번호, 안내 문구. " +
                 "한 줄에 왼쪽/오른쪽 글자를 같이 두려고 <line-height=0>을 쓴다")]
        [SerializeField, TextArea(4, 10)] private string receiptNumberFormat =
            "<size=75%><align=left><b>해내봄 카페</b></align><line-height=0>\n</line-height><align=right><color=#6B5D52>연습 영수증</color></align></size>\n" +
            "<size=75%><color=#C9BBA8>- - - - - - - - - - - - - - - - - -</color></size>\n" +
            "<size=90%><b><color=#6B5D52>주문번호</color></b></size>\n" +
            "<size=420%><b><cspace=-0.05em>{0}번</cspace></b></size>\n" +
            "<size=82%><color=#6B5D52>실제 카페에서는 이 번호가 불리면\n음료를 받으러 가요.</color></size>";

        [Header("Street")]
        [SerializeField] private Color sidewalkColor = new Color32(0xB9, 0xB4, 0xAC, 0xFF);
        [SerializeField] private Color neighborLeftColor = new Color32(0x8A, 0x4B, 0x3A, 0xFF);
        [SerializeField] private Color neighborRightColor = new Color32(0xCF, 0xCA, 0xC2, 0xFF);
        [Tooltip("이웃 건물 창 유리 (불투명, 반사)")]
        [SerializeField] private Color windowGlassColor = new Color32(0x2E, 0x3B, 0x45, 0xFF);
        [SerializeField] private Color roadColor = new Color32(0x3C, 0x3D, 0x40, 0xFF);
        [SerializeField] private Color curbColor = new Color32(0xA8, 0xA6, 0xA0, 0xFF);
        [Tooltip("점자블록/중앙선 노랑 (도로 표준색)")]
        [SerializeField] private Color tactileColor = new Color32(0xF2, 0xC2, 0x00, 0xFF);
        [SerializeField] private Color trunkColor = new Color32(0x5A, 0x4A, 0x3C, 0xFF);
        [SerializeField] private Color treeLeafColor = new Color32(0x4F, 0x7F, 0x3A, 0xFF);
        [SerializeField] private Color treeLeafLightColor = new Color32(0x7A, 0xA8, 0x4A, 0xFF);
        [SerializeField] private Color potColor = new Color32(0xB5, 0x65, 0x3F, 0xFF);
        [SerializeField] private Color bannerLightColor = new Color32(0xFA, 0xF8, 0xF4, 0xFF);
        [SerializeField] private Color drinkSleeveColor = new Color32(0xB0, 0x7A, 0x48, 0xFF);
        [SerializeField, Range(0f, 1f)] private float drinkSmoothness = 0.9f;
        [SerializeField] private Color[] drinkIconColors =
        {
            new Color32(0x6F, 0x3B, 0x22, 0xFF),
            new Color32(0xD2, 0x1F, 0x26, 0xFF),
            new Color32(0xE8, 0xC9, 0x9B, 0xFF),
        };

        [Header("Brand Text")]
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private TMP_FontAsset signFont;
        // 메인 간판은 영어 브랜드 로고. 그 외 안내 문구는 어르신을 위해 쉬운 한국어로 작성한다.
        [SerializeField] private string brandWordLeft = "GIGA";
        [SerializeField] private string brandWordRight = "COFFEE";
        [SerializeField] private string logoText = "GC";
        [SerializeField] private string taglineLeft = "BIG SIZE";
        [SerializeField] private string taglineRight = "DOUBLE SHOT";
        [Tooltip("간판 가운데 컵 모양 로고 (SVG). 왼쪽 배너, 키오스크, 벽 글자 옆에도 같이 쓴다")]
        [SerializeField] private Sprite signLogoImage;
        [SerializeField, TextArea] private string leftBannerText = "<size=170%>빅사이즈</size>\n아메리카노\n<size=150%>2,000원</size>";
        [SerializeField] private string rightBannerTitle = "MENU";
        [SerializeField] private string[] menuBoardTitles = { "커피", "라떼", "차", "에이드" };

        public Color FacadeColor => facadeColor;
        public Color FacadeTrimColor => facadeTrimColor;
        public float FacadeSmoothness => facadeSmoothness;
        public Color UpperFacadeColor => upperFacadeColor;
        public Color UpperGlassColor => upperGlassColor;
        public float GlassSmoothness => glassSmoothness;
        public Color MetalCladdingColor => metalCladdingColor;
        public float MetalCladdingSmoothness => metalCladdingSmoothness;
        public Color RoomFloorColor => roomFloorColor;
        public Color RoomLogoColor => roomLogoColor;
        public Color ChairColor => chairColor;
        public float ChairSmoothness => chairSmoothness;
        public Color PlantColor => plantColor;
        public Color AccentRed => accentRed;
        public Color SignTextColor => signTextColor;
        public Color InteriorWallColor => interiorWallColor;
        public Color InteriorFloorColor => interiorFloorColor;
        public Color WoodColor => woodColor;
        public Color MetalColor => metalColor;
        public Color MenuBoardColor => menuBoardColor;
        public Color PendantLightColor => pendantLightColor;
        public Color KioskBodyColor => kioskBodyColor;
        public Color KioskSlotColor => kioskSlotColor;
        public Color KioskTrimColor => kioskTrimColor;
        public Color KioskGlassColor => kioskGlassColor;
        public Color KioskSpeakerColor => kioskSpeakerColor;
        public Color KioskLabelColor => kioskLabelColor;
        public Color ReceiptPaperColor => receiptPaperColor;
        public Color ReceiptTextColor => receiptTextColor;
        public Color HintGhostColor => hintGhostColor;
        public Color PaymentCardColor => paymentCardColor;
        public Color PaymentCardChipColor => paymentCardChipColor;
        public Color PhoneBodyColor => phoneBodyColor;
        public Color PhoneScreenColor => phoneScreenColor;
        public string ReceiptNumberFormat => receiptNumberFormat;
        public string KioskCapText => kioskCapText;
        public string KioskCardLabel => kioskCardLabel;
        public string KioskScannerLabel => kioskScannerLabel;
        public string KioskReceiptLabel => kioskReceiptLabel;
        public Color SidewalkColor => sidewalkColor;
        public Color NeighborLeftColor => neighborLeftColor;
        public Color NeighborRightColor => neighborRightColor;
        public Color WindowGlassColor => windowGlassColor;
        public Color RoadColor => roadColor;
        public Color CurbColor => curbColor;
        public Color TactileColor => tactileColor;
        public Color TrunkColor => trunkColor;
        public Color TreeLeafColor => treeLeafColor;
        public Color TreeLeafLightColor => treeLeafLightColor;
        public Color PotColor => potColor;
        public Color BannerLightColor => bannerLightColor;
        public Color DrinkSleeveColor => drinkSleeveColor;
        public float DrinkSmoothness => drinkSmoothness;
        public Color[] DrinkIconColors => drinkIconColors;
        public TMP_FontAsset Font => font;
        public TMP_FontAsset SignFont => signFont;
        public string BrandWordLeft => brandWordLeft;
        public string BrandWordRight => brandWordRight;
        public string LogoText => logoText;
        public string TaglineLeft => taglineLeft;
        public string TaglineRight => taglineRight;
        public Sprite SignLogoImage => signLogoImage;
        public string LeftBannerText => leftBannerText;
        public string RightBannerTitle => rightBannerTitle;
        public string[] MenuBoardTitles => menuBoardTitles;
    }
}
