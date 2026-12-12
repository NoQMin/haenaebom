// 화면 언어 (한국어 / 영어). 화면 글자는 L('한국어', 'English')처럼 그 자리에서 고른다.
// 서버 문장(메뉴·미션·시범·힌트·채점)은 API에 ?lang=을 붙여 그 언어로 받는다.
export type Lang = 'ko' | 'en';
export const LANGS: Lang[] = ['ko', 'en'];

const KEY = 'kiosk-lang';
let current: Lang = initialLang();
const listeners = new Set<(l: Lang) => void>();

function isLang(v: unknown): v is Lang {
  return v === 'ko' || v === 'en';
}

/** 주소의 ?lang=en (Unity가 띄울 때) → 저장된 값 → 한국어 */
function initialLang(): Lang {
  if (typeof window === 'undefined') return 'ko';
  try {
    const fromSearch = new URLSearchParams(window.location.search).get('lang');
    const hashQuery = window.location.hash.includes('?') ? window.location.hash.slice(window.location.hash.indexOf('?')) : '';
    const fromHash = new URLSearchParams(hashQuery).get('lang');
    const v = fromSearch ?? fromHash ?? localStorage.getItem(KEY);
    return isLang(v) ? v : 'ko';
  } catch {
    return 'ko';
  }
}

export function getLang(): Lang { return current; }

export function setLang(l: Lang) {
  if (!isLang(l) || l === current) return;
  current = l;
  try { localStorage.setItem(KEY, l); } catch { /* 무시 */ }
  if (typeof document !== 'undefined') document.documentElement.lang = l;
  listeners.forEach((f) => f(l));
}

export function onLangChange(f: (l: Lang) => void): () => void {
  listeners.add(f);
  return () => listeners.delete(f);
}

if (typeof document !== 'undefined') document.documentElement.lang = current;

/** 지금 언어의 글자 */
export function L(ko: string, en: string): string {
  return current === 'en' ? en : ko;
}

/** 세는 말: 단위 키('잔'·'개')로 받는다. "2잔" / "2 cups" */
export function qtyText(n: number, unit: string): string {
  if (current !== 'en') return `${n}${unit}`;
  const [one, many] = unit === '개' ? ['piece', 'pieces'] : ['cup', 'cups'];
  return `${n} ${n === 1 ? one : many}`;
}

/** 단위 하나: "1잔" / "1 cup" (버튼 설명 등) */
export function oneUnit(unit: string): string {
  return qtyText(1, unit);
}

export function formatWon(n: number): string {
  return current === 'en' ? `₩${n.toLocaleString('en-US')}` : `${n.toLocaleString('ko-KR')}원`;
}
