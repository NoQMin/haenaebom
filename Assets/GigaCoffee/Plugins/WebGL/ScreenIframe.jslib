// 키오스크 화면 iframe (ScreenIframe.cs 에서 호출).
// iframe은 고정 CSS 크기로 만들고, 매 프레임 화면 네 모서리에 맞춰 원근 변환(matrix3d)으로 붙인다.
// 순서: Load(안 보이게 미리 로드) → IsLoaded 확인 → Reveal(서서히 나타남).
mergeInto(LibraryManager.library, {
  GigaIframe_Load: function (urlPtr, cssWidth, cssHeight, cornerRadius) {
    var url = UTF8ToString(urlPtr);
    var frame = document.getElementById('giga-kiosk-screen');
    if (!frame) {
      frame = document.createElement('iframe');
      frame.id = 'giga-kiosk-screen';
      frame.title = 'kiosk screen';
      var s = frame.style;
      s.position = 'fixed';
      s.left = '0';
      s.top = '0';
      s.border = '0';
      s.margin = '0';
      s.padding = '0';
      s.zIndex = '10';
      s.background = 'transparent';
      s.transformOrigin = '0 0';
      s.willChange = 'transform';
      s.backfaceVisibility = 'hidden';
      document.body.appendChild(frame);
    }
    // 로드되는 동안은 보이지도, 클릭되지도 않게 둔다.
    frame.style.opacity = '0';
    frame.style.pointerEvents = 'none';
    frame.style.width = cssWidth + 'px';
    frame.style.height = cssHeight + 'px';
    frame.style.borderRadius = cornerRadius + 'px';
    frame.dataset.w = cssWidth;
    frame.dataset.h = cssHeight;
    frame.dataset.loaded = '0';
    frame.onload = function () { frame.dataset.loaded = '1'; };
    // 마우스가 iframe 밖(3D 장면)으로 나오면 초점을 캔버스로 돌려, 장면을 누른 첫 클릭이 Unity에 바로 들어가게 한다.
    var canvas = Module['canvas'] || document.querySelector('canvas');
    if (canvas && !canvas.dataset.gigaFocus) {
      canvas.dataset.gigaFocus = '1';
      canvas.addEventListener('pointermove', function () {
        if (document.activeElement === document.getElementById('giga-kiosk-screen')) canvas.focus();
      });
    }
    frame.src = url;
  },

  // iframe 페이지가 window.parent.postMessage로 보낸 메시지를 Unity의 gameObject.method(json)로 넘긴다.
  // 우리 iframe에서, iframe 주소와 같은 출처에서 온 'haenaebom:' 메시지만 받는다.
  // 넘기는 json: { "type": "haenaebom:...", "payload": "<문자열>" }
  GigaIframe_Listen: function (gameObjectPtr, methodPtr) {
    var target = UTF8ToString(gameObjectPtr);
    var method = UTF8ToString(methodPtr);
    if (window.gigaIframeListener) window.removeEventListener('message', window.gigaIframeListener);
    window.gigaIframeListener = function (e) {
      var frame = document.getElementById('giga-kiosk-screen');
      if (!frame || e.source !== frame.contentWindow) return;
      var origin;
      try { origin = new URL(frame.src).origin; } catch (err) { return; }
      if (e.origin !== origin) return;
      var d = e.data;
      if (!d || typeof d.type !== 'string' || d.type.indexOf('haenaebom:') !== 0) return;
      var payload = typeof d.payload === 'string' ? d.payload : (d.payload == null ? '' : JSON.stringify(d.payload));
      SendMessage(target, method, JSON.stringify({ type: d.type, payload: payload }));
    };
    window.addEventListener('message', window.gigaIframeListener);
  },

  // Unity가 iframe 페이지에 메시지를 보낸다: { type, payload(JSON 문자열) }. 받는 쪽은 iframe 주소의 출처로만 정한다.
  GigaIframe_Post: function (typePtr, payloadPtr) {
    var frame = document.getElementById('giga-kiosk-screen');
    if (!frame || !frame.contentWindow) return;
    var origin;
    try { origin = new URL(frame.src).origin; } catch (err) { return; }
    frame.contentWindow.postMessage({ type: UTF8ToString(typePtr), payload: UTF8ToString(payloadPtr) }, origin);
  },

  // Unity 캔버스로 키보드/마우스 초점을 가져온다. iframe 안을 누른 뒤에는 초점이 iframe에 있어서
  // Unity가 다음 클릭 한 번을 놓친다. (3D 부품을 눌러야 할 때 부른다)
  GigaIframe_FocusCanvas: function () {
    var canvas = Module['canvas'] || document.querySelector('canvas');
    if (canvas) canvas.focus();
  },

  GigaIframe_IsLoaded: function () {
    var frame = document.getElementById('giga-kiosk-screen');
    return frame && frame.dataset.loaded === '1' ? 1 : 0;
  },

  GigaIframe_Reveal: function (fadeSeconds) {
    var frame = document.getElementById('giga-kiosk-screen');
    if (!frame) return;
    frame.style.transition = 'opacity ' + fadeSeconds + 's ease';
    frame.style.pointerEvents = 'auto';
    requestAnimationFrame(function () { frame.style.opacity = '1'; });
  },

  // 모서리 좌표: 캔버스 기준 비율(0~1, 위쪽이 0). 순서: 왼쪽 위, 오른쪽 위, 오른쪽 아래, 왼쪽 아래.
  GigaIframe_SetQuad: function (x0, y0, x1, y1, x2, y2, x3, y3) {
    var frame = document.getElementById('giga-kiosk-screen');
    if (!frame) return;
    var canvas = Module['canvas'] || document.querySelector('canvas');
    var r = canvas.getBoundingClientRect();
    x0 = r.left + x0 * r.width; y0 = r.top + y0 * r.height;
    x1 = r.left + x1 * r.width; y1 = r.top + y1 * r.height;
    x2 = r.left + x2 * r.width; y2 = r.top + y2 * r.height;
    x3 = r.left + x3 * r.width; y3 = r.top + y3 * r.height;

    // 단위 정사각형 → 사각형 원근 변환 (Heckbert)
    var dx1 = x1 - x2, dx2 = x3 - x2, dx3 = x0 - x1 + x2 - x3;
    var dy1 = y1 - y2, dy2 = y3 - y2, dy3 = y0 - y1 + y2 - y3;
    var a, b, c, d, e, f, g, h;
    if (Math.abs(dx3) < 1e-9 && Math.abs(dy3) < 1e-9) {
      a = x1 - x0; b = x3 - x0; c = x0;
      d = y1 - y0; e = y3 - y0; f = y0;
      g = 0; h = 0;
    } else {
      var det = dx1 * dy2 - dx2 * dy1;
      if (Math.abs(det) < 1e-9) return;
      g = (dx3 * dy2 - dx2 * dy3) / det;
      h = (dx1 * dy3 - dx3 * dy1) / det;
      a = x1 - x0 + g * x1; b = x3 - x0 + h * x3; c = x0;
      d = y1 - y0 + g * y1; e = y3 - y0 + h * y3; f = y0;
    }
    // iframe 픽셀(0~w, 0~h)을 단위 정사각형으로 줄이는 배율을 합친다.
    var w = +frame.dataset.w, hh = +frame.dataset.h;
    a /= w; d /= w; g /= w;
    b /= hh; e /= hh; h /= hh;
    frame.style.transform = 'matrix3d(' + [a, d, 0, g, b, e, 0, h, 0, 0, 1, 0, c, f, 0, 1].join(',') + ')';
  },

  GigaIframe_SetVisible: function (visible) {
    var frame = document.getElementById('giga-kiosk-screen');
    if (frame) frame.style.visibility = visible ? 'visible' : 'hidden';
  },

  GigaIframe_Hide: function () {
    var frame = document.getElementById('giga-kiosk-screen');
    if (frame) frame.parentNode.removeChild(frame);
    if (window.gigaIframeListener) {
      window.removeEventListener('message', window.gigaIframeListener);
      window.gigaIframeListener = null;
    }
  }
});
