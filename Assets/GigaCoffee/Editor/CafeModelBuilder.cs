using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using GigaCoffee.Data;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace GigaCoffee.EditorTools
{
    /// <summary>
    /// 기가커피 매장 모델을 기본 도형(Primitive)으로 생성하는 에디터 빌더.
    /// CafeTheme(색/문구)과 CafeLayout(치수)만 읽어서 프리팹과 씬을 다시 만든다.
    /// 값 조정은 SO 에셋에서 하고, 메뉴 "Giga Coffee/Build Cafe Model"로 재생성한다.
    /// </summary>
    public static partial class CafeModelBuilder
    {
        private const string RootFolder = "Assets/GigaCoffee";
        private const string DataFolder = RootFolder + "/Data";
        private const string MaterialFolder = RootFolder + "/Materials";
        private const string MeshFolder = RootFolder + "/Meshes";
        private const int CupMeshSegments = 32;
        // 음료 컵 윗지름 = 컵 높이 x 이 비율
        private const float DrinkCupWidthRatio = 0.7f;
        private const string PrefabFolder = RootFolder + "/Prefabs";
        private const string SceneFolder = RootFolder + "/Scenes";
        private const string ThemePath = DataFolder + "/CafeTheme.asset";
        private const string LayoutPath = DataFolder + "/CafeLayout.asset";
        private const string LightingPath = DataFolder + "/CafeLighting.asset";
        private const string LightingSettingsPath = DataFolder + "/GigaCoffee.lighting";
        private const string PostProfilePath = DataFolder + "/GigaCoffeePost.asset";
        private const string SurfacesPath = DataFolder + "/CafeSurfaces.asset";
        private const string IntroPath = DataFolder + "/KioskIntroSettings.asset";
        private const string DofProfilePath = DataFolder + "/KioskDofPost.asset";
        private const string TextureFolder = RootFolder + "/Textures";
        private const string BoxMeshContainerPath = RootFolder + "/Meshes/Boxes.asset";
        private const string PrefabPath = PrefabFolder + "/GigaCoffeeStore.prefab";
        private const string ScenePath = SceneFolder + "/Kiosk.unity";
        private const string SignLogoImagePath = RootFolder + "/Art/GigaCoffeeLogo.svg";
        // 간판 로고 재질: 반광 도장 느낌, 알파 경계값
        private const float LogoSmoothness = 0.45f;
        private const float LogoAlphaCutoff = 0.5f;
        // 디테일 텍스처 모양 높이: 파인 홈(-), 튀어나온 부분(+). 노멀맵 경사 방향만 정한다 (크기는 bumpScale).
        private const float Inset = -1f;
        private const float Raised = 1f;
        private const int SvgTextureSize = 512;
        private const int SvgSampleCount = 4;
        private const string LitShaderName = "Universal Render Pipeline/Lit";
        private const string BodyFontSourcePath = RootFolder + "/Fonts/Pretendard-Bold.ttf";
        private const string BodyFontAssetPath = RootFolder + "/Fonts/Pretendard-Bold SDF.asset";
        private const string SignFontSourcePath = RootFolder + "/Fonts/Montserrat-ExtraBold.ttf";
        private const string SignFontAssetPath = RootFolder + "/Fonts/Montserrat-ExtraBold SDF.asset";
        private const int FontSamplingSize = 90;
        private const int FontPadding = 9;
        private static readonly int[] FontAtlasSizes = { 256, 512, 1024, 2048, 4096 };
        // 가격 등 숫자 표시에 항상 필요한 기본 글자.
        private const string BaseCharacters = "0123456789 ,.";

        // 텍스트는 사각형 영역에 맞춰 자동 크기 조절하므로 상한만 크게 둔다.
        private const float AutoSizeMax = 200f;
        // 겹치는 면이 깜빡이지 않도록 띄우는 최소 간격.
        private const float SurfaceGap = 0.005f;

        private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Mesh> MeshCache = new Dictionary<string, Mesh>();
        private static readonly Dictionary<string, Mesh> BoxCache = new Dictionary<string, Mesh>();
        private static Mesh boxContainer;
        private static CafeSurfaces surfaces;

        [MenuItem("Giga Coffee/Regenerate Surface Textures")]
        public static void RegenerateSurfaceTexturesFromMenu()
        {
            SurfaceTextureGenerator.EnsureTextures(LoadOrCreate<CafeSurfaces>(SurfacesPath), TextureFolder, true);
            AssetDatabase.SaveAssets();
            Debug.Log("Giga Coffee: 표면 텍스처를 다시 만들었습니다. Build Cafe Model을 실행하면 적용됩니다.");
        }

        [MenuItem("Giga Coffee/Build Cafe Model")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Debug.Log(Build());
        }

        /// <summary>
        /// 테마/레이아웃 에셋을 준비하고 매장 프리팹과 씬을 생성한다. CLI에서도 호출 가능.
        /// </summary>
        public static string Build()
        {
            EnsureFolders();
            var theme = LoadOrCreate<CafeTheme>(ThemePath);
            var layout = LoadOrCreate<CafeLayout>(LayoutPath);
            var lighting = LoadOrCreate<CafeLighting>(LightingPath);
            EnsureLightingAssets(lighting);
            surfaces = LoadOrCreate<CafeSurfaces>(SurfacesPath);
            SurfaceTextureGenerator.EnsureTextures(surfaces, TextureFolder, false);
            PrepareFonts(theme);
            AssignDefaultImages(theme);
            MaterialCache.Clear();
            MeshCache.Clear();
            ResetBoxMeshes();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var store = BuildStore(theme, layout, lighting);
            MarkStaticForBaking(store);
            PrefabUtility.SaveAsPrefabAssetAndConnect(store, PrefabPath, InteractionMode.AutomatedAction);
            StageScene(layout, lighting);
            StageIntro(store, layout, LoadOrCreate<KioskIntroSettings>(IntroPath));
            ApplyPipelineQuality(lighting);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            StartLightBake();
            return $"Giga Coffee built: {PrefabPath}, {ScenePath} (lightmap bake started)";
        }

        // ───────────────────────── 조명 굽기 ─────────────────────────

        /// <summary>
        /// 라이트맵/반사 프로브를 비동기로 굽고, 끝나면 씬을 저장한다. (씬을 다시 만들면 다시 구워야 한다)
        /// </summary>
        private static void StartLightBake()
        {
            Lightmapping.bakeCompleted -= OnBakeCompleted;
            Lightmapping.bakeCompleted += OnBakeCompleted;
            if (!Lightmapping.BakeAsync()) Debug.LogWarning("라이트맵 굽기를 시작하지 못했습니다.");
        }

        private static void OnBakeCompleted()
        {
            Lightmapping.bakeCompleted -= OnBakeCompleted;
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            Debug.Log("Giga Coffee: 조명 굽기 완료, 씬 저장됨");
        }

        /// <summary>
        /// 움직이지 않는 매장 메쉬를 라이트맵/반사 프로브/배칭 대상으로 표시한다.
        /// TextMeshPro 글자는 반투명이라 제외한다.
        /// </summary>
        private static void MarkStaticForBaking(GameObject root)
        {
            const StaticEditorFlags flags = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
                                            StaticEditorFlags.ReflectionProbeStatic;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.GetComponent<TMP_Text>() != null) continue;
                // 유리 같은 반투명 재질은 빛을 가리지 않도록 굽기에서 뺀다.
                if (r.sharedMaterial != null && r.sharedMaterial.renderQueue >= (int)RenderQueue.Transparent) continue;
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags);
                // 외부 에셋(나무 등 프리팹 인스턴스)은 라이트맵 UV가 없으므로: 그림자는 굽기에 넣고(움직이지 않음),
                // 자기 조명은 라이트 프로브로 받는다. 씬 인스턴스 설정만 바꾸고 원본 프리팹은 그대로 둔다.
                if (PrefabUtility.IsPartOfPrefabInstance(r)) r.receiveGI = ReceiveGI.LightProbes;
            }
        }

        /// <summary>
        /// 조명 데이터의 하위 에셋(라이트맵 설정, 후처리 프로필)이 비어 있으면 기본값으로 만든다.
        /// 이미 있으면 그대로 두므로 인스펙터에서 조정한 값이 유지된다.
        /// </summary>
        private static void EnsureLightingAssets(CafeLighting lighting)
        {
            var so = new SerializedObject(lighting);
            var settingsProp = so.FindProperty("lightingSettings");
            if (settingsProp.objectReferenceValue == null)
            {
                settingsProp.objectReferenceValue = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingSettingsPath)
                                                    ?? CreateDefaultLightingSettings();
            }
            var profileProp = so.FindProperty("postProcessProfile");
            if (profileProp.objectReferenceValue == null)
            {
                profileProp.objectReferenceValue = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProfilePath)
                                                   ?? CreateDefaultPostProfile();
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>웹용 기본 라이트맵 설정: 구운 간접광 + AO, 방향성 없음, 1024 아틀라스, 압축.</summary>
        private static LightingSettings CreateDefaultLightingSettings()
        {
            var ls = new LightingSettings
            {
                name = Path.GetFileNameWithoutExtension(LightingSettingsPath),
                bakedGI = true,
                realtimeGI = false,
                mixedBakeMode = MixedLightingMode.IndirectOnly,
                lightmapper = LightingSettings.Lightmapper.ProgressiveGPU,
                lightmapResolution = 16f,
                lightmapPadding = 4,
                lightmapMaxSize = 1024,
                directionalityMode = LightmapsMode.NonDirectional,
                lightmapCompression = LightmapCompression.NormalQuality,
                ao = true,
                aoMaxDistance = 1f,
                directSampleCount = 32,
                indirectSampleCount = 256,
                environmentSampleCount = 256,
                maxBounces = 2,
            };
            AssetDatabase.CreateAsset(ls, LightingSettingsPath);
            return ls;
        }

        /// <summary>기본 후처리: 톤매핑, 은은한 블룸, 대비/채도 약간, 따뜻한 화이트밸런스, 약한 비네트.</summary>
        private static VolumeProfile CreateDefaultPostProfile()
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, PostProfilePath);

            var tone = AddVolumeComponent<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.Neutral);
            var bloom = AddVolumeComponent<Bloom>(profile);
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.6f);
            bloom.scatter.Override(0.65f);
            var color = AddVolumeComponent<ColorAdjustments>(profile);
            color.postExposure.Override(0f);
            color.contrast.Override(12f);
            color.saturation.Override(8f);
            var white = AddVolumeComponent<WhiteBalance>(profile);
            white.temperature.Override(6f);
            var vignette = AddVolumeComponent<Vignette>(profile);
            vignette.intensity.Override(0.18f);
            vignette.smoothness.Override(0.4f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        /// <summary>키오스크 피사계 심도 프로필 (가우시안: 웹/모바일에서 가벼움). 매 빌드 설정값으로 다시 맞춘다.</summary>
        private static VolumeProfile KioskDofProfile(KioskIntroSettings intro)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(DofProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, DofProfilePath);
            }
            if (!profile.TryGet(out DepthOfField dof)) dof = AddVolumeComponent<DepthOfField>(profile);
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(intro.DofStartDistance);
            dof.gaussianEnd.Override(intro.DofStartDistance + intro.DofBlurFalloff);
            dof.gaussianMaxRadius.Override(intro.DofMaxRadius);
            dof.highQualitySampling.Override(true);
            EditorUtility.SetDirty(dof);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static T AddVolumeComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            var component = profile.Add<T>(true);
            component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        /// <summary>모든 품질 단계의 URP 에셋에 MSAA와 그림자 거리를 맞춘다. (웹 빌드는 낮은 품질 단계를 쓸 수 있음)</summary>
        private static void ApplyPipelineQuality(CafeLighting g)
        {
            var assets = new HashSet<UniversalRenderPipelineAsset>();
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset def) assets.Add(def);
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                if (QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset q) assets.Add(q);
            }
            foreach (var a in assets)
            {
                a.msaaSampleCount = g.MsaaSampleCount;
                a.shadowDistance = g.ShadowDistance;
                EditorUtility.SetDirty(a);
            }
        }

        // ───────────────────────── 매장 전체 ─────────────────────────

        private static GameObject BuildStore(CafeTheme t, CafeLayout l, CafeLighting g)
        {
            var root = new GameObject("GigaCoffeeStore").transform;
            BuildStreet(root, t, l);
            BuildStreetDressing(root, t, l);
            BuildFacade(root, t, l);
            BuildSign(root, t, l, g);
            BuildAwning(root, t, l);
            BuildInterior(root, t, l, g);
            BuildUpperFloor(root, t, l, g);
            BuildKiosk(root, t, l);
            BuildBanners(root, t, l);
            return root.gameObject;
        }

        /// <summary>
        /// 인도와 양옆 이웃 건물 줄. 플레이어는 앞쪽만 보므로 건물마다 앞면 한 장이고,
        /// 매장 바로 옆 건물만 매장 쪽 옆면 띠(이웃 앞면과 안으로 들어간 매장 벽 사이 틈을 막음)를 더한다.
        /// 건물은 벽돌/미장 재질을 번갈아 쓴다.
        /// </summary>
        private static void BuildStreet(Transform root, CafeTheme t, CafeLayout l)
        {
            var street = Group("Street", root);
            float hw = l.StoreWidth * 0.5f;
            float frontZ = -l.FacadeDepth;

            Box("Sidewalk", street, new Vector3(0f, -l.SidewalkThickness * 0.5f, -l.SidewalkDepth * 0.5f),
                new Vector3(l.SidewalkWidth, l.SidewalkThickness, l.SidewalkDepth), Mat("Sidewalk", t.SidewalkColor, 0.1f));
            var neighborSize = new Vector2(l.NeighborWidth, l.BuildingHeight);
            var returnSize = new Vector2(l.FacadeDepth, l.BuildingHeight);
            var brick = Mat("NeighborLeft", t.NeighborLeftColor, 0.1f);
            var plaster = Mat("NeighborRight", t.NeighborRightColor, 0.1f);
            foreach (float side in new[] { -1f, 1f })
            {
                string name = side < 0 ? "NeighborLeft" : "NeighborRight";
                for (int i = 0; i < l.NeighborBuildingsPerSide; i++)
                {
                    // 왼쪽 줄은 벽돌부터, 오른쪽 줄은 미장부터 번갈아
                    var mat = (side < 0) == (i % 2 == 0) ? brick : plaster;
                    FrontPanel($"{name}_{i}", street, new Vector3(l.NeighborCenterX(side, i), l.BuildingHeight * 0.5f, frontZ), neighborSize, mat);
                    if (i > 0) continue;
                    // 매장 쪽 옆면: 앞면 가장자리(z = -FacadeDepth)부터 매장 앞면 선(z = 0)까지, 매장을 바라본다.
                    var edge = FrontPanel(name + "Return", street, new Vector3(side * hw, l.BuildingHeight * 0.5f, frontZ * 0.5f), returnSize, mat);
                    edge.transform.localRotation = Quaternion.Euler(0f, side * 90f, 0f);
                }
            }
        }

        /// <summary>기둥, 하단 단, 카운터 전면 패널(몰딩), 카운터 상판, 윗층 외벽.</summary>
        private static void BuildFacade(Transform root, CafeTheme t, CafeLayout l)
        {
            var facade = Group("Facade", root);
            float hw = l.StoreWidth * 0.5f;
            float innerWidth = l.StoreWidth - l.PillarWidth * 2f;
            float fz = -l.FacadeDepth * 0.5f;
            var wall = Mat("Facade", t.FacadeColor, t.FacadeSmoothness);
            var trim = Mat("FacadeTrim", t.FacadeTrimColor, 0.35f);

            // 좌우 기둥
            foreach (float side in new[] { -1f, 1f })
            {
                Box(side < 0 ? "PillarLeft" : "PillarRight", facade,
                    new Vector3(side * (hw - l.PillarWidth * 0.5f), l.SignBottom * 0.5f, fz),
                    new Vector3(l.PillarWidth, l.SignBottom, l.FacadeDepth), wall);
            }

            // 하단 단
            float stepDepth = l.FacadeDepth + l.BaseStepProtrude;
            Box("BaseStep", facade, new Vector3(0f, l.BaseStepHeight * 0.5f, -stepDepth * 0.5f),
                new Vector3(l.StoreWidth, l.BaseStepHeight, stepDepth), trim);

            // 카운터 전면 패널
            float panelHeight = l.CounterTopHeight - l.BaseStepHeight;
            float panelCenterY = l.BaseStepHeight + panelHeight * 0.5f;
            Box("CounterPanel", facade, new Vector3(0f, panelCenterY, fz),
                new Vector3(innerWidth, panelHeight, l.FacadeDepth), wall);

            // 패널 몰딩 (사각 테두리)
            float cellWidth = innerWidth / l.CounterPanelCount;
            float frameW = cellWidth - l.CounterPanelInset * 2f;
            float frameH = panelHeight - l.CounterPanelInset * 2f;
            float frameZ = -l.FacadeDepth - l.MoldingThickness * 0.5f;
            for (int i = 0; i < l.CounterPanelCount; i++)
            {
                float cx = -innerWidth * 0.5f + cellWidth * (i + 0.5f);
                var frame = Group($"Molding_{i}", facade);
                frame.localPosition = new Vector3(cx, panelCenterY, frameZ);
                Vector3 horizontal = new Vector3(frameW, l.MoldingThickness, l.MoldingThickness);
                Vector3 vertical = new Vector3(l.MoldingThickness, frameH, l.MoldingThickness);
                Box("Top", frame, new Vector3(0f, frameH * 0.5f, 0f), horizontal, trim);
                Box("Bottom", frame, new Vector3(0f, -frameH * 0.5f, 0f), horizontal, trim);
                Box("Left", frame, new Vector3(-frameW * 0.5f, 0f, 0f), vertical, trim);
                Box("Right", frame, new Vector3(frameW * 0.5f, 0f, 0f), vertical, trim);
            }

            // 카운터 상판 (원목)
            float topDepth = l.FacadeDepth + l.CounterTopOverhang * 2f;
            Box("CounterTop", facade,
                new Vector3(0f, l.CounterTopHeight + l.CounterTopThickness * 0.5f, -l.FacadeDepth * 0.5f),
                new Vector3(innerWidth, l.CounterTopThickness, topDepth), Mat("Wood", t.WoodColor, 0.45f));
        }

        /// <summary>
        /// 2층: 창틀이 있는 투명 유리창 + 밖에서 들여다보이는 좌석 공간
        /// (세로 골판 벽 + 벽 로고, 원형 원목 테이블, 가죽 의자, 벽돌 기둥, 화분).
        /// </summary>
        private static void BuildUpperFloor(Transform root, CafeTheme t, CafeLayout l, CafeLighting g)
        {
            var upper = Group("UpperFloor", root);
            float hw = l.StoreWidth * 0.5f;
            float floorY = l.SignBottom + l.SignHeight + l.AccentStripeHeight;
            float top = l.BuildingHeight;
            float fd = l.FacadeDepth;
            // 2층 외벽은 방 안쪽 벽과 같은 재질(무광 검정 금속 골판)로 통일
            var wallMat = Mat("RoomWall", t.MetalCladdingColor, t.MetalCladdingSmoothness);
            var trim = Mat("FacadeTrim", t.FacadeTrimColor, 0.35f);

            // 외벽: 창 구멍을 남기고 네 면을 둘러싼다.
            float m = l.UpperWindowMargin;
            float winBottom = floorY + l.UpperWindowBottomMargin;
            float winTop = top - m;
            float winW = l.StoreWidth - m * 2f;
            float winH = winTop - winBottom;
            float winY = (winBottom + winTop) * 0.5f;
            Box("WallLeft", upper, new Vector3(-hw + m * 0.5f, (floorY + top) * 0.5f, fd * 0.5f), new Vector3(m, top - floorY, fd), wallMat);
            Box("WallRight", upper, new Vector3(hw - m * 0.5f, (floorY + top) * 0.5f, fd * 0.5f), new Vector3(m, top - floorY, fd), wallMat);
            Box("WallTop", upper, new Vector3(0f, (winTop + top) * 0.5f, fd * 0.5f), new Vector3(winW, top - winTop, fd), wallMat);
            Box("WallBottom", upper, new Vector3(0f, (floorY + winBottom) * 0.5f, fd * 0.5f), new Vector3(winW, winBottom - floorY, fd), wallMat);

            // 창틀 + 세로 창살
            float fw = l.UpperWindowFrameWidth;
            Box("FrameTop", upper, new Vector3(0f, winTop - fw * 0.5f, fd * 0.5f), new Vector3(winW, fw, fd), trim);
            Box("FrameBottom", upper, new Vector3(0f, winBottom + fw * 0.5f, fd * 0.5f), new Vector3(winW, fw, fd), trim);
            Box("FrameLeft", upper, new Vector3(-winW * 0.5f + fw * 0.5f, winY, fd * 0.5f), new Vector3(fw, winH, fd), trim);
            Box("FrameRight", upper, new Vector3(winW * 0.5f - fw * 0.5f, winY, fd * 0.5f), new Vector3(fw, winH, fd), trim);
            for (int i = 1; i <= l.UpperWindowMullions; i++)
            {
                float x = -winW * 0.5f + winW * i / (l.UpperWindowMullions + 1);
                Box($"Mullion_{i}", upper, new Vector3(x, winY, fd * 0.5f), new Vector3(fw, winH, fd * 0.8f), trim);
            }

            // 유리 (투명, 그림자 없음, 라이트맵 제외)
            var glass = Box("Glass", upper, new Vector3(0f, winY, fd * 0.5f), new Vector3(winW - fw, winH - fw, SurfaceGap * 2f),
                GlassMat("UpperGlass", t.UpperGlassColor, t.GlassSmoothness));
            glass.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            BuildUpperRoom(upper, t, l, g, floorY, fd);
        }

        private static void BuildUpperRoom(Transform upper, CafeTheme t, CafeLayout l, CafeLighting g, float floorY, float frontZ)
        {
            var room = Group("Room", upper);
            room.localPosition = new Vector3(0f, floorY, 0f);
            float wt = l.RoomWallThickness;
            float w = l.StoreWidth - wt * 2f;
            float h = l.BuildingHeight - floorY;
            float back = l.InteriorDepth;
            float depth = back - frontZ;
            float midZ = (frontZ + back) * 0.5f;
            var wallMat = Mat("RoomWall", t.MetalCladdingColor, t.MetalCladdingSmoothness);
            var trim = Mat("FacadeTrim", t.FacadeTrimColor, 0.35f);

            Box("Floor", room, new Vector3(0f, -l.RoomFloorThickness * 0.5f, midZ), new Vector3(w, l.RoomFloorThickness, depth),
                Mat("RoomFloor", t.RoomFloorColor, 0.35f));
            Box("Ceiling", room, new Vector3(0f, h + wt * 0.5f, midZ), new Vector3(w, wt, depth), trim);
            Box("BackWall", room, new Vector3(0f, h * 0.5f, back + wt * 0.5f), new Vector3(w, h, wt), wallMat);
            Box("SideWallLeft", room, new Vector3(-(w + wt) * 0.5f, h * 0.5f, midZ), new Vector3(wt, h, depth), wallMat);
            Box("SideWallRight", room, new Vector3((w + wt) * 0.5f, h * 0.5f, midZ), new Vector3(wt, h, depth), wallMat);

            // 왼쪽 안쪽 모서리 벽돌 기둥
            Box("BrickColumn", room, new Vector3(-w * 0.5f + l.BrickColumnWidth * 0.5f, h * 0.5f, back - l.BrickColumnDepth * 0.5f),
                new Vector3(l.BrickColumnWidth, h, l.BrickColumnDepth), Mat("NeighborLeft", t.NeighborLeftColor, 0.1f));

            // 벽 로고 (간판과 같은 폰트, 두 줄)
            Vector2 lc = l.RoomLogoCenter, ls = l.RoomLogoSize;
            float logoZ = back - SurfaceGap * 2f;
            var top = Label("LogoTop", room, new Vector3(lc.x, lc.y + ls.y * 0.25f, logoZ), new Vector2(ls.x, ls.y * 0.5f),
                t.BrandWordLeft, t.RoomLogoColor, t.SignFont, FontStyles.Normal);
            var bottom = Label("LogoBottom", room, new Vector3(lc.x, lc.y - ls.y * 0.25f, logoZ), new Vector2(ls.x, ls.y * 0.5f),
                t.BrandWordRight, t.RoomLogoColor, t.SignFont, FontStyles.Normal);

            // 두 줄을 왼쪽 정렬해 시작점(글자 영역 왼쪽 끝)을 맞춘다.
            foreach (var line in new[] { top, bottom })
            {
                line.alignment = TextAlignmentOptions.Left;
                line.ForceMeshUpdate();
            }

            // 글자 왼쪽에 간판과 같은 컵 로고 (흰 SVG를 로고 색으로 물들임). 왼쪽 정렬이므로 글자 영역 왼쪽 끝에서 간격을 둔다.
            float textLeft = lc.x - ls.x * 0.5f;
            var mark = Group("LogoMark", room);
            var markSprite = t.SignLogoImage;
            float markWidth = markSprite != null ? l.RoomLogoMarkHeight * markSprite.bounds.size.x / markSprite.bounds.size.y : 0f;
            mark.localPosition = new Vector3(textLeft - l.RoomLogoMarkGap - markWidth * 0.5f, lc.y, logoZ);
            FlatImage(mark, markSprite, Vector3.zero, new Vector2(markWidth, l.RoomLogoMarkHeight), t.RoomLogoColor);

            // 테이블 + 양옆 의자
            var wood = Mat("Wood", t.WoodColor, 0.45f);
            var leather = Mat("ChairLeather", t.ChairColor, t.ChairSmoothness);
            for (int i = 0; i < l.TablePositions.Length; i++)
            {
                Vector2 tp = l.TablePositions[i];
                var table = Group($"Table_{i}", room);
                table.localPosition = new Vector3(tp.x, 0f, frontZ + tp.y);
                Cylinder("Base", table, new Vector3(0f, l.TableBaseHeight * 0.5f, 0f), l.TableBaseRadius, l.TableBaseHeight, trim);
                Cylinder("Pole", table, new Vector3(0f, l.TableHeight * 0.5f, 0f), l.TablePoleRadius, l.TableHeight, trim);
                Cylinder("Top", table, new Vector3(0f, l.TableHeight - l.TableTopThickness * 0.5f, 0f), l.TableTopRadius,
                    l.TableTopThickness, wood);
                foreach (float side in new[] { -1f, 1f })
                {
                    // 의자 앞(-z)이 테이블을 보도록 회전
                    var chair = Chair($"Chair_{(side < 0 ? "L" : "R")}", table, leather, trim, l);
                    chair.localPosition = new Vector3(side * l.ChairOffset, 0f, 0f);
                    chair.localRotation = Quaternion.Euler(0f, side < 0 ? -90f : 90f, 0f);
                }
            }

            // 천장 면광원 (구운 조명)
            var area = new GameObject("CeilingAreaLight", typeof(Light));
            area.transform.SetParent(room, false);
            area.transform.localPosition = new Vector3(0f, h - SurfaceGap * 4f, midZ);
            area.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var al = area.GetComponent<Light>();
            al.type = LightType.Rectangle;
            al.lightmapBakeType = LightmapBakeType.Baked;
            al.areaSize = new Vector2(w, depth) * g.InteriorLightAreaRatio;
            al.color = g.InteriorLightColor;
            al.intensity = g.InteriorLightIntensity;
        }

        /// <summary>가죽 의자: 좌판, 살짝 뒤로 기운 등받이, 다리 4개. 앞쪽은 -z.</summary>
        private static Transform Chair(string name, Transform parent, Material leather, Material frame, CafeLayout l)
        {
            var chair = Group(name, parent);
            Vector3 seat = l.ChairSeatSize;
            float sh = l.ChairSeatHeight;
            Box("Seat", chair, new Vector3(0f, sh - seat.y * 0.5f, 0f), seat, leather);
            var back = Group("Back", chair);
            back.localPosition = new Vector3(0f, sh, seat.z * 0.5f);
            back.localRotation = Quaternion.Euler(l.ChairBackTilt, 0f, 0f); // 양수 = 위쪽이 뒤(+z)로 기움
            Vector3 bs = l.ChairBackSize;
            Box("Pad", back, new Vector3(0f, bs.y * 0.5f + seat.y, bs.z * 0.5f), bs, leather);
            float lx = seat.x * 0.5f - l.ChairLegThickness, lz = seat.z * 0.5f - l.ChairLegThickness;
            var legSize = new Vector3(l.ChairLegThickness, sh - seat.y, l.ChairLegThickness);
            foreach (var (x, z) in new[] { (-lx, -lz), (lx, -lz), (-lx, lz), (lx, lz) })
            {
                Box("Leg", chair, new Vector3(x, (sh - seat.y) * 0.5f, z), legSize, frame);
            }
            return chair;
        }

        /// <summary>간판 박스, 레드 라인, 브랜드 글자(레드 그림자), 컵 로고, 태그라인.</summary>
        private static void BuildSign(Transform root, CafeTheme t, CafeLayout l, CafeLighting g)
        {
            var sign = Group("Sign", root);
            float centerY = l.SignBottom + l.SignHeight * 0.5f;
            float frontZ = -l.SignDepth;
            var red = Mat("AccentRed", t.AccentRed, 0.4f);

            Box("SignBox", sign, new Vector3(0f, centerY, -l.SignDepth * 0.5f),
                new Vector3(l.StoreWidth, l.SignHeight, l.SignDepth), Mat("Facade", t.FacadeColor, t.FacadeSmoothness));
            Box("AccentStripe", sign,
                new Vector3(0f, l.SignBottom + l.SignHeight + l.AccentStripeHeight * 0.5f, -l.SignDepth * 0.5f),
                new Vector3(l.StoreWidth, l.AccentStripeHeight, l.SignDepth), red);

            // 브랜드 글자: 흰 글자 뒤에 레드 글자를 살짝 어긋나게 두어 입체 간판 느낌을 낸다.
            var words = new[] { (t.BrandWordLeft, t.TaglineLeft, -1f), (t.BrandWordRight, t.TaglineRight, 1f) };
            TextMeshPro leftWord = null, rightWord = null;
            var glowText = GlowTextMaterial(t.SignFont, g.SignTextGlowIntensity);
            foreach (var (word, tagline, side) in words)
            {
                // 흰 글자와 태그라인은 발광 재질 (빨간 그림자 글자는 제외)
                var wordPos = new Vector3(side * l.BrandWordOffsetX, centerY + l.BrandWordOffsetY, frontZ - SurfaceGap * 2f);
                var wordSize = new Vector2(l.BrandWordWidth, l.BrandWordHeight);
                Label($"Brand_{word}_Shadow", sign, wordPos + l.LetterShadowOffset, wordSize, word, t.AccentRed, t.SignFont, FontStyles.Normal);
                var label = Label($"Brand_{word}", sign, wordPos, wordSize, word, t.SignTextColor, t.SignFont, FontStyles.Normal);
                if (side < 0) leftWord = label; else rightWord = label;
                var taglineLabel = Label($"Tagline_{tagline}", sign,
                    new Vector3(side * l.BrandWordOffsetX, centerY + l.TaglineOffsetY, frontZ - SurfaceGap * 2f),
                    new Vector2(l.BrandWordWidth, l.TaglineHeight), tagline, t.SignTextColor, t.SignFont, FontStyles.Normal);
                label.fontSharedMaterial = glowText;
                taglineLabel.fontSharedMaterial = glowText;
            }

            // 컵 모양 로고. 두 단어의 실제 글자 사이 빈칸 가운데에 둔다. (글자 길이가 달라 간판 중앙과 다르다)
            var logo = Group("Logo", sign);
            logo.localPosition = new Vector3(WordGapCenterX(sign, leftWord, rightWord), centerY, frontZ - l.SignLogoRelief);
            ReliefLogo(logo, t, l, g);
        }

        /// <summary>
        /// SVG 로고를 입체처럼 보이게 붙인다: 베벨 노멀맵을 구운 URP Lit 컷아웃 판을 간판에서 살짝 띄워
        /// 모서리가 빛을 받고, 간판 면에 실제 그림자를 드리운다.
        /// </summary>
        private static void ReliefLogo(Transform parent, CafeTheme t, CafeLayout l, CafeLighting g)
        {
            if (t.SignLogoImage == null)
            {
                Debug.LogWarning($"{parent.name}: 그림 스프라이트가 비어 있습니다.");
                return;
            }
            var (albedo, normal) = LogoReliefBaker.Bake(t.SignLogoImage, TextureFolder, "SignLogo",
                l.SignLogoTextureHeight, l.SignLogoBevelRatio);

            // 발광(HDR)으로 블룸이 생기고, 굽기 때 간판 면도 은은하게 밝힌다.
            var mat = CutoutReliefMaterial("SignLogo", t.SignTextColor, LogoSmoothness, albedo, normal, l.SignLogoBumpScale,
                t.SignTextColor * g.SignLogoGlowIntensity);

            float aspect = (float)albedo.width / albedo.height;
            float height = Mathf.Min(l.SignLogoSize.y, l.SignLogoSize.x / aspect);
            var quad = Prepare(GameObject.CreatePrimitive(PrimitiveType.Quad), "Image", parent, Vector3.zero,
                new Vector3(height * aspect, height, 1f), mat);
            quad.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
        }

        /// <summary>
        /// 알파 컷아웃 + 노멀맵 재질 (돋을새김 로고, 음각 홈 텍스처 공용). 색은 albedo × color.
        /// </summary>
        private static Material CutoutReliefMaterial(string key, Color color, float smoothness, Texture2D albedo, Texture2D normal,
            float bumpScale, Color? emission = null, Texture2D smoothnessMask = null)
        {
            var mat = Mat(key, color, smoothness, emission);
            if (smoothnessMask != null)
            {
                // 픽셀마다 매끈함 (메탈릭 맵 A 채널). _Smoothness는 곱해지는 값이라 1로 둔다.
                mat.SetTexture("_MetallicGlossMap", smoothnessMask);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetFloat("_SmoothnessTextureChannel", 0f);
                mat.SetFloat("_Smoothness", 1f);
            }
            mat.SetTexture("_BaseMap", albedo);
            mat.SetTexture("_BumpMap", normal);
            mat.SetFloat("_BumpScale", bumpScale);
            mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", LogoAlphaCutoff);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = (int)RenderQueue.AlphaTest;
            if (emission.HasValue) mat.SetTexture("_EmissionMap", albedo);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// 작은 입체 디테일 모양들을 텍스처(알파 컷아웃 + 노멀맵 + 매끈함 맵)로 구워 앞(-z)을 향한 평면 하나에 붙인다.
        /// key가 같으면 같은 텍스처/재질을 쓴다 (같은 모양을 여러 곳에 붙일 때).
        /// </summary>
        private static GameObject DetailDecal(string name, Transform parent, Vector3 center, Vector2 size,
            IReadOnlyList<PanelDetailBaker.Shape> shapes, float texelsPerMeter, float bevel, float bumpScale, string key,
            Color? emission = null)
        {
            if (!MaterialCache.ContainsKey(key))
            {
                var (albedo, normal, mask) = PanelDetailBaker.Bake(TextureFolder, key, size, shapes, texelsPerMeter, bevel);
                CutoutReliefMaterial(key, Color.white, 1f, albedo, normal, bumpScale, emission, mask);
            }
            var quad = Prepare(GameObject.CreatePrimitive(PrimitiveType.Quad), name, parent, center, new Vector3(size.x, size.y, 1f), MaterialCache[key]);
            quad.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return quad;
        }

        /// <summary>
        /// 간판 글자용 발광 TMP 재질. 폰트 기본 재질을 복사해 면 색(_FaceColor)을 1보다 밝게(HDR) 올려 블룸이 생기게 한다.
        /// 폰트 아틀라스가 빌드마다 다시 구워지므로 매번 기본 재질에서 다시 복사한다.
        /// </summary>
        private static Material GlowTextMaterial(TMP_FontAsset font, float intensity)
        {
            string path = $"{MaterialFolder}/M_SignTextGlow.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(font.material);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = font.material.shader;
            mat.CopyPropertiesFromMaterial(font.material);
            mat.SetColor("_FaceColor", Color.white * intensity);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>왼쪽 단어의 오른쪽 끝과 오른쪽 단어의 왼쪽 끝 사이 가운데 x (parent 기준).</summary>
        private static float WordGapCenterX(Transform parent, TextMeshPro left, TextMeshPro right)
        {
            left.ForceMeshUpdate();
            right.ForceMeshUpdate();
            float leftEnd = parent.InverseTransformPoint(left.transform.TransformPoint(left.textBounds.max)).x;
            float rightStart = parent.InverseTransformPoint(right.transform.TransformPoint(right.textBounds.min)).x;
            return (leftEnd + rightStart) * 0.5f;
        }

        /// <summary>간판 아래 레드 차양과 흰 테두리.</summary>
        private static void BuildAwning(Transform root, CafeTheme t, CafeLayout l)
        {
            var awning = Group("Awning", root);
            awning.localPosition = new Vector3(0f, l.SignBottom, -l.SignDepth);
            // 음의 X 회전이면 바깥(-z) 끝이 아래로 내려간다.
            awning.localRotation = Quaternion.Euler(-l.AwningAngle, 0f, 0f);
            Box("Canvas", awning, new Vector3(0f, -l.AwningThickness * 0.5f, -l.AwningDepth * 0.5f),
                new Vector3(l.StoreWidth, l.AwningThickness, l.AwningDepth), Mat("Awning", t.AccentRed, 0.4f));
            Box("Valance", awning,
                new Vector3(0f, -l.AwningThickness - l.AwningValanceHeight * 0.5f, -l.AwningDepth),
                new Vector3(l.StoreWidth, l.AwningValanceHeight, l.AwningThickness), Mat("BannerLight", t.BannerLightColor, 0.3f));
        }

        /// <summary>크림 벽 내부, 뒤 카운터, 에스프레소 머신, 메뉴판, 펜던트 조명.</summary>
        private static void BuildInterior(Transform root, CafeTheme t, CafeLayout l, CafeLighting g)
        {
            var interior = Group("Interior", root);
            float innerWidth = l.StoreWidth - l.PillarWidth * 2f;
            float wallThickness = l.MoldingThickness * 2f;
            var wallMat = Mat("InteriorWall", t.InteriorWallColor, 0.2f);
            var light = Mat("BannerLight", t.BannerLightColor, 0.3f);

            Box("Floor", interior, new Vector3(0f, -wallThickness * 0.5f, l.InteriorDepth * 0.5f),
                new Vector3(innerWidth, wallThickness, l.InteriorDepth), Mat("InteriorFloor", t.InteriorFloorColor, 0.3f));
            Box("Ceiling", interior, new Vector3(0f, l.InteriorHeight + wallThickness * 0.5f, l.InteriorDepth * 0.5f),
                new Vector3(innerWidth, wallThickness, l.InteriorDepth), Mat("FacadeTrim", t.FacadeTrimColor, 0.35f));
            Box("BackWall", interior, new Vector3(0f, l.InteriorHeight * 0.5f, l.InteriorDepth + wallThickness * 0.5f),
                new Vector3(innerWidth, l.InteriorHeight, wallThickness), wallMat);
            foreach (float side in new[] { -1f, 1f })
            {
                Box(side < 0 ? "WallLeft" : "WallRight", interior,
                    new Vector3(side * (innerWidth + wallThickness) * 0.5f, l.InteriorHeight * 0.5f, l.InteriorDepth * 0.5f),
                    new Vector3(wallThickness, l.InteriorHeight, l.InteriorDepth), wallMat);
            }

            // 뒤 카운터 + 에스프레소 머신
            float backZ = l.InteriorDepth - l.BackCounterDepth * 0.5f;
            Box("BackCounter", interior, new Vector3(0f, l.BackCounterHeight * 0.5f, backZ),
                new Vector3(innerWidth, l.BackCounterHeight, l.BackCounterDepth), Mat("Wood", t.WoodColor, 0.45f));
            Vector3 em = l.EspressoMachineSize;
            Box("EspressoMachine", interior, new Vector3(-innerWidth * 0.2f, l.BackCounterHeight + em.y * 0.5f, backZ), em,
                Mat("Metal", t.MetalColor, 0.8f));

            // 메뉴판
            var boards = Group("MenuBoards", interior);
            var titles = t.MenuBoardTitles;
            Vector2 bs = l.MenuBoardSize;
            float total = titles.Length * bs.x + (titles.Length - 1) * l.MenuBoardGap;
            float boardZ = l.InteriorDepth - SurfaceGap * 4f;
            for (int i = 0; i < titles.Length; i++)
            {
                float x = -total * 0.5f + bs.x * 0.5f + i * (bs.x + l.MenuBoardGap);
                var board = Group($"MenuBoard_{titles[i]}", boards);
                board.localPosition = new Vector3(x, l.MenuBoardCenterY, boardZ);
                Box("Board", board, Vector3.zero, new Vector3(bs.x, bs.y, SurfaceGap * 2f), Mat("MenuBoard", t.MenuBoardColor, 0.2f));
                float titleH = bs.y * 0.2f;
                Label("Title", board, new Vector3(0f, bs.y * 0.5f - titleH, -SurfaceGap * 2f),
                    new Vector2(bs.x * 0.8f, titleH), titles[i], t.SignTextColor, t.Font, FontStyles.Normal);
                float lineAreaTop = bs.y * 0.5f - titleH * 2f;
                float lineStep = (lineAreaTop + bs.y * 0.4f) / l.MenuBoardLineCount;
                for (int j = 0; j < l.MenuBoardLineCount; j++)
                {
                    Box($"Line_{j}", board, new Vector3(0f, lineAreaTop - lineStep * j, -SurfaceGap * 2f),
                        new Vector3(bs.x * 0.7f, l.MoldingThickness * 0.4f, SurfaceGap), light);
                }
            }

            // 펜던트 조명
            var pendants = Group("Pendants", interior);
            var cordMat = Mat("FacadeTrim", t.FacadeTrimColor, 0.35f);
            var bulbMat = Mat("PendantBulb", t.PendantLightColor, 0.5f, t.PendantLightColor * g.PendantBulbEmission);
            float bulbY = l.InteriorHeight - l.PendantDrop;
            for (int i = 0; i < l.PendantCount; i++)
            {
                float x = -innerWidth * 0.5f + innerWidth * (i + 0.5f) / l.PendantCount;
                var p = Group($"Pendant_{i}", pendants);
                p.localPosition = new Vector3(x, bulbY, l.PendantZ);
                Cylinder("Cord", p, new Vector3(0f, l.PendantDrop * 0.5f, 0f), SurfaceGap * 2f, l.PendantDrop, cordMat);
                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Prepare(bulb, "Bulb", p, Vector3.zero, Vector3.one * l.PendantBulbRadius * 2f, bulbMat);
                var lightGo = new GameObject("Light", typeof(Light));
                lightGo.transform.SetParent(p, false);
                var pl = lightGo.GetComponent<Light>();
                pl.type = LightType.Point;
                pl.color = t.PendantLightColor;
                pl.intensity = l.PendantLightIntensity;
                pl.range = l.PendantLightRange;
                pl.lightmapBakeType = LightmapBakeType.Baked;
                pl.shadows = LightShadows.Soft;
            }

            // 천장 면광원: 실내 전체를 부드럽게 밝히는 구운 조명 (웹에서 실시간 비용 없음)
            var area = new GameObject("CeilingAreaLight", typeof(Light));
            area.transform.SetParent(interior, false);
            area.transform.localPosition = new Vector3(0f, l.InteriorHeight - SurfaceGap * 4f, l.InteriorDepth * 0.5f);
            area.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // 아래를 향하게
            var al = area.GetComponent<Light>();
            al.type = LightType.Rectangle;
            al.lightmapBakeType = LightmapBakeType.Baked;
            al.areaSize = new Vector2(innerWidth, l.InteriorDepth) * g.InteriorLightAreaRatio;
            al.color = g.InteriorLightColor;
            al.intensity = g.InteriorLightIntensity;
        }

        /// <summary>매장 양옆 입간판: 왼쪽 레드 가격 배너, 오른쪽 흰 음료 배너.</summary>
        private static void BuildBanners(Transform root, CafeTheme t, CafeLayout l)
        {
            var banners = Group("Banners", root);
            float x = l.StoreWidth * 0.5f + l.BannerOffsetFromStoreEdge;
            var red = Mat("AccentRed", t.AccentRed, 0.4f);
            var white = Mat("BannerLight", t.BannerLightColor, 0.3f);

            // 왼쪽 배너: 위쪽은 가격 문구, 아래쪽은 간판과 같은 흰 로고
            var left = Banner("BannerLeft", banners, new Vector3(-x, 0f, l.BannerOffsetZ), red, t, l);
            float textArea = l.BannerSize.y * l.BannerTextAreaRatio;
            float imageCenterY = l.BannerBottom + (l.BannerSize.y - textArea) * 0.5f;
            float pad = l.BannerImagePadding;
            var imageCenter = new Vector3(0f, imageCenterY, -l.BannerThickness * 0.5f - SurfaceGap);
            FlatImage(left, t.SignLogoImage, imageCenter,
                new Vector2(l.BannerSize.x - pad * 2f, l.BannerSize.y - textArea - pad * 2f), t.SignTextColor);
            Label("Text", left, new Vector3(0f, l.BannerBottom + l.BannerSize.y - textArea * 0.5f, -l.BannerThickness * 0.5f - SurfaceGap),
                new Vector2(l.BannerSize.x * 0.85f, textArea * 0.85f), t.LeftBannerText, t.SignTextColor, t.Font, FontStyles.Normal);

            var right = Banner("BannerRight", banners, new Vector3(x, 0f, l.BannerOffsetZ), white, t, l);
            float top = l.BannerBottom + l.BannerSize.y;
            float frontZ = -l.BannerThickness * 0.5f - SurfaceGap;
            float titleH = l.BannerSize.y * 0.1f;
            Label("Title", right, new Vector3(0f, top - titleH, frontZ),
                new Vector2(l.BannerSize.x * 0.85f, titleH), t.RightBannerTitle, t.FacadeColor, t.Font, FontStyles.Normal);
            // 제목과 컵 사이 구분선
            Box("Divider", right, new Vector3(0f, top - titleH * 1.75f, frontZ),
                new Vector3(l.BannerSize.x * l.BannerDividerWidthRatio, l.BannerDividerThickness, SurfaceGap * 2f),
                Mat("BannerDivider", t.FacadeColor, 0.3f));

            // 음료 컵 아이콘 격자
            var colors = t.DrinkIconColors;
            int cols = colors.Length;
            float cell = l.BannerSize.x / (cols + 1);
            float rowStep = (l.BannerSize.y - titleH * 3f) / l.DrinkIconRows;
            float s = l.DrinkIconSize;
            for (int r = 0; r < l.DrinkIconRows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    var color = colors[(r + c) % cols];
                    // 뚜껑이 가장 넓으므로 뚜껑 반지름만큼 배너 앞으로 띄운다.
                    float lidRadius = (s * DrinkCupWidthRatio + s * l.DrinkLidOverhang) * 0.5f;
                    var pos = new Vector3(-l.BannerSize.x * 0.5f + cell * (c + 1), top - titleH * 2.5f - rowStep * (r + 0.5f), frontZ - lidRadius);
                    Drink($"Drink_{r}_{c}", right, pos, s, Mat($"Drink_{(r + c) % cols}", color, t.DrinkSmoothness), t, l);
                }
            }
        }

        /// <summary>
        /// 영역(areaSize) 안에 비율을 유지한 채 평면 스프라이트(SVG)를 꽉 차게 붙인다.
        /// 실제로 그려진 그림 크기를 돌려준다. (스프라이트가 없으면 0)
        /// </summary>
        private static Vector2 FlatImage(Transform parent, Sprite sprite, Vector3 center, Vector2 areaSize, Color? tint = null)
        {
            if (sprite == null)
            {
                Debug.LogWarning($"{parent.name}: 그림 스프라이트가 비어 있습니다.");
                return Vector2.zero;
            }
            var go = new GameObject("Image", typeof(SpriteRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint ?? Color.white;
            Vector2 size = sprite.bounds.size;
            float scale = Mathf.Min(areaSize.x / size.x, areaSize.y / size.y);
            go.transform.localScale = Vector3.one * scale;
            return size * scale;
        }

        /// <summary>
        /// SVG를 텍스처 스프라이트로 가져오도록 임포터를 맞춘다. (가장자리 안티에일리어싱, 원본 비율 유지)
        /// </summary>
        private static Sprite LoadSvgSprite(string path)
        {
            if (AssetImporter.GetAtPath(path) is Unity.VectorGraphics.Editor.SVGImporter importer &&
                (importer.SvgType != Unity.VectorGraphics.Editor.SVGType.TexturedSprite ||
                 importer.TextureSize != SvgTextureSize || importer.SampleCount != SvgSampleCount ||
                 !importer.PreserveSVGImageAspect))
            {
                importer.SvgType = Unity.VectorGraphics.Editor.SVGType.TexturedSprite;
                importer.TextureSize = SvgTextureSize;
                importer.SampleCount = SvgSampleCount;
                importer.PreserveSVGImageAspect = true;
                // SVG 임포터는 속성 변경만으로 dirty 표시가 되지 않아 직접 표시해야 저장된다.
                EditorUtility.SetDirty(importer);
                importer.SaveAndReimport();
            }
            // 텍스처 스프라이트 모드에서는 메인 에셋이 Texture2D이고 스프라이트는 하위 에셋이다.
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        }

        /// <summary>
        /// 테이크아웃 음료 컵 하나: 아래로 갈수록 좁아지는 몸통 + 컵 홀더 + 뚜껑 + 돔.
        /// pos는 몸통 중심, height는 몸통 높이. 모든 재질은 테마의 광택값(DrinkSmoothness)을 쓴다.
        /// </summary>
        private static void Drink(string name, Transform parent, Vector3 pos, float height, Material body, CafeTheme t, CafeLayout l)
        {
            var cup = Group(name, parent);
            cup.localPosition = pos;
            float topWidth = height * DrinkCupWidthRatio;
            float taper = l.DrinkCupTaper;
            MeshPart("Body", cup, Vector3.zero, new Vector3(topWidth, height, topWidth), FrustumMesh("CupBody", taper), body);

            // 컵 홀더: 몸통 경사를 그대로 따라가면서 바깥으로 두께만큼 튀어나오게 한다.
            float sleeveH = height * l.DrinkSleeveHeight;
            float sleeveY = height * l.DrinkSleeveCenter;
            float thickness = height * l.DrinkSleeveThickness;
            float WidthAt(float y) => topWidth * Mathf.Lerp(taper, 1f, y / height + 0.5f) + thickness;
            float sleeveTop = WidthAt(sleeveY + sleeveH * 0.5f);
            float sleeveBottom = WidthAt(sleeveY - sleeveH * 0.5f);
            MeshPart("Sleeve", cup, new Vector3(0f, sleeveY, 0f), new Vector3(sleeveTop, sleeveH, sleeveTop),
                FrustumMesh("CupSleeve", sleeveBottom / sleeveTop), Mat("DrinkSleeve", t.DrinkSleeveColor, t.DrinkSmoothness));

            // 뚜껑 테두리 + 둥근 돔
            var lidMat = Mat("DrinkLid", t.BannerLightColor, t.DrinkSmoothness);
            float lidH = height * l.DrinkLidHeight;
            float lidWidth = topWidth + height * l.DrinkLidOverhang;
            float lidY = height * 0.5f;
            Cylinder("Lid", cup, new Vector3(0f, lidY + lidH * 0.5f, 0f), lidWidth * 0.5f, lidH, lidMat);
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Prepare(dome, "Dome", cup, new Vector3(0f, lidY + lidH, 0f),
                new Vector3(topWidth, height * l.DrinkDomeHeight * 2f, topWidth), lidMat);
        }

        private static GameObject MeshPart(string name, Transform parent, Vector3 pos, Vector3 scale, Mesh mesh, Material mat)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>
        /// 위가 넓고 아래가 좁은 원뿔대(컵 모양) 메쉬. 높이 1, 윗지름 1, 아랫지름 = bottomRatio.
        /// 같은 경로의 메쉬 에셋을 제자리에서 갱신해 참조가 끊기지 않게 한다.
        /// </summary>
        private static Mesh FrustumMesh(string key, float bottomRatio)
        {
            if (MeshCache.TryGetValue(key, out var cached)) return cached;
            string path = $"{MeshFolder}/{key}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = key };
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();

            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var tris = new List<int>();
            float rTop = 0.5f, rBottom = 0.5f * bottomRatio;
            float slope = rTop - rBottom;

            // 옆면 (부드러운 법선)
            for (int i = 0; i <= CupMeshSegments; i++)
            {
                float a = Mathf.PI * 2f * i / CupMeshSegments;
                float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
                var n = new Vector3(cos, -slope, sin).normalized;
                verts.Add(new Vector3(cos * rBottom, -0.5f, sin * rBottom)); normals.Add(n);
                verts.Add(new Vector3(cos * rTop, 0.5f, sin * rTop)); normals.Add(n);
            }
            for (int i = 0; i < CupMeshSegments; i++)
            {
                int b0 = i * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                AddOutwardTri(tris, verts, b0, t0, t1, SideOutward(verts, b0, t1));
                AddOutwardTri(tris, verts, b0, t1, b1, SideOutward(verts, b0, t1));
            }

            // 윗면/아랫면 (평평한 법선)
            AddCap(verts, normals, tris, 0.5f, rTop, Vector3.up);
            AddCap(verts, normals, tris, -0.5f, rBottom, Vector3.down);

            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            Unwrapping.GenerateSecondaryUVSet(mesh); // 라이트맵용 UV2
            EditorUtility.SetDirty(mesh);
            MeshCache[key] = mesh;
            return mesh;
        }

        private static Vector3 SideOutward(List<Vector3> verts, int a, int b)
        {
            var mid = (verts[a] + verts[b]) * 0.5f;
            return new Vector3(mid.x, 0f, mid.z);
        }

        private static void AddCap(List<Vector3> verts, List<Vector3> normals, List<int> tris, float y, float radius, Vector3 normal)
        {
            int center = verts.Count;
            verts.Add(new Vector3(0f, y, 0f)); normals.Add(normal);
            for (int i = 0; i <= CupMeshSegments; i++)
            {
                float a = Mathf.PI * 2f * i / CupMeshSegments;
                verts.Add(new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius)); normals.Add(normal);
            }
            for (int i = 0; i < CupMeshSegments; i++)
            {
                AddOutwardTri(tris, verts, center, center + 1 + i, center + 2 + i, normal);
            }
        }

        /// <summary>Unity 앞면 규칙(시계 방향)에 맞게, 삼각형 법선이 outward 쪽을 향하도록 정점 순서를 정한다.</summary>
        private static void AddOutwardTri(List<int> tris, List<Vector3> verts, int a, int b, int c, Vector3 outward)
        {
            var n = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
            if (Vector3.Dot(n, outward) < 0f) (b, c) = (c, b);
            tris.Add(a); tris.Add(b); tris.Add(c);
        }

        private static Transform Banner(string name, Transform parent, Vector3 pos, Material face, CafeTheme t, CafeLayout l)
        {
            var banner = Group(name, parent);
            banner.localPosition = pos;
            var trim = Mat("FacadeTrim", t.FacadeTrimColor, 0.35f);
            Vector3 b = l.BannerBaseSize;
            Box("Base", banner, new Vector3(0f, b.y * 0.5f, 0f), b, trim);
            Box("Stand", banner, new Vector3(0f, (b.y + l.BannerBottom) * 0.5f, 0f),
                new Vector3(l.BannerThickness, l.BannerBottom - b.y, l.BannerThickness), trim);
            Box("Board", banner, new Vector3(0f, l.BannerBottom + l.BannerSize.y * 0.5f, 0f),
                new Vector3(l.BannerSize.x, l.BannerSize.y, l.BannerThickness), face);
            return banner;
        }

        // ───────────────────────── 씬 연출 ─────────────────────────

        /// <summary>
        /// 카메라, 태양(Mixed), 3색 환경광, 반사 프로브, 후처리 볼륨, 라이트맵 설정을 씬에 배치한다.
        /// </summary>
        private static void StageScene(CafeLayout l, CafeLighting g)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.rotation = Quaternion.Euler(l.CameraEuler);
                cam.fieldOfView = l.CameraFieldOfView;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            }

            var sun = Object.FindObjectsByType<Light>().FirstOrDefault(x => x.type == LightType.Directional);
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(g.SunEuler);
                sun.color = g.SunColor;
                sun.intensity = g.SunIntensity;
                // 완전히 굽기: 그림자/직접광 모두 라이트맵(정적)과 라이트 프로브(나무)에 들어가 실행 중 그림자 맵이 없다.
                sun.lightmapBakeType = LightmapBakeType.Baked;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = g.SunShadowStrength;
                sun.shadowAngle = g.SunBakedShadowAngle;
            }

            // 나무(라이트 프로브로 조명받음) 주변 프로브: 나무마다 상자 모양 격자
            var probes = new GameObject("TreeLightProbes", typeof(LightProbeGroup)).GetComponent<LightProbeGroup>();
            var positions = new List<Vector3>();
            float pr = g.TreeProbeRadius;
            foreach (var tp in l.TreePositions)
                foreach (float y in g.TreeProbeHeights)
                    for (int dx = -1; dx <= 1; dx += 2)
                        for (int dz = -1; dz <= 1; dz += 2)
                            positions.Add(new Vector3(tp.x + dx * pr, y, tp.y + dz * pr));
            probes.probePositions = positions.ToArray();

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = g.AmbientSkyColor;
            RenderSettings.ambientEquatorColor = g.AmbientEquatorColor;
            RenderSettings.ambientGroundColor = g.AmbientGroundColor;

            var probe = new GameObject("ReflectionProbe", typeof(ReflectionProbe)).GetComponent<ReflectionProbe>();
            probe.transform.position = g.ReflectionProbeCenter;
            probe.mode = ReflectionProbeMode.Baked;
            probe.size = g.ReflectionProbeSize;
            probe.resolution = g.ReflectionProbeResolution;

            var volume = new GameObject("PostProcess", typeof(Volume)).GetComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = g.PostProcessProfile;

            Lightmapping.lightingSettings = g.LightingSettings;
        }

        /// <summary>
        /// 키오스크 샷에 담을 영역을 모델에서 잰다: 화면을 둘러싼 키오스크 머리(흰 테두리)만. 위 빨간 캡과 아래 결제 선반은 담지 않는다.
        /// 둘레에 padding(미터)을 더하고, 영역 중심이 화면 중심에서 위아래로 떨어진 거리를 돌려준다.
        /// </summary>
        private static void KioskShotFrame(ScreenSurface screen, float padding, out Vector2 size, out float offsetY)
        {
            Transform head = screen.transform.parent.Find("Head");
            Renderer headRenderer = head != null ? head.GetComponent<Renderer>() : null;
            if (headRenderer == null)
            {
                Debug.LogWarning("키오스크 샷: Head를 찾지 못해 화면 크기로 담습니다.");
                size = Vector2.Scale(screen.Size, screen.transform.lossyScale) + Vector2.one * (padding * 2f);
                offsetY = 0f;
                return;
            }
            Bounds b = headRenderer.bounds;
            size = new Vector2(b.size.x, b.size.y) + Vector2.one * (padding * 2f);
            offsetY = b.center.y - screen.transform.position.y;
        }

        /// <summary>
        /// 시작 연출을 씬에 배치한다: 메인 카메라에 시네머신 브레인, 매장 전체 샷 / 키오스크 화면 샷(시네머신 카메라),
        /// 연출 감독(KioskIntroDirector)과 화면 iframe(ScreenIframe).
        /// </summary>
        private static void StageIntro(GameObject store, CafeLayout l, KioskIntroSettings intro)
        {
            var cam = Camera.main;
            var screen = store.GetComponentInChildren<ScreenSurface>();
            if (cam == null || screen == null)
            {
                Debug.LogWarning("시작 연출: 메인 카메라 또는 키오스크 화면 자리를 찾지 못했습니다.");
                return;
            }
            var brain = cam.gameObject.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = intro.Blend;

            var shots = new GameObject("Shots").transform;
            // 시작 샷: 설정에 저장된 고정 위치 (에디터 씬 뷰에서 잡은 구도)
            var storeShot = Shot("StoreShot", shots, intro.StartFieldOfView, intro.StoreShotPriority);
            storeShot.transform.SetPositionAndRotation(intro.StartPosition, Quaternion.Euler(intro.StartEuler));
            var kioskShot = Shot("KioskShot", shots, intro.StartFieldOfView, intro.StoreShotPriority - 1); // 화각은 ShotFramer가 맞춘다
            KioskShotFrame(screen, intro.KioskShotPadding, out Vector2 kioskFrame, out float kioskFrameOffsetY);
            kioskShot.gameObject.AddComponent<ShotFramer>().ConfigureTarget(cam, screen, kioskFrame, kioskFrameOffsetY, intro.KioskShotDistance);

            var director = new GameObject("KioskIntro");
            var iframe = director.AddComponent<ScreenIframe>();
            iframe.Configure(screen, cam);
            var introDirector = director.AddComponent<KioskIntroDirector>();
            introDirector.Configure(intro, brain, storeShot, kioskShot, iframe);

            // 키오스크에 다가갈수록 배경 흐림: 전용 전역 볼륨 (기본 후처리 위에 덧씌움, 가중치는 실행 중 거리로 조절)
            var dofVolume = new GameObject("KioskDof", typeof(Volume)).GetComponent<Volume>();
            dofVolume.isGlobal = true;
            dofVolume.priority = 1f;
            dofVolume.weight = 0f;
            dofVolume.sharedProfile = KioskDofProfile(intro);
            var focusDof = dofVolume.gameObject.AddComponent<KioskFocusDof>();
            focusDof.Configure(intro, cam, screen);

            // 결제 부품을 누르면 다가가는 샷 (부품마다 하나)
            string[] deviceNames = { CardTerminalName, ReceiptPrinterName, ScannerName };
            var devices = new Collider[deviceNames.Length];
            var deviceShots = new CinemachineCamera[deviceNames.Length];
            var allColliders = store.GetComponentsInChildren<BoxCollider>();
            for (int i = 0; i < deviceNames.Length; i++)
            {
                devices[i] = allColliders.First(c => c.name == deviceNames[i]);
                deviceShots[i] = Shot($"{deviceNames[i]}Shot", shots, intro.StartFieldOfView, intro.StoreShotPriority - 1);
                deviceShots[i].gameObject.AddComponent<ShotFramer>().ConfigureObject(cam, devices[i], kioskShot.transform, intro.DeviceFocusRise, intro.DeviceFocusFrameSize, intro.DeviceFocusOffsetY);
            }
            // 웹 앱이 부품을 가리킬 때 쓰는 이름 (KioskBridge "haenaebom:focusDevice"의 device 값)
            string[] deviceKeys = { "card", "receipt", "scanner" };
            var deviceFocus = director.AddComponent<KioskDeviceFocus>();
            deviceFocus.Configure(intro, introDirector, brain, cam, focusDof, devices, deviceShots, deviceKeys);

            // 미션 성공 뒤 영수증 인쇄: 영수증 출력기를 눌렀을 때와 같은 샷으로 종이가 나오는 모습을 보여 준다
            int printerIndex = System.Array.IndexOf(deviceNames, ReceiptPrinterName);
            var paper = devices[printerIndex].transform.Find(ReceiptPaperName);
            var receiptShot = deviceShots[printerIndex];
            var theme = LoadOrCreate<CafeTheme>(ThemePath);
            var kiosk = l.Kiosk;
            var printer = director.AddComponent<ReceiptPrinter>();
            float paperLength = kiosk.ReceiptPaperSize.y;
            var receiptHint = Hint(director, intro, paper);
            printer.Configure(intro, theme, cam, paper, paper.GetComponent<Collider>(),
                paper.Find(ReceiptTextName).GetComponent<TMP_Text>(), paperLength, receiptShot, focusDof, deviceFocus,
                receiptHint);

            // 결제 연습 미니게임: 체크카드를 끌어 투입구에 꽂기 / 휴대폰 바코드를 스캐너에 대기
            var terminal = devices[System.Array.IndexOf(deviceNames, CardTerminalName)].transform;
            var scanner = devices[System.Array.IndexOf(deviceNames, ScannerName)].transform;
            var shelf = terminal.parent;

            Vector3 cardSize = kiosk.PaymentCardSize;
            var cardModel = terminal.Find(PaymentCardName);
            Vector3 cardSnap = terminal.Find("Slot").localPosition + Vector3.back * (cardSize.z * 0.5f + SurfaceGap);
            var cardHome = new Pose(cardSnap + intro.PaymentCardHomeOffset, Quaternion.identity);
            var cardHint = Hint(director, intro, cardModel);
            var cardItem = director.AddComponent<PaymentItem>();
            cardItem.Configure(intro, cam, cardModel, cardModel.GetComponent<Collider>(),
                cardHome,
                new Pose(cardSnap, Quaternion.identity),
                new Pose(cardSnap + Vector3.forward * cardSize.z * 0.6f, Quaternion.identity), // 길이의 60%가 들어간다
                terminal.Find("TapLight").GetComponent<Renderer>(),
                PaymentItem.TurnMode.Twist, Vector3.up, 90f, intro.PaymentCardStartTurns, // 카드 면 위에서 돌려 칩을 투입구 쪽(+z)으로
                cardHint);

            Vector3 phoneSize = kiosk.PhoneSize;
            var phoneModel = scanner.Find(PaymentPhoneName);
            float scannerTop = scanner.GetComponent<MeshFilter>().sharedMesh.bounds.max.y;
            // 긴 축(y)으로 뒤집은 자세가 맞는 방향: 화면(-z)이 아래(스캐너 창)를, 윗끝이 키오스크 쪽(+z)을 본다
            var flip = Quaternion.AngleAxis(180f, Vector3.up);
            var phoneDown = Quaternion.Euler(90f, 0f, 0f) * flip;
            Vector3 phoneFinish = new Vector3(0f, scannerTop + phoneSize.z * 0.5f + SurfaceGap * 2f, 0f);
            Vector3 phoneSnap = phoneFinish + Vector3.up * phoneSize.y * 0.3f;
            var phoneHome = new Pose(phoneSnap + intro.PaymentPhoneHomeOffset, Quaternion.Euler(intro.PaymentPhoneHomeTilt, 0f, 0f) * flip);
            var phoneHint = Hint(director, intro, phoneModel);
            var phoneItem = director.AddComponent<PaymentItem>();
            phoneItem.Configure(intro, cam, phoneModel, phoneModel.GetComponent<Collider>(),
                phoneHome,
                new Pose(phoneSnap, phoneDown),
                new Pose(phoneFinish, phoneDown),
                shelf.Find("ScannerLight").GetComponent<Renderer>(),
                PaymentItem.TurnMode.Flip, Vector3.up, 180f, intro.PaymentPhoneStartTurns, // 처음엔 화면이 사용자 쪽: 뒤집어야 한다
                phoneHint);

            var minigame = director.AddComponent<PaymentMinigame>();
            minigame.Configure(deviceFocus, cardItem, phoneItem);

            // 키오스크 화면 웹 앱이 보내는 메시지를 받는 다리
            director.AddComponent<KioskBridge>().Configure(intro, iframe, deviceFocus, minigame, printer);
        }

        /// <summary>물건(model)의 유령 복제(키오스크 빌더가 만든 "{이름}Ghost", 같은 부모)를 ActionHint로 묶는다.</summary>
        private static ActionHint Hint(GameObject director, KioskIntroSettings intro, Transform model)
        {
            var hint = director.AddComponent<ActionHint>();
            hint.Configure(intro, model.parent.Find(model.name + GhostSuffix));
            return hint;
        }

        private static CinemachineCamera Shot(string name, Transform parent, float fieldOfView, int priority)
        {
            var go = new GameObject(name, typeof(CinemachineCamera));
            go.transform.SetParent(parent, false);
            var vcam = go.GetComponent<CinemachineCamera>();
            var lens = vcam.Lens;
            lens.FieldOfView = fieldOfView;
            vcam.Lens = lens;
            vcam.Priority = priority;
            return vcam;
        }

        // ───────────────────────── 헬퍼 ─────────────────────────

        private static Transform Group(string name, Transform parent)
        {
            var go = new GameObject(name).transform;
            go.SetParent(parent, false);
            return go;
        }

        /// <summary>
        /// 상자. 크기별 전용 메쉬를 써서 UV가 미터 단위가 되게 한다. (스케일 1)
        /// 그래서 벽돌/보도블록 텍스처가 상자 크기와 상관없이 같은 실제 크기로 반복된다.
        /// </summary>
        private static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            return MeshPart(name, parent, pos, Vector3.one, BoxMesh(size), mat);
        }

        /// <summary>앞(-z)을 향한 판 한 장. 상자처럼 UV가 미터 단위라 벽 텍스처가 같은 크기로 반복된다.</summary>
        private static GameObject FrontPanel(string name, Transform parent, Vector3 center, Vector2 size, Material mat)
        {
            string key = $"Front_{size.x:F3}x{size.y:F3}";
            if (!BoxCache.TryGetValue(key, out var mesh))
            {
                float hx = size.x * 0.5f, hy = size.y * 0.5f;
                var verts = new List<Vector3> { new(-hx, -hy, 0f), new(-hx, hy, 0f), new(hx, hy, 0f), new(hx, -hy, 0f) };
                var normals = new List<Vector3> { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
                var uvs = new List<Vector2> { new(-hx, -hy), new(-hx, hy), new(hx, hy), new(hx, -hy) };
                mesh = SaveContainerMesh(key, verts, normals, uvs, new List<int> { 0, 1, 2, 0, 2, 3 });
            }
            return MeshPart(name, parent, center, Vector3.one, mesh, mat);
        }

        /// <summary>이전 빌드의 상자 메쉬 묶음을 지우고 새 컨테이너 에셋을 만든다. (프리팹/씬도 매번 새로 만들어짐)</summary>
        private static void ResetBoxMeshes()
        {
            BoxCache.Clear();
            AssetDatabase.DeleteAsset(BoxMeshContainerPath);
            boxContainer = new Mesh { name = "Boxes" };
            AssetDatabase.CreateAsset(boxContainer, BoxMeshContainerPath);
        }

        private static Mesh BoxMesh(Vector3 size)
        {
            string key = $"Box_{size.x:F3}x{size.y:F3}x{size.z:F3}";
            if (BoxCache.TryGetValue(key, out var cached)) return cached;

            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            Vector3 half = size * 0.5f;
            // 면마다 (법선, UV 가로축, UV 세로축). 세로축은 가능하면 위(Y)라서 벽돌 줄이 수평이 된다.
            var faces = new[]
            {
                (Vector3.forward, Vector3.right, Vector3.up), (Vector3.back, Vector3.right, Vector3.up),
                (Vector3.right, Vector3.forward, Vector3.up), (Vector3.left, Vector3.forward, Vector3.up),
                (Vector3.up, Vector3.right, Vector3.forward), (Vector3.down, Vector3.right, Vector3.forward),
            };
            foreach (var (n, ua, va) in faces)
            {
                int start = verts.Count;
                for (int i = 0; i < 4; i++)
                {
                    float su = (i == 1 || i == 2) ? 1f : -1f;
                    float sv = i >= 2 ? 1f : -1f;
                    var p = Vector3.Scale(n, half) + Vector3.Scale(ua * su, half) + Vector3.Scale(va * sv, half);
                    verts.Add(p);
                    normals.Add(n);
                    uvs.Add(new Vector2(Vector3.Dot(p, ua), Vector3.Dot(p, va)));
                }
                AddOutwardTri(tris, verts, start, start + 1, start + 2, n);
                AddOutwardTri(tris, verts, start, start + 2, start + 3, n);
            }

            var mesh = new Mesh { name = key };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents(); // 노멀맵에 필요
            Unwrapping.GenerateSecondaryUVSet(mesh); // 라이트맵용 UV2
            AssetDatabase.AddObjectToAsset(mesh, boxContainer);
            BoxCache[key] = mesh;
            return mesh;
        }

        /// <summary>Y축 원통. Unity 기본 원통 높이는 2이므로 높이 스케일을 절반으로 준다.</summary>
        private static GameObject Cylinder(string name, Transform parent, Vector3 pos, float radius, float height, Material mat)
        {
            return Prepare(GameObject.CreatePrimitive(PrimitiveType.Cylinder), name, parent, pos,
                new Vector3(radius * 2f, height * 0.5f, radius * 2f), mat);
        }

        /// <summary>도형은 순수 외형용이므로 콜라이더를 제거한다.</summary>
        private static GameObject Prepare(GameObject go, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>정면(-z)에서 읽히는 3D TextMeshPro. 지정 영역에 맞춰 자동 크기 조절.</summary>
        private static TextMeshPro Label(string name, Transform parent, Vector3 pos, Vector2 size, string text,
            Color color, TMP_FontAsset font, FontStyles style)
        {
            var go = new GameObject(name, typeof(TextMeshPro));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var tmp = go.GetComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.rectTransform.sizeDelta = size;
            tmp.text = text;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0f;
            tmp.fontSizeMax = AutoSizeMax;
            // 동적 폰트에 필요한 한글 글자를 지금 아틀라스에 추가해 두고 메쉬를 바로 만든다.
            tmp.ForceMeshUpdate(true, true);
            return tmp;
        }

        /// <summary>색상별 URP Lit 머티리얼을 에셋으로 만들거나 갱신한다.</summary>
        private static Material Mat(string key, Color color, float smoothness, Color? emission = null)
        {
            if (MaterialCache.TryGetValue(key, out var cached)) return cached;
            string path = $"{MaterialFolder}/M_{key}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find(LitShaderName));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            ApplySurfaceDetail(mat, surfaces != null ? surfaces.Find(key) : null);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                mat.SetColor("_EmissionColor", emission.Value);
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
            }
            EditorUtility.SetDirty(mat);
            MaterialCache[key] = mat;
            return mat;
        }

        /// <summary>
        /// URP Lit 투명 유리. 반사광(스페큘러)은 투명도와 상관없이 유지(Preserve Specular)해 진짜 유리처럼 보이게 한다.
        /// color의 알파가 불투명도.
        /// </summary>
        private static Material GlassMat(string key, Color color, float smoothness)
        {
            var mat = Mat(key, color, smoothness);
            mat.SetFloat("_Surface", 1f);            // Transparent
            mat.SetFloat("_Blend", 0f);              // Alpha
            mat.SetFloat("_BlendModePreserveSpecular", 1f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.One);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>표면 디테일이 있으면 알베도/노멀맵을 미터 단위 반복으로 붙이고, 없으면 떼어 낸다.</summary>
        private static void ApplySurfaceDetail(Material mat, SurfaceDetail detail)
        {
            bool has = detail != null && detail.Albedo != null && detail.Normal != null;
            mat.SetTexture("_BaseMap", has ? detail.Albedo : null);
            mat.SetTexture("_BumpMap", has ? detail.Normal : null);
            mat.SetTextureScale("_BaseMap", has ? Vector2.one / detail.WorldSize : Vector2.one);
            mat.SetFloat("_BumpScale", has ? detail.BumpScale : 1f);
            if (has) mat.EnableKeyword("_NORMALMAP");
            else mat.DisableKeyword("_NORMALMAP");
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>
        /// 폰트를 준비한다. (둘 다 SIL OFL 1.1 오픈소스 폰트)
        /// 본문: Pretendard Bold (한글), 간판: Montserrat ExtraBold (영문 로고).
        /// 웹 빌드 용량을 줄이기 위해 테마 문구에 실제로 쓰인 글자만 정적(Static) 아틀라스로 굽는다.
        /// 문구를 바꾸면 빌드 메뉴를 다시 실행해야 새 글자가 아틀라스에 들어간다.
        /// </summary>
        private static void PrepareFonts(CafeTheme theme)
        {
            string signText = theme.BrandWordLeft + theme.BrandWordRight + theme.LogoText + theme.TaglineLeft + theme.TaglineRight;
            var body = BakeStaticFont(BodyFontSourcePath, BodyFontAssetPath, CollectThemeText(theme) + BaseCharacters);
            var sign = BakeStaticFont(SignFontSourcePath, SignFontAssetPath, signText + BaseCharacters);

            var so = new SerializedObject(theme);
            AssignIfEmpty(so.FindProperty("font"), body);
            AssignIfEmpty(so.FindProperty("signFont"), sign);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>테마 그림이 비어 있으면 기본 SVG 스프라이트를 넣는다.</summary>
        private static void AssignDefaultImages(CafeTheme theme)
        {
            var so = new SerializedObject(theme);
            foreach (var (field, path) in new[] { ("signLogoImage", SignLogoImagePath) })
            {
                var prop = so.FindProperty(field);
                if (prop.objectReferenceValue == null) prop.objectReferenceValue = LoadSvgSprite(path);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignIfEmpty(SerializedProperty property, TMP_FontAsset fontAsset)
        {
            if (property.objectReferenceValue != null) return;
            property.objectReferenceValue = fontAsset != null ? fontAsset : TMP_Settings.defaultFontAsset;
        }

        /// <summary>테마의 모든 문자열 필드(배열 포함)를 모아 하나의 문자열로 만든다. 리치 텍스트 태그는 제외.</summary>
        private static string CollectThemeText(CafeTheme theme)
        {
            var sb = new StringBuilder();
            var it = new SerializedObject(theme).GetIterator();
            while (it.Next(true))
            {
                if (it.propertyType == SerializedPropertyType.String) sb.Append(it.stringValue);
            }
            return Regex.Replace(sb.ToString(), "<[^>]+>", string.Empty);
        }

        /// <summary>
        /// 지정한 글자만 담은 정적 폰트 에셋을 (같은 경로/GUID를 유지하며) 다시 굽는다.
        /// 글자가 다 들어갈 때까지 아틀라스 크기를 키운다. 정적 모드에서는 원본 폰트 파일이 빌드에 포함되지 않는다.
        /// </summary>
        private static TMP_FontAsset BakeStaticFont(string sourcePath, string assetPath, string characters)
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>(sourcePath);
            if (source == null)
            {
                Debug.LogWarning($"폰트 파일이 없습니다: {sourcePath}");
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            }

            string unique = new string(characters.Where(c => !char.IsControl(c)).Distinct().ToArray());
            var fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (fontAsset == null)
            {
                fontAsset = TMP_FontAsset.CreateFontAsset(source, FontSamplingSize, FontPadding,
                    UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, FontAtlasSizes[0], FontAtlasSizes[0],
                    AtlasPopulationMode.Dynamic, false);
                fontAsset.name = Path.GetFileNameWithoutExtension(assetPath);
                AssetDatabase.CreateAsset(fontAsset, assetPath);
                // 아틀라스 텍스처와 머티리얼을 폰트 에셋의 하위 에셋으로 저장해야 씬/빌드에서 유지된다.
                fontAsset.atlasTextures[0].name = fontAsset.name + " Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
                fontAsset.material.name = fontAsset.name + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            // 다시 굽는 동안만 동적 모드로 전환 (원본 폰트 참조가 복구됨)
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            fontAsset.isMultiAtlasTexturesEnabled = false;
            string missing = unique;
            foreach (int size in FontAtlasSizes)
            {
                var so = new SerializedObject(fontAsset);
                so.FindProperty("m_AtlasWidth").intValue = size;
                so.FindProperty("m_AtlasHeight").intValue = size;
                so.ApplyModifiedPropertiesWithoutUndo();
                fontAsset.ClearFontAssetData(true);
                if (fontAsset.TryAddCharacters(unique, out missing)) break;
            }
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning($"{fontAsset.name}: 아틀라스에 넣지 못한 글자 [{missing}]");

            fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            return fontAsset;
        }

        private static void EnsureFolders()
        {
            foreach (var folder in new[] { DataFolder, MaterialFolder, MeshFolder, PrefabFolder, SceneFolder })
            {
                if (AssetDatabase.IsValidFolder(folder)) continue;
                AssetDatabase.CreateFolder(Path.GetDirectoryName(folder)!.Replace('\\', '/'), Path.GetFileName(folder));
            }
        }

        private static void AddSceneToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
