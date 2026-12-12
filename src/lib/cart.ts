// 장바구니 규칙 (명세 7절). 순수 함수만.
import type { CartLine, Menu, MenuItem } from '../api/types';
import { serverOptions } from './menuExtras';
import { formatWon, L, qtyText } from './i18n';

export const MAX_PER_LINE = 20; // 같은 음료 최대
export const MAX_TOTAL = 30; // 전체 최대
export const limitLineMsg = () => L(`같은 메뉴는 ${MAX_PER_LINE}개까지 담을 수 있어요.`, `You can add up to ${MAX_PER_LINE} of the same item.`);
export const limitTotalMsg = () => L(`한 번에 ${MAX_TOTAL}개까지 주문할 수 있어요.`, `You can order up to ${MAX_TOTAL} items at once.`);

/** 줄 이름: 백엔드 시범 target(cart:minus:<key> 등)과 반드시 같은 규칙 */
export function lineKey(line: Pick<CartLine, 'menu_id' | 'options'>): string {
  return line.menu_id + Object.keys(line.options).sort().map((k) => `.${k}-${line.options[k]}`).join('');
}

/** 서버가 아는 옵션만으로 만든 줄 이름. 버튼 이름(cart:minus:<key> 등)에 쓴다.
 * 서버가 새 옵션을 반영하면 lineKey와 같아진다 */
export function serverKey(line: Pick<CartLine, 'menu_id' | 'options'>): string {
  return lineKey({ menu_id: line.menu_id, options: serverOptions(line.options) });
}

export function findItem(menu: Menu, id: string): MenuItem | undefined {
  return menu.items.find((i) => i.id === id);
}

/** 시트를 열 때 미리 채우는 옵션: 값이 하나뿐인 옵션 + 기본값(default)이 있는 옵션 */
export function initialOptions(menu: Menu, item: MenuItem): Record<string, string> {
  const out: Record<string, string> = {};
  for (const [name, allowed] of Object.entries(item.options)) {
    if (allowed.length === 1) out[name] = allowed[0];
    else {
      const def = menu.option_defs[name]?.default;
      if (def !== undefined && allowed.includes(def)) out[name] = def;
    }
  }
  return out;
}

/** 아직 안 고른 필수 옵션 이름 */
export function missingOptions(item: MenuItem, options: Record<string, string>): string[] {
  return Object.entries(item.options).filter(([n, a]) => !a.includes(options[n])).map(([n]) => n);
}

/** "온도을(를) 먼저 골라 주세요." */
export function missingMessage(menu: Menu, item: MenuItem, options: Record<string, string>): string | null {
  const missing = missingOptions(item, options);
  if (!missing.length) return null;
  const label = menu.option_defs[missing[0]]?.label ?? missing[0];
  return L(`${label}를 먼저 골라 주세요.`, `Please choose the ${label.toLowerCase()} first.`);
}

/** 표시 이름: 고를 수 있는 옵션의 adj를 앞에 붙인다. 값이 하나뿐인 옵션은 생략 */
export function displayName(menu: Menu, line: Pick<CartLine, 'menu_id' | 'options'>): string {
  const item = findItem(menu, line.menu_id);
  if (!item) return line.menu_id;
  const adjs: string[] = [];
  for (const [name, allowed] of Object.entries(item.options)) {
    if (allowed.length <= 1) continue;
    const v = line.options[name];
    const adj = v ? menu.option_defs[name]?.values[v]?.adj : '';
    if (adj) adjs.push(adj);
  }
  return [...adjs, item.name].join(' ');
}

/** 세는 단위: 음료는 '잔', 디저트는 '개' */
export function unitOf(menu: Menu, menuId: string): string {
  return findItem(menu, menuId)?.unit ?? '잔';
}

/** 장바구니 전체 개수: 음료만 있으면 "3잔", 디저트가 섞이면 "3개" (영어: 3 cups / 3 items) */
export function countText(menu: Menu, cart: CartLine[]): string {
  const allCups = cart.every((l) => unitOf(menu, l.menu_id) === '잔');
  const n = cartCount(cart);
  if (allCups) return qtyText(n, '잔');
  return L(`${n}개`, `${n} ${n === 1 ? 'item' : 'items'}`);
}

export function formatPrice(n: number): string {
  return formatWon(n);
}

/** 카테고리 키 → 화면 이름 (영어면 Coffee 등) */
export function categoryLabel(menu: Menu, category: string): string {
  return menu.category_labels?.[category] ?? category;
}

