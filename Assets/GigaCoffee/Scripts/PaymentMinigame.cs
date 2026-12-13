using System;
using UnityEngine;

namespace GigaCoffee
{
    /// <summary>
    /// 결제 연습 미니게임: 결제 방법에 맞는 물건(카드 = 체크카드, qr = 휴대폰 바코드)을 꺼내 주고,
    /// 사용자가 끌어서 결제 부품에 넣으면 끝났다고 알린다.
    /// 하는 동안에는 부품을 눌러 카메라를 옮기는 기능(KioskDeviceFocus 클릭)을 꺼서 끌기와 겹치지 않게 한다.
    /// </summary>
    public class PaymentMinigame : MonoBehaviour
    {
        [SerializeField] private KioskDeviceFocus deviceFocus;
        [SerializeField] private PaymentItem card;
        [SerializeField] private PaymentItem phone;

        private PaymentItem active;
        private Action onDone;

        /// <summary>빌더에서 참조를 연결할 때 사용.</summary>
        public void Configure(KioskDeviceFocus focus, PaymentItem paymentCard, PaymentItem paymentPhone)
        {
            deviceFocus = focus;
            card = paymentCard;
            phone = paymentPhone;
        }

        /// <summary>결제 방법("card" | "qr")에 맞는 물건으로 미니게임을 시작한다. 모르는 방법이면 false.</summary>
        public bool Begin(string method, Action done)
        {
            PaymentItem item = method switch
            {
                "card" => card,
                "qr" => phone,
                _ => null,
            };
            if (item == null) return false;

            Cancel();
            active = item;
            onDone = done;
            active.Completed += OnCompleted;
            deviceFocus.ClicksEnabled = false;
            active.Begin();
            return true;
        }

        /// <summary>하던 미니게임을 그만두고 물건을 숨긴다.</summary>
        public void Cancel()
        {
            if (active == null) return;
            active.Completed -= OnCompleted;
            active.Hide();
            active = null;
            onDone = null;
            deviceFocus.ClicksEnabled = true;
        }

        private void OnCompleted()
        {
            Action done = onDone;
            Cancel();
            done?.Invoke();
        }
    }
}
