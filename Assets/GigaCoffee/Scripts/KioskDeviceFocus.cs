using GigaCoffee.Data;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GigaCoffee
{
    /// <summary>
    /// 결제 선반 부품(카드 결제기, 영수증 출력기, 바코드 스캐너)을 누르면 카메라가 그 부품으로 다가간다.
    /// 같은 부품을 다시 누르거나 빈 곳을 누르면 키오스크 화면 샷으로 돌아간다.
    /// 시작 연출이 끝나 카메라가 키오스크 화면에 도착한 뒤부터 동작한다.
    /// (키오스크 화면 위의 iframe을 누른 것은 웹 페이지가 받으므로 여기로 오지 않는다)
    /// </summary>
    public class KioskDeviceFocus : MonoBehaviour
    {
        [SerializeField] private KioskIntroSettings settings;
        [SerializeField] private KioskIntroDirector director;
        [SerializeField] private CinemachineBrain brain;
        [SerializeField] private Camera outputCamera;
        [Tooltip("배경 흐림 초점을 누른 부품으로 옮긴다")]
        [SerializeField] private KioskFocusDof focusDof;
        [Tooltip("누를 수 있는 부품 (devices[i]를 누르면 deviceShots[i]로 간다)")]
        [SerializeField] private Collider[] devices;
        [SerializeField] private CinemachineCamera[] deviceShots;
        [Tooltip("웹 페이지가 부품을 가리킬 때 쓰는 이름 (devices[i]의 이름이 deviceKeys[i])")]
        [SerializeField] private string[] deviceKeys;

        /// <summary>사용자가 부품을 눌렀을 때 (부품 이름, 카메라를 옮긴 뒤에 알린다).</summary>
        public event System.Action<string> DevicePressed;

        private bool ready;
        private int focused = -1;

        /// <summary>빌더에서 참조를 연결할 때 사용.</summary>
        public void Configure(KioskIntroSettings introSettings, KioskIntroDirector introDirector, CinemachineBrain cameraBrain,
            Camera output, KioskFocusDof dof, Collider[] deviceColliders, CinemachineCamera[] shots, string[] keys)
        {
            settings = introSettings;
            director = introDirector;
            brain = cameraBrain;
            outputCamera = output;
            focusDof = dof;
            devices = deviceColliders;
            deviceShots = shots;
            deviceKeys = keys;
        }

        private void OnEnable() => director.Arrived += OnArrived;
        private void OnDisable() => director.Arrived -= OnArrived;

        private void Start()
        {
            for (int i = 0; i < deviceShots.Length; i++) deviceShots[i].Priority = settings.StoreShotPriority - 1;
        }

        // 도착한 뒤부터는 부품 샷 사이를 짧은 블렌드로 오간다.
        private void OnArrived()
        {
            brain.DefaultBlend = settings.DeviceFocusBlend;
            ready = true;
        }

        private void Update()
        {
            if (!ready) return;
            var pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame) return;

            int hit = HitDevice(pointer.position.ReadValue());
            Focus(hit == focused ? -1 : hit);
            if (hit >= 0) DevicePressed?.Invoke(deviceKeys[hit]);
        }

        /// <summary>누른 곳에 있는 부품 번호. 부품이 아니면 -1.</summary>
        private int HitDevice(Vector2 screenPosition)
        {
            Ray ray = outputCamera.ScreenPointToRay(screenPosition);
            if (!Physics.Raycast(ray, out RaycastHit hit)) return -1;
            return System.Array.IndexOf(devices, hit.collider);
        }

        /// <summary>
        /// 이름으로 부품 샷으로 간다 (웹 페이지 안내용). 빈 문자열이나 "none"이면 키오스크 화면 샷으로 돌아간다.
        /// 카메라가 아직 키오스크 화면에 도착하지 않았거나 모르는 이름이면 false.
        /// </summary>
        public bool FocusDevice(string key)
        {
            if (!ready) return false;
            if (string.IsNullOrEmpty(key) || key == "none")
            {
                Focus(-1);
                return true;
            }
            int index = System.Array.IndexOf(deviceKeys, key);
            if (index < 0) return false;
            Focus(index);
            return true;
        }

        /// <summary>index 부품 샷으로 간다. -1이면 키오스크 화면 샷으로 돌아간다.</summary>
        private void Focus(int index)
        {
            if (focused >= 0) deviceShots[focused].Priority = settings.StoreShotPriority - 1;
            focused = index;
            // 키오스크 샷은 도착 후 StoreShotPriority + 1 이므로, 부품 샷은 그보다 높여야 보인다.
            if (focused >= 0) deviceShots[focused].Priority = settings.StoreShotPriority + 2;
            focusDof.SetFocus(focused >= 0 ? devices[focused].transform : null);
        }
    }
}
