using System;
using System.Collections;
using GigaCoffee.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GigaCoffee
{
    /// <summary>
    /// 결제 연습용 3D 물건(체크카드, 휴대폰). 두 단계로 끈다.
    /// 1) 돌리기: 물건이 잘못된 방향으로 나온다. 끌어서 돌린다.
    ///    - Twist(카드): 물건 가운데를 중심으로 손잡이 돌리듯 끌면 카드가 제자리에서 돈다 (IC 칩이 투입구 쪽으로)
    ///    - Flip(휴대폰): 옆으로 쓸듯 끌면 휴대폰이 긴 축으로 뒤집힌다 (바코드 화면이 스캐너 쪽으로)
    ///    손을 떼면 가장 가까운 칸(turnStep)으로 맞춰지고, 맞는 방향(각도 0)이면 옮기기 단계로 넘어간다.
    /// 2) 옮기기: 끌어서 결제 부품에 가져가면 맞춤 자리로 붙고(snap), 마무리 동작(카드는 투입구로 쏙,
    ///    휴대폰은 스캐너 위로 내려감)을 한 뒤 잠시 결제 중으로 기다렸다가 Completed를 알린다. 놓치면 처음 자리로 돌아간다.
    /// 자세(처음/맞춤/마무리)는 모두 물건 부모 기준 로컬 값이며 빌더가 부품 모양에 맞춰 정한다.
    /// 처음 자세(homeRotation)는 "맞는 방향"이고, 시작할 때는 거기서 startTurns칸 돌린 채로 나온다.
    /// </summary>
    public class PaymentItem : MonoBehaviour
    {
        /// <summary>돌리는 손짓: 손잡이 돌리듯(Twist) / 옆으로 쓸어 뒤집기(Flip).</summary>
        public enum TurnMode { Twist, Flip }

        private enum State { Hidden, Turnable, Turning, Movable, Moving, Busy }

        [SerializeField] private KioskIntroSettings settings;
        [SerializeField] private Camera outputCamera;
        [Tooltip("움직일 물건 (카드/휴대폰 모델)")]
        [SerializeField] private Transform item;
        [Tooltip("물건을 잡는 영역 (실제 모델보다 넉넉하게)")]
        [SerializeField] private Collider grabArea;
        [Tooltip("처음 자리. 회전은 '맞는 방향' (돌리기를 마친 자세)")]
        [SerializeField] private Vector3 homePosition;
        [SerializeField] private Quaternion homeRotation = Quaternion.identity;
        [Tooltip("투입구 바로 앞 / 스캐너 바로 위 맞춤 자리")]
        [SerializeField] private Vector3 snapPosition;
        [SerializeField] private Quaternion snapRotation = Quaternion.identity;
        [Tooltip("다 넣은 자리 (카드가 꽂힌 자리 / 휴대폰을 스캐너에 댄 자리)")]
        [SerializeField] private Vector3 finishPosition;
        [SerializeField] private Quaternion finishRotation = Quaternion.identity;
        [Tooltip("결제 중에 깜빡일 불빛 (없으면 깜빡이지 않음)")]
        [SerializeField] private Renderer flashLight;

        [Header("Turn")]
        [SerializeField] private TurnMode turnMode;
        [Tooltip("돌리는 축 (물건 로컬)")]
        [SerializeField] private Vector3 turnAxis = Vector3.up;
        [Tooltip("손을 떼면 맞춰지는 칸 (도). 카드 90, 휴대폰 180")]
        [SerializeField] private float turnStep = 90f;
        [Tooltip("시작할 때 맞는 방향에서 몇 칸 돌아가 있는지")]
        [SerializeField] private int startTurns = 1;

        [Header("Hint")]
        [Tooltip("할 동작을 보여 주는 안내 (반투명 유령 물건)")]
        [SerializeField] private ActionHint hint;

        /// <summary>결제 부품에 다 넣고 결제 중 기다리기까지 끝났을 때.</summary>
        public event Action Completed;

        private State current = State.Hidden;

        // 상태가 바뀔 때마다 안내를 맞춘다: 돌리기/옮기기를 기다릴 때만 보이고, 끄는 중이나 연출 중에는 숨긴다.
        private State state
        {
            get => current;
            set
            {
                current = value;
                switch (value)
                {
                    case State.Turnable:
                        // 지금 각도에서 가장 가까운 맞는 방향(0 또는 360도)으로 돌아가는 모습
                        float from = turnAngle, to = turnAngle > 180f ? 360f : 0f;
                        hint.Show(k => new Pose(homePosition, TurnedRotation(Mathf.Lerp(from, to, k))));
                        break;
                    case State.Movable:
                        Quaternion turned = TurnedRotation(turnAngle);
                        hint.Show(k => new Pose(Vector3.Lerp(homePosition, snapPosition, k), Quaternion.Slerp(turned, snapRotation, k)));
                        break;
                    default:
                        hint.Hide();
                        break;
                }
            }
        }
        private float turnAngle;       // 맞는 방향에서 turnAxis로 돌아간 각도 (도)
        private Vector2 lastPointer;   // 돌리는 중 지난 프레임 손가락 위치 (화면 픽셀)
        private Plane dragPlane;
        private Vector3 grabOffset;

        /// <summary>빌더에서 참조, 자세, 돌리기 방식을 연결할 때 사용. 자세는 item 부모 기준 로컬 값.</summary>
        public void Configure(KioskIntroSettings introSettings, Camera output, Transform model, Collider grab,
            Pose home, Pose snap, Pose finish, Renderer light, TurnMode mode, Vector3 axis, float step, int turnsAtStart,
            ActionHint actionHint)
        {
            hint = actionHint;
            settings = introSettings;
            outputCamera = output;
            item = model;
            grabArea = grab;
            homePosition = home.position;
            homeRotation = home.rotation;
            snapPosition = snap.position;
            snapRotation = snap.rotation;
            finishPosition = finish.position;
            finishRotation = finish.rotation;
            flashLight = light;
            turnMode = mode;
            turnAxis = axis;
            turnStep = step;
            startTurns = turnsAtStart;
            item.SetLocalPositionAndRotation(homePosition, TurnedRotation(startTurns * turnStep)); // 에디터 씬에서도 시작 자세로 보이게
        }

        private void Awake() => Hide();

        /// <summary>처음 자리에 잘못된 방향으로 물건을 보여 주고 돌리기부터 시작한다.</summary>
        public void Begin()
        {
            StopAllCoroutines();
            turnAngle = startTurns * turnStep;
            item.SetLocalPositionAndRotation(homePosition, TurnedRotation(turnAngle));
            item.gameObject.SetActive(true);
            state = IsAligned ? State.Movable : State.Turnable;
        }

        /// <summary>물건을 숨기고 하던 동작을 멈춘다.</summary>
        public void Hide()
        {
            StopAllCoroutines();
            if (flashLight != null) flashLight.enabled = true;
            item.gameObject.SetActive(false);
            state = State.Hidden;
        }

        private Quaternion TurnedRotation(float angle) => homeRotation * Quaternion.AngleAxis(angle, turnAxis);

        private bool IsAligned => Mathf.Abs(Mathf.DeltaAngle(turnAngle, 0f)) < turnStep * 0.5f;

        private void Update()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;
            Vector2 screen = pointer.position.ReadValue();
            Ray ray = outputCamera.ScreenPointToRay(screen);

            switch (state)
            {
                case State.Turnable:
                    if (pointer.press.wasPressedThisFrame && grabArea.Raycast(ray, out _, float.MaxValue))
                    {
                        lastPointer = screen;
                        state = State.Turning;
                    }
                    break;

                case State.Turning:
                    turnAngle += turnMode == TurnMode.Twist ? TwistDelta(screen) : FlipDelta(screen);
                    lastPointer = screen;
                    item.localRotation = TurnedRotation(turnAngle);
                    if (pointer.press.wasReleasedThisFrame) StartCoroutine(SettleTurn());
                    break;

                case State.Movable:
                    if (pointer.press.wasPressedThisFrame && grabArea.Raycast(ray, out _, float.MaxValue))
                    {
                        // 처음 자리와 맞춤 자리를 둘 다 지나면서 카메라를 최대한 마주 보는 평면 위에서 끈다.
                        // (카메라 평면만 쓰면 맞춤 자리가 평면 뒤에 있어 아무리 끌어도 가까워지지 않는다)
                        // 잡은 점과 물건 중심의 차이를 지켜 손가락 아래에서 미끄러지지 않게.
                        Vector3 toSnap = item.parent.TransformPoint(snapPosition) - item.position;
                        Vector3 normal = Vector3.ProjectOnPlane(-outputCamera.transform.forward, toSnap.normalized);
                        if (normal.sqrMagnitude < 1e-6f) normal = -outputCamera.transform.forward;
                        dragPlane = new Plane(normal.normalized, item.position);
                        grabOffset = dragPlane.Raycast(ray, out float enter) ? item.position - ray.GetPoint(enter) : Vector3.zero;
                        state = State.Moving;
                    }
                    break;

                case State.Moving:
                    if (dragPlane.Raycast(ray, out float distance)) item.position = ray.GetPoint(distance) + grabOffset;
                    if (Vector3.Distance(item.position, item.parent.TransformPoint(snapPosition)) <= settings.PaymentSnapDistance)
                        StartCoroutine(Finish());
                    else if (pointer.press.wasReleasedThisFrame)
                        StartCoroutine(MoveTo(homePosition, TurnedRotation(turnAngle), settings.PaymentReturnSeconds, State.Movable));
                    break;
            }
        }

        /// <summary>손잡이 돌리기: 물건 가운데(화면) 둘레로 손가락이 돈 각도만큼 축으로 돌린다.</summary>
        private float TwistDelta(Vector2 screen)
        {
            Vector2 center = outputCamera.WorldToScreenPoint(item.position);
            Vector2 from = lastPointer - center, to = screen - center;
            float minRadius = Screen.height * settings.PaymentTwistDeadZone; // 가운데 바로 위에서는 각도가 튀므로 무시
            if (from.magnitude < minRadius || to.magnitude < minRadius) return 0f;
            // 화면에서 반시계(+) = 카메라에서 멀어지는 쪽을 향한 축 기준 + 회전 (Unity 왼손 좌표계)
            Vector3 worldAxis = item.TransformDirection(turnAxis);
            float sign = Vector3.Dot(worldAxis, outputCamera.transform.forward) >= 0f ? 1f : -1f;
            return Vector2.SignedAngle(from, to) * sign;
        }

        /// <summary>뒤집기: 카메라 쪽 면이 손가락을 따라가는 방향으로, 끈 거리(화면 높이 비율)에 비례해 돌린다.</summary>
        private float FlipDelta(Vector2 screen)
        {
            Vector2 delta = screen - lastPointer;
            Transform cam = outputCamera.transform;
            Vector3 worldAxis = item.TransformDirection(turnAxis);
            Vector3 faceMove = Vector3.Cross(worldAxis, -cam.forward); // 축으로 + 회전할 때 카메라 쪽 면이 움직이는 방향
            Vector2 faceMoveScreen = new Vector2(Vector3.Dot(faceMove, cam.right), Vector3.Dot(faceMove, cam.up));
            if (faceMoveScreen.sqrMagnitude < 1e-6f) return 0f;
            return Vector2.Dot(delta, faceMoveScreen.normalized) / Screen.height * settings.PaymentFlipDegreesPerScreen;
        }

        /// <summary>손을 떼면 가장 가까운 칸으로 맞추고, 맞는 방향이면 옮기기 단계로 넘어간다.</summary>
        private IEnumerator SettleTurn()
        {
            turnAngle = Mathf.Round(turnAngle / turnStep) * turnStep;
            turnAngle = Mathf.Repeat(turnAngle, 360f);
            if (Mathf.Abs(Mathf.DeltaAngle(turnAngle, 0f)) < 0.01f) turnAngle = 0f;
            yield return MoveTo(homePosition, TurnedRotation(turnAngle), settings.PaymentTurnSettleSeconds,
                IsAligned ? State.Movable : State.Turnable);
        }

        /// <summary>맞춤 자리로 붙고, 마무리 동작 뒤 결제 중으로 기다렸다가 끝을 알리고 숨는다.</summary>
        private IEnumerator Finish()
        {
            state = State.Busy;
            yield return MoveTo(snapPosition, snapRotation, settings.PaymentSnapSeconds, State.Busy);
            yield return MoveTo(finishPosition, finishRotation, settings.PaymentFinishSeconds, State.Busy);

            // 결제 중: 불빛 깜빡임
            for (float t = 0f; t < settings.PaymentHoldSeconds; t += settings.PaymentFlashInterval)
            {
                if (flashLight != null) flashLight.enabled = !flashLight.enabled;
                yield return new WaitForSeconds(settings.PaymentFlashInterval);
            }
            Hide();
            Completed?.Invoke();
        }

        /// <summary>item을 로컬 자세로 seconds 동안 부드럽게 옮긴 뒤 상태를 바꾼다.</summary>
        private IEnumerator MoveTo(Vector3 position, Quaternion rotation, float seconds, State after)
        {
            state = State.Busy;
            item.GetLocalPositionAndRotation(out Vector3 fromPosition, out Quaternion fromRotation);
            float duration = Mathf.Max(0.01f, seconds);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / duration);
                item.SetLocalPositionAndRotation(Vector3.Lerp(fromPosition, position, k), Quaternion.Slerp(fromRotation, rotation, k));
                yield return null;
            }
            item.SetLocalPositionAndRotation(position, rotation);
            state = after;
        }
    }
}
