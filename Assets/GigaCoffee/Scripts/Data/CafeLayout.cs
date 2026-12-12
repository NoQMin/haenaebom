using UnityEngine;

namespace GigaCoffee.Data
{
    /// <summary>
    /// 기가커피 매장 모델의 치수/배치 데이터 (단위: 미터).
    /// 매장 정면은 z = 0, 바깥(카메라 쪽)은 -z, 매장 내부는 +z 방향이다.
    /// </summary>
    [CreateAssetMenu(fileName = "CafeLayout", menuName = "Giga Coffee/Cafe Layout")]
    public class CafeLayout : ScriptableObject
    {
        [Header("Storefront")]
        [SerializeField] private float storeWidth = 6f;
        [SerializeField] private float pillarWidth = 0.35f;
        [SerializeField] private float facadeDepth = 0.3f;
        [SerializeField] private float baseStepHeight = 0.12f;
        [SerializeField] private float baseStepProtrude = 0.25f;
        [SerializeField] private float counterTopHeight = 1.05f;
        [SerializeField] private float counterTopThickness = 0.06f;
        [SerializeField] private float counterTopOverhang = 0.3f;
        [SerializeField] private float counterPanelInset = 0.12f;
        [SerializeField] private float moldingThickness = 0.05f;
        [SerializeField] private int counterPanelCount = 3;

        [Header("Sign")]
        [SerializeField] private float signBottom = 3.9f;
        [SerializeField] private float signHeight = 1.6f;
        [SerializeField] private float signDepth = 0.5f;
        [SerializeField] private float accentStripeHeight = 0.12f;
        [SerializeField] private float brandWordWidth = 2.1f;
        [SerializeField] private float brandWordHeight = 0.62f;
        [SerializeField] private float brandWordOffsetX = 1.55f;
        [SerializeField] private float brandWordOffsetY = 0.15f;
        [SerializeField] private float taglineHeight = 0.2f;
        [SerializeField] private float taglineOffsetY = -0.36f;
        [SerializeField] private Vector3 letterShadowOffset = new Vector3(0.025f, -0.025f, 0.012f);
        [Tooltip("간판 가운데 로고 그림이 들어갈 영역 (가로, 세로). 비율은 그림 원본을 따른다")]
        [SerializeField] private Vector2 signLogoSize = new Vector2(1.0f, 1.18f);
        [Tooltip("로고가 간판 면에서 떠 있는 거리 (m). 실제 그림자가 생겨 튀어나와 보인다")]
        [SerializeField] private float signLogoRelief = 0.03f;
        [Tooltip("로고 입체 텍스처 높이 (px)")]
        [SerializeField] private int signLogoTextureHeight = 512;
        [Tooltip("로고 베벨(둥근 모서리 경사) 폭, 텍스처 높이 대비 비율")]
        [Range(0.005f, 0.1f)]
        [SerializeField] private float signLogoBevelRatio = 0.03f;
        [Tooltip("로고 베벨 노멀 세기 (머티리얼 _BumpScale)")]
        [SerializeField] private float signLogoBumpScale = 1.2f;

        [Header("Awning")]
        [SerializeField] private float awningDepth = 1.1f;
        [SerializeField] private float awningThickness = 0.06f;
        [SerializeField] private float awningAngle = 18f;
        [SerializeField] private float awningValanceHeight = 0.18f;

        [Header("Upper Building")]
        [SerializeField] private float buildingHeight = 9.3f;
        [SerializeField] private float upperWindowMargin = 0.5f;
        [Tooltip("창 아래 여백. 작을수록 밖에서 방 안(테이블)이 잘 보인다")]
        [SerializeField] private float upperWindowBottomMargin = 0.12f;
        [SerializeField] private float upperWindowFrameWidth = 0.06f;
        [SerializeField] private int upperWindowMullions = 2;

