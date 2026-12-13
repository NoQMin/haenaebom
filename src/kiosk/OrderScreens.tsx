// 주문 시작(매장/포장), 포인트 적립, 결제 화면과 공통 조각. 실제로 결제되지 않는다.
import { useEffect, useRef, useState } from 'react';
import type { PaymentMethod } from '../api/types';
import { cartTotal, countText, formatPrice } from '../lib/cart';
import { A } from '../lib/kioskState';
import { Icon, type IconName } from './Icon';
import { useKiosk } from './store';
import { L } from '../lib/i18n';
import { inUnity, onUnityMessage, postToUnity } from '../lib/unityBridge';

// 버튼 글자는 서버 안내 문장(i18n.py)의 버튼 이름과 같아야 한다
const dineChoices = (): { d: 'dine_in' | 'takeout'; ico: IconName; label: string; sub: string }[] => [
  { d: 'dine_in', ico: 'cup', label: L('매장에서 먹어요', 'Eat here'), sub: L('머그컵에 담아 드려요', 'Served in a mug') },
  { d: 'takeout', ico: 'bag', label: L('포장해 가요', 'Take out'), sub: L('일회용 컵에 담아 드려요', 'Served in a to-go cup') },
];

const STEP_IDS = ['dine', 'menu', 'confirm', 'points', 'pay'] as const;
const stepLabel = (id: (typeof STEP_IDS)[number]) => ({
  dine: L('매장/포장', 'Here/To go'),
  menu: L('메뉴 고르기', 'Menu'),
  confirm: L('주문 확인', 'Check'),
  points: L('적립', 'Points'),
  pay: L('결제', 'Pay'),
})[id];

/** 지금 몇 번째 단계인지 위에 보여 준다 */
export function OrderSteps({ at }: { at: (typeof STEP_IDS)[number] }) {
  const STEPS = STEP_IDS.map((id) => ({ id, label: stepLabel(id) }));
  const cur = STEPS.findIndex((s) => s.id === at);
  return (
    <ol className="order-steps" aria-label={L(`주문 단계 ${STEPS.length}단계 중 ${cur + 1}단계`, `Order step ${cur + 1} of ${STEPS.length}`)}>
      {STEPS.map((s, i) => (
        <li key={s.id} className={i < cur ? 'done' : i === cur ? 'now' : ''} aria-current={i === cur ? 'step' : undefined}>
          <b>{i < cur ? <Icon name="check" /> : i + 1}</b><span>{s.label}</span>
        </li>
      ))}
    </ol>
  );
}

/** 주문 확인에서 매장/포장을 보여 주고, 누르면 반대로 바꾼다 (처음에 잘못 골랐을 때) */
export function DineChip() {
  const { view, act } = useKiosk();
  const d = dineChoices().find((x) => x.d === view.dine);
  if (!d) return null;
  const other = d.d === 'dine_in' ? 'takeout' : 'dine_in';
  return (
    <button type="button" className="dine-chip" data-demo={`dine:${other}`} onClick={() => act(`dine:${other}`, A.setDine(other))}>
      <Icon name={d.ico} /> {d.d === 'dine_in' ? L('매장', 'Eat here') : L('포장', 'Take out')} <span className="dine-chip-change">{L('바꾸기', 'Change')}</span>
    </button>
  );
}

function TotalBar() {
  const { menu, view } = useKiosk();
  if (!menu) return null;
  return (
    <div className="total-bar">
      <span>{L(`총 ${countText(menu, view.cart)} · 결제할 금액`, `Total ${countText(menu, view.cart)} · Amount due`)}</span>
      <strong>{formatPrice(cartTotal(menu, view.cart))}</strong>
    </div>
  );
}

export function DineScreen() {
  const { act } = useKiosk();
  return (
    <section className="screen order-screen dine-screen">
      <OrderSteps at="dine" />
      <h1 className="screen-title big-q">{L('어디에서 드시나요?', 'Where will you eat?')}</h1>
      <div className="choice-grid">
        {dineChoices().map(({ d, ico, label, sub }) => (
          <button key={d} type="button" className="big-choice" data-demo={`dine:${d}`}
            onClick={() => act(`dine:${d}`, A.setDine(d), A.go('menu'))}>
            <span className={`bc-ico bc-${d}`}><Icon name={ico} /></span>
            <span className="bc-label">{label}</span>
            <span className="bc-sub">{sub}</span>
          </button>
        ))}
      </div>
    </section>
  );
}

