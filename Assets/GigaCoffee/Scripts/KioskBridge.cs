using System;
using UnityEngine;
using UnityEngine.Events;

namespace GigaCoffee
{
    /// <summary>
    /// 키오스크 화면 웹 앱(haenaebom, iframe)과 Unity 사이의 다리.
    /// 웹 앱이 window.parent.postMessage({ type, payload }, ...)로 보낸 메시지를 받아 Unity 쪽 동작으로 바꾼다.
    /// - "haenaebom:orderComplete" payload { mission_id, practice_order_number }: 미션 성공 알림 (주문번호 영수증을 인쇄한다)
    /// - "haenaebom:focusDevice"   payload { device: "card" | "receipt" | "scanner" | "none" }: 카메라가 그 부품을 보게 한다
    /// - "haenaebom:awaitPayment"  payload { method: "card" | "qr" }: 결제 부품(카드 결제기/스캐너)을 보여 주고,
    ///   사용자가 그 3D 부품을 누르면 웹 앱에 "haenaebom:paymentDone" { method }를 보낸다
    /// - "haenaebom:cancelPayment" : 결제 기다리기를 그만두고 키오스크 화면으로 돌아간다
    /// 받는 쪽 출처 검사(우리 iframe, iframe 주소와 같은 출처)는 ScreenIframe.jslib가 한다.
    /// </summary>
    public class KioskBridge : MonoBehaviour
    {
        // 웹 앱과 맞춘 메시지 종류 (웹 앱 frontend 브랜치 src/kiosk/store.tsx 등과 같은 문자열)
        private const string OrderCompleteType = "haenaebom:orderComplete";
        private const string FocusDeviceType = "haenaebom:focusDevice";
        private const string AwaitPaymentType = "haenaebom:awaitPayment";
        private const string CancelPaymentType = "haenaebom:cancelPayment";
        private const string PaymentDoneType = "haenaebom:paymentDone";

        /// <summary>미션 성공 알림 내용. 필드 이름은 웹 앱 JSON 키와 같다.</summary>
        [Serializable]
        public struct OrderComplete
        {
            public string mission_id;
            public string practice_order_number;
        }

        [Serializable]
        private struct FocusDeviceRequest
        {
            public string device;
        }

        // 결제 방법 (웹 앱 PaymentMethod와 같은 값: "card" | "qr")
        [Serializable]
        private struct PaymentRequest
        {
            public string method;
        }

        [SerializeField] private ScreenIframe screen;
        [SerializeField] private KioskDeviceFocus deviceFocus;
        [Tooltip("미션 성공 뒤 주문번호가 찍힌 영수증을 인쇄한다")]
        [SerializeField] private ReceiptPrinter receiptPrinter;
        [Tooltip("웹 앱에서 미션을 성공했을 때 (인스펙터 연결용)")]
        [SerializeField] private UnityEvent onOrderComplete;

        /// <summary>웹 앱에서 미션을 성공했을 때 (코드 연결용).</summary>
        public event Action<OrderComplete> OrderCompleted;

        private string pendingPayment; // 기다리는 결제 방법 (없으면 null)

        /// <summary>빌더에서 참조를 연결할 때 사용.</summary>
        public void Configure(ScreenIframe kioskScreen, KioskDeviceFocus focus, ReceiptPrinter printer)
        {
            screen = kioskScreen;
            deviceFocus = focus;
            receiptPrinter = printer;
        }

        private void OnEnable()
        {
            screen.MessageReceived += OnMessage;
            deviceFocus.DevicePressed += OnDevicePressed;
        }

        private void OnDisable()
        {
            screen.MessageReceived -= OnMessage;
            deviceFocus.DevicePressed -= OnDevicePressed;
        }

        /// <summary>결제 방법에 맞는 부품 이름. 카드 = 카드 결제기, 간편결제(qr) = 바코드 스캐너. 모르는 방법이면 null.</summary>
        private static string PaymentDevice(string method) => method switch
        {
            "card" => "card",
            "qr" => "scanner",
            _ => null,
        };

        // 결제를 기다리는 중에 그 결제 부품을 누르면 결제가 끝났다고 웹 앱에 알리고 화면으로 돌아간다.
        private void OnDevicePressed(string device)
        {
            if (pendingPayment == null || device != PaymentDevice(pendingPayment)) return;
            string method = pendingPayment;
            pendingPayment = null;
            screen.Post(PaymentDoneType, JsonUtility.ToJson(new PaymentRequest { method = method }));
            deviceFocus.FocusDevice("none");
        }

        private void OnMessage(string type, string payload)
        {
            switch (type)
            {
                case OrderCompleteType:
                    if (!TryParse(payload, out OrderComplete order)) return;
                    Debug.Log($"[KioskBridge] 미션 성공: {order.mission_id} (연습 주문번호 {order.practice_order_number})");
                    receiptPrinter.Print(order.practice_order_number);
                    onOrderComplete?.Invoke();
                    OrderCompleted?.Invoke(order);
                    break;
                case FocusDeviceType:
                    if (!TryParse(payload, out FocusDeviceRequest request)) return;
                    if (!deviceFocus.FocusDevice(request.device))
                        Debug.LogWarning($"[KioskBridge] 부품 '{request.device}'을(를) 볼 수 없습니다 (아직 도착 전이거나 모르는 이름).");
                    break;
                case AwaitPaymentType:
                    if (!TryParse(payload, out PaymentRequest payment)) return;
                    string device = PaymentDevice(payment.method);
                    if (device == null)
                    {
                        Debug.LogWarning($"[KioskBridge] 모르는 결제 방법: {payment.method}");
                        return;
                    }
                    pendingPayment = payment.method;
                    deviceFocus.FocusDevice(device);
                    screen.FocusCanvas(); // 웹 앱 버튼을 누른 직후라 초점이 iframe에 있다: 3D 부품 첫 클릭이 바로 들어가게
                    break;
                case CancelPaymentType:
                    if (pendingPayment == null) return;
                    pendingPayment = null;
                    deviceFocus.FocusDevice("none");
                    break;
                default:
                    Debug.LogWarning($"[KioskBridge] 모르는 메시지 종류: {type}");
                    break;
            }
        }

        /// <summary>payload JSON을 읽는다. 비었거나 잘못되면 경고를 남기고 false.</summary>
        private static bool TryParse<T>(string payload, out T value)
        {
            value = default;
            if (string.IsNullOrEmpty(payload))
            {
                Debug.LogWarning($"[KioskBridge] 내용이 빈 메시지 ({typeof(T).Name})");
                return false;
            }
            try
            {
                value = JsonUtility.FromJson<T>(payload);
                return true;
            }
            catch (ArgumentException)
            {
                Debug.LogWarning($"[KioskBridge] 읽을 수 없는 메시지 내용: {payload}");
                return false;
            }
        }
    }
}
