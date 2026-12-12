import { afterEach, describe, expect, it } from 'vitest';
import type { Menu, Mission } from '../api/types';
import menuJson from './fixtures/menu.json';
import { countText, formatPrice, limitLineMsg } from './cart';
import { formatWon, getLang, L, onLangChange, qtyText, setLang } from './i18n';
import { initialUi } from './kioskState';
import { localHint } from './localHint';
import { formatElapsed, levelLabel } from './missions';
import { demoTitle, importantPrefix } from './demo';

const menu = menuJson as Menu;
const mission = (goal: Partial<Mission['goal']>): Mission => ({
  id: 'm', level: 2, title: '', instruction: '', goal: { items: [], dine_option: null, ...goal },
});

afterEach(() => setLang('ko'));

describe('화면 언어', () => {
  it('기본은 한국어, 바꾸면 알린다', () => {
    expect(getLang()).toBe('ko');
    const seen: string[] = [];
    const off = onLangChange((l) => seen.push(l));
    setLang('en');
    setLang('en'); // 같은 값은 다시 알리지 않는다
    off();
    expect(seen).toEqual(['en']);
    expect(L('가', 'A')).toBe('A');
  });

  it('세는 말·금액', () => {
    expect(qtyText(2, '잔')).toBe('2잔');
    expect(formatWon(4500)).toBe('4,500원');
    setLang('en');
    expect(qtyText(1, '잔')).toBe('1 cup');
    expect(qtyText(3, '잔')).toBe('3 cups');
    expect(qtyText(2, '개')).toBe('2 pieces');
    expect(formatWon(4500)).toBe('₩4,500');
    expect(formatPrice(3000)).toBe('₩3,000');
    expect(countText(menu, [{ menu_id: 'americano', quantity: 2, options: {} }])).toBe('2 cups');
    expect(limitLineMsg()).toMatch(/^You can add up to/);
  });

  it('영어 힌트의 버튼 이름은 영어 화면 버튼과 같다', () => {
    setLang('en');
    const pay = { ...initialUi, screen: 'pay' as const };
    expect(localHint(pay, mission({ payment_method: 'qr' }), 1)?.text).toContain("'Mobile pay'");
    expect(localHint({ ...pay, payment: 'card' }, mission({}), 1)?.text).toContain("'Insert card'");
    const points = { ...initialUi, screen: 'points' as const };
    expect(localHint(points, mission({ points: false }), 1)?.text).toContain("'No, thanks'");
    expect(localHint({ ...initialUi, screen: 'dine' as const }, mission({ dine_option: 'takeout' }), 1)?.text).toContain("'Take out'");
  });

  it('미션 단계·시간·시범 제목', () => {
    expect(levelLabel(1)).toBe('단계 1 · 처음 해 봐요');
    expect(levelLabel(4)).toBe('단계 4 · 꼼꼼하게');
    expect(formatElapsed(75)).toBe('1분 15초');
    setLang('en');
    expect(levelLabel(3)).toBe('Level 3 · Like the real thing');
    expect(levelLabel(5)).toBe('Level 5 · Put it all together');
    expect(formatElapsed(75)).toBe('1 min 15 sec');
    expect(demoTitle('fix')).toBe('How to fix it');
    expect(importantPrefix()).toBe('This part is important. ');
  });
});
