using GigaCoffee.Data;
using UnityEditor;
using UnityEngine;

namespace GigaCoffee.EditorTools
{
    /// <summary>
    /// 거리 소품 (서울 골목 카페 거리 참고): 도로/연석/횡단보도/중앙선, 점자블록, 볼라드,
    /// 가로수, 화분, 야외 좌석과 파라솔, 이웃 건물 창문.
    /// 매장 본체 빌더(CafeModelBuilder.cs)의 헬퍼(Box, Mat, Cylinder, Chair 등)를 함께 쓴다.
    /// </summary>
    public static partial class CafeModelBuilder
    {
        // 파라솔 천: 위가 뾰족한 원뿔. FrustumMesh는 윗지름 1 기준이므로 아랫지름을 이 배수로 크게 만든다.
        private const float ParasolConeRatio = 12f;
        // 수관(나뭇잎 덩어리) 배치 난수 시드. 값이 같으면 매번 같은 모양.
        private const int TreeSeed = 1234;

        private static void BuildStreetDressing(Transform root, CafeTheme t, CafeLayout l)
        {
            var street = Group("StreetDressing", root);
            BuildRoad(street, t, l);
            BuildTactilePaving(street, t, l);
            BuildBollards(street, t, l);
            for (int i = 0; i < l.TreePositions.Length; i++) BuildTree(street, $"Tree_{i}", l.TreePositions[i], i, t, l);
            for (int i = 0; i < l.PlanterPositions.Length; i++) BuildPlanter(street, $"Planter_{i}", l.PlanterPositions[i], i, t, l);
            BuildOutdoorSeat(street, t, l);
            foreach (float side in new[] { -1f, 1f }) BuildNeighborWindows(street, side, t, l);
        }

        /// <summary>연석 + 아스팔트 도로 + 노란 중앙선(두 줄) + 흰 횡단보도.</summary>
        private static void BuildRoad(Transform parent, CafeTheme t, CafeLayout l)
        {
            var road = Group("Road", parent);
            float sw = l.SidewalkWidth;
            float curbZ = -l.SidewalkDepth;
            float roadTop = -l.CurbHeight;
            float mark = l.RoadMarkThickness;

            Box("Curb", road, new Vector3(0f, (SurfaceGap - l.CurbHeight - l.SidewalkThickness) * 0.5f, curbZ + l.CurbWidth * 0.5f),
                new Vector3(sw, l.CurbHeight + l.SidewalkThickness + SurfaceGap, l.CurbWidth), Mat("Curb", t.CurbColor, 0.2f));
            Box("Asphalt", road, new Vector3(0f, roadTop - l.SidewalkThickness * 0.5f, curbZ - l.RoadDepth * 0.5f),
                new Vector3(sw, l.SidewalkThickness, l.RoadDepth), Mat("Road", t.RoadColor, 0.15f));

            // 중앙선: 횡단보도 구간은 끊는다.
            var yellow = Mat("RoadYellow", t.TactileColor, 0.3f);
            float centerZ = curbZ - l.RoadDepth * 0.5f;
            float cwLeft = l.CrosswalkCenterX - l.CrosswalkWidth * 0.5f;
            float cwRight = l.CrosswalkCenterX + l.CrosswalkWidth * 0.5f;
            foreach (float off in new[] { -1f, 1f })
            {
                float z = centerZ + off * (l.LaneLineGap + l.LaneLineWidth) * 0.5f;
                float leftLen = cwLeft + sw * 0.5f, rightLen = sw * 0.5f - cwRight;
                Box("CenterLineA", road, new Vector3(-sw * 0.5f + leftLen * 0.5f, roadTop + mark * 0.5f, z), new Vector3(leftLen, mark, l.LaneLineWidth), yellow);
                Box("CenterLineB", road, new Vector3(cwRight + rightLen * 0.5f, roadTop + mark * 0.5f, z), new Vector3(rightLen, mark, l.LaneLineWidth), yellow);
            }

            // 횡단보도 줄무늬: 연석에서 도로 끝까지 일정 간격
            var white = Mat("RoadWhite", t.BannerLightColor, 0.3f);
            float step = l.CrosswalkStripeDepth + l.CrosswalkStripeGap;
            int count = Mathf.FloorToInt((l.RoadDepth - l.CrosswalkStripeGap) / step);
            for (int i = 0; i < count; i++)
            {
                float z = curbZ - l.CrosswalkStripeGap - l.CrosswalkStripeDepth * 0.5f - i * step;
                Box($"Crosswalk_{i}", road, new Vector3(l.CrosswalkCenterX, roadTop + mark * 0.5f, z),
                    new Vector3(l.CrosswalkWidth, mark, l.CrosswalkStripeDepth), white);
            }
        }

