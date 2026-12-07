import { cartTotal, displayName, formatPrice, lineKey, linePrice } from '../lib/cart';
import { A } from '../lib/kioskState';
import { useKiosk } from './store';

export function ConfirmScreen() {
  const { menu, view, act, submit, submitting } = useKiosk();
  if (!menu) return null;
  const dineChoices = [
    { d: 'dine_in' as const, label: '🍽️ 매장에서 먹어요' },
    { d: 'takeout' as const, label: '🛍️ 포장해 가요' },
  ];
  return (
    <section className="screen confirm-screen">
      <h1 className="screen-title">주문 확인</h1>
      <div className="receipt">
        {view.cart.length === 0 ? (
          <p className="receipt-empty">아직 담은 음료가 없어요.</p>
        ) : (
          <ul className="receipt-lines">
            {view.cart.map((l) => (
              <li key={lineKey(l)}>
                <span className="r-name">{displayName(menu, l)}</span>
                <span className="r-qty">{l.quantity}잔</span>
                <span className="r-price">{formatPrice(linePrice(menu, l))}</span>
              </li>
            ))}
          </ul>
        )}
        <div className="receipt-total"><span>합계</span><strong>{formatPrice(cartTotal(menu, view.cart))}</strong></div>
      </div>

      <h2 className="confirm-q">어디에서 드시나요?</h2>
      <div className="dine-choices" role="radiogroup" aria-label="매장 또는 포장">
        {dineChoices.map(({ d, label }) => {
          const t = `confirm:dine:${d}`;
          const on = view.dine === d;
          return (
            <button key={d} type="button" role="radio" aria-checked={on} data-demo={t}
              className={`dine-btn ${on ? 'on' : ''}`} onClick={() => act(t, A.setDine(d))}>
              {label}{on && <span className="dine-check"> ✔ 선택됨</span>}
            </button>
          );
        })}
      </div>

      <div className="confirm-actions">
        <button type="button" className="btn btn-lg" onClick={() => act(null, A.go('menu'))}>← 메뉴로</button>
        <button type="button" className="btn btn-accent btn-xl btn-submit" data-demo="confirm:submit"
          disabled={submitting} onClick={() => submit()}>
          {submitting ? '확인하는 중…' : '주문 완료'}
        </button>
      </div>
    </section>
  );
}