// 키 이름(data-demo)은 그대로 두고 화면 글자만 바꾼다
const KEYS = ['1', '2', '3', '4', '5', '6', '7', '8', '9', '지움', '0', '전체 지움'];
const keyLabel = (k: string) => (k === '지움' ? L('지움', 'Delete') : k === '전체 지움' ? L('전체 지움', 'Clear') : k);

/** 포인트 적립 연습. 번호는 이 화면 안에만 두고 어디에도 보내거나 저장하지 않는다 */
export function PointsScreen() {
  const { view, act, showToast } = useKiosk();
  const [digits, setDigits] = useState(''); // 010 뒤 8자리
  const press = (k: string) => setDigits((d) => (k === '지움' ? d.slice(0, -1) : k === '전체 지움' ? '' : (d + k).slice(0, 8)));

  if (view.points !== 'typing') {
    return (
      <section className="screen order-screen">
        <OrderSteps at="points" />
          <h1 className="screen-title big-q">{L('포인트를 적립하시겠어요?', 'Would you like to save points?')}</h1>
        <p className="screen-sub center">{L('휴대폰 번호로 적립해요. 적립하지 않아도 주문할 수 있어요.', 'Points are saved with your phone number. You can order without them.')}</p>
        <div className="choice-grid">
          <button type="button" className="big-choice" data-demo="points:yes" onClick={() => act('points:yes', A.setPoints('typing'))}>
            <span className="bc-ico bc-star"><Icon name="star" /></span>
            <span className="bc-label">{L('적립할게요', 'Yes, save points')}</span>
            <span className="bc-sub">{L('휴대폰 번호를 눌러요', 'Enter your phone number')}</span>
          </button>
          <button type="button" className="big-choice" data-demo="points:skip"
            onClick={() => act('points:skip', A.setPoints('skipped'), A.go('pay'))}>
            <span className="bc-ico bc-skip"><Icon name="skipArrow" /></span>
            <span className="bc-label">{L('적립 안 할게요', 'No, thanks')}</span>
            <span className="bc-sub">{L('바로 결제로 넘어가요', 'Go straight to payment')}</span>
          </button>
        </div>
        <div className="order-actions single">
          <button type="button" className="btn btn-lg" onClick={() => act(null, A.go('confirm'))}><Icon name="left" /> {L('이전', 'Back')}</button>
        </div>
      </section>
    );
  }
  return (
    <section className="screen order-screen">
      <OrderSteps at="points" />
      <h1 className="screen-title big-q">{L('휴대폰 번호를 눌러 주세요', 'Enter your phone number')}</h1>
      <p className="screen-sub center">{L('아무 번호나 눌러도 돼요. 저장되지 않아요.', "Any number is fine. It isn't saved.")}</p>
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
            onClick={() => press(k)}>{keyLabel(k)}</button>
        ))}
      </div>
      <div className="order-actions">
        <button type="button" className="btn btn-lg" onClick={() => { setDigits(''); act(null, A.setPoints(null)); }}><Icon name="left" /> {L('이전', 'Back')}</button>
        <button type="button" className="btn btn-accent btn-xl btn-submit" data-demo="points:save" disabled={digits.length < 8}
          onClick={() => { setDigits(''); showToast(L('포인트를 적립했어요. (연습)', 'Points saved. (practice)')); act('points:save', A.setPoints('saved'), A.go('pay')); }}>
          {digits.length < 8 ? L(`${8 - digits.length}자리 더 눌러 주세요`, `${8 - digits.length} more digit${8 - digits.length === 1 ? '' : 's'}`) : L('적립하기', 'Save points')}
        </button>
      </div>
    </section>
  );
}

