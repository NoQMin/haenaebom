// 레벨별 묶기, 완료 표시 localStorage
import type { Mission } from '../api/types';
import { L } from './i18n';

export const levelLabel = (level: number): string => ({
  1: L('단계 1 · 처음 해 봐요', 'Level 1 · First steps'),
  2: L('단계 2 · 조금 더', 'Level 2 · A bit more'),
  3: L('단계 3 · 실전처럼', 'Level 3 · Like the real thing'),
  4: L('단계 4 · 꼼꼼하게', 'Level 4 · Mind the details'),
  5: L('단계 5 · 모두 해내기', 'Level 5 · Put it all together'),
} as Record<number, string>)[level] ?? L(`단계 ${level}`, `Level ${level}`);

export function groupByLevel(missions: Mission[]): { level: number; label: string; missions: Mission[] }[] {
  const levels = [...new Set(missions.map((m) => m.level))].sort((a, b) => a - b);
  return levels.map((level) => ({
    level,
    label: levelLabel(level),
    missions: missions.filter((m) => m.level === level),
  }));
}

const KEY = 'mission-done';

export function loadDone(): string[] {
  try {
    const v = JSON.parse(localStorage.getItem(KEY) ?? '[]');
    return Array.isArray(v) ? v.filter((x) => typeof x === 'string') : [];
  } catch {
    return [];
  }
}

export function markDone(id: string): string[] {
  const done = loadDone();
  if (!done.includes(id)) done.push(id);
  try { localStorage.setItem(KEY, JSON.stringify(done)); } catch { /* 무시 */ }
  return done;
}

/** "1분 5초" */
export function formatElapsed(sec: number | null | undefined): string {
  if (sec === null || sec === undefined || !Number.isFinite(sec)) return '-';
  const s = Math.max(0, Math.round(sec));
  const m = Math.floor(s / 60);
  const r = s % 60;
  if (!m) return L(`${r}초`, `${r} sec`);
  return r ? L(`${m}분 ${r}초`, `${m} min ${r} sec`) : L(`${m}분`, `${m} min`);
}