        [Header("Upper Room (2층 좌석, 방 바닥 기준 좌표)")]
        [SerializeField] private float roomFloorThickness = 0.12f;
        [SerializeField] private float roomWallThickness = 0.1f;
        [Tooltip("벽 로고 중심 (x, 바닥에서 높이)")]
        [SerializeField] private Vector2 roomLogoCenter = new Vector2(1.01f, 2.05f);
        [SerializeField] private Vector2 roomLogoSize = new Vector2(2.6f, 1.5f);
        [Tooltip("벽 글자 왼쪽 컵 로고 높이 (m)")]
        [SerializeField] private float roomLogoMarkHeight = 1.35f;
        [Tooltip("컵 로고와 글자 사이 간격 (m)")]
        [SerializeField] private float roomLogoMarkGap = 0.2f;
        [SerializeField] private float brickColumnWidth = 0.45f;
        [SerializeField] private float brickColumnDepth = 0.25f;
        [Tooltip("테이블 위치 (x, 창에서 안쪽 거리 z)")]
        [SerializeField] private Vector2[] tablePositions = { new Vector2(-1.0f, 1.7f), new Vector2(0.9f, 2.3f) };
        [SerializeField] private float tableTopRadius = 0.33f;
        [SerializeField] private float tableHeight = 0.74f;
        [SerializeField] private float tableTopThickness = 0.05f;
        [SerializeField] private float tablePoleRadius = 0.035f;
        [SerializeField] private float tableBaseRadius = 0.22f;
        [SerializeField] private float tableBaseHeight = 0.03f;
        [Tooltip("테이블 중심에서 의자까지 가로 거리")]
        [SerializeField] private float chairOffset = 0.62f;
        [SerializeField] private Vector3 chairSeatSize = new Vector3(0.44f, 0.07f, 0.42f);
        [SerializeField] private float chairSeatHeight = 0.46f;
        [SerializeField] private Vector3 chairBackSize = new Vector3(0.42f, 0.34f, 0.05f);
        [SerializeField] private float chairBackTilt = 10f;
        [SerializeField] private float chairLegThickness = 0.025f;

        [Header("Interior")]
        [SerializeField] private float interiorDepth = 3.5f;
        [SerializeField] private float interiorHeight = 4.2f;
        [SerializeField] private float backCounterHeight = 0.95f;
        [SerializeField] private float backCounterDepth = 0.6f;
        [SerializeField] private Vector3 espressoMachineSize = new Vector3(0.8f, 0.5f, 0.45f);
        [SerializeField] private Vector2 menuBoardSize = new Vector2(1.0f, 0.75f);
        [SerializeField] private float menuBoardCenterY = 2.6f;
        [SerializeField] private float menuBoardGap = 0.2f;
        [SerializeField] private int menuBoardLineCount = 5;
        [SerializeField] private int pendantCount = 3;
        [SerializeField] private float pendantDrop = 0.9f;
        [SerializeField] private float pendantBulbRadius = 0.09f;
        [SerializeField] private float pendantLightIntensity = 2.5f;
        [SerializeField] private float pendantLightRange = 3f;
        [SerializeField] private float pendantZ = 1.4f;

        [Header("Kiosk (바닥형, 보도 위)")]
        [SerializeField] private KioskLayout kiosk = new KioskLayout();

        [Header("Street")]
        [SerializeField] private float sidewalkDepth = 8f;
        [SerializeField] private float sidewalkThickness = 0.1f;
        [Tooltip("이웃 건물 한 채의 폭")]
        [SerializeField] private float neighborWidth = 6f;
        [Tooltip("매장 한쪽에 늘어선 이웃 건물 수. 인도/도로 폭은 이 건물 줄 전체 폭을 따라간다")]
        [SerializeField, Min(1)] private int neighborBuildingsPerSide = 5;

