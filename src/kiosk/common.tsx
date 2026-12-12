// 도구 막대, 토스트, 오류 패널, 무조작 타이머
import { useEffect, useRef, useState } from 'react';
import { BrandMark, Icon } from './Icon';
import { Mascot } from './Mascot';
import { useKiosk } from './store';
import { L, LANGS } from '../lib/i18n';

export function Toolbar() {
  const { ui, prefs, setPref, goHome, lang, setLang } = useKiosk();
  // 글이 막대 밑으로 지나갈 때만 뒤를 흐리게
  const [scrolled, setScrolled] = useState(false);
  useEffect(() => {
    const on = () => setScrolled(window.scrollY > 4);
    on();
    window.addEventListener('scroll', on, { passive: true });
    return () => window.removeEventListener('scroll', on);
  }, []);
  // 언어는 연습을 시작하기 전(처음·미션 고르기·미션 소개)에만 바꾼다
  const canSwitchLang = ui.screen === 'start' || ui.screen === 'missions' || ui.screen === 'missionIntro';
  return (
    <header className={`toolbar${scrolled ? ' scrolled' : ''}`} role="toolbar" aria-label={L('화면 설정', 'Settings')}>
      <span className="brand" aria-hidden><BrandMark /><span className="brand-name">{L('해내봄', 'Haenaebom')}<small>CAFE</small></span></span>
      <div className="tool-spacer" />
      {canSwitchLang && (
        <div className="lang-switch" role="group" aria-label="언어 · Language">
          {LANGS.map((l) => (
            <button key={l} type="button" className="tool-btn lang-btn" aria-pressed={lang === l} lang={l}
              onClick={() => setLang(l)}>{l === 'ko' ? '한국어' : 'English'}</button>
          ))}
        </div>
      )}
      <button type="button" className="tool-btn" aria-pressed={!prefs.sound} onClick={() => setPref('sound', !prefs.sound)}>
        <Icon name={prefs.sound ? 'sound' : 'mute'} className="tool-ico" />{prefs.sound ? L('소리 켬', 'Sound on') : L('소리 끔', 'Sound off')}
      </button>
      {ui.screen !== 'start' && (
        <button type="button" className="tool-btn" onClick={goHome}>
          <Icon name="home" className="tool-ico" />{L('처음으로', 'Home')}
        </button>
      )}
    </header>
  );
}

export function ToastView() {
  const { toast } = useKiosk();
  const [shown, setShown] = useState<{ id: number; text: string } | null>(null);
  useEffect(() => {
    if (!toast) return;
    setShown(toast);
    const t = setTimeout(() => setShown((s) => (s?.id === toast.id ? null : s)), 2600);
    return () => clearTimeout(t);
  }, [toast]);
  return (
    <div className="toast-wrap" aria-live="polite" role="status">
      {shown && <div key={shown.id} className="toast">{shown.text}</div>}
    </div>
  );
}

export function ErrorPanel({ text, onRetry }: { text: string; onRetry: () => void }) {
  return (
    <div className="error-panel" role="alert">
      <div className="error-icon"><Mascot mood="oops" size="3.4em" /></div>
      <p className="error-text">{text}</p>
      <p className="error-help">{L('잠시 후 다시 눌러 주세요. 계속 안 되면 선생님께 알려 주세요.', 'Please try again in a moment. If it keeps failing, tell your teacher.')}</p>
      <button type="button" className="btn btn-primary btn-lg" onClick={onRetry}><Icon name="retry" /> {L('다시 시도', 'Try again')}</button>
    </div>
  );
}

export function Loading({ text }: { text: string }) {
  return <div className="loading" role="status"><Mascot mood="think" size="2.2em" bob /> {text}</div>;
}

const GRACE_SECONDS = 10;

/** 무조작 타이머: 시범·개입 중에는 세지 않는다 */
export function IdleGuard() {
  const { ui, demoRun, pendingIv, goHome } = useKiosk();
  const [warn, setWarn] = useState<number | null>(null); // 남은 초
  const last = useRef(Date.now());
  const busy = !!demoRun || !!pendingIv;
  const active = ui.screen !== 'start' && !busy;
  const limit = ui.screen === 'menu' || ui.screen === 'confirm' || ui.screen === 'points' || ui.screen === 'pay' ? 120 : 60;

  // 화면이 바뀌거나 시범·개입이 시작·끝날 때 처음부터 다시 센다
  useEffect(() => { last.current = Date.now(); setWarn(null); }, [ui.screen, busy]);

  useEffect(() => {
    const reset = () => { last.current = Date.now(); };
    window.addEventListener('pointerdown', reset, true);
    window.addEventListener('keydown', reset, true);
    return () => {
      window.removeEventListener('pointerdown', reset, true);
      window.removeEventListener('keydown', reset, true);
    };
  }, []);

  useEffect(() => {
    if (!active) return;
    const t = setInterval(() => {
      const idle = (Date.now() - last.current) / 1000;
      if (idle < limit) { setWarn(null); return; }
      const remain = Math.ceil(limit + GRACE_SECONDS - idle);
      if (remain <= 0) { setWarn(null); goHome(); return; }
      setWarn(remain);
    }, 500);
    return () => clearInterval(t);
  }, [active, limit, goHome]);

  if (warn === null || !active) return null;
  return (
    <div className="modal-backdrop idle-backdrop" role="dialog" aria-modal="true" aria-labelledby="idle-title">
      <div className="modal-card idle-card">
        <div className="idle-visual"><Mascot mood="think" size="3.2em" /><div className="modal-badge"><span>{warn}</span></div></div>
        <h2 id="idle-title" className="modal-title">{L('계속 연습하시겠어요?', 'Still practicing?')}</h2>
        <p className="modal-text">{L(`${warn}초 뒤에 처음 화면으로 돌아가요.`, `Going back to the start in ${warn} sec.`)}</p>
        <button type="button" className="btn btn-primary btn-xl" autoFocus
          onClick={() => { last.current = Date.now(); setWarn(null); }}>
          {L('네, 계속할게요', 'Yes, keep going')}
        </button>
      </div>
    </div>
  );
}
