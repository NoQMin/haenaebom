// 매장/포장·적립·결제 화면의 힌트. 답이 미션 목표로 정해져 있어 서버(AI)에 묻지 않고 바로 만든다.
// 1단계는 말로만, 2단계부터는 눌러야 할 버튼도 짚는다.
import type { Mission } from '../api/types';
import type { UiState } from './kioskState';
import { L } from './i18n';

export type LocalHint = { text: string; target: string | null };

export const LOCAL_HINT_SCREENS = ['dine', 'points', 'pay'] as const;

export function isLocalHintScreen(screen: UiState['screen']): boolean {
  return (LOCAL_HINT_SCREENS as readonly string[]).includes(screen);
}

function pick(level: number, text: string, target: string | null): LocalHint {
  return { text, target: level >= 2 ? target : null };
}

export function localHint(ui: UiState, mission: Mission, level: number): LocalHint | null {
  const goal = mission.goal;
  if (ui.screen === 'dine') {
    if (goal.dine_option === 'dine_in') return pick(level, L("미션은 매장에서 먹고 가는 거예요. '매장에서 먹어요'를 누르세요.", "The mission says to eat here. Press 'Eat here'."), 'dine:dine_in');
    if (goal.dine_option === 'takeout') return pick(level, L("미션은 포장해 가는 거예요. '포장해 가요'를 누르세요.", "The mission says to take it out. Press 'Take out'."), 'dine:takeout');
    return pick(level, L("이 미션은 매장도 포장도 괜찮아요. 가게에서 드실 거면 '매장에서 먹어요'를 누르세요.", "Either is fine for this mission. If you're eating here, press 'Eat here'."), 'dine:dine_in');
  }
  if (ui.screen === 'points') {
    if (ui.points === 'typing') {
      return pick(level, L("휴대폰 번호 뒤 8자리를 눌러 주세요. 연습이라 아무 번호나 괜찮아요. 다 누르면 '적립하기'를 누르세요.", "Enter the last 8 digits of your phone number. Any number is fine for practice. Then press 'Save points'."), 'points:save');
    }
    if (goal.points === true) return pick(level, L("미션에서 포인트를 적립하라고 했어요. '적립할게요'를 누르세요.", "The mission says to save points. Press 'Yes, save points'."), 'points:yes');
    if (goal.points === false) return pick(level, L("미션에서 포인트는 적립하지 말라고 했어요. '적립 안 할게요'를 누르세요.", "The mission says not to save points. Press 'No, thanks'."), 'points:skip');
    return pick(level, L("적립은 해도 되고 안 해도 돼요. 잘 모르겠으면 '적립 안 할게요'를 누르세요.", "Saving points is optional. If you're not sure, press 'No, thanks'."), 'points:skip');
  }
  if (ui.screen === 'pay') {
    if (ui.payment && (!goal.payment_method || goal.payment_method === ui.payment)) {
      return pick(level, ui.payment === 'card'
        ? L("이제 '카드 꽂기'를 누르면 결제가 끝나요. 실제로 돈이 나가지 않아요.", "Now press 'Insert card' to finish paying. No real money is charged.")
        : L("이제 '바코드 보여 주기'를 누르면 결제가 끝나요. 실제로 돈이 나가지 않아요.", "Now press 'Show barcode' to finish paying. No real money is charged."), 'pay:submit');
    }
    if (goal.payment_method === 'qr') return pick(level, L("미션에서 간편결제로 내라고 했어요. '간편결제'를 누르세요.", "The mission says to pay by mobile. Press 'Mobile pay'."), 'pay:qr');
    if (goal.payment_method === 'card') return pick(level, L("미션에서 카드로 내라고 했어요. '신용·체크카드'를 누르세요.", "The mission says to pay by card. Press 'Credit/Debit card'."), 'pay:card');
    return pick(level, L("결제 방법을 골라야 해요. 카드로 내실 거면 '신용·체크카드'를 누르세요.", "Choose how to pay. To pay by card, press 'Credit/Debit card'."), 'pay:card');
  }
  return null;
}