export function cartCount(cart: CartLine[]): number {
  return cart.reduce((s, l) => s + l.quantity, 0);
}

/** 한 잔 값: 메뉴 값 + 고른 옵션의 추가 금액 */
export function unitPrice(menu: Menu, line: Pick<CartLine, 'menu_id' | 'options'>): number {
  const base = findItem(menu, line.menu_id)?.price ?? 0;
  return Object.entries(line.options).reduce((s, [k, v]) => s + (menu.option_defs[k]?.values[v]?.price ?? 0), base);
}

export function linePrice(menu: Menu, line: CartLine): number {
  return unitPrice(menu, line) * line.quantity;
}

/** 이름에 안 들어간 옵션을 한 줄로: "크게 (라지) · 오트 우유". 기본값은 생략 */
export function optionSummary(menu: Menu, line: Pick<CartLine, 'menu_id' | 'options'>): string {
  const item = findItem(menu, line.menu_id);
  if (!item) return '';
  return Object.entries(item.options)
    .filter(([k, allowed]) => allowed.length > 1 && !menu.option_defs[k]?.values[line.options[k]]?.adj)
    .filter(([k]) => line.options[k] !== undefined && line.options[k] !== menu.option_defs[k]?.default)
    .map(([k]) => menu.option_defs[k]?.values[line.options[k]]?.label ?? line.options[k])
    .join(' · ');
}

export function cartTotal(menu: Menu, cart: CartLine[]): number {
  return cart.reduce((s, l) => s + linePrice(menu, l), 0);
}

export type CartResult = { cart: CartLine[]; error: string | null };

/** 같은 메뉴 + 같은 옵션이면 수량을 합친다. 한도를 넘으면 그대로 두고 오류 */
export function addLine(cart: CartLine[], line: CartLine): CartResult {
  if (line.quantity <= 0) return { cart, error: null };
  const key = lineKey(line);
  const idx = cart.findIndex((l) => lineKey(l) === key);
  const current = idx >= 0 ? cart[idx].quantity : 0;
  if (current + line.quantity > MAX_PER_LINE) return { cart, error: limitLineMsg() };
  if (cartCount(cart) + line.quantity > MAX_TOTAL) return { cart, error: limitTotalMsg() };
  if (idx >= 0) {
    const next = cart.slice();
    next[idx] = { ...cart[idx], quantity: current + line.quantity };
    return { cart: next, error: null };
  }
  return { cart: [...cart, { menu_id: line.menu_id, quantity: line.quantity, options: { ...line.options } }], error: null };
}

/** 줄 수량 바꾸기. 0이 되면 줄을 지운다 */
export function changeLine(cart: CartLine[], key: string, change: { delta: number } | 'remove'): CartResult {
  // 서버 시범·개입은 서버용 줄 이름(serverKey)을 보낸다
  let idx = cart.findIndex((l) => lineKey(l) === key);
  if (idx < 0) idx = cart.findIndex((l) => serverKey(l) === key);
  if (idx < 0) return { cart, error: null };
  if (change === 'remove') return { cart: cart.filter((_, i) => i !== idx), error: null };
  const q = cart[idx].quantity + change.delta;
  if (q <= 0) return { cart: cart.filter((_, i) => i !== idx), error: null };
  if (q > MAX_PER_LINE) return { cart, error: limitLineMsg() };
  if (change.delta > 0 && cartCount(cart) + change.delta > MAX_TOTAL) return { cart, error: limitTotalMsg() };
  const next = cart.slice();
  next[idx] = { ...cart[idx], quantity: q };
  return { cart: next, error: null };
}

const EMOJI: Record<string, string> = {
  americano: '☕', decaf_americano: '☕', cafe_latte: '🥛', vanilla_latte: '🍦',
  green_tea_latte: '🍵', strawberry_latte: '🍓', lemonade: '🍋', chamomile: '🌼',
  choco_cookie: '🍪', croissant: '🥐', cheesecake: '🍰', madeleine: '🧁',
};
const CATEGORY_EMOJI: Record<string, string> = { 커피: '☕', 음료: '🥤', 차: '🍵', 디저트: '🍰' };
const CATEGORY_CLASS: Record<string, string> = { 커피: 'coffee', 음료: 'drink', 차: 'tea', 디저트: 'dessert' };

export function menuEmoji(item: MenuItem): string {
  return EMOJI[item.id] ?? CATEGORY_EMOJI[item.category] ?? '☕';
}
export function categoryClass(category: string): string {
  return CATEGORY_CLASS[category] ?? 'coffee';
}
