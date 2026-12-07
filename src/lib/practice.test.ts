import { describe, expect, it } from 'vitest';
import type { Menu } from '../api/types';
import menuJson from './fixtures/menu.json';
import { A, missionStartUi, reduceUi } from './kioskState';
import { createSequencer, eventContext, eventScreen, restoreFor } from './practice';

const menu = menuJson as Menu;

describe('eventScreen / eventContext', () => {
  it('화면 판정', () => {
    const s = missionStartUi();
    expect(eventScreen(s)).toBe('menu');
    expect(eventScreen({ ...s, cartOpen: true })).toBe('cart');
    expect(eventScreen(reduceUi(menu, s, A.openSheet('americano')))).toBe('option');
    expect(eventScreen({ ...s, screen: 'confirm' })).toBe('confirm');
  });
  it('맥락', () => {
    expect(eventContext(missionStartUi(), menu)).toEqual({ category: '커피', open_menu_id: null, sheet_options: null, sheet_quantity: null });
    const s = reduceUi(menu, missionStartUi(), A.openSheet('vanilla_latte'));
    expect(eventContext(s, menu)).toEqual({ category: '커피', open_menu_id: 'vanilla_latte', sheet_options: { sweetness: 'normal' }, sheet_quantity: 1 });
  });
});

describe('sequencer', () => {
  it('늦은 응답은 버린다', () => {
    const q = createSequencer();
    const a = q.next();
    const b = q.next();
    expect(q.isLatest(a)).toBe(false);
    expect(q.isLatest(b)).toBe(true);
  });
  it('invalidate 뒤에는 이전 응답 모두 무시', () => {
    const q = createSequencer();
    const a = q.next();
    q.invalidate();
    expect(q.isLatest(a)).toBe(false);
    const b = q.next();
    expect(q.isLatest(b)).toBe(true);
  });
});

describe('restoreFor', () => {
  const base = { ...missionStartUi(), cart: [{ menu_id: 'americano', quantity: 2, options: { temp: 'ice' } }] };
  it('cart:minus → 장바구니 펼침', () => {
    expect(restoreFor({ ...base, screen: 'confirm' }, 'cart:minus:americano.temp-ice')).toMatchObject({ screen: 'menu', cartOpen: true, sheet: null, cart: base.cart });
  });
  it('그 밖 cart:* → 접음', () => {
    expect(restoreFor({ ...base, cartOpen: true }, 'cart:checkout')).toMatchObject({ screen: 'menu', cartOpen: false });
  });
  it('menu/category → 시트 닫음', () => {
    const s = reduceUi(menu, base, A.openSheet('americano'));
    expect(restoreFor(s, 'menu:americano')).toMatchObject({ sheet: null, cartOpen: false, screen: 'menu' });
    expect(restoreFor(s, 'category:차')).toMatchObject({ sheet: null });
  });
  it('confirm:* → 확인 화면', () => {
    expect(restoreFor(base, 'confirm:dine:takeout').screen).toBe('confirm');
  });
  it('option/qty/add-to-cart → 그대로', () => {
    const s = reduceUi(menu, base, A.openSheet('americano'));
    expect(restoreFor(s, 'option:temp:ice')).toBe(s);
    expect(restoreFor(s, 'qty:plus')).toBe(s);
    expect(restoreFor(s, 'add-to-cart')).toBe(s);
    expect(restoreFor(s, null)).toBe(s);
  });
});
