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
        // 결제 연습 물건 (시작 연출에서 PaymentItem에 연결할 때 찾는다)
        private const string PaymentCardName = "PaymentCard";
        private const string PaymentPhoneName = "PaymentPhone";
        // 할 동작 안내 유령 (물건 이름 뒤에 붙인다: PaymentCardGhost ...)
        private const string GhostSuffix = "Ghost";
        // 유령을 진짜 물건보다 사방으로 이만큼(미터) 부풀려 면이 겹치지 않게 한다 (SurfaceGap의 1/5 = 1 mm)
        private const float GhostInflate = SurfaceGap * 0.2f;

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
            LightDecal("TapLight", card, new Vector3(0f, ct.y, ct.z * 0.35f), new Vector2(ct.x * 0.6f, ct.z * 0.06f), m, k);
            // 카드 투입구: 금속 테 + 검은 틈 (앞면 데칼. 가운데가 투입구 자리라 PaymentItem 맞춤 자리 기준으로 쓴다)
            float slotY = ct.y * 0.45f, faceZ = -ct.z * 0.5f;
            Vector2 trim = new Vector2(k.CardSlotSize.x * 1.15f, k.CardSlotSize.y * 2.6f);
            var slotShapes = new List<PanelDetailBaker.Shape>
            {
                PanelDetailBaker.Shape.Box(Vector2.zero, trim, m.Metal.GetColor("_BaseColor"), -Inset * 0.5f, m.Metal.GetFloat("_Smoothness")),
                PanelDetailBaker.Shape.Box(Vector2.zero, k.CardSlotSize, m.Slot.GetColor("_BaseColor"), Inset, m.Slot.GetFloat("_Smoothness")),
            };
            DetailDecal("Slot", card, new Vector3(0f, slotY, faceZ - SurfaceGap * 0.2f), trim + Vector2.one * k.DetailBevel * 4f, slotShapes,
                k.DetailTexelsPerMeter, k.DetailBevel, k.DetailBumpScale, "CardTerminalSlot");

            // 영수증 출력기: 흰 몸체, 윗면 검은 틈에서 종이가 앞으로 기울어 나온다.
            // 종이 앞면에 주문번호 글자 (실행 중에는 숨겨 두었다가 ReceiptPrinter가 인쇄할 때 밀어 낸다)
            Vector3 rp = k.ReceiptPrinterSize;
            var printer = Group(ReceiptPrinterName, shelf);
            printer.localPosition = new Vector3(xs[1], 0f, itemZ);
            RoundedBox("Body", printer, new Vector3(0f, rp.y * 0.5f, 0f), rp, rp.y * 0.3f, k.CornerSegments, m.Body);
            float paperZ = rp.z * 0.1f;
            // 종이 나오는 틈 (윗면 데칼)
            Vector2 paperSlot = new Vector2(k.ReceiptPaperSize.x * 1.15f, k.CardSlotSize.y);
            var paperSlotShapes = new List<PanelDetailBaker.Shape>
            {
                PanelDetailBaker.Shape.Box(Vector2.zero, paperSlot, m.Slot.GetColor("_BaseColor"), Inset, m.Slot.GetFloat("_Smoothness")),
            };
            var paperSlotDecal = DetailDecal("Slot", printer, new Vector3(0f, rp.y + SurfaceGap * 0.2f, paperZ), paperSlot + Vector2.one * k.DetailBevel * 4f,
                paperSlotShapes, k.DetailTexelsPerMeter, k.DetailBevel, k.DetailBumpScale, "ReceiptPrinterSlot");
            paperSlotDecal.transform.localRotation = FaceUp;
            var paper = Group(ReceiptPaperName, printer);
            paper.localPosition = new Vector3(0f, rp.y, paperZ);
            paper.localRotation = Quaternion.Euler(-k.ReceiptPaperLean, 0f, 0f); // 음수: 윗끝이 앞으로 기운다
            Box("Sheet", paper, new Vector3(0f, k.ReceiptPaperSize.y * 0.5f, 0f),
                new Vector3(k.ReceiptPaperSize.x, k.ReceiptPaperSize.y, SurfaceGap), Mat("ReceiptPaper", t.ReceiptPaperColor, 0.2f));
            var receiptText = Label(ReceiptTextName, paper, new Vector3(0f, k.ReceiptPaperSize.y * 0.5f, -SurfaceGap),
                new Vector2(k.ReceiptPaperSize.x * 0.85f, k.ReceiptPaperSize.y * 0.85f),
                string.Format(t.ReceiptNumberFormat, "000"), t.ReceiptTextColor, t.Font, FontStyles.Normal);
            receiptText.textWrappingMode = TextWrappingModes.Normal;

            // 바코드 스캐너: 검은 유리 창 + 빨간 스캔 빛
            Vector3 sc = k.ScannerSize;
            var scanner = RoundedBox(ScannerName, shelf, new Vector3(xs[2], sc.y * 0.5f, itemZ), sc, sc.y * 0.4f, k.CornerSegments, m.Glass);
            LightDecal("ScannerLight", shelf, new Vector3(xs[2], sc.y, itemZ), new Vector2(sc.x * 0.7f, sc.z * 0.12f), m, k);

            // 누르면 카메라가 다가가도록 부품마다 상자 콜라이더 (KioskDeviceFocus가 찾는다)
            FitBoxCollider(card);
            FitBoxCollider(printer);
            FitBoxCollider(scanner.transform);

            // 영수증을 잡아 뽑는 영역 (실제 종이보다 넉넉하게. 출력기 콜라이더를 맞춘 뒤에 붙인다)
            var paperGrab = paper.gameObject.AddComponent<BoxCollider>();
            paperGrab.center = new Vector3(0f, k.ReceiptPaperSize.y * 0.5f, 0f);
            paperGrab.size = new Vector3(k.ReceiptPaperSize.x * 1.6f, k.ReceiptPaperSize.y * 1.1f, k.ReceiptPaperSize.x * 0.5f);

            // 결제 연습 물건 (부품 콜라이더를 만든 뒤에 붙여야 부품 클릭 영역에 섞이지 않는다)
            BuildPaymentCard(card, t, k);
            BuildPaymentPhone(scanner.transform, t, k);

            // 할 동작 안내: 물건마다 반투명 유령 복제 (움직임은 시작 연출에서 정한다)
            foreach (var model in new[] { card.Find(PaymentCardName), scanner.transform.Find(PaymentPhoneName), paper })
                BuildGhost(model, t);

            // 선반 위에 눕힌 안내 글자 (사용자 쪽에서 읽힘)
            string[] labels = { t.KioskCardLabel, t.KioskReceiptLabel, t.KioskScannerLabel };
            for (int i = 0; i < labels.Length; i++)
            {
                var label = Label($"ShelfLabel_{i}", shelf, new Vector3(xs[i], SurfaceGap * 2f, labelZ),
                    new Vector2(k.ShelfItemSpacing * 0.95f, k.ShelfLabelHeight), labels[i], t.KioskLabelColor, t.Font, FontStyles.Normal);
                label.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }

        /// <summary>
        /// 할 동작을 보여 줄 반투명 유령 복제 ("{이름}Ghost", 같은 부모). 콜라이더와 글자는 빼고 모든 렌더러를 유령 머티리얼 하나로 칠한다.
        /// 깜빡임 막기:
        /// - 데칼(알파 컷아웃 쿼드: 카드 칩, 휴대폰 화면)은 뺀다. 몸체 바로 위에 붙은 반투명 면이 둘이면 그리는 순서가 프레임마다 바뀌어 깜빡인다.
        /// - 몸체를 사방으로 GhostInflate만큼 부풀린다. 진짜 물건과 겹쳐 있을 때 면이 같은 자리에 있으면 깊이 싸움(z-fighting)으로 깜빡인다.
        /// </summary>
        private static Transform BuildGhost(Transform model, CafeTheme t)
        {
            var ghost = Object.Instantiate(model.gameObject, model.parent);
            ghost.name = model.name + GhostSuffix;
            foreach (var c in ghost.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            foreach (var text in ghost.GetComponentsInChildren<TMP_Text>(true)) Object.DestroyImmediate(text.gameObject);
            foreach (var r in ghost.GetComponentsInChildren<Renderer>(true))
                if (r.sharedMaterial != null && r.sharedMaterial.renderQueue == (int)RenderQueue.AlphaTest) Object.DestroyImmediate(r.gameObject);

            // 남은 메쉬를 감싸는 상자(유령 로컬)를 구해 축마다 GhostInflate씩 더 크게
            var root = ghost.transform;
            var bounds = new Bounds();
            bool any = false;
            foreach (var mf in ghost.GetComponentsInChildren<MeshFilter>(true))
            {
                Matrix4x4 toRoot = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                Bounds mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 p = toRoot.MultiplyPoint3x4(corner);
                    if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; } else bounds.Encapsulate(p);
                }
            }
            if (any)
            {
                Vector3 size = bounds.size;
                root.localScale = Vector3.Scale(root.localScale, new Vector3(
                    (size.x + GhostInflate * 2f) / Mathf.Max(size.x, 1e-5f),
                    (size.y + GhostInflate * 2f) / Mathf.Max(size.y, 1e-5f),
                    (size.z + GhostInflate * 2f) / Mathf.Max(size.z, 1e-5f)));
            }

            var mat = GhostMaterial(t);
            foreach (var r in ghost.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            return ghost.transform;
        }

        /// <summary>반투명(알파 블렌딩) 유령 머티리얼: 매끈한 유리 느낌, 조명과 상관없이 잘 보이도록 같은 색으로 은은하게 빛난다.</summary>
        private static Material GhostMaterial(CafeTheme t)
        {
            Color c = t.HintGhostColor;
            var mat = Mat("HintGhost", c, 0.9f, new Color(c.r, c.g, c.b) * 1.1f);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);   // Alpha
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            // 다른 반투명(영수증 글자 TextMeshPro 등, 3000)보다 늘 먼저 그린다. 같은 큐면 거리순 정렬이 프레임마다 바뀌어 깜빡인다.
            mat.SetFloat("_QueueOffset", -1f); // URP Lit은 큐를 Transparent + _QueueOffset으로 다시 맞춘다
            mat.renderQueue = (int)RenderQueue.Transparent - 1;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>윗면 데칼용 회전: 쿼드(앞 -z)를 x축으로 90도 눕혀 위(+y)를 보게 한다. 데칼 y = 부모 z.</summary>
        private static readonly Quaternion FaceUp = Quaternion.Euler(90f, 0f, 0f);

        /// <summary>
        /// 윗면에 붙는 빨간 불빛 줄 데칼 (빛남). 불빛마다 따로 만들어 결제 중 깜빡일 때 렌더러를 하나씩 끌 수 있다.
        /// topCenter는 붙을 윗면 위의 가운데 점, size는 (폭, 깊이).
        /// </summary>
        private static GameObject LightDecal(string name, Transform parent, Vector3 topCenter, Vector2 size, KioskMaterials m, KioskLayout k)
        {
            var shapes = new List<PanelDetailBaker.Shape>
            {
                PanelDetailBaker.Shape.Box(Vector2.zero, size, m.Led.GetColor("_BaseColor"), 0f, m.Led.GetFloat("_Smoothness")),
            };
            var decal = DetailDecal(name, parent, topCenter + Vector3.up * SurfaceGap * 0.2f, size + Vector2.one * k.DetailBevel * 4f, shapes,
                k.DetailTexelsPerMeter, k.DetailBevel, k.DetailBumpScale, "KioskLight", Color.white * k.ScannerEmission);
            decal.transform.localRotation = FaceUp;
            return decal;
        }

        /// <summary>
        /// 결제 연습용 체크카드: 파란 카드 + 금색 IC 칩(윗면 데칼 텍스처). 카드 결제기 아래에 납작하게(XZ 면) 만들고,
        /// 짧은 변(칩 쪽, +z)부터 투입구에 꽂힌다. 자세는 시작 연출에서 PaymentItem이 정한다.
        /// </summary>
        private static void BuildPaymentCard(Transform terminal, CafeTheme t, KioskLayout k)
        {
            Vector3 cs = k.PaymentCardSize;
            var cardRoot = Group(PaymentCardName, terminal);
            RoundedBox("Body", cardRoot, Vector3.zero, cs, cs.y * 0.45f, k.CornerSegments, Mat("PaymentCard", t.PaymentCardColor, 0.6f));
            // 윗면 데칼: 칩만 그리고 나머지는 투명. 쿼드(앞 -z)를 x축으로 90도 눕혀 위(+y)를 보게 한다 → 데칼 y = 카드 z
            var chipShapes = new List<PanelDetailBaker.Shape>
            {
                PanelDetailBaker.Shape.Box(new Vector2(0f, cs.z * 0.25f), k.PaymentCardChipSize, t.PaymentCardChipColor, -Inset * 0.5f, 0.85f),
            };
            var face = DetailDecal("Face", cardRoot, new Vector3(0f, cs.y * 0.5f + SurfaceGap * 0.25f, 0f), new Vector2(cs.x, cs.z), chipShapes,
                k.DetailTexelsPerMeter, k.DetailBevel, k.DetailBumpScale, "PaymentCardFace");
            face.transform.localRotation = FaceUp;

            // 잡기 쉽게 실제 카드보다 넉넉한 잡기 영역
            var grab = cardRoot.gameObject.AddComponent<BoxCollider>();
            grab.size = new Vector3(cs.x * 1.6f, cs.x * 0.5f, cs.z * 1.3f);
        }

        /// <summary>
        /// 결제 연습용 휴대폰: 검은 몸체 + 흰 화면과 결제 바코드(앞면 데칼 텍스처 하나). 스캐너 아래에 세워(XY 면, 화면 -z) 만든다.
        /// 스캔할 때는 화면이 아래(스캐너 창)를 보도록 눕는다. 자세는 시작 연출에서 PaymentItem이 정한다.
        /// </summary>
        private static void BuildPaymentPhone(Transform scanner, CafeTheme t, KioskLayout k)
        {
            Vector3 ps = k.PhoneSize;
            float b = k.PhoneBezel, front = -ps.z * 0.5f;
            var phoneRoot = Group(PaymentPhoneName, scanner);
            RoundedBox("Body", phoneRoot, Vector3.zero, ps, ps.z * 0.45f, k.CornerSegments, Mat("PhoneBody", t.PhoneBodyColor, 0.7f));
            // 화면 데칼: 흰 화면 위에 결제 바코드 = 굵기가 다른 검은 막대 (늘 같은 무늬가 나오게 씨앗 고정)
            var screen = new Vector2(ps.x - b * 2f, ps.y - b * 2f);
            float barcodeY = ps.y * 0.08f;
            Vector2 bs = k.PhoneBarcodeSize;
            var rng = new System.Random(7);
            var widths = new float[k.PhoneBarcodeBars];
            float total = 0f;
            for (int i = 0; i < widths.Length; i++) total += widths[i] = 1 + rng.Next(3);
            float unit = bs.x / (total * 2f); // 막대와 같은 폭의 빈칸을 번갈아 둔다
            var shapes = new List<PanelDetailBaker.Shape>
            {
                PanelDetailBaker.Shape.Box(Vector2.zero, screen, t.PhoneScreenColor, 0f, 0.9f),
            };
            float x = -bs.x * 0.5f;
            foreach (float w in widths)
            {
                shapes.Add(PanelDetailBaker.Shape.Box(new Vector2(x + w * unit * 0.5f, barcodeY), new Vector2(w * unit, bs.y * 0.85f), t.PhoneBodyColor, 0f, 0.9f));
                x += w * unit * 2f;
            }
            DetailDecal("Screen", phoneRoot, new Vector3(0f, 0f, front - SurfaceGap * 0.25f), screen, shapes,
                k.DetailTexelsPerMeter, k.DetailBevel, k.DetailBumpScale, "PhoneScreen");

            var grab = phoneRoot.gameObject.AddComponent<BoxCollider>();
            grab.size = new Vector3(ps.x * 1.4f, ps.y * 1.2f, ps.x * 0.6f);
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
