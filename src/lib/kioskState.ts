// 화면 상태 reducer (명세 6절). 학습자 조작과 시범 재생이 같은 순수 함수를 쓴다.
import type { CartLine, DineOption, Menu, PaymentMethod } from '../api/types';
import { addLine, changeLine, displayName, findItem, initialOptions, missingMessage, unitOf } from './cart';
import { L, qtyText } from './i18n';

export type Screen = 'start' | 'missions' | 'missionIntro' | 'dine' | 'menu' | 'confirm' | 'points' | 'pay' | 'missionResult';
export type Sheet = { menu_id: string; options: Record<string, string>; qty: number; error: string | null };
export type Notice = { id: number; text: string };
/** 적립 화면: null 아직 안 고름, typing 번호 누르는 중, saved 적립함, skipped 적립 안 함 */
export type PointsState = 'typing' | 'saved' | 'skipped' | null;
export type UiState = {
  screen: Screen;
  category: string | null;
  sheet: Sheet | null;
  cartOpen: boolean;
  cart: CartLine[];
  dine: DineOption | null;
  points: PointsState;
  payment: PaymentMethod | null;
  notice: Notice | null;
  /** '주문하기' 뒤 "디저트도 함께 드릴까요?" 창 (시범에서도 보이게 상태에 둔다) */
  upsell: boolean;
};

export const initialUi: UiState = {
  screen: 'start', category: null, sheet: null, cartOpen: false, cart: [], dine: null, points: null, payment: null, notice: null, upsell: false,
};
/** 연습 시작·재도전 상태 */
export const missionStartUi = (): UiState => ({ ...initialUi, screen: 'menu' });
/** 학습자가 연습을 시작할 때: 매장/포장부터 고른다 (시범은 missionStartUi에서 시작) */
export const orderStartUi = (): UiState => ({ ...initialUi, screen: 'dine' });

export type UiAction =
  | { type: 'go'; screen: Screen }
  | { type: 'category'; category: string }
  | { type: 'openSheet'; menuId: string }
  | { type: 'closeSheet' }
  | { type: 'sheetOption'; name: string; value: string }
  | { type: 'sheetQty'; delta: number }
  | { type: 'addSheet' }
  | { type: 'cartOpen'; open: boolean }
  | { type: 'setCart'; cart: CartLine[] }
  | { type: 'cartLine'; key: string; change: { delta: number } | 'remove' }
  | { type: 'setDine'; dine: DineOption | null }
  | { type: 'setPoints'; points: PointsState }
  | { type: 'setPayment'; payment: PaymentMethod | null }
  | { type: 'upsell'; open: boolean }
  | { type: 'replace'; state: UiState };

export const A = {
  go: (screen: Screen): UiAction => ({ type: 'go', screen }),
  category: (category: string): UiAction => ({ type: 'category', category }),
  openSheet: (menuId: string): UiAction => ({ type: 'openSheet', menuId }),
  closeSheet: (): UiAction => ({ type: 'closeSheet' }),
  sheetOption: (name: string, value: string): UiAction => ({ type: 'sheetOption', name, value }),
  sheetQty: (delta: number): UiAction => ({ type: 'sheetQty', delta }),
  addSheet: (): UiAction => ({ type: 'addSheet' }),
  cartOpen: (open: boolean): UiAction => ({ type: 'cartOpen', open }),
  setCart: (cart: CartLine[]): UiAction => ({ type: 'setCart', cart }),
  cartLine: (key: string, change: { delta: number } | 'remove'): UiAction => ({ type: 'cartLine', key, change }),
  setDine: (dine: DineOption | null): UiAction => ({ type: 'setDine', dine }),
  setPoints: (points: PointsState): UiAction => ({ type: 'setPoints', points }),
  setPayment: (payment: PaymentMethod | null): UiAction => ({ type: 'setPayment', payment }),
  upsell: (open: boolean): UiAction => ({ type: 'upsell', open }),
  replace: (state: UiState): UiAction => ({ type: 'replace', state }),
};

export const SHEET_QTY_MIN = 1;
export const SHEET_QTY_MAX = 20;

function notice(state: UiState, text: string): Notice {
  return { id: (state.notice?.id ?? 0) + 1, text };
}

export function reduceUi(menu: Menu, state: UiState, action: UiAction): UiState {
  switch (action.type) {
    case 'go':
      return { ...state, screen: action.screen, sheet: null, cartOpen: false, upsell: false };
    case 'category':
      return { ...state, category: action.category, sheet: null };
    case 'openSheet': {
      const item = findItem(menu, action.menuId);
      if (!item) return state;
      return {
        ...state,
        screen: 'menu',
        category: item.category,
        cartOpen: false,
        upsell: false,
        sheet: { menu_id: item.id, options: initialOptions(menu, item), qty: 1, error: null },
      };
    }
    case 'closeSheet':
      return state.sheet ? { ...state, sheet: null } : state;
    case 'sheetOption': {
      const sheet = state.sheet;
      if (!sheet) return state;
      const item = findItem(menu, sheet.menu_id);
      if (!item || !item.options[action.name]?.includes(action.value)) return state;
      return { ...state, sheet: { ...sheet, options: { ...sheet.options, [action.name]: action.value }, error: null } };
    }
    case 'sheetQty': {
      const sheet = state.sheet;
      if (!sheet) return state;
      const qty = Math.min(SHEET_QTY_MAX, Math.max(SHEET_QTY_MIN, sheet.qty + action.delta));
      return qty === sheet.qty ? state : { ...state, sheet: { ...sheet, qty } };
    }
    case 'addSheet': {
      const sheet = state.sheet;
      if (!sheet) return state;
      const item = findItem(menu, sheet.menu_id);
      if (!item) return state;
      const miss = missingMessage(menu, item, sheet.options);
      if (miss) return { ...state, sheet: { ...sheet, error: miss } };
      const line: CartLine = { menu_id: item.id, quantity: sheet.qty, options: { ...sheet.options } };
      const r = addLine(state.cart, line);
      if (r.error) return { ...state, sheet: { ...sheet, error: r.error } };
      return {
        ...state,
        cart: r.cart,
        sheet: null,
        notice: notice(state, L(`${displayName(menu, line)} ${sheet.qty}${unitOf(menu, line.menu_id)} 담았어요.`,
          `Added ${qtyText(sheet.qty, unitOf(menu, line.menu_id))} of ${displayName(menu, line)}.`)),
      };
    }
    case 'cartOpen':
      return action.open ? { ...state, cartOpen: true, sheet: null } : { ...state, cartOpen: false };
    case 'setCart':
      return { ...state, cart: action.cart, cartOpen: action.cart.length ? state.cartOpen : false };
    case 'cartLine': {
      const r = changeLine(state.cart, action.key, action.change);
      if (r.error) return { ...state, notice: notice(state, r.error) };
      return { ...state, cart: r.cart, cartOpen: r.cart.length ? state.cartOpen : false };
    }
    case 'setDine':
      return { ...state, dine: action.dine };
    case 'setPoints':
      return { ...state, points: action.points };
    case 'setPayment':
      return { ...state, payment: action.payment };
    case 'upsell':
      return { ...state, upsell: action.open };
    case 'replace':
      return action.state;
    default:
      return state;
  }
}
