import { describe, expect, it } from 'vitest';
import type { Menu } from '../api/types';
import menuJson from './fixtures/menu.json';
import { A, initialUi, missionStartUi, reduceUi, type UiAction, type UiState } from './kioskState';

const menu = menuJson as Menu;
const run = (s: UiState, ...acts: UiAction[]) => acts.reduce((st, a) => reduceUi(menu, st, a), s);

describe('reduceUi', () => {
  it('필수 옵션 없이 담기 → 시트 오류', () => {
    const s = run(missionStartUi(), A.openSheet('americano'), A.addSheet());
    expect(s.sheet?.error).toBe('온도를 먼저 골라 주세요.');
    expect(s.cart).toEqual([]);
    const s2 = run(s, A.sheetOption('temp', 'ice'));
    expect(s2.sheet?.error).toBeNull();
  });
  it('담기 성공 → 시트 닫힘 + 알림', () => {
    const s = run(missionStartUi(), A.openSheet('americano'), A.sheetOption('temp', 'ice'), A.sheetQty(1), A.addSheet());
    expect(s.sheet).toBeNull();
    expect(s.cart).toEqual([{ menu_id: 'americano', quantity: 2, options: { temp: 'ice' } }]);
    expect(s.notice?.text).toBe('차가운 아메리카노 2잔 담았어요.');
  });
  it('openSheet는 카테고리를 맞추고 장바구니를 접는다', () => {
    const s = run({ ...missionStartUi(), cartOpen: true }, A.openSheet('chamomile'));
    expect(s.category).toBe('차');
    expect(s.cartOpen).toBe(false);
    expect(s.sheet).toEqual({ menu_id: 'chamomile', options: { temp: 'hot' }, qty: 1, error: null });
  });
  it('메뉴에 없는 옵션 값은 무시', () => {
    const s = run(missionStartUi(), A.openSheet('strawberry_latte'));
    expect(run(s, A.sheetOption('temp', 'hot'))).toBe(s);
  });
  it('수량은 1~20', () => {
    let s = run(missionStartUi(), A.openSheet('americano'), A.sheetQty(-1));
    expect(s.sheet?.qty).toBe(1);
    for (let i = 0; i < 30; i++) s = run(s, A.sheetQty(1));
    expect(s.sheet?.qty).toBe(20);
  });
  it('go는 시트와 장바구니를 닫는다', () => {
    const s = run(missionStartUi(), A.openSheet('americano'), A.go('confirm'));
    expect(s).toMatchObject({ screen: 'confirm', sheet: null, cartOpen: false });
  });
  it('장바구니가 비면 접힌다', () => {
    const s = run(missionStartUi(), A.openSheet('americano'), A.sheetOption('temp', 'ice'), A.addSheet(), A.cartOpen(true));
    expect(s.cartOpen).toBe(true);
    const s2 = run(s, A.cartLine('americano.temp-ice', { delta: -1 }));
    expect(s2.cart).toEqual([]);
    expect(s2.cartOpen).toBe(false);
  });
  it('replace', () => {
    expect(run(missionStartUi(), A.replace(initialUi))).toBe(initialUi);
  });
});
