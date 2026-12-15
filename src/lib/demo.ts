// 시범 단계 → reducer 액션, 재생 속도, 자막 위치 (명세 12절)
import type { Demo, DemoStep, DineOption, Menu, PaymentMethod } from '../api/types';
import { needsUpsell } from './menuExtras';
import { A, reduceUi, type UiAction, type UiState } from './kioskState';
import { getLang, L } from './i18n';

export function stepActions(state: UiState, step: Pick<DemoStep, 'target'>): UiAction[] {
  const t = step.target;
  if (t.startsWith('category:')) {
    const acts: UiAction[] = [];
    if (state.screen !== 'menu') acts.push(A.go('menu'));
    acts.push(A.category(t.slice('category:'.length)));
    return acts;
  }
  if (t.startsWith('menu:')) return [A.openSheet(t.slice('menu:'.length))];
  if (t.startsWith('option:')) {
    const rest = t.slice('option:'.length);
    const i = rest.indexOf(':');
    if (i < 0) return [];
    return [A.sheetOption(rest.slice(0, i), rest.slice(i + 1))];
  }
  if (t === 'qty:plus') return [A.sheetQty(1)];
  if (t === 'qty:minus') return [A.sheetQty(-1)];
  if (t === 'add-to-cart') return [A.addSheet()];
  if (t === 'cart:open') return [A.cartOpen(true)];
  if (t === 'cart:checkout' || t === 'upsell:no') return [A.go('confirm')];
  if (t === 'confirm:submit') return [A.go('points')]; // 실제 화면처럼 적립 화면으로
  const m = /^cart:(minus|plus|remove):(.+)$/.exec(t);
  if (m) {
    const acts: UiAction[] = [];
    if (!state.cartOpen || state.screen !== 'menu') acts.push(A.go('menu'), A.cartOpen(true));
    acts.push(A.cartLine(m[2], m[1] === 'remove' ? 'remove' : { delta: m[1] === 'plus' ? 1 : -1 }));
    return acts;
  }
  // 새 대본: 맨 처음 매장/포장 화면에서 고른다
  if (t.startsWith('dine:')) {
    const acts: UiAction[] = [];
    if (state.screen !== 'dine') acts.push(A.go('dine'));
    acts.push(A.setDine(t.slice('dine:'.length) as DineOption));
    return acts;
  }
  // 적립: 번호판 열기 / 적립 / 건너뛰기 (시범에서는 번호를 채우지 않고 손가락만 보여 준다)
  if (t === 'points:yes' || t === 'points:skip' || t === 'points:save') {
    const acts: UiAction[] = [];
    if (state.screen !== 'points') acts.push(A.go('points'));
    if (t === 'points:yes') acts.push(A.setPoints('typing'));
    else acts.push(A.setPoints(t === 'points:save' ? 'saved' : 'skipped'), A.go('pay'));
    return acts;
  }
  if (t === 'pay:card' || t === 'pay:qr') {
    const acts: UiAction[] = [];
    if (state.screen !== 'pay') acts.push(A.go('pay'));
    acts.push(A.setPayment(t.slice('pay:'.length) as PaymentMethod));
    return acts;
  }
  // 옛 대본(확인 화면에서 고르기): 확인 화면에 버튼이 없어졌으니 값만 바꾼다
  if (t.startsWith('confirm:dine:')) {
    const acts: UiAction[] = [];
    if (state.screen !== 'confirm') acts.push(A.go('confirm'));
    acts.push(A.setDine(t.slice('confirm:dine:'.length) as DineOption));
    return acts;
  }
  return []; // confirm:submit, pay:submit 등: 손가락만 보여 준다
}

/** 대본이 매장/포장(dine:*)부터면 매장/포장 화면에서 시작해야 손가락이 그 버튼을 짚는다 */
export function demoStart(state: UiState, steps: Pick<DemoStep, 'target'>[]): UiState {
  return steps[0]?.target.startsWith('dine:') && state.screen !== 'dine' ? { ...state, screen: 'dine', sheet: null, cartOpen: false } : state;
}