        [Header("Street Dressing (참고: 서울 골목 카페 거리)")]
        [SerializeField] private float roadDepth = 18f;
        [SerializeField] private float curbWidth = 0.25f;
        [SerializeField] private float curbHeight = 0.15f;
        [SerializeField] private float roadMarkThickness = 0.005f;
        [SerializeField] private float laneLineWidth = 0.12f;
        [SerializeField] private float laneLineGap = 0.12f;
        [SerializeField] private float crosswalkCenterX = -1.5f;
        [SerializeField] private float crosswalkWidth = 3f;
        [SerializeField] private float crosswalkStripeDepth = 0.45f;
        [SerializeField] private float crosswalkStripeGap = 0.45f;
        [Tooltip("점자블록 줄 중심 z (건물 앞 = 0)")]
        [SerializeField] private float tactileCenterZ = -3.6f;
        [SerializeField] private float tactileWidth = 0.3f;
        [SerializeField] private float tactileHeight = 0.012f;
        [SerializeField] private float bollardSpacing = 1.6f;
        [SerializeField] private float bollardRadius = 0.07f;
        [SerializeField] private float bollardHeight = 0.85f;
        [SerializeField] private float bollardInsetFromCurb = 0.35f;
        [Tooltip("가로수 위치 (x, z)")]
        [SerializeField] private Vector2[] treePositions = { new Vector2(-6.8f, -7.2f), new Vector2(6.8f, -7.2f) };
        [Tooltip("가로수 모델 프리팹 (순서대로 번갈아 사용). 비어 있으면 기본 도형 나무를 만든다")]
        [SerializeField] private GameObject[] treePrefabs;
        [Tooltip("나무 프리팹 크기 배수 (비율 유지)")]
        [SerializeField] private float treePrefabScale = 1.8f;
        [SerializeField] private float trunkRadius = 0.12f;
        [SerializeField] private float trunkHeight = 3.2f;
        [SerializeField] private float canopyRadius = 1.6f;
        [SerializeField] private int canopyBlobCount = 14;
        [SerializeField] private float canopyBlobSize = 1.2f;
        [SerializeField] private float treePitSize = 1.0f;
        [Tooltip("야외 좌석(테이블+의자+파라솔) 위치 (x, z)")]
        [SerializeField] private Vector2 outdoorSeatPosition = new Vector2(-5.036f, -2.116f);
        [Tooltip("야외 좌석 회전 (y축, 도)")]
        [SerializeField] private float outdoorSeatRotation = 29.6f;
        [SerializeField] private float parasolHeight = 2.2f;
        [SerializeField] private float parasolRadius = 0.95f;
        [SerializeField] private float parasolCanopyHeight = 0.45f;
        [Tooltip("화분 위치 (x, z)")]
        [SerializeField] private Vector2[] planterPositions = { };
        [SerializeField] private float planterRadius = 0.25f;
        [SerializeField] private float planterHeight = 0.5f;
        [SerializeField] private float shrubSize = 0.55f;
        [SerializeField] private int flowersPerPlanter = 4;
        [Tooltip("이웃 건물 창 크기")]
        [SerializeField] private Vector2 neighborWindowSize = new Vector2(1.1f, 1.4f);
        [Tooltip("이웃 건물 창 줄 높이 (창 중심 y)")]
        [SerializeField] private float[] neighborWindowRows = { 3.05f, 7.3f };
        [SerializeField] private int neighborWindowColumns = 3;
        [SerializeField] private float neighborWindowFrame = 0.07f;
        [Tooltip("이웃 건물 창 텍스처 해상도 (미터당 픽셀). 창은 메쉬 대신 구운 텍스처 한 장을 모든 창에 같이 쓴다")]
        [SerializeField] private float neighborWindowTexelsPerMeter = 256f;
        [Tooltip("창틀/창턱/유리 가장자리 경사 폭 (미터)")]
        [SerializeField] private float neighborWindowBevel = 0.025f;
        [Tooltip("창 노멀맵 세기")]
        [SerializeField] private float neighborWindowBumpScale = 1f;

        [Header("Banners")]
        [SerializeField] private Vector2 bannerSize = new Vector2(1.1f, 2.4f);
        [SerializeField] private float bannerBottom = 0.25f;
        [SerializeField] private float bannerOffsetFromStoreEdge = 0f;
        [SerializeField] private float bannerOffsetZ = -1.0f;
        [SerializeField] private float bannerThickness = 0.03f;
        [SerializeField] private Vector3 bannerBaseSize = new Vector3(0.9f, 0.1f, 0.4f);
        [SerializeField] private float drinkIconSize = 0.22f;
        [SerializeField] private int drinkIconRows = 3;
        [Tooltip("오른쪽 배너 제목과 음료 컵 사이 구분선 길이 (배너 폭 대비 비율)")]
        [SerializeField, Range(0.1f, 1f)] private float bannerDividerWidthRatio = 0.7f;
        [Tooltip("구분선 두께 (미터)")]
        [SerializeField] private float bannerDividerThickness = 0.012f;
        // 아래 값들은 음료 컵 높이(drinkIconSize) 기준 비율
        [SerializeField, Range(0.3f, 1f)] private float drinkCupTaper = 0.75f;
        [SerializeField] private float drinkSleeveHeight = 0.34f;
        [SerializeField] private float drinkSleeveCenter = -0.04f;
        [SerializeField] private float drinkSleeveThickness = 0.04f;
        [SerializeField] private float drinkLidHeight = 0.07f;
        [SerializeField] private float drinkLidOverhang = 0.06f;
        [SerializeField] private float drinkDomeHeight = 0.16f;
        [SerializeField, Range(0.1f, 0.9f)] private float bannerTextAreaRatio = 0.4f;
        [SerializeField] private float bannerImagePadding = 0.12f;

