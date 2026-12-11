// 조작 기록 화면/맥락, 응답 순서 관리, 복원 규칙 (명세 8·9절)
import type { Cart, EventContext, EventScreen, Menu } from '../api/types';
import type { UiState } from './kioskState';
import { serverLines, serverOptions } from './menuExtras';

export function eventScreen(ui: UiState): EventScreen {
  if (ui.screen === 'confirm') return 'confirm';
  if (ui.sheet) return 'option';
  if (ui.cartOpen) return 'cart';
  return 'menu';
}

export function eventContext(ui: UiState, menu: Menu): EventContext {
  return {
    category: ui.category ?? menu.categories[0] ?? null,
    open_menu_id: ui.sheet?.menu_id ?? null,
    sheet_options: ui.sheet ? serverOptions(ui.sheet.options) : null,
    sheet_quantity: ui.sheet?.qty ?? null,
  };
}

export function cartOf(ui: UiState): Cart {
  return { items: serverLines(ui.cart), dine_option: ui.dine };
}

/** 응답 순서 관리: 가장 최근 요청의 응답만 처리한다 */
export type Sequencer = { next(): number; isLatest(n: number): boolean; invalidate(): void };
export function createSequencer(): Sequencer {
  let counter = 0;
  let latest = 0;
  return {
    next() { counter += 1; latest = counter; return counter; },
    isLatest(n) { return n === latest; },
    invalidate() { counter += 1; latest = -1; },
  };
}

/**
 * 시범 뒤 되돌릴 상태: 시범 직전 상태를 그대로 두고,
 * 학습자가 눌러야 할 버튼이 보이도록 화면만 맞춘다.
 */
export function restoreFor(state: UiState, expected: string | null | undefined): UiState {
  if (!expected) return state;
  if (/^cart:(minus|plus|remove):/.test(expected)) {
    return { ...state, screen: 'menu', sheet: null, cartOpen: state.cart.length > 0 };
  }
  if (expected.startsWith('cart:')) return { ...state, screen: 'menu', sheet: null, cartOpen: false };
  if (expected.startsWith('category:') || expected.startsWith('menu:')) {
    return { ...state, screen: 'menu', sheet: null, cartOpen: false };
  }
  if (expected.startsWith('dine:')) return { ...state, screen: 'dine', sheet: null, cartOpen: false };
  if (expected.startsWith('points:')) return { ...state, screen: 'points', sheet: null, cartOpen: false };
  if (expected.startsWith('pay:')) return { ...state, screen: 'pay', sheet: null, cartOpen: false };
  if (expected.startsWith('confirm:')) return { ...state, screen: 'confirm', sheet: null, cartOpen: false };
  return state; // option:*, qty:*, add-to-cart → 그대로
}