export function applyStep(menu: Menu, state: UiState, step: Pick<DemoStep, 'target'>): UiState {
  // 실제 화면처럼 디저트를 안 담았으면 '주문하기' 뒤에 권유 창이 뜬다
  const acts = step.target === 'cart:checkout' && !state.upsell && needsUpsell(menu, state.cart) ? [A.upsell(true)] : stepActions(state, step);
  return acts.reduce((s, a) => reduceUi(menu, s, a), state);
}

/**
 * 서버 대본을 지금 화면에 맞춘다: 담은 목록은 늘 보이니 '장바구니 열기'는 빼고,
 * '주문하기' 뒤에 디저트 권유 창이 뜨면 '아니요, 괜찮아요'를 누르는 단계를 넣는다.
 */
export function fitDemo<D extends Pick<Demo, 'steps' | 'focus_step'>>(menu: Menu, start: UiState, demo: D): D {
  const steps: DemoStep[] = [];
  let focus: number | null = null;
  let s = demoStart(start, demo.steps);
  demo.steps.forEach((step, i) => {
    if (step.target === 'cart:open') return;
    if (i === demo.focus_step) focus = steps.length;
    steps.push(step);
    s = applyStep(menu, s, step);
    if (s.upsell) {
      const no: DemoStep = { screen: 'cart', action: 'tap', target: 'upsell:no', say: L("디저트가 필요 없으면 '아니요, 괜찮아요'를 눌러요.", "If you don't want dessert, press ‘No, thanks’.") };
      steps.push(no);
      s = applyStep(menu, s, no);
    }
  });
  return steps.length ? { ...demo, steps, focus_step: focus } : demo;
}

export function runSteps(menu: Menu, state: UiState, steps: Pick<DemoStep, 'target'>[]): UiState {
  return steps.reduce((s, step) => applyStep(menu, s, step), state);
}

export type StepTiming = { moveMs: number; dwellMs: number; waitForNext: boolean; important: boolean };

export function stepTiming(step: Pick<DemoStep, 'say'>, index: number, focusStep: number | null, slow: boolean): StepTiming {
  const important = focusStep !== null && index === focusStep;
  // 한국어 한 글자 ≈ 영어 2.2글자 (같은 말을 읽는 시간)
  const perChar = getLang() === 'en' ? 50 : 110;
  const base = Math.max(1800, step.say.length * perChar);
  const factor = (slow ? 1.5 : 1) * (important ? 1.5 : 1);
  return {
    moveMs: Math.round((slow ? 1200 : 800) * (important ? 1.2 : 1)),
    dwellMs: Math.round(base * factor),
    waitForNext: slow,
    important,
  };
}

export type Box = { y: number; h: number };
export type ToolbarBox = { top: number; bottom: number; height: number };

/** 자막 바를 대상의 위·아래 중 빈 공간이 더 넓은 쪽에 둔다 */
export function captionPlaceFor(target: Box | null, viewportH: number, toolbar: ToolbarBox | null): { atTop: boolean; offset: number } {
  const toolbarAtTop = !!toolbar && toolbar.top + toolbar.height / 2 < viewportH / 2;
  const spaceAbove = target ? target.y - (toolbar && toolbarAtTop ? toolbar.bottom : 0) : 0;
  const spaceBelow = target
    ? viewportH - (target.y + target.h) - (toolbar && !toolbarAtTop ? viewportH - toolbar.top : 0)
    : 1;
  const atTop = !!target && spaceAbove > spaceBelow;
  let offset = 0;
  if (toolbar && atTop && toolbarAtTop) offset = toolbar.bottom;
  if (toolbar && !atTop && !toolbarAtTop) offset = viewportH - toolbar.top;
  return { atTop, offset };
}

export const demoTitle = (kind: 'preview' | 'full' | 'fix' | 'hint'): string => ({
  preview: L('시범: 처음부터 끝까지', 'Demo: start to finish'),
  full: L('시범: 처음부터 끝까지', 'Demo: start to finish'),
  fix: L('이렇게 고쳐요', 'How to fix it'),
  hint: L('다음에 할 일', 'What to do next'),
})[kind];

/** 시범 중 강조 단계 앞에 붙여 읽는 말 */
export const importantPrefix = () => L('여기가 중요해요. ', 'This part is important. ');
