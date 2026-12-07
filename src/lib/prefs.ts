// 접근성 설정 localStorage (명세 16절). 저장 실패해도 동작한다.
export type Prefs = { sound: boolean };
export const defaultPrefs: Prefs = { sound: true };
const KEY = 'kiosk-prefs';

export function loadPrefs(): Prefs {
  try {
    const raw = localStorage.getItem(KEY);
    if (!raw) return { ...defaultPrefs };
    const p = JSON.parse(raw) as Partial<Prefs>;
    return {
      sound: p.sound === undefined ? true : !!p.sound,
    };
  } catch {
    return { ...defaultPrefs };
  }
}

export function savePrefs(p: Prefs) {
  try { localStorage.setItem(KEY, JSON.stringify(p)); } catch { /* 무시 */ }
}
