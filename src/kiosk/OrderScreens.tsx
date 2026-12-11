// 주문 시작(매장/포장), 포인트 적립, 결제 화면과 공통 조각. 실제로 결제되지 않는다.
import { useState } from 'react';
import type { PaymentMethod } from '../api/types';
import { cartTotal, countText, formatPrice } from '../lib/cart';
import { A } from '../lib/kioskState';
import { useKiosk } from './store';

const DINE = [
  { d: 'dine_in' as const, ico: '🍽️', label: '매장에서 먹어요', sub: '머그컵에 담아 드려요' },
  { d: 'takeout' as const, ico: '🛍️', label: '포장해 가요', sub: '일회용 컵에 담아 드려요' },
];

const STEPS = [
  { id: 'dine', label: '매장/포장' },
  { id: 'menu', label: '메뉴 고르기' },
  { id: 'confirm', label: '주문 확인' },
  { id: 'points', label: '적립' },
  { id: 'pay', label: '결제' },
] as const;

/** 지금 몇 번째 단계인지 위에 보여 준다 */
export function OrderSteps({ at }: { at: (typeof STEPS)[number]['id'] }) {
  const cur = STEPS.findIndex((s) => s.id === at);
  return (
    <ol className="order-steps" aria-label={`주문 단계 ${STEPS.length}단계 중 ${cur + 1}단계`}>
      {STEPS.map((s, i) => (
        <li key={s.id} className={i < cur ? 'done' : i === cur ? 'now' : ''} aria-current={i === cur ? 'step' : undefined}>
          <b>{i < cur ? '✔' : i + 1}</b><span>{s.label}</span>
        </li>
      ))}
    </ol>
  );
}

/** 주문 확인에서 매장/포장을 보여 주고, 누르면 반대로 바꾼다 (처음에 잘못 골랐을 때) */
export function DineChip() {
  const { view, act } = useKiosk();
  const d = DINE.find((x) => x.d === view.dine);
  if (!d) return null;
  const other = d.d === 'dine_in' ? 'takeout' : 'dine_in';
  return (
    <button type="button" className="dine-chip" data-demo={`dine:${other}`} onClick={() => act(`dine:${other}`, A.setDine(other))}>
      {d.ico} {d.d === 'dine_in' ? '매장' : '포장'} <span className="dine-chip-change">바꾸기</span>
    </button>
  );
}

/** 매장/포장·적립·결제 화면에서도 미션을 볼 수 있게 */
function MissionNote() {
  const { practice } = useKiosk();
  return practice ? <p className="order-mission"><b>미션</b>{practice.mission.instruction}</p> : null;
}

function TotalBar() {
  const { menu, view } = useKiosk();
  if (!menu) return null;
  return (
    <div className="total-bar">
      <span>총 {countText(menu, view.cart)} · 결제할 금액</span>
      <strong>{formatPrice(cartTotal(menu, view.cart))}</strong>
    </div>
  );
}

export function DineScreen() {
  const { act } = useKiosk();
  return (
    <section className="screen order-screen dine-screen">
      <OrderSteps at="dine" />
      <MissionNote />
      <h1 className="screen-title big-q">어디에서 드시나요?</h1>
      <div className="choice-grid">
        {DINE.map(({ d, ico, label, sub }) => (
          <button key={d} type="button" className="big-choice" data-demo={`dine:${d}`}
            onClick={() => act(`dine:${d}`, A.setDine(d), A.go('menu'))}>
            <span className="bc-ico" aria-hidden>{ico}</span>
            <span className="bc-label">{label}</span>
            <span className="bc-sub">{sub}</span>
          </button>
        ))}
      </div>
    </section>
  );
}

const KEYS = ['1', '2', '3', '4', '5', '6', '7', '8', '9', '지움', '0', '전체 지움'];

