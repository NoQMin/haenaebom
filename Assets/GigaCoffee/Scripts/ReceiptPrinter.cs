using System.Collections;
using GigaCoffee.Data;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;

namespace GigaCoffee
{
    /// <summary>
    /// 키오스크 영수증 출력기: 주문번호가 찍힌 영수증 종이가 출력기 틈에서 천천히 밀려 나온다.
    /// 출력하는 동안 카메라가 영수증 샷으로 다가가 보여 주고, 다 나오면 잠시 뒤 키오스크 화면으로 돌아간다.
    /// 종이는 처음에는 숨겨 두고, 인쇄할 때마다 출력기 안쪽에서 다시 나온다.
    /// </summary>
    public class ReceiptPrinter : MonoBehaviour
    {
        [SerializeField] private KioskIntroSettings settings;
        [SerializeField] private CafeTheme theme;
        [Tooltip("영수증 종이 (출력기 틈에 붙은 피벗, 로컬 +y 방향으로 나온다)")]
        [SerializeField] private Transform paper;
        [SerializeField] private TMP_Text numberText;
        [Tooltip("종이가 나오는 길이 (종이 로컬 단위). 빌더가 종이 길이로 정한다")]
        [SerializeField] private float paperLength;
        [SerializeField] private CinemachineCamera receiptShot;
        [Tooltip("인쇄하는 동안 배경 흐림 초점을 영수증으로 옮긴다")]
        [SerializeField] private KioskFocusDof focusDof;

        private Vector3 outPosition;

        /// <summary>빌더에서 참조를 연결할 때 사용.</summary>
        public void Configure(KioskIntroSettings introSettings, CafeTheme cafeTheme, Transform receiptPaper, TMP_Text text,
            float length, CinemachineCamera shot, KioskFocusDof dof)
        {
            settings = introSettings;
            theme = cafeTheme;
            paper = receiptPaper;
            numberText = text;
            paperLength = length;
            receiptShot = shot;
            focusDof = dof;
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
            numberText.text = string.Format(theme.ReceiptNumberFormat, orderNumber);

            // 출력기 안쪽(종이 길이만큼 아래)에서 시작해 틈 밖으로 밀려 나온다.
            Vector3 inPosition = outPosition - paper.localRotation * Vector3.up * paperLength;
            paper.localPosition = inPosition;
            paper.gameObject.SetActive(true);

            // 부품 샷(+2)보다 위에 둬야 영수증 샷이 보인다.
            receiptShot.Priority = settings.StoreShotPriority + 3;
            focusDof.SetFocus(paper);

            float duration = Mathf.Max(0.01f, settings.ReceiptPrintSeconds);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                paper.localPosition = Vector3.Lerp(inPosition, outPosition, t / duration);
                yield return null;
            }
            paper.localPosition = outPosition;

            yield return new WaitForSeconds(settings.ReceiptHoldSeconds);
            receiptShot.Priority = settings.StoreShotPriority - 1;
            focusDof.SetFocus(null);
        }
    }
}
