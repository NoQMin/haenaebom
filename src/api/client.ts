import type {
  Demo, HintRequest, HintResult, Intervention, Menu, Mission, PracticeStartResponse,
  SubmitRequest, SubmitResult, Summary, TapEventRequest,
} from './types';

const DEFAULT_API_BASE = 'https://cafe-api-990788092168.asia-northeast3.run.app';
export const API_BASE: string = ((import.meta.env.VITE_API_BASE as string | undefined) || DEFAULT_API_BASE).replace(/\/+$/, '');

export class ApiError extends Error {
  status: number;
  detail: unknown;
  constructor(status: number, detail: unknown, message: string) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.detail = detail;
  }
}

/** 학습자에게 보여 줄 오류 문장 (17절) */
export function errorMessage(status: number, detail: unknown): string {
  if (typeof detail === 'string' && detail.trim()) return detail;
  if (status === 0) return '인터넷 연결이 원활하지 않아요.';
  if (status >= 500) return '잠시 문제가 생겼어요.';
  return '요청을 처리하지 못했어요.';
}

async function request<T>(method: 'GET' | 'POST', path: string, body: unknown, timeoutMs: number): Promise<T> {
  const ctrl = new AbortController();
  const timer = setTimeout(() => ctrl.abort(), timeoutMs);
  try {
    let res: Response;
    try {
      res = await fetch(API_BASE + path, {
        method,
        headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
        body: body === undefined ? undefined : JSON.stringify(body),
        signal: ctrl.signal,
      });
    } catch {
      throw new ApiError(0, null, errorMessage(0, null));
    }
    let data: unknown = null;
    const text = await res.text().catch(() => '');
    if (text) {
      try { data = JSON.parse(text); } catch { data = null; }
    }
    if (!res.ok) {
      const detail = data && typeof data === 'object' && 'detail' in data ? (data as { detail: unknown }).detail : null;
      throw new ApiError(res.status, detail, errorMessage(res.status, detail));
    }
    return data as T;
  } catch (e) {
    if (e instanceof ApiError) throw e;
    throw new ApiError(0, null, errorMessage(0, null));
  } finally {
    clearTimeout(timer);
  }
}

const enc = encodeURIComponent;

/** categories가 비면 메뉴 항목에서 만들어 채운다 */
export function normalizeMenu(menu: Menu): Menu {
  const items = menu.items ?? [];
  let categories = menu.categories ?? [];
  if (!categories.length) categories = [...new Set(items.map((i) => i.category))];
  return { categories, option_defs: menu.option_defs ?? {}, items };
}

export const api = {
  menu: () => request<Menu>('GET', '/menu', undefined, 15000).then(normalizeMenu),
  missions: () => request<{ missions: Mission[] }>('GET', '/missions', undefined, 15000).then((r) => r.missions),
  mission: (id: string) => request<Mission>('GET', `/missions/${enc(id)}`, undefined, 15000),
  missionDemo: (id: string) => request<Demo>('GET', `/missions/${enc(id)}/demo`, undefined, 15000),
  /** 응답을 기다리지 않는다. 실패해도 조용히 넘어간다. */
  warmup: () => { request<unknown>('POST', '/ai/warmup', undefined, 5000).catch(() => {}); },
  startPractice: (mission_id: string, assist: boolean) =>
    request<PracticeStartResponse>('POST', '/practices', { mission_id, assist }, 15000),
  event: (practiceId: string, body: TapEventRequest) =>
    request<{ intervention: Intervention | null }>('POST', `/practices/${enc(practiceId)}/events`, body, 20000),
  hint: (practiceId: string, body: HintRequest) =>
    request<HintResult>('POST', `/practices/${enc(practiceId)}/hints`, body, 20000),
  submit: (practiceId: string, body: SubmitRequest) =>
    request<SubmitResult>('POST', `/practices/${enc(practiceId)}/submit`, body, 20000),
  summary: (practiceId: string) => request<Summary>('GET', `/practices/${enc(practiceId)}`, undefined, 15000),
};
