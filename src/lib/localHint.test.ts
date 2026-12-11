import { describe, expect, it } from 'vitest';
import type { Mission } from '../api/types';
import { initialUi } from './kioskState';
import { localHint } from './localHint';

const mission = (goal: Partial<Mission['goal']>): Mission => ({
  id: 'm', level: 2, title: '', instruction: '',
  goal: { items: [], dine_option: null, ...goal },
});

describe('매장/포장·적립·결제 힌트 (localHint)', () => {
  it('1단계는 말로만, 2단계는 미션이 정한 버튼을 짚는다', () => {
    const ui = { ...initialUi, screen: 'dine' as const };
    expect(localHint(ui, mission({ dine_option: 'takeout' }), 1)?.target).toBeNull();
    expect(localHint(ui, mission({ dine_option: 'takeout' }), 2)?.target).toBe('dine:takeout');
  });
  it('적립: 목표대로, 번호 입력 중이면 적립하기', () => {
    const ui = { ...initialUi, screen: 'points' as const };
    expect(localHint(ui, mission({ points: true }), 2)?.target).toBe('points:yes');
    expect(localHint(ui, mission({ points: false }), 2)?.target).toBe('points:skip');
    expect(localHint({ ...ui, points: 'typing' }, mission({ points: true }), 2)?.target).toBe('points:save');
  });
  it('결제: 방법을 잘못 골랐으면 맞는 방법을, 맞게 골랐으면 결제 버튼을 짚는다', () => {
    const ui = { ...initialUi, screen: 'pay' as const };
    expect(localHint(ui, mission({ payment_method: 'qr' }), 2)?.target).toBe('pay:qr');
    expect(localHint({ ...ui, payment: 'card' }, mission({ payment_method: 'qr' }), 2)?.target).toBe('pay:qr');
    expect(localHint({ ...ui, payment: 'qr' }, mission({ payment_method: 'qr' }), 2)?.target).toBe('pay:submit');
    expect(localHint({ ...ui, payment: 'card' }, mission({}), 2)?.target).toBe('pay:submit');
  });
  it('메뉴 화면은 서버 힌트를 쓴다', () => {
    expect(localHint({ ...initialUi, screen: 'menu' }, mission({}), 1)).toBeNull();
  });
});