/** 포인트 적립 연습. 번호는 이 화면 안에만 두고 어디에도 보내거나 저장하지 않는다 */
export function PointsScreen() {
  const { view, act, showToast } = useKiosk();
  const [digits, setDigits] = useState(''); // 010 뒤 8자리
  const press = (k: string) => setDigits((d) => (k === '지움' ? d.slice(0, -1) : k === '전체 지움' ? '' : (d + k).slice(0, 8)));

  if (view.points !== 'typing') {
    return (
      <section className="screen order-screen">
        <OrderSteps at="points" />
        <MissionNote />
        <h1 className="screen-title big-q">포인트를 적립하시겠어요?</h1>
        <p className="screen-sub center">휴대폰 번호로 적립해요. 적립하지 않아도 주문할 수 있어요.</p>
        <div className="choice-grid">
          <button type="button" className="big-choice" data-demo="points:yes" onClick={() => act(null, A.setPoints('typing'))}>
            <span className="bc-ico" aria-hidden>⭐</span>
            <span className="bc-label">적립할게요</span>
            <span className="bc-sub">휴대폰 번호를 눌러요</span>
          </button>
          <button type="button" className="big-choice" data-demo="points:skip"
            onClick={() => act(null, A.setPoints('skipped'), A.go('pay'))}>
            <span className="bc-ico" aria-hidden>➡️</span>
            <span className="bc-label">적립 안 할게요</span>
            <span className="bc-sub">바로 결제로 넘어가요</span>
          </button>
        </div>
        <div className="order-actions single">
          <button type="button" className="btn btn-lg" onClick={() => act(null, A.go('confirm'))}>← 주문 확인으로</button>
        </div>
      </section>
    );
  }
  return (
    <section className="screen order-screen">
      <OrderSteps at="points" />
      <MissionNote />
      <h1 className="screen-title big-q">휴대폰 번호를 눌러 주세요</h1>
      <p className="screen-sub center">연습이라 아무 번호나 눌러도 돼요. 번호는 저장되지 않아요.</p>
      <div className="phone-display" aria-live="polite" aria-label={`010 ${digits}`}>
        <span className="pd-fixed">010</span>
        <span className="pd-dash">-</span>
        <span>{digits.slice(0, 4).padEnd(4, '·')}</span>
        <span className="pd-dash">-</span>
        <span>{digits.slice(4).padEnd(4, '·')}</span>
      </div>
      <div className="keypad">
        {KEYS.map((k) => (
          <button key={k} type="button" className={`key ${k.length > 1 ? 'key-fn' : ''}`} data-demo={`points:key:${k}`}
            onClick={() => press(k)}>{k}</button>
        ))}
      </div>
      <div className="order-actions">
        <button type="button" className="btn btn-lg" onClick={() => { setDigits(''); act(null, A.setPoints(null)); }}>← 이전</button>
        <button type="button" className="btn btn-accent btn-xl btn-submit" data-demo="points:save" disabled={digits.length < 8}
          onClick={() => { setDigits(''); showToast('포인트를 적립했어요. (연습)'); act(null, A.setPoints('saved'), A.go('pay')); }}>
          {digits.length < 8 ? `${8 - digits.length}자리 더 눌러 주세요` : '적립하기'}
        </button>
      </div>
    </section>
  );
}

const METHODS: { id: PaymentMethod; ico: string; label: string; how: string; act: string }[] = [
  { id: 'card', ico: '💳', label: '신용·체크카드', how: '카드를 아래 투입구에 끝까지 꽂아 주세요.', act: '카드 꽂기' },
  { id: 'qr', ico: '📱', label: '간편결제', how: '휴대폰의 결제 바코드를 아래 스캐너에 보여 주세요.', act: '바코드 보여 주기' },
];

export function PayScreen() {
  const { menu, view, act, submit, submitting } = useKiosk();
  if (!menu) return null;
  const method = view.payment;
  const m = METHODS.find((x) => x.id === method);
  return (
    <section className="screen order-screen pay-screen">
      <OrderSteps at="pay" />
      <MissionNote />
      <TotalBar />
      <h2 className="sub-q">결제 방법을 골라 주세요</h2>
      <div className="choice-grid" role="radiogroup" aria-label="결제 방법">
        {METHODS.map(({ id, ico, label }) => (
          <button key={id} type="button" role="radio" aria-checked={method === id} data-demo={`pay:${id}`}
            className={`big-choice compact ${method === id ? 'on' : ''}`} disabled={submitting} onClick={() => act(null, A.setPayment(id))}>
            <span className="bc-ico" aria-hidden>{ico}</span>
            <span className="bc-label">{label}</span>
            {method === id && <span className="bc-check">✔ 선택됨</span>}
          </button>
        ))}
      </div>

      {m && (
        <div className="panel pay-step" aria-live="polite">
          <p className="pay-how">{submitting ? '결제하는 중이에요… 잠시만 기다려 주세요.' : m.how}</p>
          <button type="button" className="btn btn-accent btn-xl btn-submit" data-demo="pay:submit"
            disabled={submitting} onClick={() => submit()}>
            {submitting ? '결제 중…' : `${m.ico} ${m.act}`}
          </button>
          <p className="pay-note">연습이라 실제로 결제되지 않아요.</p>
        </div>
      )}

      <div className="order-actions single">
        <button type="button" className="btn btn-lg" disabled={submitting} onClick={() => act(null, A.setPoints(null), A.go('points'))}>← 이전</button>
      </div>
    </section>
  );
}
