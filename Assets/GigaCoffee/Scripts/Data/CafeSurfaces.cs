using System;
using UnityEngine;

namespace GigaCoffee.Data
{
    /// <summary>표면 무늬 종류. 모두 이음매 없이 반복(타일링)되는 절차적 텍스처로 생성된다.</summary>
    public enum SurfacePattern
    {
        Brick,   // 엇갈려 쌓은 벽돌/보도블록/타일 (홀수 줄 반 칸 밀림)
        Planks,  // 나무 판재 (줄마다 무작위로 밀림 + 결 무늬)
        Panel,   // 큰 패널 격자 (밀림 없음, 얇은 이음매)
        Plaster, // 미장/페인트 벽 (노이즈만)
        Canvas,  // 천막 직조 무늬
        Ribbed,  // 금속 골판 (세로 접힘만, 가로선 없음)
    }

    /// <summary>
    /// 머티리얼 하나에 입힐 표면 디테일 설정. 생성된 알베도(밝기 변화) + 노멀맵으로 굴곡을 흉내 낸다.
    /// 텍스처는 회색조라서 머티리얼의 Base Color(테마 색)와 곱해진다.
    /// </summary>
    [Serializable]
    public class SurfaceDetail
    {
        [Tooltip("CafeModelBuilder의 머티리얼 키 (예: Sidewalk, InteriorWall)")]
        [SerializeField] private string materialKey;
        [SerializeField] private SurfacePattern pattern;
        [Tooltip("텍스처 한 장이 덮는 실제 크기 (미터)")]
        [SerializeField] private float worldSize = 1f;
        [Tooltip("텍스처 한 장 안의 칸 수 (가로, 세로)")]
        [SerializeField] private Vector2Int cells = new Vector2Int(4, 8);
        [Tooltip("이음매(줄눈) 폭 (미터)")]
        [SerializeField] private float jointWidth = 0.006f;
        [Tooltip("칸 가장자리 경사 폭 (미터)")]
        [SerializeField] private float bevelWidth = 0.01f;
        [SerializeField] private float noiseFrequency = 8f;
        [SerializeField, Range(0f, 1f)] private float noiseStrength = 0.3f;
        [Tooltip("칸마다 밝기 차이")]
        [SerializeField, Range(0f, 0.5f)] private float albedoVariation = 0.12f;
        [Tooltip("이음매 밝기 배율 (1 = 칸과 동일)")]
        [SerializeField, Range(0f, 1f)] private float jointShade = 0.7f;
        [Tooltip("머티리얼 노멀 강도 (_BumpScale)")]
        [SerializeField] private float bumpScale = 1f;
        [Tooltip("자동 생성됨")]
        [SerializeField] private Texture2D albedo;
        [Tooltip("자동 생성됨")]
        [SerializeField] private Texture2D normal;

        public SurfaceDetail() { }

        public SurfaceDetail(string materialKey, SurfacePattern pattern, float worldSize, Vector2Int cells,
            float jointWidth, float bevelWidth, float noiseFrequency, float noiseStrength,
            float albedoVariation, float jointShade, float bumpScale)
        {
            this.materialKey = materialKey;
            this.pattern = pattern;
            this.worldSize = worldSize;
            this.cells = cells;
            this.jointWidth = jointWidth;
            this.bevelWidth = bevelWidth;
            this.noiseFrequency = noiseFrequency;
            this.noiseStrength = noiseStrength;
            this.albedoVariation = albedoVariation;
            this.jointShade = jointShade;
            this.bumpScale = bumpScale;
        }

        public string MaterialKey => materialKey;
        public SurfacePattern Pattern => pattern;
        public float WorldSize => worldSize;
        public Vector2Int Cells => cells;
        public float JointWidth => jointWidth;
        public float BevelWidth => bevelWidth;
        public float NoiseFrequency => noiseFrequency;
        public float NoiseStrength => noiseStrength;
        public float AlbedoVariation => albedoVariation;
        public float JointShade => jointShade;
        public float BumpScale => bumpScale;
        public Texture2D Albedo => albedo;
        public Texture2D Normal => normal;
    }

