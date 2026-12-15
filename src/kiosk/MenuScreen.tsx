import { useEffect, useLayoutEffect, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import type { CartLine, MenuItem } from '../api/types';
import {
  cartCount, cartTotal, categoryClass, categoryLabel, countText, displayName, findItem, formatPrice, lineKey, linePrice, menuEmoji, missingMessage, optionSummary, serverKey, unitOf, unitPrice,
} from '../lib/cart';
import { A, SHEET_QTY_MAX, SHEET_QTY_MIN } from '../lib/kioskState';
import { dessertsOf, needsUpsell } from '../lib/menuExtras';
import { Icon } from './Icon';
import { Mascot } from './Mascot';
import { useKiosk } from './store';
import { L, qtyText } from '../lib/i18n';

export function MenuScreen() {
  const { menu, view, act } = useKiosk();
  if (!menu) return null;
  const cat = view.category ?? menu.categories[0];
  const items = menu.items.filter((i) => i.category === cat);

  return (
    <section className="screen menu-screen">
      <p className="step-label"><b>1</b> {L('종류를 고르세요', 'Pick a category')}</p>
      <nav className="category-tabs" role="tablist" aria-label={L('메뉴 종류', 'Menu categories')}>
        {menu.categories.map((c) => {
          const t = `category:${c}`;
          return (
            <button key={c} type="button" role="tab" aria-selected={c === cat} data-demo={t}
              className={`cat-tab ${c === cat ? 'active' : ''}`} onClick={() => act(t, A.category(c))}>
              {categoryLabel(menu, c)}
            </button>
          );
        })}
      </nav>
      <p className="step-label"><b>2</b> {L('메뉴를 누르세요', 'Tap an item')}</p>
      <div className="menu-grid">
        {items.map((item) => {
          const t = `menu:${item.id}`;
          return (
            <button key={item.id} type="button" className="menu-card" data-demo={t} onClick={() => act(t, A.openSheet(item.id))}>
              <MenuThumb item={item} />
              <span className="menu-name">{item.name}</span>
              <span className="menu-price">{formatPrice(item.price)}</span>
              <span className="menu-add" aria-hidden>+</span>
            </button>
          );
        })}
      </div>
      {view.sheet && <OptionSheet />}
      <CartBar />
    </section>
  );
}

/** 메뉴 사진: public/images/menu/<id>.jpg 가 있으면 사진, 없으면 이모지 */
/** 장바구니 줄의 − 수량 + (메뉴 화면 장바구니와 주문 확인에서 같이 쓴다) */
export function LineQty({ line, className = '' }: { line: CartLine; className?: string }) {
  const { menu, act } = useKiosk();
  if (!menu) return null;
  // 버튼 이름은 서버 시범·개입이 짚는 짧은 이름, 실제로 바꿀 줄은 긴 이름(옵션만 다른 줄끼리 짧은 이름이 같을 수 있음)
  const key = serverKey(line);
  const name = displayName(menu, line);
  const u = unitOf(menu, line.menu_id);
  return (
    <div className={`cl-qty ${className}`}>
      <button type="button" className="qty-btn sm" data-demo={`cart:minus:${key}`} aria-label={L(`${name} 1${u} 빼기`, `One less ${name}`)}
        onClick={() => act(`cart:minus:${key}`, A.cartLine(lineKey(line), { delta: -1 }))}>−</button>
      <span className="cl-count">{qtyText(line.quantity, u)}</span>
      <button type="button" className="qty-btn sm" data-demo={`cart:plus:${key}`} aria-label={L(`${name} 1${u} 더하기`, `One more ${name}`)}
        onClick={() => act(`cart:plus:${key}`, A.cartLine(lineKey(line), { delta: 1 }))}>+</button>
    </div>
  );
}

export function MenuThumb({ item, big = false }: { item: MenuItem; big?: boolean }) {
  const [failed, setFailed] = useState(false);
  const cls = `menu-emoji${big ? ' big' : ''} card-${categoryClass(item.category)}`;
  if (failed) return <span className={cls} aria-hidden>{menuEmoji(item)}</span>;
  return (
    <img className={`${cls} menu-photo`} src={`${import.meta.env.BASE_URL}images/menu/${item.id}.jpg`}
      alt="" onError={() => setFailed(true)} />
  );
}

function OptionSheet() {
  const { menu, view, act } = useKiosk();
  const sheet = view.sheet!;
  const item = menu ? findItem(menu, sheet.menu_id) : undefined;
  const closeRef = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') act(null, A.closeSheet()); };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [act]);

  if (!menu || !item) return null;
  const miss = missingMessage(menu, item, sheet.options);
  const unit = unitOf(menu, item.id);
  const one = unitPrice(menu, { menu_id: item.id, options: sheet.options });

  return (
    <div className="sheet-backdrop" onClick={(e) => { if (e.target === e.currentTarget) act(null, A.closeSheet()); }}>
      <div className="sheet" role="dialog" aria-modal="true" aria-labelledby="sheet-title">
        <div className="sheet-body">
        <div className="sheet-head">
          <MenuThumb item={item} big />
          <div>
            <h2 id="sheet-title" className="sheet-title">{item.name}</h2>
            <p className="sheet-price">{formatPrice(item.price)}</p>
            <p className="sheet-desc">{item.description}</p>
            <p className="sheet-info">
              <span className="info-chip">{item.allergens.length ? L(`알레르기: ${item.allergens.join(', ')}`, `Allergens: ${item.allergens.join(', ')}`) : L('알레르기 성분 없음', 'No allergens')}</span>
              <span className={`info-chip ${item.caffeine ? 'caf' : 'decaf'}`}>{item.caffeine ? L('카페인 있음', 'Contains caffeine') : L('카페인 없음', 'Caffeine-free')}</span>
            </p>
          </div>
        </div>

        {Object.entries(item.options).map(([name, allowed]) => {
          const def = menu.option_defs[name];
          if (!def) return null;
          if (allowed.length <= 1) {
            const v = allowed[0];
            return (
              <div key={name} className="opt-group">
                <h3 className="opt-label">{def.label}</h3>
                <p className="opt-only">{L(`${def.values[v]?.label ?? v}만 가능해요`, `${def.values[v]?.label ?? v} only`)}</p>
              </div>
            );
          }
          return (
            <div key={name} className="opt-group" role="radiogroup" aria-label={def.label}>
              <h3 className="opt-label">{def.label}{def.question && <span className="opt-q">{def.question}</span>}</h3>
              <div className={`opt-buttons n${allowed.length}`}>
                {allowed.map((v) => {
                  const t = `option:${name}:${v}`;
                  const on = sheet.options[name] === v;
                  return (
                    <button key={v} type="button" role="radio" aria-checked={on} data-demo={t}
                      className={`opt-btn ${on ? 'on' : ''} opt-${name}-${v}`} onClick={() => act(t, A.sheetOption(name, v))}>
                      <span className="opt-text">{on && <Icon name="check" className="opt-check" />}{def.values[v]?.label ?? v}</span>
                      {!!def.values[v]?.price && <span className="opt-price">+{formatPrice(def.values[v]!.price!)}</span>}
                    </button>
                  );
                })}
              </div>
            </div>
          );
        })}

        </div>

        <div className="sheet-foot">
        {/* 수량은 옵션이 길어도 늘 보이게 담기 버튼 위에 둔다 */}
        <div className="sheet-qty">
          <h3 className="opt-label">{L('수량', 'Quantity')}</h3>
          <div className="qty-row">
            <button type="button" className="qty-btn" data-demo="qty:minus" aria-label={L(`1${unit} 빼기`, 'One less')}
              disabled={sheet.qty <= SHEET_QTY_MIN} onClick={() => act('qty:minus', A.sheetQty(-1))}>−</button>
            <span className="qty-value" aria-live="polite">{qtyText(sheet.qty, unit)}</span>
            <button type="button" className="qty-btn" data-demo="qty:plus" aria-label={L(`1${unit} 더하기`, 'One more')}
              disabled={sheet.qty >= SHEET_QTY_MAX} onClick={() => act('qty:plus', A.sheetQty(1))}>+</button>
          </div>
        </div>
        {/* 아직 안 고른 옵션은 안내로만, 담기를 시도해 생긴 오류만 빨간 경고로 */}
        {sheet.error ? <p className="sheet-error" role="alert">{sheet.error}</p> : miss && <p className="sheet-need">{miss}</p>}
        <div className="sheet-actions">
          <button ref={closeRef} type="button" className="btn btn-lg" onClick={() => act(null, A.closeSheet())}>{L('닫기', 'Close')}</button>
          <button type="button" className="btn btn-primary btn-lg btn-add" data-demo="add-to-cart" disabled={!!miss}
            onClick={() => act('add-to-cart', A.addSheet())}>
            <span className="hide-sm">{L('장바구니에 ', '')}</span>{L('담기', 'Add to cart')} · {formatPrice(one * sheet.qty)}
          </button>
        </div>
        </div>
      </div>
    </div>
  );
}

// styles.css의 휴대폰 배치(@media max-width: 480px)와 같은 기준
const isPhone = () => window.matchMedia('(max-width: 480px)').matches;

/** 실제 키오스크의 "함께 드시겠어요?" 권유. 디저트를 고르면 옵션 창이 열리고, 필요 없으면 '아니요' */
function UpsellPopup({ items, onPick, onNo }: { items: MenuItem[]; onPick: (id: string) => void; onNo: () => void }) {
  // 주문 패널(흰 글씨, 낮은 z-index) 밖, 키오스크 틀 안에 띄운다
  return createPortal(
    <div className="modal-backdrop" role="dialog" aria-modal="true" aria-labelledby="upsell-title">
      <div className="modal-card upsell-card">
        <Mascot mood="cheer" size="3.4em" className="upsell-mascot" />
        <h2 id="upsell-title" className="modal-title">{L('디저트도 함께 드릴까요?', 'Would you like a dessert too?')}</h2>
        <p className="modal-text">{L('필요 없으면 아래 ‘아니요’를 눌러 주세요.', "If not, press ‘No, thanks’ below.")}</p>
        <div className="upsell-items">
          {items.map((it) => (
            <button key={it.id} type="button" className="upsell-item" data-demo={`upsell:${it.id}`} onClick={() => onPick(it.id)}>
              <MenuThumb item={it} />
              <span>{it.name}</span>
              <span className="upsell-price">{formatPrice(it.price)}</span>
            </button>
          ))}
        </div>
        <button type="button" className="btn btn-primary btn-xl" data-demo="upsell:no" autoFocus onClick={onNo}>
          {L('아니요, 괜찮아요', 'No, thanks')}
        </button>
      </div>
    </div>,
    document.querySelector('.kiosk') ?? document.body, // 키오스크 글자 크기를 그대로 받도록
  );
}

function CartBar() {
  const { menu, view, act, showToast } = useKiosk();
  const ref = useRef<HTMLDivElement>(null);
  const desserts = menu ? dessertsOf(menu) : [];
  // 디저트를 아직 안 담았을 때만 권유한다 (권유에서 디저트를 담고 돌아오면 바로 주문 확인으로)
  const shouldUpsell = !!menu && needsUpsell(menu, view.cart);

  // 메뉴 목록이 아래 주문 패널에 가리지 않도록 높이를 CSS 변수로 알린다
  useLayoutEffect(() => {
    const el = ref.current;
    if (!el) return;
    const root = document.documentElement;
    const set = () => root.style.setProperty('--cart-h', `${el.offsetHeight}px`);
    set();
    const ro = new ResizeObserver(set);
    ro.observe(el);
    return () => { ro.disconnect(); root.style.setProperty('--cart-h', '0px'); };
  }, []);

  if (!menu) return null;
  const count = cartCount(view.cart);
  const total = cartTotal(menu, view.cart);
  const first = view.cart[0];
  const rest = first ? count - first.quantity : 0;

  return (
    <div ref={ref} className={`cart-bar ${view.cartOpen ? 'open' : ''}`}>
      {/* 실제 키오스크처럼 담은 목록을 항상 보여 준다. 휴대폰(좁은 화면)에서만 접어 두고 [🛒 n잔]으로 펼친다 */}
      {count === 0 ? (
        <p className="cart-empty"><Mascot mood="happy" size="1.9em" /> {L('아직 담은 메뉴가 없어요. 위에서 메뉴를 눌러 담아 주세요.', 'Your cart is empty. Tap an item above to add it.')}</p>
      ) : (
        <ul className="cart-lines" aria-label={L('담은 메뉴', 'Your cart')}>
          {view.cart.map((line) => {
            const key = serverKey(line); // 서버 시범·개입이 짚는 이름과 같게
            const name = displayName(menu, line);
            const opts = optionSummary(menu, line);
            return (
              <li key={lineKey(line)} className="cart-line">
                <div className="cl-info">
                  <span className="cl-name">{name}</span>
                  {opts && <span className="cl-opts">{opts}</span>}
                  <span className="cl-price">{formatPrice(linePrice(menu, line))}</span>
                </div>
                <LineQty line={line} />
                <button type="button" className="btn btn-danger-ghost cl-remove" data-demo={`cart:remove:${key}`}
                  aria-label={L(`${name} 삭제`, `Remove ${name}`)} onClick={() => act(`cart:remove:${key}`, A.cartLine(lineKey(line), 'remove'))}>{L('삭제', 'Remove')}</button>
              </li>
            );
          })}
        </ul>
      )}
      {/* 휴대폰에서 목록을 접었을 때도 무엇을 담았는지 보이게 */}
      {first && (
        <p className="cart-summary">
          {displayName(menu, first)} {qtyText(first.quantity, unitOf(menu, first.menu_id))}{rest > 0 && L(` 외 ${rest}개`, ` + ${rest} more`)}
        </p>
      )}
      <div className="op-row">
        {/* 번호는 버튼 밖 문장 앞에 둔다: 버튼 안에 두면 "4 주문하기"가 4개처럼 읽힌다 */}
        <div className="op-col">
        <p className="step-label"><b>3</b> <span className="hide-sm">{L('담은 메뉴를 확인하세요', 'Check your cart')}</span><span className="show-sm">{L('담은 메뉴', 'Your cart')}</span></p>
        <button type="button" className="cart-toggle" data-demo="cart:open" disabled={!count} aria-label={L(`담은 메뉴 ${countText(menu, view.cart)}`, `Cart: ${countText(menu, view.cart)}`)}
          aria-expanded={view.cartOpen}
          onClick={() => act('cart:open', A.cartOpen(isPhone() ? !view.cartOpen : true))}>
          <span className="cart-toggle-main"><Icon name="cart" /> {countText(menu, view.cart)}</span>
          <span className="cart-toggle-hint">
            {!count ? L('비어 있어요', 'Empty') : (
              <><span className="hide-sm">{L('담은 메뉴', 'In cart')}</span><span className="show-sm">{view.cartOpen ? L('접기 ▼', 'Hide ▼') : L('목록 보기 ▲', 'Show ▲')}</span></>
            )}
          </span>
        </button>
        </div>
        <div className="op-total"><span>{L('총 금액', 'Total')}</span><strong>{formatPrice(total)}</strong></div>
        <div className="op-col">
        <p className="step-label"><b>4</b> <span className="hide-sm">{L('다 담았으면 누르세요', 'Done? Tap here')}</span><span className="show-sm">{L('다 담았으면', 'When done')}</span></p>
        <button type="button" className="btn btn-accent btn-checkout" data-demo="cart:checkout"
          onClick={() => {
            // 빈 장바구니는 실제 키오스크처럼 넘어가지 않는다 (누른 것은 서버에 그대로 알린다)
            if (!count) { act('cart:checkout'); showToast(L('메뉴를 먼저 담아 주세요.', 'Please add an item first.')); return; }
            if (shouldUpsell) act(null, A.upsell(true)); else act('cart:checkout', A.go('confirm'));
          }}>
          {L('주문하기', 'Order')} <Icon name="right" className="hide-sm" />
        </button>
        </div>
      </div>
      {view.upsell && (
        <UpsellPopup items={desserts.slice(0, 3)}
          onPick={(id) => act(`menu:${id}`, A.openSheet(id))}
          onNo={() => act('cart:checkout', A.go('confirm'))} />
      )}
    </div>
  );
}
