using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Rendering;

namespace GigaCoffee.Data
{
    /// <summary>
    /// 기가커피 씬의 조명 데이터: 환경광, 태양, 실내 조명, 반사 프로브, 후처리, 렌더 파이프라인 품질.
    /// 라이트맵(구운 조명)을 기본으로 써서 웹(WebGL)에서도 가볍게 좋은 조명을 낸다.
    /// </summary>
    [CreateAssetMenu(fileName = "CafeLighting", menuName = "Giga Coffee/Cafe Lighting")]
    public class CafeLighting : ScriptableObject
    {
        [Header("Ambient (Trilight)")]
        [SerializeField] private Color ambientSkyColor = new Color32(0xB4, 0xC8, 0xDE, 0xFF);
        [SerializeField] private Color ambientEquatorColor = new Color32(0xB8, 0xB0, 0xA4, 0xFF);
        [SerializeField] private Color ambientGroundColor = new Color32(0x6E, 0x62, 0x55, 0xFF);

        [Header("Sun (Mixed: 실시간 그림자 + 구운 간접광)")]
        [SerializeField] private Color sunColor = new Color32(0xFF, 0xF1, 0xDE, 0xFF);
        [SerializeField] private float sunIntensity = 1.6f;
        [SerializeField] private Vector3 sunEuler = new Vector3(38f, 22f, 0f);
        [SerializeField, Range(0f, 1f)] private float sunShadowStrength = 0.85f;
        [Tooltip("구운 그림자 가장자리 부드러움 (태양 겉보기 각도, 도)")]
        [SerializeField, Range(0f, 10f)] private float sunBakedShadowAngle = 1.5f;
        [Tooltip("나무 주변 라이트 프로브 간격 (나무 중심에서 x/z로 ±, 미터)")]
        [SerializeField] private float treeProbeRadius = 2.5f;
        [Tooltip("나무 주변 라이트 프로브 높이들 (미터)")]
        [SerializeField] private float[] treeProbeHeights = { 0.3f, 3f, 6.5f };

        [Header("Interior (Baked)")]
        [SerializeField] private Color interiorLightColor = new Color32(0xFF, 0xD9, 0xA0, 0xFF);
        [SerializeField] private float interiorLightIntensity = 3f;
        [Tooltip("천장 면광원 크기 = 실내 바닥 크기 x 이 비율")]
        [SerializeField, Range(0.1f, 1f)] private float interiorLightAreaRatio = 0.7f;
        [Tooltip("펜던트 전구 발광 세기 (블룸이 생기도록 1보다 크게)")]
        [SerializeField] private float pendantBulbEmission = 4f;
        [Tooltip("간판 로고 발광 세기 (1보다 크면 블룸으로 번져 보인다)")]
        [FormerlySerializedAs("signGlowIntensity")]
        [SerializeField] private float signLogoGlowIntensity = 2.5f;
        [Tooltip("간판 글자 발광 세기. 작은 글자가 번져 읽기 어렵지 않게 로고보다 낮게")]
        [SerializeField] private float signTextGlowIntensity = 1.3f;

        [Header("Reflection Probe (Baked)")]
        [SerializeField] private Vector3 reflectionProbeCenter = new Vector3(0f, 3f, -2f);
        [SerializeField] private Vector3 reflectionProbeSize = new Vector3(16f, 9f, 12f);
        [SerializeField] private int reflectionProbeResolution = 128;

        [Header("Render Pipeline (모든 품질 단계에 적용)")]
        [SerializeField] private int msaaSampleCount = 4;
        [SerializeField] private float shadowDistance = 30f;

        [Header("Assets (비어 있으면 빌더가 기본값으로 생성)")]
        [SerializeField] private LightingSettings lightingSettings;
        [SerializeField] private VolumeProfile postProcessProfile;

        public Color AmbientSkyColor => ambientSkyColor;
        public Color AmbientEquatorColor => ambientEquatorColor;
        public Color AmbientGroundColor => ambientGroundColor;
        public Color SunColor => sunColor;
        public float SunIntensity => sunIntensity;
        public Vector3 SunEuler => sunEuler;
        public float SunShadowStrength => sunShadowStrength;
        public float SunBakedShadowAngle => sunBakedShadowAngle;
        public float TreeProbeRadius => treeProbeRadius;
        public float[] TreeProbeHeights => treeProbeHeights;
        public Color InteriorLightColor => interiorLightColor;
        public float InteriorLightIntensity => interiorLightIntensity;
        public float InteriorLightAreaRatio => interiorLightAreaRatio;
        public float PendantBulbEmission => pendantBulbEmission;
        public float SignLogoGlowIntensity => signLogoGlowIntensity;
        public float SignTextGlowIntensity => signTextGlowIntensity;
        public Vector3 ReflectionProbeCenter => reflectionProbeCenter;
        public Vector3 ReflectionProbeSize => reflectionProbeSize;
        public int ReflectionProbeResolution => reflectionProbeResolution;
        public int MsaaSampleCount => msaaSampleCount;
        public float ShadowDistance => shadowDistance;
        public LightingSettings LightingSettings => lightingSettings;
        public VolumeProfile PostProcessProfile => postProcessProfile;
    }
}
