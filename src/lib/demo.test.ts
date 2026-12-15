import { describe, expect, it } from 'vitest';
import type { Demo, Menu, Mission } from '../api/types';
import demosJson from './fixtures/demos.json';
import menuJson from './fixtures/menu.json';
import missionsJson from './fixtures/missions.json';
import { applyStep, captionPlaceFor, demoStart, fitDemo, runSteps, stepTiming } from './demo';
import { withMenuExtras } from './menuExtras';
import { A, missionStartUi, reduceUi } from './kioskState';
import { initialOptions } from './cart';

const menu = menuJson as Menu;
const missions = (missionsJson as { missions: Mission[] }).missions;
const demos = demosJson as Record<string, Demo>;
const step = (target: string) => ({ target });

describe('applyStep', () => {
  it('단계마다 상태가 바뀐다', () => {
    let s = missionStartUi();
    s = applyStep(menu, s, step('category:차'));
    expect(s.category).toBe('차');
    s = applyStep(menu, s, step('menu:americano'));
    expect(s.sheet?.menu_id).toBe('americano');
    s = applyStep(menu, s, step('option:temp:ice'));
    s = applyStep(menu, s, step('qty:plus'));
    expect(s.sheet).toMatchObject({ options: { temp: 'ice' }, qty: 2 });
    s = applyStep(menu, s, step('add-to-cart'));
    expect(s.cart).toEqual([{ menu_id: 'americano', quantity: 2, options: { temp: 'ice' } }]);
    s = applyStep(menu, s, step('cart:minus:americano.temp-ice'));
    expect(s.cartOpen).toBe(true);
    expect(s.cart[0].quantity).toBe(1);
    s = applyStep(menu, s, step('cart:plus:americano.temp-ice'));
    expect(s.cart[0].quantity).toBe(2);
    s = applyStep(menu, s, step('cart:checkout'));
    expect(s.screen).toBe('confirm');
    s = applyStep(menu, s, step('confirm:dine:takeout'));
    expect(s.dine).toBe('takeout');
    expect(applyStep(menu, s, step('confirm:submit')).screen).toBe('points');
    s = applyStep(menu, s, step('cart:remove:americano.temp-ice'));
    expect(s).toMatchObject({ screen: 'menu', cart: [], cartOpen: false });
  });
  it('category는 메뉴 화면으로 돌아온다', () => {
    const s = applyStep(menu, { ...missionStartUi(), screen: 'confirm' }, step('category:음료'));
    expect(s).toMatchObject({ screen: 'menu', category: '음료' });
  });
});

describe('모든 미션의 시범 → 정답 장바구니', () => {
  it('미션이 15개', () => expect(missions).toHaveLength(15));
  for (const m of missions) {
    it(`${m.id} ${m.title}`, () => {
      const demo = demos[m.id];
      expect(demo, `${m.id} 시범`).toBeTruthy();
      const s = runSteps(menu, missionStartUi(), demo.steps);
      expect(s.dine).toBe(m.goal.dine_option);
      expect(s.cart).toHaveLength(m.goal.items.length);
      for (const g of m.goal.items) {
        // 정답 옵션 + 자동으로 채운 옵션(단일값·기본값)
        const item = menu.items.find((i) => i.id === g.menu_id)!;
        const expected = { ...initialOptions(menu, item), ...g.options };
        const line = s.cart.find((l) => l.menu_id === g.menu_id && JSON.stringify(Object.entries(l.options).sort()) === JSON.stringify(Object.entries(expected).sort()));
        expect(line, `${m.id} ${g.name}`).toBeTruthy();
        expect(line!.quantity).toBe(g.quantity);
      }
      // 마지막 단계는 주문 완료, 손가락만
      expect(demo.steps.at(-1)?.target).toBe('confirm:submit');
    });
  }
});

describe('stepTiming', () => {
  it('보통 / 중요 / 느리게', () => {
    const say = '가'.repeat(10);
    expect(stepTiming({ say }, 0, null, false)).toEqual({ moveMs: 800, dwellMs: 1800, waitForNext: false, important: false });
    expect(stepTiming({ say }, 1, 1, false)).toEqual({ moveMs: 960, dwellMs: 2700, waitForNext: false, important: true });
    expect(stepTiming({ say: '가'.repeat(40) }, 0, null, true)).toEqual({ moveMs: 1200, dwellMs: 6600, waitForNext: true, important: false });
  });
});

