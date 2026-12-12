import { cartTotal, countText, displayName, findItem, formatPrice, lineKey, linePrice, optionSummary } from '../lib/cart';
import { A } from '../lib/kioskState';
import { LineQty, MenuThumb } from './MenuScreen';
import { DineChip, OrderSteps } from './OrderScreens';
import { Icon } from './Icon';
import { useKiosk } from './store';
import { L } from '../lib/i18n';

export function ConfirmScreen() {
  const { menu, view, act } = useKiosk();
  if (!menu) return null;
  return (
    <section className="screen order-screen confirm-screen">
      <OrderSteps at="confirm" />
      <div className="order-head">
        <h1 className="screen-title">{L('주문 내역을 확인해 주세요', 'Please check your order')}</h1>
        <DineChip />
      </div>

      {view.cart.length === 0 ? (
        <p className="panel receipt-empty">{L('아직 담은 메뉴가 없어요.', 'Nothing in your order yet.')}</p>
      ) : (
        <ul className="panel order-lines">
          {view.cart.map((l) => {
            const item = findItem(menu, l.menu_id);
            const opts = optionSummary(menu, l);
            return (
              <li key={lineKey(l)} className="order-line">
                {item && <MenuThumb item={item} />}
                <div className="ol-info">
                  <span className="ol-name">{displayName(menu, l)}</span>
                  {opts && <span className="ol-opts">{opts}</span>}
                </div>
                <LineQty line={l} className="ol-qty" />
                <span className="ol-price">{formatPrice(linePrice(menu, l))}</span>
              </li>
            );
          })}
        </ul>
      )}

      <div className="total-bar">
        <span>{L('총 ', 'Total ')}{countText(menu, view.cart)}</span>
        <strong>{formatPrice(cartTotal(menu, view.cart))}</strong>
      </div>

      <div className="order-actions">
        <button type="button" className="btn btn-lg" onClick={() => act(null, A.go('menu'))}><Icon name="left" /> {L('더 고르기', 'Add more')}</button>
        <button type="button" className="btn btn-accent btn-xl btn-submit" data-demo="confirm:submit"
          disabled={!view.cart.length} onClick={() => act(null, A.go('points'))}>
          {L('결제하기', 'Pay now')} <Icon name="right" />
        </button>
      </div>
    </section>
  );
}
