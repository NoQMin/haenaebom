import { describe, expect, it } from 'vitest';
import type { CartLine, Menu } from '../api/types';
import menuJson from './fixtures/menu.json';
import {
  addLine, changeLine, displayName, formatPrice, initialOptions, lineKey, LIMIT_LINE_MSG, LIMIT_TOTAL_MSG, linePrice, missingOptions,
  countText, optionSummary, serverKey, unitOf, unitPrice,
} from './cart';
import { dessertsOf, serverLines, serverOptions, withMenuExtras } from './menuExtras';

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

describe('늘어난 옵션 (menuExtras)', () => {
  const full = withMenuExtras(menu);
  it('서버에 없는 옵션을 덧붙이고, 서버로 보낼 때는 뺀다', () => {
    expect(Object.keys(full.items.find((i) => i.id === 'cafe_latte')!.options).sort()).toEqual(['milk', 'shot', 'size', 'syrup', 'temp']);
    expect(full.items.find((i) => i.id === 'chamomile')!.options.honey).toEqual(['none', 'add']);
    expect(serverOptions({ temp: 'ice', size: 'large', shot: 'extra' })).toEqual({ temp: 'ice' });
  });
  it('서버가 이미 가진 옵션은 덮어쓰지 않는다', () => {
    const withSize = { ...menu, option_defs: { ...menu.option_defs, size: { label: '사이즈', values: { s: { label: 'S', adj: '' } } } } };
    const m = withMenuExtras(withSize);
    expect(m.option_defs.size.label).toBe('사이즈');
    expect(serverOptions({ size: 's' })).toEqual({ size: 's' });
    withMenuExtras(menu); // 다른 테스트를 위해 원래대로
  });
  it('추가 금액을 더하고, 기본값이 아닌 옵션만 요약한다', () => {
    const line = { menu_id: 'cafe_latte', quantity: 2, options: { temp: 'ice', size: 'large', shot: 'normal', milk: 'oat', syrup: 'none' } };
    expect(unitPrice(full, line)).toBe(3500 + 500 + 500);
    expect(linePrice(full, line)).toBe(9000);
    expect(optionSummary(full, line)).toBe('크게 (라지) · 오트 우유');
    expect(displayName(full, line)).toBe('차가운 카페라떼');
  });
});

describe('디저트 (menuExtras)', () => {
  const full = withMenuExtras(menu);
  it('디저트 탭과 4가지 디저트를 덧붙인다', () => {
    expect(full.categories.at(-1)).toBe('디저트');
    expect(dessertsOf(full).map((d) => d.id)).toEqual(['choco_cookie', 'croissant', 'cheesecake', 'madeleine']);
  });
  it('단위: 음료는 잔, 디저트는 개, 섞이면 개로 센다', () => {
    expect(unitOf(full, 'americano')).toBe('잔');
    expect(unitOf(full, 'croissant')).toBe('개');
    const drink = { menu_id: 'americano', quantity: 2, options: { temp: 'ice' } };
    const bread = { menu_id: 'croissant', quantity: 1, options: { warm: 'yes' } };
    expect(countText(full, [drink])).toBe('2잔');
    expect(countText(full, [drink, bread])).toBe('3개');
    expect(displayName(full, bread)).toBe('따뜻하게 데운 크루아상');
  });
  it('서버로 보낼 때 서버가 모르는 디저트 줄과 옵션을 뺀다', () => {
    const lines: CartLine[] = [
      { menu_id: 'americano', quantity: 1, options: { temp: 'ice', size: 'large' } },
      { menu_id: 'croissant', quantity: 1, options: { warm: 'yes' } },
    ];
    expect(serverLines(lines)).toEqual([{ menu_id: 'americano', quantity: 1, options: { temp: 'ice' } }]);
  });
});

describe('서버용 줄 이름 (serverKey)', () => {
  const full = withMenuExtras(menu);
  const line = { menu_id: 'americano', quantity: 2, options: { ...initialOptions(full, full.items.find((i) => i.id === 'americano')!), temp: 'ice' } };
  it('서버가 모르는 옵션을 뺀 이름을 만들고, 그 이름으로도 줄을 바꿀 수 있다', () => {
    expect(lineKey(line)).toBe('americano.shot-normal.size-regular.syrup-none.temp-ice');
    expect(serverKey(line)).toBe('americano.temp-ice');
    expect(changeLine([line], 'americano.temp-ice', { delta: -1 }).cart[0].quantity).toBe(1);
    expect(changeLine([line], lineKey(line), 'remove').cart).toEqual([]);
  });
  it('서버용 이름이 같은 두 줄(크기만 다름)도 긴 이름으로는 정확히 그 줄만 바꾼다', () => {
    const large = { ...line, quantity: 1, options: { ...line.options, size: 'large' } };
    expect(serverKey(large)).toBe(serverKey(line));
    const r = changeLine([line, large], lineKey(large), { delta: 1 }).cart;
    expect(r.map((l) => l.quantity)).toEqual([2, 2]);
    expect(changeLine([line, large], lineKey(large), 'remove').cart).toEqual([line]);
  });
});