        [Header("Staging")]
        [SerializeField] private Vector3 cameraFrameCenter = new Vector3(0f, 4.45f, 0f);
        [SerializeField] private Vector2 cameraFrameSize = new Vector2(8.6f, 9.5f);
        [SerializeField] private Vector3 cameraEuler = new Vector3(0f, 0f, 0f);
        [SerializeField] private float cameraFieldOfView = 40f;

        public float StoreWidth => storeWidth;
        public float PillarWidth => pillarWidth;
        public float FacadeDepth => facadeDepth;
        public float BaseStepHeight => baseStepHeight;
        public float BaseStepProtrude => baseStepProtrude;
        public float CounterTopHeight => counterTopHeight;
        public float CounterTopThickness => counterTopThickness;
        public float CounterTopOverhang => counterTopOverhang;
        public float CounterPanelInset => counterPanelInset;
        public float MoldingThickness => moldingThickness;
        public int CounterPanelCount => counterPanelCount;
        public float SignBottom => signBottom;
        public float SignHeight => signHeight;
        public float SignDepth => signDepth;
        public float AccentStripeHeight => accentStripeHeight;
        public float BrandWordWidth => brandWordWidth;
        public float BrandWordHeight => brandWordHeight;
        public float BrandWordOffsetX => brandWordOffsetX;
        public float BrandWordOffsetY => brandWordOffsetY;
        public float TaglineHeight => taglineHeight;
        public float TaglineOffsetY => taglineOffsetY;
        public Vector3 LetterShadowOffset => letterShadowOffset;
        public Vector2 SignLogoSize => signLogoSize;
        public float SignLogoRelief => signLogoRelief;
        public int SignLogoTextureHeight => signLogoTextureHeight;
        public float SignLogoBevelRatio => signLogoBevelRatio;
        public float SignLogoBumpScale => signLogoBumpScale;
        public float AwningDepth => awningDepth;
        public float AwningThickness => awningThickness;
        public float AwningAngle => awningAngle;
        public float AwningValanceHeight => awningValanceHeight;
        public float BuildingHeight => buildingHeight;
        public float UpperWindowMargin => upperWindowMargin;
        public float UpperWindowBottomMargin => upperWindowBottomMargin;
        public float UpperWindowFrameWidth => upperWindowFrameWidth;
        public int UpperWindowMullions => upperWindowMullions;
        public float RoomFloorThickness => roomFloorThickness;
        public float RoomWallThickness => roomWallThickness;
        public Vector2 RoomLogoCenter => roomLogoCenter;
        public Vector2 RoomLogoSize => roomLogoSize;
        public float RoomLogoMarkHeight => roomLogoMarkHeight;
        public float RoomLogoMarkGap => roomLogoMarkGap;
        public float BrickColumnWidth => brickColumnWidth;
        public float BrickColumnDepth => brickColumnDepth;
        public Vector2[] TablePositions => tablePositions;
        public float TableTopRadius => tableTopRadius;
        public float TableHeight => tableHeight;
        public float TableTopThickness => tableTopThickness;
        public float TablePoleRadius => tablePoleRadius;
        public float TableBaseRadius => tableBaseRadius;
        public float TableBaseHeight => tableBaseHeight;
        public float ChairOffset => chairOffset;
        public Vector3 ChairSeatSize => chairSeatSize;
        public float ChairSeatHeight => chairSeatHeight;
        public Vector3 ChairBackSize => chairBackSize;
        public float ChairBackTilt => chairBackTilt;
        public float ChairLegThickness => chairLegThickness;
        public float InteriorDepth => interiorDepth;
        public float InteriorHeight => interiorHeight;
        public float BackCounterHeight => backCounterHeight;
        public float BackCounterDepth => backCounterDepth;
        public Vector3 EspressoMachineSize => espressoMachineSize;
        public Vector2 MenuBoardSize => menuBoardSize;
        public float MenuBoardCenterY => menuBoardCenterY;
        public float MenuBoardGap => menuBoardGap;
        public int MenuBoardLineCount => menuBoardLineCount;
        public int PendantCount => pendantCount;
        public float PendantDrop => pendantDrop;
        public float PendantBulbRadius => pendantBulbRadius;
        public float PendantLightIntensity => pendantLightIntensity;
        public float PendantLightRange => pendantLightRange;
        public float PendantZ => pendantZ;
        public KioskLayout Kiosk => kiosk;
        /// <summary>인도/도로 폭: 매장 + 양쪽 이웃 건물 줄 전체.</summary>
        public float SidewalkWidth => storeWidth + 2f * neighborBuildingsPerSide * neighborWidth;
        public int NeighborBuildingsPerSide => neighborBuildingsPerSide;
        /// <summary>side(-1 왼쪽, +1 오른쪽) 쪽 index번째(매장에서 가까운 순) 이웃 건물 중심 x.</summary>
        public float NeighborCenterX(float side, int index) => side * (storeWidth * 0.5f + neighborWidth * (index + 0.5f));
        public float SidewalkDepth => sidewalkDepth;
        public float SidewalkThickness => sidewalkThickness;
        public float NeighborWidth => neighborWidth;
        public float RoadDepth => roadDepth;
        public float CurbWidth => curbWidth;
        public float CurbHeight => curbHeight;
        public float RoadMarkThickness => roadMarkThickness;
        public float LaneLineWidth => laneLineWidth;
        public float LaneLineGap => laneLineGap;
        public float CrosswalkCenterX => crosswalkCenterX;
        public float CrosswalkWidth => crosswalkWidth;
        public float CrosswalkStripeDepth => crosswalkStripeDepth;
        public float CrosswalkStripeGap => crosswalkStripeGap;
        public float TactileCenterZ => tactileCenterZ;
        public float TactileWidth => tactileWidth;
        public float TactileHeight => tactileHeight;
        public float BollardSpacing => bollardSpacing;
        public float BollardRadius => bollardRadius;
        public float BollardHeight => bollardHeight;
        public float BollardInsetFromCurb => bollardInsetFromCurb;
        public Vector2[] TreePositions => treePositions;
        public GameObject[] TreePrefabs => treePrefabs;
        public float TreePrefabScale => treePrefabScale;
        public float TrunkRadius => trunkRadius;
        public float TrunkHeight => trunkHeight;
        public float CanopyRadius => canopyRadius;
        public int CanopyBlobCount => canopyBlobCount;
        public float CanopyBlobSize => canopyBlobSize;
        public float TreePitSize => treePitSize;
        public Vector2 OutdoorSeatPosition => outdoorSeatPosition;
        public float OutdoorSeatRotation => outdoorSeatRotation;
        public float ParasolHeight => parasolHeight;
        public float ParasolRadius => parasolRadius;
        public float ParasolCanopyHeight => parasolCanopyHeight;
        public Vector2[] PlanterPositions => planterPositions;
        public float PlanterRadius => planterRadius;
        public float PlanterHeight => planterHeight;
        public float ShrubSize => shrubSize;
        public int FlowersPerPlanter => flowersPerPlanter;
        public Vector2 NeighborWindowSize => neighborWindowSize;
        public float[] NeighborWindowRows => neighborWindowRows;
        public int NeighborWindowColumns => neighborWindowColumns;
        public float NeighborWindowFrame => neighborWindowFrame;
        public float NeighborWindowTexelsPerMeter => neighborWindowTexelsPerMeter;
        public float NeighborWindowBevel => neighborWindowBevel;
        public float NeighborWindowBumpScale => neighborWindowBumpScale;
        public Vector2 BannerSize => bannerSize;
        public float BannerBottom => bannerBottom;
        public float BannerOffsetFromStoreEdge => bannerOffsetFromStoreEdge;
        public float BannerOffsetZ => bannerOffsetZ;
        public float BannerThickness => bannerThickness;
        public Vector3 BannerBaseSize => bannerBaseSize;
        public float DrinkIconSize => drinkIconSize;
        public int DrinkIconRows => drinkIconRows;
        public float BannerDividerWidthRatio => bannerDividerWidthRatio;
        public float BannerDividerThickness => bannerDividerThickness;
        public float DrinkCupTaper => drinkCupTaper;
        public float DrinkSleeveHeight => drinkSleeveHeight;
        public float DrinkSleeveCenter => drinkSleeveCenter;
        public float DrinkSleeveThickness => drinkSleeveThickness;
        public float DrinkLidHeight => drinkLidHeight;
        public float DrinkLidOverhang => drinkLidOverhang;
        public float DrinkDomeHeight => drinkDomeHeight;
        public float BannerTextAreaRatio => bannerTextAreaRatio;
        public float BannerImagePadding => bannerImagePadding;
        public Vector3 CameraFrameCenter => cameraFrameCenter;
        public Vector2 CameraFrameSize => cameraFrameSize;
        public Vector3 CameraEuler => cameraEuler;
        public float CameraFieldOfView => cameraFieldOfView;
    }
}