        /// <summary>
        /// 노란 선형 점자블록(유도블록) 한 줄. 상자를 90도 돌려 세로 골 무늬(Tactile 텍스처)가 걷는 방향(x)과 나란하게 한다.
        /// </summary>
        private static void BuildTactilePaving(Transform parent, CafeTheme t, CafeLayout l)
        {
            var strip = Box("TactilePaving", parent, new Vector3(0f, l.TactileHeight * 0.5f, l.TactileCenterZ),
                new Vector3(l.TactileWidth, l.TactileHeight, l.SidewalkWidth), Mat("Tactile", t.TactileColor, 0.3f));
            strip.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        }

        /// <summary>연석 안쪽 회색 볼라드 줄 (가로수 근처는 비움). 윗부분에 밝은 띠.</summary>
        private static void BuildBollards(Transform parent, CafeTheme t, CafeLayout l)
        {
            var bollards = Group("Bollards", parent);
            var metal = Mat("Metal", t.MetalColor, 0.8f);
            var band = Mat("BannerLight", t.BannerLightColor, 0.3f);
            float z = -l.SidewalkDepth + l.BollardInsetFromCurb;
            float half = l.SidewalkWidth * 0.5f - l.BollardSpacing * 0.5f;
            int index = 0;
            for (float x = -half; x <= half; x += l.BollardSpacing)
            {
                bool nearTree = false;
                foreach (var tp in l.TreePositions) nearTree |= Mathf.Abs(tp.x - x) < l.TreePitSize;
                if (nearTree) continue;
                var b = Group($"Bollard_{index++}", bollards);
                b.localPosition = new Vector3(x, 0f, z);
                Cylinder("Post", b, new Vector3(0f, l.BollardHeight * 0.5f, 0f), l.BollardRadius, l.BollardHeight, metal);
                float bandH = l.BollardHeight * 0.08f;
                Cylinder("Band", b, new Vector3(0f, l.BollardHeight * 0.85f, 0f), l.BollardRadius * 1.02f, bandH, band);
            }
        }

        /// <summary>
        /// 가로수 + 나무 보호 덮개. 레이아웃에 나무 프리팹이 있으면 그 모델을 쓰고(번갈아, 무작위 회전),
        /// 없으면 줄기 + 잎 덩어리(두 가지 초록)로 만든다.
        /// </summary>
        private static void BuildTree(Transform parent, string name, Vector2 pos, int index, CafeTheme t, CafeLayout l)
        {
            var tree = Group(name, parent);
            tree.localPosition = new Vector3(pos.x, 0f, pos.y);
            Box("Pit", tree, new Vector3(0f, SurfaceGap, 0f), new Vector3(l.TreePitSize, SurfaceGap * 2f, l.TreePitSize),
                Mat("FacadeTrim", t.FacadeTrimColor, 0.35f));

            var prefabs = l.TreePrefabs;
            if (prefabs != null && prefabs.Length > 0 && prefabs[index % prefabs.Length] != null)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[index % prefabs.Length], tree);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.Euler(0f, new System.Random(TreeSeed + index).Next(0, 360), 0f);
                model.transform.localScale = Vector3.one * l.TreePrefabScale;
                return;
            }
            Cylinder("Trunk", tree, new Vector3(0f, l.TrunkHeight * 0.5f, 0f), l.TrunkRadius, l.TrunkHeight, Mat("Trunk", t.TrunkColor, 0.1f));