const payMethods = (): { id: PaymentMethod; ico: IconName; label: string; how: string; act: string; wait: string }[] => [
  { id: 'card', ico: 'card', label: L('신용·체크카드', 'Credit/Debit card'), how: L('카드를 아래 투입구에 끝까지 꽂아 주세요.', 'Insert your card all the way into the slot below.'), act: L('카드 꽂기', 'Insert card'),
    wait: L('아래 카드 결제기를 눌러 카드를 꽂아 주세요.', 'Tap the card reader below to insert your card.') },
  { id: 'qr', ico: 'phone', label: L('간편결제', 'Mobile pay'), how: L('휴대폰의 결제 바코드를 아래 스캐너에 보여 주세요.', 'Show the payment barcode on your phone to the scanner below.'), act: L('바코드 보여 주기', 'Show barcode'),
    wait: L('아래 바코드 스캐너를 눌러 바코드를 보여 주세요.', 'Tap the barcode scanner below to show your barcode.') },
];

export function PayScreen() {
  const { menu, view, act, submit, submitting } = useKiosk();
  const method = view.payment;
  const stepRef = useRef<HTMLDivElement>(null);
  // Unity 키오스크 안에서는 결제 버튼을 누르면 3D 결제 부품(카드 결제기/스캐너)을 누를 때까지 기다린다.
  const [waiting, setWaiting] = useState<PaymentMethod | null>(null);
  useEffect(() => {
    if (!waiting) return;
    postToUnity('haenaebom:awaitPayment', { method: waiting });
    const stop = onUnityMessage<{ method?: string }>('haenaebom:paymentDone', (p) => {
      if (p.method !== waiting) return;
      setWaiting(null);
      submit();
    });
    return () => stop();
  }, [waiting, submit]);
  // 결제 방법을 바꾸거나 이 화면을 떠나면 기다리기를 그만두고 Unity에도 알린다.
  useEffect(() => { if (waiting && waiting !== method) setWaiting(null); }, [method, waiting]);
  const waitingRef = useRef(waiting);
  waitingRef.current = waiting;
  useEffect(() => () => { if (waitingRef.current) postToUnity('haenaebom:cancelPayment'); }, []);
  const cancelWaiting = () => { if (waiting) { setWaiting(null); postToUnity('haenaebom:cancelPayment'); } };
  // 결제 방법을 고르면 나타나는 결제 버튼이 낮은 화면(유니티 키오스크)에서 아래로 잘리지 않게
  useEffect(() => { if (method) stepRef.current?.scrollIntoView({ block: 'nearest', behavior: 'smooth' }); }, [method]);
  if (!menu) return null;
  const METHODS = payMethods();
  const m = METHODS.find((x) => x.id === method);
  return (
    <section className="screen order-screen pay-screen">
      <OrderSteps at="pay" />
      <TotalBar />
      <h2 className="sub-q">{L('결제 방법을 골라 주세요', 'Choose how to pay')}</h2>
      <div className="choice-grid" role="radiogroup" aria-label={L('결제 방법', 'Payment method')}>
        {METHODS.map(({ id, ico, label }) => (
          <button key={id} type="button" role="radio" aria-checked={method === id} data-demo={`pay:${id}`}
            className={`big-choice compact ${method === id ? 'on' : ''}`} disabled={submitting} onClick={() => { cancelWaiting(); act(`pay:${id}`, A.setPayment(id)); }}>
            <span className="bc-ico"><Icon name={ico} /></span>
            <span className="bc-label">{label}</span>
            {method === id && <span className="bc-check"><Icon name="check" /> {L('선택됨', 'Selected')}</span>}
          </button>
        ))}
      </div>

      {m && (
        <div ref={stepRef} className="panel pay-step" aria-live="polite">
          <p className="pay-how">{submitting ? L('결제하는 중이에요… 잠시만 기다려 주세요.', 'Processing… please wait.') : waiting ? m.wait : m.how}</p>
          <button type="button" className="btn btn-accent btn-xl btn-submit" data-demo="pay:submit"
            disabled={submitting || waiting !== null} onClick={() => (inUnity() ? setWaiting(m.id) : submit())}>
            {submitting ? L('결제 중…', 'Paying…') : <><Icon name={m.ico} /> {m.act}</>}
          </button>
          <p className="pay-note">{L('연습이라 실제로 결제되지 않아요.', "It's practice, so nothing is really charged.")}</p>
        </div>
      )}

      <div className="order-actions single">
        <button type="button" className="btn btn-lg" disabled={submitting} onClick={() => { cancelWaiting(); act(null, A.setPoints(null), A.go('points')); }}><Icon name="left" /> {L('이전', 'Back')}</button>
      </div>
    </section>
  );
}
