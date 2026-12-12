using System.IO;
using GigaCoffee.Data;
using UnityEditor;
using UnityEngine;

namespace GigaCoffee.EditorTools
{
    /// <summary>
    /// CafeSurfaces 설정으로 이음매 없이 반복되는 알베도(회색조)와 노멀맵 PNG를 만든다.
    /// 외부 이미지 없이 코드로 생성하므로 라이선스 문제가 없고 용량도 작다.
    /// </summary>
    public static class SurfaceTextureGenerator
    {
        // 높이 차이를 노멀 기울기로 바꾸는 배율 (해상도 512 기준). 실제 세기는 머티리얼 _BumpScale로 조정.
        private const float NormalSlopeScale = 6f;
        private const int FbmOctaves = 4;

        /// <summary>텍스처가 비어 있는 항목만(force면 전부) 생성해 SO에 연결한다.</summary>
        public static void EnsureTextures(CafeSurfaces library, string folder, bool force)
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(Path.GetDirectoryName(folder)!.Replace('\\', '/'), Path.GetFileName(folder));
            }

            var so = new SerializedObject(library);
            var list = so.FindProperty("surfaces");
            for (int i = 0; i < library.Surfaces.Length; i++)
            {
                var detail = library.Surfaces[i];
                if (!force && detail.Albedo != null && detail.Normal != null) continue;

                Generate(detail, library.TextureSize, library.RandomSeed + i, out var albedoPixels, out var normalPixels);
                string baseName = $"{folder}/T_{detail.MaterialKey}";
                var element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("albedo").objectReferenceValue =
                    WritePng(baseName + "_A.png", albedoPixels, library.TextureSize, library.TextureSize, false, TextureWrapMode.Repeat);
                element.FindPropertyRelative("normal").objectReferenceValue =
                    WritePng(baseName + "_N.png", normalPixels, library.TextureSize, library.TextureSize, true, TextureWrapMode.Repeat);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(library);
        }

        // ───────────────────────── 생성 ─────────────────────────

