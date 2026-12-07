import { describe, expect, it } from 'vitest';
import type { Menu } from '../api/types';
import menuJson from './fixtures/menu.json';
import {
  addLine, changeLine, displayName, formatPrice, initialOptions, lineKey, LIMIT_LINE_MSG, LIMIT_TOTAL_MSG, missingOptions,
} from './cart';

const menu = menuJson as Menu;
const item = (id: string) => menu.items.find((i) => i.id === id)!;

describe('lineKey', () => {
  it('옵션 이름순으로 붙인다', () => {
    expect(lineKey({ menu_id: 'vanilla_latte', options: { temp: 'ice', sweetness: 'less' } })).toBe('vanilla_latte.sweetness-less.temp-ice');
    expect(lineKey({ menu_id: 'americano', options: { temp: 'ice' } })).toBe('americano.temp-ice');
  });
  it('옵션이 없으면 menu_id만', () => {
    expect(lineKey({ menu_id: 'x', options: {} })).toBe('x');
  });
});

describe('옵션', () => {
  it('initialOptions: 단일값 + 기본값', () => {
    expect(initialOptions(menu, item('americano'))).toEqual({});
    expect(initialOptions(menu, item('chamomile'))).toEqual({ temp: 'hot' });
    expect(initialOptions(menu, item('strawberry_latte'))).toEqual({ temp: 'ice', sweetness: 'normal' });
    expect(initialOptions(menu, item('vanilla_latte'))).toEqual({ sweetness: 'normal' });
  });
  it('missingOptions', () => {
    expect(missingOptions(item('americano'), {})).toEqual(['temp']);
    expect(missingOptions(item('americano'), { temp: 'ice' })).toEqual([]);
  });
});

describe('displayName', () => {
  it('고를 수 있는 옵션의 adj만 붙인다', () => {
    expect(displayName(menu, { menu_id: 'americano', options: { temp: 'ice' } })).toBe('차가운 아메리카노');
    expect(displayName(menu, { menu_id: 'vanilla_latte', options: { temp: 'ice', sweetness: 'less' } })).toBe('차가운 덜 단 바닐라라떼');
    expect(displayName(menu, { menu_id: 'vanilla_latte', options: { temp: 'hot', sweetness: 'normal' } })).toBe('따뜻한 바닐라라떼');
    expect(displayName(menu, { menu_id: 'strawberry_latte', options: { temp: 'ice', sweetness: 'normal' } })).toBe('딸기라떼');
    expect(displayName(menu, { menu_id: 'lemonade', options: { temp: 'ice', sweetness: 'less' } })).toBe('덜 단 레몬에이드');
  });
  it('formatPrice', () => {
    expect(formatPrice(3000)).toBe('3,000원');
    expect(formatPrice(12500)).toBe('12,500원');
  });
});

describe('addLine / changeLine', () => {
  const ice = { menu_id: 'americano', quantity: 1, options: { temp: 'ice' } };
  it('같은 줄은 합친다', () => {
    const a = addLine([], ice).cart;
    const b = addLine(a, { ...ice, quantity: 2 }).cart;
    expect(b).toEqual([{ ...ice, quantity: 3 }]);
    const c = addLine(b, { ...ice, options: { temp: 'hot' } }).cart;
    expect(c).toHaveLength(2);
  });
  it('같은 음료 20잔 한도', () => {
    const a = addLine([], { ...ice, quantity: 20 }).cart;
    const r = addLine(a, ice);
    expect(r.error).toBe(LIMIT_LINE_MSG);
    expect(r.cart).toBe(a);
    expect(changeLine(a, 'americano.temp-ice', { delta: 1 }).error).toBe(LIMIT_LINE_MSG);
  });
  it('전체 30잔 한도', () => {
    let cart = addLine([], { ...ice, quantity: 20 }).cart;
    cart = addLine(cart, { menu_id: 'cafe_latte', quantity: 10, options: { temp: 'hot' } }).cart;
    const r = addLine(cart, { menu_id: 'lemonade', quantity: 1, options: { temp: 'ice', sweetness: 'normal' } });
    expect(r.error).toBe(LIMIT_TOTAL_MSG);
    expect(changeLine(cart, 'cafe_latte.temp-hot', { delta: 1 }).error).toBe(LIMIT_TOTAL_MSG);
  });
  it('0이 되면 줄을 지운다, remove', () => {
    const a = addLine([], ice).cart;
    expect(changeLine(a, 'americano.temp-ice', { delta: -1 }).cart).toEqual([]);
    expect(changeLine(a, 'americano.temp-ice', 'remove').cart).toEqual([]);
    expect(changeLine(a, 'nope', 'remove').cart).toBe(a);
  });
});
