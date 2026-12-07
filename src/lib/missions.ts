// 레벨별 묶기, 완료 표시 localStorage
import type { Mission } from '../api/types';

export const LEVEL_LABELS: Record<number, string> = {
  1: '단계 1 · 처음 해 봐요',
  2: '단계 2 · 조금 더',
  3: '단계 3 · 실전처럼',
};

export function groupByLevel(missions: Mission[]): { level: number; label: string; missions: Mission[] }[] {
  const levels = [...new Set(missions.map((m) => m.level))].sort((a, b) => a - b);
  return levels.map((level) => ({
    level,
    label: LEVEL_LABELS[level] ?? `단계 ${level}`,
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
  if (!m) return `${r}초`;
  return r ? `${m}분 ${r}초` : `${m}분`;
}