        private static void Generate(SurfaceDetail d, int size, int seed, out Color32[] albedo, out Color32[] normal)
        {
            var height = new float[size * size];
            albedo = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, v = (y + 0.5f) / size;
                    Sample(d, u, v, seed, out float h, out float a);
                    height[y * size + x] = h;
                    byte g = (byte)(Mathf.Clamp01(a) * 255f);
                    albedo[y * size + x] = new Color32(g, g, g, 255);
                }
            }
            normal = HeightToNormal(height, size);
        }

        /// <summary>한 점의 높이(0=이음매 바닥, 1=표면)와 밝기를 계산한다.</summary>
        private static void Sample(SurfaceDetail d, float u, float v, int seed, out float height, out float albedo)
        {
            int freq = Mathf.Max(1, Mathf.RoundToInt(d.NoiseFrequency));
            switch (d.Pattern)
            {
                case SurfacePattern.Plaster:
                {
                    float n = Fbm(u, v, freq, freq, seed);
                    height = 0.5f + (n - 0.5f) * d.NoiseStrength;
                    albedo = 1f - d.AlbedoVariation * (1f - n);
                    return;
                }
                case SurfacePattern.Canvas:
                {
                    // 가로/세로 실이 번갈아 위아래로 지나가는 평직 무늬
                    float wx = Mathf.Abs(Mathf.Sin(Mathf.PI * u * d.Cells.x));
                    float wy = Mathf.Abs(Mathf.Sin(Mathf.PI * v * d.Cells.y));
                    bool over = ((Mathf.FloorToInt(u * d.Cells.x) + Mathf.FloorToInt(v * d.Cells.y)) & 1) == 0;
                    float n = Fbm(u, v, freq, freq, seed);
                    height = (over ? wx : wy) * (1f - d.NoiseStrength * 0.5f) + n * d.NoiseStrength * 0.5f;
                    albedo = 1f - d.AlbedoVariation * (1f - height);
                    return;
                }
                default:
                    SampleCells(d, u, v, seed, freq, out height, out albedo);
                    return;
            }
        }

        /// <summary>벽돌/판재/패널: 칸 안은 솟아 있고 이음매는 파여 있다. 거리는 미터 단위로 계산해 칸 비율과 무관하게 일정한 줄눈 폭을 만든다.</summary>
        private static void SampleCells(SurfaceDetail d, float u, float v, int seed, int freq, out float height, out float albedo)
        {
            int cols = Mathf.Max(1, d.Cells.x), rows = Mathf.Max(1, d.Cells.y);
            float cellW = d.WorldSize / cols, cellH = d.WorldSize / rows;

            float fyAll = v * rows;
            int row = Mathf.FloorToInt(fyAll);
            float fy = fyAll - row;
            float offset = d.Pattern switch
            {
                SurfacePattern.Brick => (row & 1) * 0.5f,
                SurfacePattern.Planks => Hash(row, 0, seed),
                _ => 0f,
            };
            float fxAll = u * cols + offset;
            int col = Mathf.FloorToInt(fxAll);
            float fx = fxAll - col;
            col = Mod(col, cols);

            // 세로 골판은 세로 이음매까지의 거리만 본다 (가로선 없음)
            float distX = Mathf.Min(fx, 1f - fx) * cellW;
            float dist = d.Pattern == SurfacePattern.Ribbed ? distX : Mathf.Min(distX, Mathf.Min(fy, 1f - fy) * cellH);
            float face = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(d.JointWidth, d.JointWidth + d.BevelWidth, dist));

            // 판재는 가로로 길게 늘인 결 무늬, 나머지는 고른 노이즈
            float n = d.Pattern == SurfacePattern.Planks
                ? Fbm(u, v, Mathf.Max(1, freq / 4), freq * rows, seed)
                : Fbm(u, v, freq, freq, seed);
            float cellTone = 1f - d.AlbedoVariation * Hash(col, row, seed + 101);

            height = face * (1f - d.NoiseStrength * 0.3f + n * d.NoiseStrength * 0.3f);
            float surface = cellTone * (1f - d.NoiseStrength * 0.15f * (1f - n));
            albedo = Mathf.Lerp(d.JointShade, surface, face);
        }

        /// <summary>높이맵 → 탄젠트 공간 노멀맵 (가장자리는 반대편과 이어서 계산해 이음매가 없다).</summary>
        private static Color32[] HeightToNormal(float[] h, int size)
        {
            var result = new Color32[size * size];
            float k = NormalSlopeScale * size / 512f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = h[y * size + Mod(x + 1, size)] - h[y * size + Mod(x - 1, size)];
                    float dy = h[Mod(y + 1, size) * size + x] - h[Mod(y - 1, size) * size + x];
                    var n = new Vector3(-dx * k, -dy * k, 1f).normalized;
                    result[y * size + x] = new Color32(
                        (byte)((n.x * 0.5f + 0.5f) * 255f),
                        (byte)((n.y * 0.5f + 0.5f) * 255f),
                        (byte)((n.z * 0.5f + 0.5f) * 255f), 255);
                }
            }
            return result;
        }

        // ───────────────────────── 노이즈 ─────────────────────────

        /// <summary>주기(px, py)로 반복되는 프랙탈 노이즈, 0~1.</summary>
        private static float Fbm(float u, float v, int px, int py, int seed)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int o = 0; o < FbmOctaves; o++)
            {
                int f = 1 << o;
                sum += ValueNoise(u * px * f, v * py * f, px * f, py * f, seed + o * 31) * amp;
                norm += amp;
                amp *= 0.5f;
            }
            return sum / norm;
        }

        private static float ValueNoise(float x, float y, int px, int py, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float tx = x - x0, ty = y - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            int ax = Mod(x0, px), bx = Mod(x0 + 1, px), ay = Mod(y0, py), by = Mod(y0 + 1, py);
            float a = Mathf.Lerp(Hash(ax, ay, seed), Hash(bx, ay, seed), tx);
            float b = Mathf.Lerp(Hash(ax, by, seed), Hash(bx, by, seed), tx);
            return Mathf.Lerp(a, b, ty);
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        private static int Mod(int a, int m) => ((a % m) + m) % m;

        // ───────────────────────── 저장 ─────────────────────────

        /// <summary>픽셀을 PNG로 저장하고 텍스처(또는 노멀맵)로 가져온다. 알베도의 알파는 투명도로 쓴다.</summary>
        internal static Texture2D WritePng(string path, Color32[] pixels, int width, int height, bool isNormal, TextureWrapMode wrap)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false, isNormal);
            tex.SetPixels32(pixels);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !isNormal;
            importer.wrapMode = wrap;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = !isNormal;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = Mathf.NextPowerOfTwo(Mathf.Max(width, height));
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
