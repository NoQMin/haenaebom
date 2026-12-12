// 도구 막대, 토스트, 오류 패널, 무조작 타이머
import { useEffect, useRef, useState } from 'react';
import { BrandMark, Icon } from './Icon';
import { useKiosk } from './store';

export function Toolbar() {
  const { ui, prefs, setPref, goHome } = useKiosk();
  return (
    <header className="toolbar" role="toolbar" aria-label="화면 설정">
      <span className="brand" aria-hidden><BrandMark /><span className="brand-name">해내봄<small>CAFE</small></span></span>
      <div className="tool-spacer" />
      <button type="button" className="tool-btn" aria-pressed={!prefs.sound} onClick={() => setPref('sound', !prefs.sound)}>
        <Icon name={prefs.sound ? 'sound' : 'mute'} className="tool-ico" />{prefs.sound ? '소리 켬' : '소리 끔'}
      </button>
      {ui.screen !== 'start' && (
        <button type="button" className="tool-btn home" onClick={goHome}>
          <Icon name="home" className="tool-ico" />처음으로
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
      <div className="error-icon"><Icon name="wifiOff" /></div>
      <p className="error-text">{text}</p>
      <p className="error-help">잠시 후 다시 눌러 주세요. 계속 안 되면 선생님께 알려 주세요.</p>
      <button type="button" className="btn btn-primary btn-lg" onClick={onRetry}><Icon name="retry" /> 다시 시도</button>
    </div>
  );
}

export function Loading({ text }: { text: string }) {
  return <div className="loading" role="status"><span className="spinner" aria-hidden /> {text}</div>;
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
        <div className="modal-badge"><span>{warn}</span></div>
        <h2 id="idle-title" className="modal-title">계속 연습하시겠어요?</h2>
        <p className="modal-text">{warn}초 뒤에 처음 화면으로 돌아가요.</p>
        <button type="button" className="btn btn-primary btn-xl" autoFocus
          onClick={() => { last.current = Date.now(); setWarn(null); }}>
          네, 계속할게요
        </button>
      </div>
    </div>
  );
}
