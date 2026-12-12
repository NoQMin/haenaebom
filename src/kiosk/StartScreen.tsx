import { Icon } from './Icon';
import { Mascot } from './Mascot';
import { useKiosk } from './store';
import { L } from '../lib/i18n';

export function StartScreen() {
  const { goMissions } = useKiosk();
  return (
    <section className="screen start-screen">
      {/* 배경: public/images/background/main.jpg (없으면 기본 배경색) */}
      <div className="start-bg" aria-hidden
        style={{ backgroundImage: `url(${import.meta.env.BASE_URL}images/background/main.jpg)` }} />
      <div className="start-copy">
        <Mascot mood="wave" size="4.4em" bob className="start-mascot" />
        <p className="start-kicker">{L('키오스크 주문 연습', 'Kiosk ordering practice')}</p>
        <h1 className="start-title">{L('천천히 해도', 'Take your')}<br /><em>{L('괜찮아요', 'time')}</em></h1>
        <p className="start-sub">{L('진짜 카페 키오스크와 똑같은 화면이에요.', 'It looks just like a real café kiosk.')}<br />{L('실제로 주문·결제되지 않아요.', 'Nothing is really ordered or paid.')}</p>
      </div>
      <button type="button" className="start-touch" onClick={goMissions} autoFocus>
        <span className="start-touch-text">
          <span className="start-touch-label">{L('연습 시작하기', 'Start practice')}</span>
          <span className="start-touch-help">{L('미션을 하나 고르고, 틀리면 시범을 보며 다시 해 봐요.', 'Pick a mission. If you make a mistake, watch the demo and try again.')}</span>
        </span>
        <span className="start-touch-arrow"><Icon name="right" /></span>
      </button>
      <ul className="start-points" aria-label={L('이런 점이 좋아요', 'Why it helps')}>
        <li><Icon name="check" /> {L('실제 결제 없음', 'No real payment')}</li>
        <li><Icon name="eye" /> {L('틀리면 시범으로', 'A demo if you slip')}</li>
        <li><Icon name="sound" /> {L('소리로 안내', 'Spoken guidance')}</li>
      </ul>
    </section>
  );
}
