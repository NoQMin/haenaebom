// Unity 키오스크 페이지와 주고받는 메시지.
// Unity 웹 빌드가 이 앱을 iframe으로 띄워 3D 키오스크 화면에 붙인다. 그때만 바깥 페이지(Unity)와 이야기한다.
// 메시지 모양: { type: 'haenaebom:...', payload: JSON 문자열 }
// Unity 쪽: Assets/GigaCoffee/Scripts/KioskBridge.cs (unity 브랜치)

/** Unity 페이지 안(iframe)에서 열렸는지. 혼자 열렸으면 false. */
export const inUnity = (): boolean => window.parent !== window;

/**
 * Unity에 메시지를 보낸다. Unity 안이 아니면 아무것도 하지 않는다.
 * 미션 id·결제 방법 같은 연습용 값만 보내므로 받는 주소를 '*'로 둔다.
 * 개인 정보처럼 민감한 값은 이 함수로 보내지 않는다.
 */
export function postToUnity(type: string, payload?: object): void {
  if (!inUnity()) return;
  window.parent.postMessage({ type, payload: payload === undefined ? '' : JSON.stringify(payload) }, '*');
}

/**
 * Unity가 보낸 type 메시지를 받으면 handler(payload 객체)를 부른다. 그만 받을 때 쓰는 함수를 돌려준다.
 * 바깥 페이지(window.parent)에서 온 메시지만 받는다.
 */
export function onUnityMessage<T>(type: string, handler: (payload: T) => void): () => void {
  const listener = (e: MessageEvent) => {
    if (e.source !== window.parent || window.parent === window) return;
    const d = e.data as { type?: unknown; payload?: unknown } | null;
    if (!d || d.type !== type) return;
    let payload: T;
    try {
      payload = (typeof d.payload === 'string' && d.payload ? JSON.parse(d.payload) : {}) as T;
    } catch {
      return;
    }
    handler(payload);
  };
  window.addEventListener('message', listener);
  return () => window.removeEventListener('message', listener);
}