    /// <summary>
    /// 매장 머티리얼별 표면 디테일 목록. 값을 바꾼 뒤 메뉴 "Giga Coffee/Regenerate Surface Textures"로 다시 만든다.
    /// </summary>
    [CreateAssetMenu(fileName = "CafeSurfaces", menuName = "Giga Coffee/Cafe Surfaces")]
    public class CafeSurfaces : ScriptableObject
    {
        [SerializeField] private int textureSize = 512;
        [SerializeField] private int randomSeed = 7;
        [SerializeField] private SurfaceDetail[] surfaces =
        {
            //                key              pattern                 size  cells                     joint   bevel  freq noise var   jointShade bump
            new SurfaceDetail("Sidewalk",      SurfacePattern.Brick,   1.6f, new Vector2Int(4, 8),   0.004f, 0.010f, 12f, 0.12f, 0.07f, 0.85f, 0.5f),
            new SurfaceDetail("NeighborLeft",  SurfacePattern.Brick,   1.0f, new Vector2Int(4, 15),  0.008f, 0.010f, 16f, 0.30f, 0.20f, 0.60f, 1.2f),
            new SurfaceDetail("NeighborRight", SurfacePattern.Plaster, 2.0f, new Vector2Int(1, 1),   0f,     0f,     12f, 1.00f, 0.08f, 1.00f, 0.5f),
            new SurfaceDetail("UpperFacade",   SurfacePattern.Panel,   3.0f, new Vector2Int(2, 2),   0.010f, 0.004f,  8f, 0.20f, 0.06f, 0.50f, 0.8f),
            new SurfaceDetail("InteriorWall",  SurfacePattern.Brick,   0.8f, new Vector2Int(4, 11),  0.004f, 0.006f, 12f, 0.10f, 0.03f, 0.90f, 0.45f),
            new SurfaceDetail("InteriorFloor", SurfacePattern.Planks,  2.0f, new Vector2Int(2, 12),  0.003f, 0.003f,  6f, 0.60f, 0.18f, 0.55f, 0.6f),
            new SurfaceDetail("Wood",          SurfacePattern.Planks,  1.5f, new Vector2Int(1, 4),   0.002f, 0.003f,  6f, 0.60f, 0.10f, 0.60f, 0.4f),
            new SurfaceDetail("RoomWall",      SurfacePattern.Ribbed,  2.4f, new Vector2Int(16, 1),  0.006f, 0.030f,  8f, 0.02f, 0.00f, 0.85f, 1.4f),
            new SurfaceDetail("RoomFloor",     SurfacePattern.Panel,   2.4f, new Vector2Int(4, 4),   0.003f, 0.004f, 12f, 0.25f, 0.06f, 0.70f, 0.6f),
            new SurfaceDetail("Road",          SurfacePattern.Plaster, 2.0f, new Vector2Int(1, 1),   0f,     0f,     32f, 0.80f, 0.10f, 1.00f, 0.6f),
            new SurfaceDetail("Tactile",       SurfacePattern.Ribbed,  0.3f, new Vector2Int(4, 1),   0.020f, 0.008f, 16f, 0.05f, 0.00f, 0.90f, 1.5f),
            new SurfaceDetail("Awning",        SurfacePattern.Canvas,  0.25f, new Vector2Int(24, 24), 0f,    0f,     32f, 0.20f, 0.05f, 1.00f, 0.5f),
        };

        public int TextureSize => textureSize;
        public int RandomSeed => randomSeed;
        public SurfaceDetail[] Surfaces => surfaces;

        /// <summary>머티리얼 키로 표면 디테일을 찾는다. 없으면 null.</summary>
        public SurfaceDetail Find(string materialKey)
        {
            foreach (var s in surfaces)
            {
                if (s.MaterialKey == materialKey) return s;
            }
            return null;
        }
    }
}