            var leaves = new[] { Mat("TreeLeaves", t.TreeLeafColor, 0.25f), Mat("TreeLeavesLight", t.TreeLeafLightColor, 0.25f) };
            var rng = new System.Random(TreeSeed + index);
            float R() => (float)rng.NextDouble() * 2f - 1f;
            for (int i = 0; i < l.CanopyBlobCount; i++)
            {
                var blob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                var p = new Vector3(R(), R() * 0.6f, R()) * l.CanopyRadius * 0.7f + Vector3.up * (l.TrunkHeight + l.CanopyRadius * 0.4f);
                float size = l.CanopyBlobSize * (0.75f + 0.35f * (float)rng.NextDouble());
                Prepare(blob, $"Leaves_{i}", tree, p, new Vector3(size, size * 0.8f, size), leaves[i % leaves.Length]);
            }
        }

        /// <summary>테라코타 화분 + 관목 + 작은 빨간 꽃.</summary>
        private static void BuildPlanter(Transform parent, string name, Vector2 pos, int index, CafeTheme t, CafeLayout l)
        {
            var planter = Group(name, parent);
            planter.localPosition = new Vector3(pos.x, 0f, pos.y);
            float d = l.PlanterRadius * 2f;
            MeshPart("Pot", planter, new Vector3(0f, l.PlanterHeight * 0.5f, 0f), new Vector3(d, l.PlanterHeight, d),
                FrustumMesh("CupBody", l.DrinkCupTaper), Mat("Terracotta", t.PotColor, 0.2f));
            var shrub = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Prepare(shrub, "Shrub", planter, new Vector3(0f, l.PlanterHeight + l.ShrubSize * 0.3f, 0f),
                new Vector3(l.ShrubSize, l.ShrubSize * 0.8f, l.ShrubSize), Mat("Plant", t.PlantColor, 0.4f));
            var flower = Mat("AccentRed", t.AccentRed, 0.4f);
            for (int i = 0; i < l.FlowersPerPlanter; i++)
            {
                float a = Mathf.PI * 2f * (i + index * 0.37f) / l.FlowersPerPlanter;
                var f = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                var p = new Vector3(Mathf.Cos(a) * l.ShrubSize * 0.35f, l.PlanterHeight + l.ShrubSize * 0.55f, Mathf.Sin(a) * l.ShrubSize * 0.35f);
                Prepare(f, $"Flower_{i}", planter, p, Vector3.one * l.ShrubSize * 0.14f, flower);
            }
        }

        /// <summary>야외 좌석: 흰 상판 원형 테이블 + 검은 금속 의자 2개 + 빨간 파라솔.</summary>
        private static void BuildOutdoorSeat(Transform parent, CafeTheme t, CafeLayout l)
        {
            var seat = Group("OutdoorSeat", parent);
            seat.localPosition = new Vector3(l.OutdoorSeatPosition.x, 0f, l.OutdoorSeatPosition.y);
            seat.localRotation = Quaternion.Euler(0f, l.OutdoorSeatRotation, 0f);
            var metal = Mat("FacadeTrim", t.FacadeTrimColor, 0.35f);
            Cylinder("TableBase", seat, new Vector3(0f, l.TableBaseHeight * 0.5f, 0f), l.TableBaseRadius, l.TableBaseHeight, metal);
            Cylinder("TablePole", seat, new Vector3(0f, l.TableHeight * 0.5f, 0f), l.TablePoleRadius, l.TableHeight, metal);
            Cylinder("TableTop", seat, new Vector3(0f, l.TableHeight - l.TableTopThickness * 0.5f, 0f), l.TableTopRadius,
                l.TableTopThickness, Mat("BannerLight", t.BannerLightColor, 0.3f));
            foreach (float side in new[] { -1f, 1f })
            {
                var chair = Chair(side < 0 ? "Chair_L" : "Chair_R", seat, metal, metal, l);
                chair.localPosition = new Vector3(side * l.ChairOffset, 0f, 0f);
                chair.localRotation = Quaternion.Euler(0f, side < 0 ? -90f : 90f, 0f);
            }

            // 파라솔: 테이블 가운데 기둥 + 원뿔 천 (차양과 같은 빨간 캔버스)
            Cylinder("ParasolPole", seat, new Vector3(0f, l.ParasolHeight * 0.5f, 0f), l.TablePoleRadius * 0.6f, l.ParasolHeight, metal);
            float baseWidth = l.ParasolRadius * 2f / ParasolConeRatio;
            var canopy = MeshPart("ParasolCanopy", seat,
                new Vector3(0f, l.ParasolHeight - l.ParasolCanopyHeight * 0.5f, 0f),
                new Vector3(baseWidth, l.ParasolCanopyHeight, baseWidth),
                FrustumMesh("ParasolCone", ParasolConeRatio), Mat("Awning", t.AccentRed, 0.4f));
            canopy.name = "ParasolCanopy";
        }

        /// <summary>
        /// 이웃 건물 창: 창틀(튀어나옴), 가운데 살, 창턱, 안으로 들어간 반짝이는 유리를 텍스처 한 장으로 굽고
        /// 모든 창 자리에 평면으로 붙인다 (메쉬 대신 UV 디테일).
        /// </summary>
        private static void BuildNeighborWindows(Transform parent, float side, CafeTheme t, CafeLayout l)
        {
            var windows = Group(side < 0 ? "NeighborLeftWindows" : "NeighborRightWindows", parent);
            float frontZ = -l.FacadeDepth - SurfaceGap;
            Vector2 ws = l.NeighborWindowSize;
            float f = l.NeighborWindowFrame;
            var frame = Mat("FacadeTrim", t.FacadeTrimColor, 0.35f);
            var glass = Mat("WindowGlass", t.WindowGlassColor, 0.92f);
            var sill = Mat("Curb", t.CurbColor, 0.2f);

            // 판: 창턱(양옆으로 더 넓음)까지 감싼다. 모양 좌표는 판 중심 기준이라 창 중심을 offsetY만큼 올린다.
            float top = ws.y * 0.5f + f, bottom = -ws.y * 0.5f - f * 1.5f;
            var panel = new Vector2(ws.x + f * 4f, top - bottom);
            float offsetY = -(top + bottom) * 0.5f;
            PanelDetailBaker.Shape Part(Vector2 c, Vector2 size, Material m, float height) =>
                PanelDetailBaker.Shape.Box(c + Vector2.up * offsetY, size, m.GetColor("_BaseColor"), height, m.GetFloat("_Smoothness"));
            var shapes = new[]
            {
                Part(Vector2.zero, new Vector2(ws.x + f * 2f, ws.y + f * 2f), frame, Raised),
                Part(new Vector2(0f, -ws.y * 0.5f - f), new Vector2(panel.x, f), sill, Raised),
                Part(Vector2.zero, ws, glass, Inset),
                Part(Vector2.zero, new Vector2(f * 0.6f, ws.y), frame, Raised),
            };

            float colStep = l.NeighborWidth / l.NeighborWindowColumns;
            for (int b = 0; b < l.NeighborBuildingsPerSide; b++)
            {
                float left = l.NeighborCenterX(side, b) - l.NeighborWidth * 0.5f;
                for (int r = 0; r < l.NeighborWindowRows.Length; r++)
                {
                    for (int c = 0; c < l.NeighborWindowColumns; c++)
                    {
                        float x = left + colStep * (c + 0.5f);
                        DetailDecal($"Window_{b}_{r}_{c}", windows, new Vector3(x, l.NeighborWindowRows[r] - offsetY, frontZ), panel, shapes,
                            l.NeighborWindowTexelsPerMeter, l.NeighborWindowBevel, l.NeighborWindowBumpScale, "NeighborWindow");
                    }
                }
            }
        }
    }
}
