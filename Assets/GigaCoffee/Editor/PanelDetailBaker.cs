using System.Collections.Generic;
using UnityEngine;

namespace GigaCoffee.EditorTools
{
    /// <summary>
    /// 판 위의 작은 입체 디테일(문 테두리 홈, 통풍구, 열쇠 구멍, 스피커 구멍, 창틀/유리/창턱)을 메쉬 대신 텍스처로 굽는다.
    /// - 알베도: 모양마다 색 + 알파 (머티리얼에서 알파 컷아웃)
    /// - 노멀맵: 모양마다 높이(+ 튀어나옴 / - 파임)와 가장자리 경사(베벨) → 조명에 따라 입체로 보인다
    /// - 마스크: 모양마다 매끈함 (URP Lit 메탈릭 맵, A 채널) → 유리는 반짝이고 창틀은 무광
    /// 모양 좌표는 판 중심 기준 미터 (x 오른쪽, y 위). 뒤에 나온 모양이 앞 모양을 덮는다.
    /// 텍스처는 판 크기 그대로 Unity Quad(앞 -z)에 붙인다.
    /// </summary>
    public static class PanelDetailBaker
    {
        /// <summary>판 위 모양 하나: 사각형 또는 원(rect에 내접), 색, 높이(+ 튀어나옴 / - 파임), 매끈함.</summary>
        public struct Shape
        {
            public Rect Rect;
            public bool Round;
            public Color Color;
            public float Height;
            public float Smoothness;

            public static Shape Box(Vector2 center, Vector2 size, Color color, float height, float smoothness) =>
                new Shape { Rect = new Rect(center - size * 0.5f, size), Color = color, Height = height, Smoothness = smoothness };

            public static Shape Circle(Vector2 center, float radius, Color color, float height, float smoothness) =>
                new Shape
                {
                    Rect = new Rect(center - Vector2.one * radius, Vector2.one * radius * 2f), Round = true,
                    Color = color, Height = height, Smoothness = smoothness,
                };
        }

        /// <summary>
        /// panelSize(미터) 판을 texelsPerMeter 해상도로 굽고 folder에 T_{key}_A / _N / _M.png로 저장한다.
        /// bevelMeters: 모양 가장자리 경사 폭 (미터).
        /// </summary>
        public static (Texture2D albedo, Texture2D normal, Texture2D mask) Bake(string folder, string key, Vector2 panelSize,
            IReadOnlyList<Shape> shapes, float texelsPerMeter, float bevelMeters)
        {
            int w = Mathf.Max(4, Mathf.CeilToInt(panelSize.x * texelsPerMeter));
            int h = Mathf.Max(4, Mathf.CeilToInt(panelSize.y * texelsPerMeter));
            var albedo = new Color32[w * h];
            var mask = new Color32[w * h];
            var height = new float[w * h];
            Vector2 origin = -panelSize * 0.5f;

            foreach (var s in shapes)
            {
                // 모양이 덮는 픽셀 범위만 돈다 (픽셀 중심이 모양 안이면 칠한다)
                int x0 = Mathf.Clamp(Mathf.FloorToInt((s.Rect.xMin - origin.x) * texelsPerMeter), 0, w - 1);
                int x1 = Mathf.Clamp(Mathf.CeilToInt((s.Rect.xMax - origin.x) * texelsPerMeter), 0, w - 1);
                int y0 = Mathf.Clamp(Mathf.FloorToInt((s.Rect.yMin - origin.y) * texelsPerMeter), 0, h - 1);
                int y1 = Mathf.Clamp(Mathf.CeilToInt((s.Rect.yMax - origin.y) * texelsPerMeter), 0, h - 1);
                Color32 c = s.Color;
                c.a = 255;
                var m = new Color32(0, 0, 0, (byte)(Mathf.Clamp01(s.Smoothness) * 255f));
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        var p = origin + new Vector2((x + 0.5f) / texelsPerMeter, (y + 0.5f) / texelsPerMeter);
                        float edge = EdgeDistance(s, p);
                        if (edge < 0f) continue;
                        int i = y * w + x;
                        albedo[i] = c;
                        mask[i] = m;
                        // 가장자리 0 → 베벨 폭 안쪽에서 모양 높이까지 둥글게
                        float t = bevelMeters > 0f ? Mathf.Clamp01(edge / bevelMeters) : 1f;
                        height[i] = s.Height * Mathf.Sin(t * Mathf.PI * 0.5f);
                    }
                }
            }

            float bevelPx = Mathf.Max(1f, bevelMeters * texelsPerMeter);
            var normal = LogoReliefBaker.HeightToNormal(height, w, h, bevelPx * 0.5f);

            string baseName = $"{folder}/T_{key}";
            return (SurfaceTextureGenerator.WritePng(baseName + "_A.png", albedo, w, h, false, TextureWrapMode.Clamp),
                    SurfaceTextureGenerator.WritePng(baseName + "_N.png", normal, w, h, true, TextureWrapMode.Clamp),
                    SurfaceTextureGenerator.WritePng(baseName + "_M.png", mask, w, h, false, TextureWrapMode.Clamp));
        }

        /// <summary>점에서 모양 가장자리까지 안쪽 거리 (미터). 밖이면 음수.</summary>
        private static float EdgeDistance(Shape s, Vector2 p)
        {
            if (s.Round)
            {
                float r = s.Rect.width * 0.5f;
                return r - Vector2.Distance(p, s.Rect.center);
            }
            return Mathf.Min(Mathf.Min(p.x - s.Rect.xMin, s.Rect.xMax - p.x), Mathf.Min(p.y - s.Rect.yMin, s.Rect.yMax - p.y));
        }
    }
}
