using UnityEditor;
using UnityEngine;

namespace GigaCoffee.EditorTools
{
    /// <summary>
    /// 평면 SVG 로고를 '튀어나온 입체 글자'처럼 보이게 하는 텍스처 두 장을 굽는다.
    /// - 알베도: 흰색 + 모양 알파 (머티리얼에서 알파 컷아웃, 색은 _BaseColor로 입힘)
    /// - 노멀맵: 가장자리에서 안쪽으로 둥글게 솟는 베벨 높이를 노멀로 변환
    /// 조명에 따라 모서리가 밝고 어두워져 실제 메쉬 없이도 입체로 보인다.
    /// </summary>
    public static class LogoReliefBaker
    {
        // 알파가 이 값 이상이면 로고 안쪽으로 본다.
        private const float InsideThreshold = 0.5f;

        /// <summary>
        /// 로고 스프라이트를 높이 textureHeight(px)로 굽고 folder에 T_{key}_A.png / _N.png로 저장한다.
        /// bevelRatio: 베벨 폭 (텍스처 높이 대비 비율).
        /// </summary>
        public static (Texture2D albedo, Texture2D normal) Bake(Sprite logo, string folder, string key, int textureHeight, float bevelRatio)
        {
            var mask = RenderMask(logo, textureHeight, Mathf.CeilToInt(textureHeight * bevelRatio) + 2, out int w, out int h);
            float bevelPx = Mathf.Max(1f, textureHeight * bevelRatio);
            var height = BevelHeight(mask, w, h, bevelPx);

            var albedo = new Color32[w * h];
            for (int i = 0; i < albedo.Length; i++) albedo[i] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(mask[i]) * 255f));
            var normal = HeightToNormal(height, w, h, bevelPx * 0.5f);

            string baseName = $"{folder}/T_{key}";
            return (SurfaceTextureGenerator.WritePng(baseName + "_A.png", albedo, w, h, false, TextureWrapMode.Clamp),
                    SurfaceTextureGenerator.WritePng(baseName + "_N.png", normal, w, h, true, TextureWrapMode.Clamp));
        }

        /// <summary>
        /// 스프라이트(SVG 임포터가 만든 텍스처 스프라이트)를 원래 비율로 높이 innerHeight에 다시 그려 알파(0~1) 배열을 만든다.
        /// 베벨이 잘리지 않게 사방에 pad 픽셀 여백을 둔다.
        /// </summary>
        private static float[] RenderMask(Sprite sprite, int innerHeight, int pad, out int w, out int h)
        {
            Rect r = sprite.textureRect;
            var src = sprite.texture;
            int innerWidth = Mathf.Max(1, Mathf.RoundToInt(innerHeight * r.width / r.height));

            // 스프라이트 영역만 잘라 원하는 크기로 GPU에서 축소/확대 (원본 텍스처는 읽기 불가여도 됨)
            var rt = RenderTexture.GetTemporary(innerWidth, innerHeight, 0, RenderTextureFormat.ARGB32);
            var scale = new Vector2(r.width / src.width, r.height / src.height);
            var offset = new Vector2(r.x / src.width, r.y / src.height);
            Graphics.Blit(src, rt, scale, offset);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var readback = new Texture2D(innerWidth, innerHeight, TextureFormat.RGBA32, false);
            readback.ReadPixels(new Rect(0, 0, innerWidth, innerHeight), 0, 0);
            readback.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var pixels = readback.GetPixels32();
            Object.DestroyImmediate(readback);

            w = innerWidth + pad * 2;
            h = innerHeight + pad * 2;
            var mask = new float[w * h];
            for (int y = 0; y < innerHeight; y++)
                for (int x = 0; x < innerWidth; x++)
                    mask[(y + pad) * w + x + pad] = pixels[y * innerWidth + x].a / 255f;
            return mask;
        }

        /// <summary>
        /// 각 안쪽 픽셀에서 가장 가까운 바깥 픽셀까지 거리(bevelPx까지만 탐색)를 재어
        /// 가장자리 0 → 안쪽 1로 둥글게(사인 곡선) 솟는 높이를 만든다.
        /// </summary>
        private static float[] BevelHeight(float[] mask, int w, int h, float bevelPx)
        {
            int r = Mathf.CeilToInt(bevelPx);
            var height = new float[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float a = mask[y * w + x];
                    if (a < InsideThreshold) continue;
                    float best = r * r + 1f;
                    for (int dy = -r; dy <= r; dy++)
                    {
                        int yy = y + dy;
                        for (int dx = -r; dx <= r; dx++)
                        {
                            int xx = x + dx;
                            float d2 = dx * dx + dy * dy;
                            if (d2 >= best) continue;
                            bool outside = xx < 0 || yy < 0 || xx >= w || yy >= h || mask[yy * w + xx] < InsideThreshold;
                            if (outside) best = d2;
                        }
                    }
                    float t = Mathf.Clamp01((Mathf.Sqrt(best) - 0.5f) / bevelPx);
                    height[y * w + x] = Mathf.Sin(t * Mathf.PI * 0.5f);
                }
            }
            return height;
        }

        /// <summary>높이맵 → 탄젠트 공간 노멀맵 (가장자리는 반복하지 않고 끝 픽셀을 씀).</summary>
        internal static Color32[] HeightToNormal(float[] hgt, int w, int h, float slope)
        {
            var result = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = hgt[y * w + Mathf.Min(x + 1, w - 1)] - hgt[y * w + Mathf.Max(x - 1, 0)];
                    float dy = hgt[Mathf.Min(y + 1, h - 1) * w + x] - hgt[Mathf.Max(y - 1, 0) * w + x];
                    var n = new Vector3(-dx * slope, -dy * slope, 1f).normalized;
                    result[y * w + x] = new Color32(
                        (byte)((n.x * 0.5f + 0.5f) * 255f),
                        (byte)((n.y * 0.5f + 0.5f) * 255f),
                        (byte)((n.z * 0.5f + 0.5f) * 255f), 255);
                }
            }
            return result;
        }
    }
}
