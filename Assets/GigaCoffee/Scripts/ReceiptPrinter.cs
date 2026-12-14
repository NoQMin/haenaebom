using System.Collections;
using GigaCoffee.Data;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GigaCoffee
{
    /// <summary>
    /// 키오스크 영수증 출력기: 주문번호가 찍힌 영수증 종이가 출력기 틈에서 천천히 밀려 나온다.
    /// 출력하는 동안 카메라가 영수증 출력기 샷(출력기를 눌렀을 때와 같은 샷)으로 옮겨 보여 주고, 사용자가 종이를 위로 끌어 뽑을 때까지 기다린다.
    /// 충분히 끌어 올리면 종이가 유령 안내가 보여 준 높이까지 올라가 잠깐 멈췄다가, 사용자 쪽(카메라보다 조금 아래)으로
    /// 당겨져 화면 밖으로 사라지고 카메라가 키오스크 화면으로 돌아간다.
    /// 덜 끌고 손을 떼면 종이가 제자리로 돌아간다. 기다리는 동안에는 부품 클릭(카메라 옮기기)을 끈다.
    /// 종이는 처음에는 숨겨 두고, 인쇄할 때마다 출력기 안쪽에서 다시 나온다.
    /// </summary>
    public class ReceiptPrinter : MonoBehaviour
    {
        private enum State { Idle, Printing, Waiting, Pulling, Leaving }

        [SerializeField] private KioskIntroSettings settings;
        [SerializeField] private CafeTheme theme;
        [SerializeField] private Camera outputCamera;
        [Tooltip("영수증 종이 (출력기 틈에 붙은 피벗, 로컬 +y 방향으로 나온다)")]
        [SerializeField] private Transform paper;
        [Tooltip("종이를 잡는 영역")]
        [SerializeField] private Collider paperGrab;
        [SerializeField] private TMP_Text numberText;
        [Tooltip("종이가 나오는 길이 (종이 로컬 단위). 빌더가 종이 길이로 정한다")]
        [SerializeField] private float paperLength;
        [SerializeField] private CinemachineCamera receiptShot;
        [Tooltip("인쇄하는 동안 배경 흐림 초점을 영수증으로 옮긴다")]
        [SerializeField] private KioskFocusDof focusDof;
        [Tooltip("영수증을 기다리는 동안 부품 클릭을 끈다")]
        [SerializeField] private KioskDeviceFocus deviceFocus;
        [Tooltip("영수증을 뽑으라는 안내 (반투명 유령 종이)")]
        [SerializeField] private ActionHint hint;

        private State current = State.Idle;

        // 뽑기를 기다릴 때만 안내를 보인다: 유령 종이가 위로 당겨지는 모습
        private State state
        {
            get => current;
            set
            {
                current = value;
                if (value != State.Waiting) { hint.Hide(); return; }
                hint.Show(k => new Pose(Vector3.Lerp(outPosition, PulledPosition, k), paper.localRotation));
            }
        }
        private Vector3 outPosition;   // 다 나온 자리 (로컬)
        private Plane dragPlane;
        private Vector3 grabPoint;     // 잡은 순간 손가락이 닿은 평면 위 점 (월드)

        /// <summary>빌더에서 참조를 연결할 때 사용.</summary>
        public void Configure(KioskIntroSettings introSettings, CafeTheme cafeTheme, Camera output, Transform receiptPaper,
            Collider grab, TMP_Text text, float length, CinemachineCamera shot, KioskFocusDof dof, KioskDeviceFocus focus,
            ActionHint actionHint)
        {
            hint = actionHint;
            settings = introSettings;
            theme = cafeTheme;
            outputCamera = output;
            paper = receiptPaper;
            paperGrab = grab;
            numberText = text;
            paperLength = length;
            receiptShot = shot;
            focusDof = dof;
            deviceFocus = focus;
        }

        private void Awake()
        {
            outPosition = paper.localPosition;
            paper.gameObject.SetActive(false);
            receiptShot.Priority = settings.StoreShotPriority - 1;
        }

        /// <summary>주문번호를 찍은 영수증을 인쇄한다. 인쇄 중에 다시 부르면 처음부터 다시 인쇄한다.</summary>
        public void Print(string orderNumber)
        {
            StopAllCoroutines();
            StartCoroutine(PrintRoutine(orderNumber));
        }

        private IEnumerator PrintRoutine(string orderNumber)
        {
            state = State.Printing;
            numberText.text = string.Format(theme.ReceiptNumberFormat, orderNumber);

            // 출력기 안쪽(종이 길이만큼 아래)에서 시작해 틈 밖으로 밀려 나온다.
            Vector3 inPosition = outPosition - paper.localRotation * Vector3.up * paperLength;
            paper.localPosition = inPosition;
            paper.gameObject.SetActive(true);

            // 부품 샷(+2)보다 위에 둬야 영수증 샷이 보인다.
            receiptShot.Priority = settings.StoreShotPriority + 3;
            focusDof.SetFocus(paper);
            deviceFocus.ClicksEnabled = false;

            yield return Slide(inPosition, outPosition, settings.ReceiptPrintSeconds);
            state = State.Waiting; // 이제 사용자가 뽑을 때까지 기다린다
        }

        private void Update()
        {
            if (state != State.Waiting && state != State.Pulling) return;
            var pointer = Pointer.current;
            if (pointer == null) return;
            Ray ray = outputCamera.ScreenPointToRay(pointer.position.ReadValue());

            if (state == State.Waiting)
            {
                if (!pointer.press.wasPressedThisFrame || !paperGrab.Raycast(ray, out _, float.MaxValue)) return;
                // 종이가 나오는 방향을 품고 카메라를 최대한 마주 보는 평면 위에서 끈다.
                Vector3 up = PaperUp;
                Vector3 normal = Vector3.ProjectOnPlane(-outputCamera.transform.forward, up);
                if (normal.sqrMagnitude < 1e-6f) normal = -outputCamera.transform.forward;
                dragPlane = new Plane(normal.normalized, paper.position);
                if (!dragPlane.Raycast(ray, out float enter)) return;
                grabPoint = ray.GetPoint(enter);
                state = State.Pulling;
                return;
            }

            // 끌기: 종이가 나오는 방향으로만 움직인다 (안쪽으로는 밀리지 않음)
            float pull = 0f;
            if (dragPlane.Raycast(ray, out float distance))
                pull = Mathf.Max(0f, Vector3.Dot(ray.GetPoint(distance) - grabPoint, PaperUp));
            paper.localPosition = outPosition + paper.localRotation * Vector3.up * pull;

            if (pull >= paperLength * settings.ReceiptTakeFraction)
                StartCoroutine(TakeRoutine());
            else if (pointer.press.wasReleasedThisFrame)
                StartCoroutine(ReturnRoutine());
        }

        /// <summary>뽑은 종이가 공중에 멈추는 자리 (로컬). 유령 안내가 끝나는 자리와 같다.</summary>
        private Vector3 PulledPosition => outPosition + paper.localRotation * Vector3.up * (paperLength * settings.ReceiptPulledFraction);

        /// <summary>종이가 나오는 방향 (월드).</summary>
        private Vector3 PaperUp => paper.parent.TransformDirection(paper.localRotation * Vector3.up);

        /// <summary>
        /// 뽑았다: 유령 안내가 끝나는 높이(PulledPosition)까지 올라가 잠깐 멈춘 뒤,
        /// 카메라보다 조금 아래를 향해 점점 빨라지며 당겨져 화면 밖으로 사라진다. 그다음 카메라가 키오스크 화면으로 돌아간다.
        /// </summary>
        private IEnumerator TakeRoutine()
        {
            state = State.Leaving;
            yield return Slide(paper.localPosition, PulledPosition, settings.ReceiptTakeSeconds);
            yield return new WaitForSeconds(settings.ReceiptHangSeconds);

            Vector3 from = paper.position;
            Vector3 to = outputCamera.transform.position + Vector3.down * settings.ReceiptToPlayerDrop;
            float duration = Mathf.Max(0.01f, settings.ReceiptToPlayerSeconds);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                paper.position = Vector3.Lerp(from, to, k * k); // 처음엔 천천히, 갈수록 빨리 (손으로 잡아당기는 느낌)
                yield return null;
            }
            paper.gameObject.SetActive(false);
            receiptShot.Priority = settings.StoreShotPriority - 1;
            deviceFocus.FocusDevice("none"); // 결제 뒤 출력기를 보고 있었다면 그 부품 샷도 내린다
            focusDof.SetFocus(null);
            deviceFocus.ClicksEnabled = true;
            state = State.Idle;
        }

        /// <summary>덜 뽑고 손을 뗐다: 종이가 다 나온 자리로 돌아가 다시 기다린다.</summary>
        private IEnumerator ReturnRoutine()
        {
            state = State.Leaving;
            yield return Slide(paper.localPosition, outPosition, settings.ReceiptReturnSeconds);
            state = State.Waiting;
        }

        /// <summary>종이를 로컬 위치 from에서 to로 seconds 동안 옮긴다.</summary>
        private IEnumerator Slide(Vector3 from, Vector3 to, float seconds)
        {
            float duration = Mathf.Max(0.01f, seconds);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                paper.localPosition = Vector3.Lerp(from, to, t / duration);
                yield return null;
            }
            paper.localPosition = to;
        }
    }
}
