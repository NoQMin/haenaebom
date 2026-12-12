import { BrandMark, Icon } from './Icon';
import { useKiosk } from './store';

export function StartScreen() {
  const { goMissions } = useKiosk();
  return (
    <section className="screen start-screen">
      {/* 배경: public/images/background/main.jpg (없으면 기본 배경색) */}
      <div className="start-bg" aria-hidden
        style={{ backgroundImage: `url(${import.meta.env.BASE_URL}images/background/main.jpg)` }} />
      <div className="start-copy">
        <p className="start-kicker"><BrandMark size="1.5em" /> 해내봄 · 키오스크 주문 연습</p>
        <h1 className="start-title">천천히 해도<br /><em>괜찮아요</em></h1>
        <p className="start-sub">진짜 카페 키오스크와 똑같은 화면이에요.<br />실제로 주문·결제되지 않아요.</p>
        <ul className="start-points" aria-label="이런 점이 좋아요">
          <li><Icon name="check" /> 실제 결제 없음</li>
          <li><Icon name="eye" /> 틀리면 시범으로</li>
          <li><Icon name="sound" /> 소리로 안내</li>
        </ul>
      </div>
      <button type="button" className="start-touch" onClick={goMissions} autoFocus>
        <span className="start-touch-text">
          <span className="start-touch-label">연습 시작하기</span>
          <span className="start-touch-help">미션을 하나 고르고, 틀리면 시범을 보며 다시 해 봐요.</span>
        </span>
        <span className="start-touch-arrow"><Icon name="right" /></span>
      </button>
    </section>
  );
}
