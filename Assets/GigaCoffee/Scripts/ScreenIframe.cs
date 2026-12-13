using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace GigaCoffee
{
    /// <summary>
    /// 웹 페이지의 iframe을 3D 화면 자리(ScreenSurface)에 붙인다. (WebGL 빌드 전용)
    /// 카메라가 그리기 직전마다 화면 네 모서리를 투영해 iframe을 원근 변환으로 맞추므로,
    /// 카메라가 움직이거나 창 크기가 바뀌어도 한 프레임 늦지 않고 화면에 딱 붙어 있다.
    /// 화면이 카메라 뒤로 가면 숨긴다. 에디터나 다른 플랫폼에서는 아무것도 띄우지 않는다.
    /// iframe 페이지가 보낸 'haenaebom:' 메시지는 MessageReceived(종류, 내용)로 알린다.
    /// </summary>
    public class ScreenIframe : MonoBehaviour
    {
        // GetWorldCorners 순서(왼쪽 아래, 왼쪽 위, 오른쪽 위, 오른쪽 아래)를
        // iframe 순서(왼쪽 위, 오른쪽 위, 오른쪽 아래, 왼쪽 아래)로 바꾸는 표
        private static readonly int[] CornerOrder = { 1, 2, 3, 0 };

        [SerializeField] private ScreenSurface surface;
        [SerializeField] private Camera outputCamera;

        private readonly Vector3[] corners = new Vector3[4];
        private readonly Vector2[] quad = new Vector2[4];
        private bool shown;
        private bool visible = true;

        // iframe 페이지가 보낸 메시지 (jslib가 JSON으로 넘긴다)
        [Serializable]
        private struct IframeMessage
        {
            public string type;
            public string payload;
        }

        /// <summary>iframe 페이지가 보낸 메시지. (종류 예: "haenaebom:orderComplete", 내용: JSON 문자열)</summary>
        public event Action<string, string> MessageReceived;

        /// <summary>빌더에서 참조를 연결할 때 사용.</summary>
        public void Configure(ScreenSurface screenSurface, Camera output)
        {
            surface = screenSurface;
            outputCamera = output;
        }

        /// <summary>
        /// iframe을 만들어 url을 안 보이게 미리 로드한다. 화면 위치는 이때부터 계속 따라간다.
        /// cssWidth: 페이지가 배치될 iframe 가로 크기(CSS px). 세로는 화면 비율로 정한다.
        /// </summary>
        public void Load(string url, float cssWidth, float cornerRadius)
        {
            float cssHeight = cssWidth * surface.Size.y / surface.Size.x;
            shown = true;
            visible = true;
#if UNITY_WEBGL && !UNITY_EDITOR
            GigaIframe_Load(url, cssWidth, cssHeight, cornerRadius);
            GigaIframe_Listen(gameObject.name, nameof(OnIframeMessage));
#else
            Debug.Log($"[ScreenIframe] 웹 빌드에서 '{url}' 을(를) 키오스크 화면에 미리 로드합니다. ({cssWidth}x{cssHeight}px, 에디터에서는 표시 안 함)");
#endif
            UpdateQuad();
        }

        /// <summary>jslib가 SendMessage로 부른다. json: { "type": "...", "payload": "..." }</summary>
        private void OnIframeMessage(string json)
        {
            IframeMessage message;
            try
            {
                message = JsonUtility.FromJson<IframeMessage>(json);
            }
            catch (ArgumentException)
            {
                Debug.LogWarning($"[ScreenIframe] 읽을 수 없는 iframe 메시지: {json}");
                return;
            }
            MessageReceived?.Invoke(message.type, message.payload);
        }

        /// <summary>iframe 페이지에 메시지를 보낸다. payloadJson: JSON 문자열. (에디터에서는 로그만)</summary>
        public void Post(string type, string payloadJson)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            GigaIframe_Post(type, payloadJson);
#else
            Debug.Log($"[ScreenIframe] iframe에 보낼 메시지: {type} {payloadJson} (에디터에서는 보내지 않음)");
#endif
        }

        /// <summary>
        /// 키보드/마우스 초점을 iframe에서 Unity 캔버스로 가져온다.
        /// iframe 안을 누른 직후 3D 장면을 눌러야 할 때, 첫 클릭이 사라지지 않게 한다.
        /// </summary>
        public void FocusCanvas()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            GigaIframe_FocusCanvas();
#endif
        }

        /// <summary>Load 한 페이지가 다 로드되었는지. (에디터에서는 바로 true)</summary>
        public bool IsLoaded
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return GigaIframe_IsLoaded() != 0;
#else
                return shown;
#endif
            }
        }

        /// <summary>미리 로드한 iframe을 서서히 나타나게 하고 터치를 받게 한다.</summary>
        public void Reveal(float fadeSeconds)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            GigaIframe_Reveal(fadeSeconds);
#endif
        }

        /// <summary>iframe을 없앤다.</summary>
        public void Hide()
        {
            shown = false;
#if UNITY_WEBGL && !UNITY_EDITOR
            GigaIframe_Hide();
#endif
        }

        private void OnEnable() => RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        private void OnDisable() => RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
        private void OnDestroy() => Hide();

        // 시네머신이 카메라를 옮긴 뒤(렌더 직전)에 맞춰야 iframe이 화면보다 늦게 따라오지 않는다.
        private void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (shown && cam == outputCamera) UpdateQuad();
        }

        /// <summary>화면 네 모서리를 캔버스 기준 비율(0~1, 위쪽이 0)로 투영해 iframe에 넘긴다.</summary>
        private void UpdateQuad()
        {
            surface.GetWorldCorners(corners);
            bool inFront = true;
            float w = Screen.width, h = Screen.height;
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = outputCamera.WorldToScreenPoint(corners[CornerOrder[i]]);
                if (p.z <= outputCamera.nearClipPlane) inFront = false;
                quad[i] = new Vector2(p.x / w, 1f - p.y / h);
            }
            SetVisible(inFront);
            if (!inFront) return;
#if UNITY_WEBGL && !UNITY_EDITOR
            GigaIframe_SetQuad(quad[0].x, quad[0].y, quad[1].x, quad[1].y, quad[2].x, quad[2].y, quad[3].x, quad[3].y);
#endif
        }

        private void SetVisible(bool value)
        {
            if (visible == value) return;
            visible = value;
#if UNITY_WEBGL && !UNITY_EDITOR
            GigaIframe_SetVisible(value ? 1 : 0);
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        // Plugins/WebGL/ScreenIframe.jslib
        [DllImport("__Internal")] private static extern void GigaIframe_Load(string url, float cssWidth, float cssHeight, float cornerRadius);
        [DllImport("__Internal")] private static extern void GigaIframe_Listen(string gameObjectName, string methodName);
        [DllImport("__Internal")] private static extern void GigaIframe_Post(string type, string payloadJson);
        [DllImport("__Internal")] private static extern void GigaIframe_FocusCanvas();
        [DllImport("__Internal")] private static extern int GigaIframe_IsLoaded();
        [DllImport("__Internal")] private static extern void GigaIframe_Reveal(float fadeSeconds);
        [DllImport("__Internal")] private static extern void GigaIframe_SetQuad(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3);
        [DllImport("__Internal")] private static extern void GigaIframe_SetVisible(int visible);
        [DllImport("__Internal")] private static extern void GigaIframe_Hide();
#endif
    }
}