describe('captionPlaceFor', () => {
  const H = 1000;
  const topBar = { top: 0, bottom: 80, height: 80 };
  const bottomBar = { top: 920, bottom: 1000, height: 80 };
  it('아래 대상 → 위', () => {
    expect(captionPlaceFor({ y: 850, h: 80 }, H, topBar)).toEqual({ atTop: true, offset: 80 });
  });
  it('위 대상 → 아래', () => {
    expect(captionPlaceFor({ y: 120, h: 80 }, H, topBar)).toEqual({ atTop: false, offset: 0 });
  });
  it('낮은 화면 모드: 도구 막대가 아래', () => {
    expect(captionPlaceFor({ y: 120, h: 80 }, H, bottomBar)).toEqual({ atTop: false, offset: 80 });
    expect(captionPlaceFor({ y: 800, h: 80 }, H, bottomBar)).toEqual({ atTop: true, offset: 0 });
  });
  it('큰 대상: 남는 공간이 넓은 쪽', () => {
    expect(captionPlaceFor({ y: 100, h: 700 }, H, topBar)).toEqual({ atTop: false, offset: 0 });
    expect(captionPlaceFor({ y: 300, h: 650 }, H, topBar).atTop).toBe(true);
  });
  it('대상 없음 → 아래', () => {
    expect(captionPlaceFor(null, H, null)).toEqual({ atTop: false, offset: 0 });
  });
});

it('reduceUi 사용 확인', () => {
  expect(reduceUi(menu, missionStartUi(), A.go('confirm')).screen).toBe('confirm');
});

it('새 대본: dine:* 는 매장/포장 화면에서 고르고, 다음 단계에서 메뉴로 간다', () => {
  let s = applyStep(menu, missionStartUi(), step('dine:takeout'));
  expect(s).toMatchObject({ screen: 'dine', dine: 'takeout' });
  s = applyStep(menu, s, step('category:커피'));
  expect(s.screen).toBe('menu');
});

it('새 대본: 주문 확인 → 적립 → 결제 단계', () => {
  let s = applyStep(menu, { ...missionStartUi(), screen: 'confirm' }, step('confirm:submit'));
  expect(s.screen).toBe('points');
  s = applyStep(menu, s, step('points:yes'));
  expect(s).toMatchObject({ screen: 'points', points: 'typing' });
  s = applyStep(menu, s, step('points:save'));
  expect(s).toMatchObject({ screen: 'pay', points: 'saved' });
  s = applyStep(menu, s, step('pay:qr'));
  expect(s).toMatchObject({ screen: 'pay', payment: 'qr' });
  expect(applyStep(menu, s, step('pay:submit'))).toBe(s);
  expect(applyStep(menu, { ...missionStartUi(), screen: 'confirm' }, step('points:skip'))).toMatchObject({ screen: 'pay', points: 'skipped' });
});

it('대본이 dine:* 로 시작하면 매장/포장 화면에서 시작한다', () => {
  expect(demoStart(missionStartUi(), [step('dine:takeout'), step('category:커피')]).screen).toBe('dine');
  const s = missionStartUi();
  expect(demoStart(s, [step('category:커피')])).toBe(s);
});

it('fitDemo: 장바구니 열기는 빼고, 디저트 권유 창에서 아니요를 누른다', () => {
  const full = withMenuExtras(menu);
  const d = fitDemo(full, missionStartUi(), { focus_step: 5, steps: demos.m1.steps });
  const targets = d.steps.map((x) => x.target);
  expect(targets).not.toContain('cart:open');
  expect(targets.slice(targets.indexOf('cart:checkout'), targets.indexOf('cart:checkout') + 2)).toEqual(['cart:checkout', 'upsell:no']);
  expect(d.steps[d.focus_step!].target).toBe('cart:checkout'); // 원래 5번(주문하기)을 그대로 가리킨다
  const s = runSteps(full, missionStartUi(), d.steps);
  expect(s).toMatchObject({ screen: 'points', upsell: false });
  // 디저트를 이미 담았으면 권유 창이 없다
  const withCake = { ...missionStartUi(), cart: [{ menu_id: 'cheesecake', quantity: 1, options: {} }] };
  expect(fitDemo(full, withCake, { focus_step: null, steps: [step('cart:checkout')] as never }).steps).toHaveLength(1);
});
