// 유니티 키오스크 화면 맞춤: 세로로 긴 큰 창에서는 폭 720px 화면을 통째로 키우거나 줄여서 보여 준다.
// 휴대폰(폭 600px 미만)과 가로 화면(일반 웹)은 그대로 둔다.
export const DESIGN_W = 720;

export function fitToScreen(): void {
  const w = window.innerWidth;
  const h = window.innerHeight;
  const z = h > w && w >= 600 ? w / DESIGN_W : 1;
  const root = document.documentElement;
  root.style.zoom = z === 1 ? '' : String(z);
  root.style.setProperty('--vh', `${h / z / 100}px`);
}

/** 지금 배율 */
export const zoom = (): number => Number(document.documentElement.style.zoom) || 1;

/** getBoundingClientRect(실제 화면 px) → position: fixed에 쓰는 CSS px */
export function cssRect(r: DOMRect) {
  const z = zoom();
  return { left: r.left / z, top: r.top / z, width: r.width / z, height: r.height / z, bottom: r.bottom / z };
}

/** CSS px 기준 화면 크기 */
export const viewW = (): number => window.innerWidth / zoom();
export const viewH = (): number => window.innerHeight / zoom();
