using System.Collections.Generic;
using GigaCoffee.Data;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace GigaCoffee.EditorTools
{
    /// <summary>
    /// 보도 위에 세우는 바닥형 주문 키오스크 (교육의 주인공이라 가까이서 봐도 되도록 세밀하게).
    /// 몸체는 모서리가 둥근 상자 메쉬로 만들어 가장자리에 빛이 맺힌다.
    /// </summary>
    public static partial class CafeModelBuilder
    {
        // 누를 수 있는 결제 부품 이름 (선반을 만들 때와 시작 연출에서 찾을 때 같이 쓴다)
        private const string CardTerminalName = "CardTerminal";
        private const string ReceiptPrinterName = "ReceiptPrinter";
        private const string ScannerName = "Scanner";
        // 영수증 종이와 그 위 글자 (시작 연출에서 ReceiptPrinter에 연결할 때 찾는다)
        private const string ReceiptPaperName = "ReceiptPaper";
        private const string ReceiptTextName = "ReceiptText";

        private static void BuildKiosk(Transform root, CafeTheme t, CafeLayout l)
        {
            var k = l.Kiosk;
            var kiosk = Group("Kiosk", root);
            kiosk.localPosition = new Vector3(k.Position.x, 0f, k.Position.y);
            kiosk.localRotation = Quaternion.Euler(0f, k.RotationY, 0f);
            kiosk.localScale = Vector3.one * k.Scale;

            var m = new KioskMaterials
            {
                Body = Mat("KioskBody", t.KioskBodyColor, 0.6f),
                Trim = Mat("KioskTrim", t.KioskTrimColor, 0.45f),
                Glass = Mat("KioskGlass", t.KioskGlassColor, 0.95f),
                Slot = Mat("KioskSlot", t.KioskSlotColor, 0.5f),
                Metal = Mat("Metal", t.MetalColor, 0.8f),
                Led = Mat("KioskLed", t.AccentRed, 0.9f, t.AccentRed * k.ScannerEmission),
                Speaker = Mat("KioskSpeaker", t.KioskSpeakerColor, 0.3f),
            };

            Vector3 bs = k.BaseSize, cs = k.CabinetSize;
            float cabBottom = bs.y, cabTop = bs.y + cs.y;
            RoundedBox("Base", kiosk, new Vector3(0f, bs.y * 0.5f, 0f), bs, k.CornerRadius, k.CornerSegments, m.Trim);

            BuildKioskCabinet(kiosk, t, k, m, cabBottom, cabTop);
            BuildKioskShelf(kiosk, t, k, m, cabTop, -cs.z * 0.5f);
            BuildKioskHead(kiosk, t, k, m, cabTop);
        }

        /// <summary>키오스크 재질 묶음 (부품 함수끼리 넘겨 쓰기 위함).</summary>
        private struct KioskMaterials
        {
            public Material Body, Trim, Glass, Slot, Metal, Led, Speaker;
        }

        /// <summary>하부 캐비닛: 흰 몸체 + 짙은 측면 패널, 점검 문(테두리 홈, 열쇠 구멍), 통풍구, 로고.</summary>
        private static void BuildKioskCabinet(Transform kiosk, CafeTheme t, KioskLayout k, KioskMaterials m, float cabBottom, float cabTop)
        {
            Vector3 cs = k.CabinetSize;
            float r = k.CornerRadius, front = -cs.z * 0.5f, cy = cabBottom + cs.y * 0.5f;
            RoundedBox("Cabinet", kiosk, new Vector3(0f, cy, 0f), cs, r, k.CornerSegments, m.Body);
            foreach (float side in new[] { -1f, 1f })
            {
                RoundedBox(side < 0 ? "SidePanelLeft" : "SidePanelRight", kiosk,
                    new Vector3(side * (cs.x + k.SidePanelThickness) * 0.5f, cy, 0f),
                    new Vector3(k.SidePanelThickness, cs.y, cs.z), k.SidePanelThickness * 0.45f, k.CornerSegments, m.Trim);
            }

            // 앞면 홈 텍스처: 점검 문 테두리 홈, 열쇠 구멍, 통풍구 (좌표는 캐비닛 앞면 중심 기준)
            float left = -cs.x * 0.5f + k.DoorInset, right = cs.x * 0.5f - k.DoorInset;
            float bottom = k.DoorRange.x - cs.y * 0.5f, top = k.DoorRange.y - cs.y * 0.5f;
            float w = k.SeamWidth;
            Color slot = m.Slot.GetColor("_BaseColor"), metal = m.Metal.GetColor("_BaseColor");
            float slotGloss = m.Slot.GetFloat("_Smoothness"), metalGloss = m.Metal.GetFloat("_Smoothness");
            var shapes = new List<PanelDetailBaker.Shape>
            {
                PanelDetailBaker.Shape.Box(new Vector2(0f, top), new Vector2(right - left + w, w), slot, Inset, slotGloss),
                PanelDetailBaker.Shape.Box(new Vector2(0f, bottom), new Vector2(right - left + w, w), slot, Inset, slotGloss),
                PanelDetailBaker.Shape.Box(new Vector2(left, (top + bottom) * 0.5f), new Vector2(w, top - bottom), slot, Inset, slotGloss),
                PanelDetailBaker.Shape.Box(new Vector2(right, (top + bottom) * 0.5f), new Vector2(w, top - bottom), slot, Inset, slotGloss),
                PanelDetailBaker.Shape.Circle(new Vector2(right - k.KeyholeRadius * 4f, top - k.KeyholeRadius * 4f), k.KeyholeRadius, metal, Inset, metalGloss),
            };
            for (int i = 0; i < k.VentSlotCount; i++)
                shapes.Add(PanelDetailBaker.Shape.Box(new Vector2(0f, k.VentBottom + i * k.VentSlotSpacing - cs.y * 0.5f), k.VentSlotSize, slot, Inset, slotGloss));
            DetailDecal("CabinetDetails", kiosk, new Vector3(0f, cy, front - SurfaceGap), new Vector2(cs.x, cs.y), shapes,
                k.DetailTexelsPerMeter, k.DetailBevel, k.DetailBumpScale, "KioskCabinetDetails");

            // 문 가운데 빨간 컵 로고
            var logo = Group("DoorLogo", kiosk);
            logo.localPosition = new Vector3(0f, cabBottom + k.DoorLogoY, front - SurfaceGap * 2f);
            FlatImage(logo, t.SignLogoImage, Vector3.zero, new Vector2(cs.x, k.DoorLogoHeight), t.AccentRed);
        }

        /// <summary>
        /// 앞으로 기울어진 결제 선반: 카드 결제기(대기 + 꽂기), 영수증 출력기, 바코드 스캐너, 각 부품 아래 쉬운 안내 글자.
        /// 선반 밑 빈 공간은 쐐기 모양으로 막는다.
        /// </summary>
        private static void BuildKioskShelf(Transform kiosk, CafeTheme t, KioskLayout k, KioskMaterials m, float cabTop, float cabFront)
        {
            Vector3 ss = k.ShelfSize;
            var tilt = Quaternion.Euler(-k.ShelfTilt, 0f, 0f); // 음수: 앞쪽이 내려간다
            var pivot = new Vector3(0f, cabTop, cabFront);
            var shelf = Group("PaymentShelf", kiosk);
            shelf.localPosition = pivot;
            shelf.localRotation = tilt;

            // 선반 판 (윗면이 y = 0, 앞(-z)으로 뻗음) + 밑 쐐기
            RoundedBox("Plate", shelf, new Vector3(0f, -ss.y * 0.5f, -ss.z * 0.5f), ss, ss.y * 0.45f, k.CornerSegments, m.Trim);
            Vector3 underBack = pivot + tilt * new Vector3(0f, -ss.y, 0f);
            Vector3 underFront = pivot + tilt * new Vector3(0f, -ss.y, -ss.z * 0.97f);
            MeshPart("ShelfWedge", kiosk, Vector3.zero, Vector3.one, WedgeMesh(ss.x, underBack, underFront), m.Trim);

            float itemZ = -ss.z * 0.42f, labelZ = -ss.z * 0.86f;
            float[] xs = { -k.ShelfItemSpacing, 0f, k.ShelfItemSpacing };

            // 카드 결제기 (한 덩어리): 검은 유리 윗면에 카드를 대고(빨간 불빛 줄), 앞면 틈에 카드를 꽂는다(금속 테).
            Vector3 ct = k.CardTerminalSize;
            var card = Group(CardTerminalName, shelf);
            card.localPosition = new Vector3(xs[0], 0f, itemZ);
            RoundedBox("Body", card, new Vector3(0f, ct.y * 0.5f, 0f), ct, ct.y * 0.3f, k.CornerSegments, m.Glass);
            Box("TapLight", card, new Vector3(0f, ct.y + SurfaceGap, ct.z * 0.35f), new Vector3(ct.x * 0.6f, SurfaceGap * 2f, ct.z * 0.06f), m.Led);
            float slotY = ct.y * 0.45f, faceZ = -ct.z * 0.5f;
            Box("SlotTrim", card, new Vector3(0f, slotY, faceZ - SurfaceGap),
                new Vector3(k.CardSlotSize.x * 1.15f, k.CardSlotSize.y * 2.6f, SurfaceGap * 2f), m.Metal);
            Box("Slot", card, new Vector3(0f, slotY, faceZ - SurfaceGap * 3f),
                new Vector3(k.CardSlotSize.x, k.CardSlotSize.y, SurfaceGap * 2f), m.Slot);

            // 영수증 출력기: 흰 몸체, 윗면 검은 틈에서 종이가 앞으로 기울어 나온다.
            // 종이 앞면에 주문번호 글자 (실행 중에는 숨겨 두었다가 ReceiptPrinter가 인쇄할 때 밀어 낸다)
            Vector3 rp = k.ReceiptPrinterSize;
            var printer = Group(ReceiptPrinterName, shelf);
            printer.localPosition = new Vector3(xs[1], 0f, itemZ);
            RoundedBox("Body", printer, new Vector3(0f, rp.y * 0.5f, 0f), rp, rp.y * 0.3f, k.CornerSegments, m.Body);
            float paperZ = rp.z * 0.1f;
            Box("Slot", printer, new Vector3(0f, rp.y + SurfaceGap, paperZ),
                new Vector3(k.ReceiptPaperSize.x * 1.15f, SurfaceGap * 2f, k.CardSlotSize.y), m.Slot);
            var paper = Group(ReceiptPaperName, printer);
            paper.localPosition = new Vector3(0f, rp.y, paperZ);
            paper.localRotation = Quaternion.Euler(-k.ReceiptPaperLean, 0f, 0f); // 음수: 윗끝이 앞으로 기운다
            Box("Sheet", paper, new Vector3(0f, k.ReceiptPaperSize.y * 0.5f, 0f),
                new Vector3(k.ReceiptPaperSize.x, k.ReceiptPaperSize.y, SurfaceGap), Mat("ReceiptPaper", t.ReceiptPaperColor, 0.2f));
            var receiptText = Label(ReceiptTextName, paper, new Vector3(0f, k.ReceiptPaperSize.y * 0.55f, -SurfaceGap),
                new Vector2(k.ReceiptPaperSize.x * 0.8f, k.ReceiptPaperSize.y * 0.7f),
                string.Format(t.ReceiptNumberFormat, "000"), t.ReceiptTextColor, t.Font, FontStyles.Normal);
            receiptText.textWrappingMode = TextWrappingModes.Normal;

            // 바코드 스캐너: 검은 유리 창 + 빨간 스캔 빛
            Vector3 sc = k.ScannerSize;
            var scanner = RoundedBox(ScannerName, shelf, new Vector3(xs[2], sc.y * 0.5f, itemZ), sc, sc.y * 0.4f, k.CornerSegments, m.Glass);
            Box("ScannerLight", shelf, new Vector3(xs[2], sc.y + SurfaceGap, itemZ),
                new Vector3(sc.x * 0.7f, SurfaceGap * 2f, sc.z * 0.12f), m.Led);

            // 누르면 카메라가 다가가도록 부품마다 상자 콜라이더 (KioskDeviceFocus가 찾는다)
            FitBoxCollider(card);
            FitBoxCollider(printer);
            FitBoxCollider(scanner.transform);

            // 선반 위에 눕힌 안내 글자 (사용자 쪽에서 읽힘)
            string[] labels = { t.KioskCardLabel, t.KioskReceiptLabel, t.KioskScannerLabel };
            for (int i = 0; i < labels.Length; i++)
            {
                var label = Label($"ShelfLabel_{i}", shelf, new Vector3(xs[i], SurfaceGap * 2f, labelZ),
                    new Vector2(k.ShelfItemSpacing * 0.95f, k.ShelfLabelHeight), labels[i], t.KioskLabelColor, t.Font, FontStyles.Normal);
                label.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }

        /// <summary>물체와 자식들의 메쉬를 모두 감싸는 상자 콜라이더를 물체에 붙인다 (물체 기준 좌표).</summary>
        private static BoxCollider FitBoxCollider(Transform root)
        {
            var bounds = new Bounds();
            bool any = false;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>())
            {
                Bounds mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3(
                        (i & 1) == 0 ? mb.min.x : mb.max.x,
                        (i & 2) == 0 ? mb.min.y : mb.max.y,
                        (i & 4) == 0 ? mb.min.z : mb.max.z);
                    Vector3 local = root.InverseTransformPoint(mf.transform.TransformPoint(corner));
                    if (any) bounds.Encapsulate(local);
                    else { bounds = new Bounds(local, Vector3.zero); any = true; }
                }
            }
            var box = root.gameObject.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = bounds.size;
            return box;
        }

        /// <summary>화면 머리 (흰 테두리 + 검은 유리, 화면 자리(iframe용 모서리), 카메라, 양쪽 스피커) + 빨간 상단 캡 (흰 로고, 안내 문구).</summary>
        private static void BuildKioskHead(Transform kiosk, CafeTheme t, KioskLayout k, KioskMaterials m, float cabTop)
        {
            Vector3 hs = k.HeadSize;
            float r = k.CornerRadius, hy = cabTop + hs.y * 0.5f, hz = k.HeadCenterZ;
            float front = hz - hs.z * 0.5f;
            RoundedBox("Head", kiosk, new Vector3(0f, hy, hz), hs, r, k.CornerSegments, m.Body); // 흰 머리 테두리 (캐비닛과 같은 색)

            float margin = Mathf.Max(k.GlassMargin, r);
            Vector2 glass = new Vector2(hs.x - margin * 2f, hs.y - margin * 2f);
            Box("Glass", kiosk, new Vector3(0f, hy, front - SurfaceGap), new Vector3(glass.x, glass.y, SurfaceGap * 2f), m.Glass);

            // 화면 자리: 메쉬 없이 네 모서리 정보만 둔다. 실제 화면은 웹 페이지의 iframe이 이 위에 겹친다.
            Vector2 ds = k.DisplaySize;
            float dy = hy + k.DisplayOffsetY;
            var display = Group("Display", kiosk);
            display.localPosition = new Vector3(0f, dy, front - SurfaceGap * 3f);
            display.gameObject.AddComponent<ScreenSurface>().Configure(ds);

            // 화면 위 카메라
            float glassTop = hy + glass.y * 0.5f, glassBottom = hy - glass.y * 0.5f;
            float camY = (glassTop + dy + ds.y * 0.5f) * 0.5f;
            FacingCylinder("Camera", kiosk, new Vector3(0f, camY, front - SurfaceGap * 3f), k.CameraRadius, SurfaceGap * 2f, m.Speaker);
            FacingCylinder("CameraLens", kiosk, new Vector3(0f, camY, front - SurfaceGap * 5f), k.CameraRadius * 0.5f, SurfaceGap * 2f, m.Glass);

            // 화면 아래 양쪽 스피커 구멍 (텍스처 하나를 양쪽에 같이 쓴다)
            Vector2Int g = k.SpeakerGrid;
            float sp = k.SpeakerDotSpacing;
            float gridW = (g.x - 1) * sp, gridH = (g.y - 1) * sp;
            float speakerY = (glassBottom + dy - ds.y * 0.5f) * 0.5f;
            var holes = new List<PanelDetailBaker.Shape>();
            Color speakerColor = m.Speaker.GetColor("_BaseColor");
            float speakerGloss = m.Speaker.GetFloat("_Smoothness");
            for (int y = 0; y < g.y; y++)
                for (int x = 0; x < g.x; x++)
                    holes.Add(PanelDetailBaker.Shape.Circle(new Vector2(x * sp - gridW * 0.5f, y * sp - gridH * 0.5f), k.SpeakerDotSize * 0.5f,
                        speakerColor, Inset, speakerGloss));
            var speakerArea = new Vector2(gridW + sp, gridH + sp);
            foreach (float side in new[] { -1f, 1f })
            {
                float cx = side * (ds.x - gridW) * 0.5f;
                DetailDecal(side < 0 ? "SpeakerLeft" : "SpeakerRight", kiosk, new Vector3(cx, speakerY, front - SurfaceGap * 3f),
                    speakerArea, holes, k.DetailTexelsPerMeter, k.DetailBevel, k.DetailBumpScale, "KioskSpeakerHoles");
            }

            // 빨간 상단 캡: 흰 컵 로고 + 안내 문구
            float capY = cabTop + hs.y + k.CapHeight * 0.5f;
            RoundedBox("Cap", kiosk, new Vector3(0f, capY, hz), new Vector3(hs.x, k.CapHeight, hs.z), r, k.CornerSegments,
                Mat("AccentRed", t.AccentRed, 0.4f));
            Vector2 text = k.CapTextSize;
            float logoW = t.SignLogoImage != null ? k.CapLogoHeight * t.SignLogoImage.bounds.size.x / t.SignLogoImage.bounds.size.y : 0f;
            float gap = margin;
            float totalW = logoW + gap + text.x;
            var capLogo = Group("CapLogo", kiosk);
            capLogo.localPosition = new Vector3(-totalW * 0.5f + logoW * 0.5f, capY, front - SurfaceGap * 2f);
            FlatImage(capLogo, t.SignLogoImage, Vector3.zero, new Vector2(logoW, k.CapLogoHeight), t.SignTextColor);
            Label("CapText", kiosk, new Vector3(totalW * 0.5f - text.x * 0.5f, capY, front - SurfaceGap * 2f), text,
                t.KioskCapText, t.SignTextColor, t.Font, FontStyles.Normal);
        }

        /// <summary>앞(-z)을 향하는 납작한 원통 (카메라).</summary>
        private static GameObject FacingCylinder(string name, Transform parent, Vector3 pos, float radius, float depth, Material mat)
        {
            var go = Cylinder(name, parent, pos, radius, depth, mat);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return go;
        }

        // ───────────────────────── 메쉬 ─────────────────────────

        private static GameObject RoundedBox(string name, Transform parent, Vector3 pos, Vector3 size, float radius, int segments, Material mat)
        {
            return MeshPart(name, parent, pos, Vector3.one, RoundedBoxMesh(size, radius, segments), mat);
        }

        /// <summary>
        /// 모서리가 둥근 상자 메쉬. 면마다 격자를 만들고, 각 점을 '안쪽 상자 + 반지름 방향'으로 옮겨 둥글게 한다.
        /// UV는 미터 단위, 법선은 부드럽게 이어진다. 상자 메쉬 묶음 에셋에 함께 저장된다.
        /// </summary>
        private static Mesh RoundedBoxMesh(Vector3 size, float radius, int segments)
        {
            Vector3 half = size * 0.5f;
            float r = Mathf.Clamp(radius, 0.0001f, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * 0.98f);
            string key = $"RBox_{size.x:F3}x{size.y:F3}x{size.z:F3}_r{r:F4}_s{segments}";
            if (BoxCache.TryGetValue(key, out var cached)) return cached;

            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            Vector3 innerHalf = half - Vector3.one * r;
            var faces = new[]
            {
                (Vector3.forward, Vector3.right, Vector3.up), (Vector3.back, Vector3.right, Vector3.up),
                (Vector3.right, Vector3.forward, Vector3.up), (Vector3.left, Vector3.forward, Vector3.up),
                (Vector3.up, Vector3.right, Vector3.forward), (Vector3.down, Vector3.right, Vector3.forward),
            };
            foreach (var (n, ua, va) in faces)
            {
                float[] cu = RoundedCoords(Vector3.Dot(Abs(ua), half), r, segments);
                float[] cv = RoundedCoords(Vector3.Dot(Abs(va), half), r, segments);
                float hn = Vector3.Dot(Abs(n), half);
                int start = verts.Count;
                foreach (float v in cv)
                {
                    foreach (float u in cu)
                    {
                        Vector3 p = n * hn + ua * u + va * v;
                        var inner = new Vector3(Mathf.Clamp(p.x, -innerHalf.x, innerHalf.x),
                            Mathf.Clamp(p.y, -innerHalf.y, innerHalf.y), Mathf.Clamp(p.z, -innerHalf.z, innerHalf.z));
                        Vector3 d = p - inner;
                        Vector3 nn = d.sqrMagnitude > 1e-12f ? d.normalized : n;
                        Vector3 q = inner + nn * r;
                        verts.Add(q);
                        normals.Add(nn);
                        uvs.Add(new Vector2(Vector3.Dot(q, ua), Vector3.Dot(q, va)));
                    }
                }
                int nu = cu.Length;
                for (int j = 0; j < cv.Length - 1; j++)
                {
                    for (int i = 0; i < nu - 1; i++)
                    {
                        int a = start + j * nu + i;
                        AddOutwardTri(tris, verts, a, a + 1, a + nu + 1, n);
                        AddOutwardTri(tris, verts, a, a + nu + 1, a + nu, n);
                    }
                }
            }
            return SaveContainerMesh(key, verts, normals, uvs, tris);
        }

        /// <summary>한 축의 격자 좌표: 양 끝 반지름 구간은 원호 간격으로 잘게, 가운데는 한 칸.</summary>
        private static float[] RoundedCoords(float h, float r, int segments)
        {
            var c = new float[(segments + 1) * 2];
            for (int i = 0; i <= segments; i++)
            {
                float cos = Mathf.Cos(Mathf.PI * 0.5f * i / segments);
                c[i] = -h + r - r * cos;
                c[c.Length - 1 - i] = h - r + r * cos;
            }
            return c;
        }

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

        /// <summary>
        /// x 방향으로 width만큼 늘인 직각 삼각기둥 (결제 선반 밑 쐐기). 빗변은 back → front (선반 아랫면),
        /// 직각 꼭짓점은 back 아래 (front와 같은 높이). 좌표는 부모 기준 그대로.
        /// </summary>
        private static Mesh WedgeMesh(float width, Vector3 back, Vector3 front)
        {
            string key = $"Wedge_{width:F3}_{back.y:F3}_{back.z:F3}_{front.y:F3}_{front.z:F3}";
            if (BoxCache.TryGetValue(key, out var cached)) return cached;

            var corner = new Vector3(0f, front.y, back.z);
            float hx = width * 0.5f;
            Vector3 L(Vector3 p) => new Vector3(-hx, p.y, p.z);
            Vector3 R(Vector3 p) => new Vector3(hx, p.y, p.z);
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            void Face(Vector3[] quad, Vector3 outward)
            {
                int s = verts.Count;
                var n = Vector3.Cross(quad[1] - quad[0], quad[2] - quad[0]).normalized;
                if (Vector3.Dot(n, outward) < 0f) n = -n;
                foreach (var p in quad)
                {
                    verts.Add(p);
                    normals.Add(n);
                    uvs.Add(Mathf.Abs(n.x) > 0.5f ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y + p.z));
                }
                AddOutwardTri(tris, verts, s, s + 1, s + 2, outward);
                if (quad.Length == 4) AddOutwardTri(tris, verts, s, s + 2, s + 3, outward);
            }
            var slopeOut = Vector3.Cross(front - back, Vector3.right);
            if (slopeOut.y < 0f) slopeOut = -slopeOut;
            Face(new[] { L(back), L(front), L(corner) }, Vector3.left);
            Face(new[] { R(back), R(front), R(corner) }, Vector3.right);
            Face(new[] { L(back), R(back), R(front), L(front) }, slopeOut);
            Face(new[] { L(front), R(front), R(corner), L(corner) }, Vector3.down);
            Face(new[] { L(corner), R(corner), R(back), L(back) }, Vector3.forward);
            return SaveContainerMesh(key, verts, normals, uvs, tris);
        }

        private static Mesh SaveContainerMesh(string key, List<Vector3> verts, List<Vector3> normals, List<Vector2> uvs, List<int> tris)
        {
            var mesh = new Mesh { name = key };
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            Unwrapping.GenerateSecondaryUVSet(mesh); // 라이트맵용 UV2
            AssetDatabase.AddObjectToAsset(mesh, boxContainer);
            BoxCache[key] = mesh;
            return mesh;
        }
    }
}
