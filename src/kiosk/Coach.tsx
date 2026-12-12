// 개입 창, 힌트 패널, 버튼 강조(펄스), 미션 배너
import { useEffect, useRef, useState } from 'react';
import { listen, sttSupported, type Listener } from '../lib/speech';
import { aiNote, useKiosk } from './store';
import { Icon, type IconName } from './Icon';
import { Mascot, type MascotMood } from './Mascot';
import { cssRect } from '../lib/screenFit';
import { isLocalHintScreen } from '../lib/localHint';
import type { Screen } from '../lib/kioskState';
import { L } from '../lib/i18n';

/** 실수하고 시범이 저절로 시작될 때까지 (초). 실수 알림 포함 5초 안에 시범이 나오게 짧게 둔다 */
export const IV_COUNTDOWN = 3;

/** 위쪽 미션·도움 바를 보여 주는 주문 화면 */
const ORDER_SCREENS: Screen[] = ['dine', 'menu', 'confirm', 'points', 'pay'];

export function findDemoEl(target: string): HTMLElement | null {
  let els: NodeListOf<HTMLElement>;
  try {
    els = document.querySelectorAll<HTMLElement>(`[data-demo="${CSS.escape(target)}"]`);
  } catch {
    return null;
  }
  for (const el of els) {
    if (el.getClientRects().length > 0 && getComputedStyle(el).visibility !== 'hidden') return el;
  }
  return null;
}

export function MissionBanner() {
  const { view, practice, demoRun, pendingIv, hintLoading, previewLoading, requestHint, playPreview, say } = useKiosk();
  if (!practice && !demoRun) return null;
  if (!demoRun && !ORDER_SCREENS.includes(view.screen)) return null;
  if (demoRun && demoRun.kind === 'preview' && !practice) {
    return <div className="mission-banner demo"><span className="mb-tag"><Icon name="eye" /> {L('시범', 'Demo')}</span><span className="mb-text">{L('미리 보기', 'Preview')}</span></div>;
  }
  if (demoRun) {
    return (
      <div className="mission-banner demo">
        <span className="mb-tag"><Icon name="eye" /> {L('시범', 'Demo')}</span>
        <span className="mb-text">{practice?.mission.instruction}</span>
      </div>
    );
  }
  if (!practice) return null;
  return (
    <div className="mission-banner">
      <p className="mb-text"><span className="mb-tag" aria-label={L('미션', 'Mission')}><Icon name="note" /> {L('미션', 'Mission')}</span> {practice.mission.instruction}</p>
      <div className="mb-help">
        <span className={`mb-mode ${practice.assist ? 'assist' : 'solo'}`}>
          {practice.assist ? <><Icon name="together" /> {L('도움', 'Guided')}</> : <><Icon name="solo" /> {L('혼자', 'Solo')}</>}
        </span>
        <button type="button" className="icon-btn" aria-label={L('미션 다시 듣기', 'Hear the mission again')} onClick={() => say(L(`미션입니다. ${practice.mission.instruction}`, `Your mission: ${practice.mission.instruction}`))}><Icon name="sound" /></button>
        <button type="button" className="help-btn hint-btn" disabled={hintLoading || !!pendingIv} onClick={() => requestHint()}>
          <Icon name="bulb" /> {L('힌트', 'Hint')}
        </button>
        <button type="button" className="help-btn" disabled={previewLoading || !!pendingIv} onClick={() => playPreview()}>
          <Icon name="eye" /> {previewLoading ? L('불러오는 중…', 'Loading…') : <>{L('시범', 'Watch')}<span className="hide-sm">{L(' 보기', ' demo')}</span></>}
        </button>
      </div>
    </div>
  );
}

/** 실시간 시범 전 개입 창 */
export function InterventionOverlay() {
  const { pendingIv, demoRun, startFixDemo } = useKiosk();
  const iv = pendingIv?.iv;
  const total = iv ? IV_COUNTDOWN : 0;
  const [left, setLeft] = useState(total);
  const btnRef = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    if (!iv || demoRun) return;
    setLeft(total);
    btnRef.current?.focus();
    const started = Date.now();
    const t = setInterval(() => {
      const remain = total - Math.floor((Date.now() - started) / 1000);
      setLeft(Math.max(0, remain));
      if (remain <= 0) { clearInterval(t); startFixDemo(); }
    }, 250);
    return () => clearInterval(t);
  }, [iv, demoRun, total, startFixDemo]);

  if (!iv || demoRun) return null;
  return (
    <div className="modal-backdrop iv-backdrop" role="alertdialog" aria-modal="true" aria-labelledby="iv-title" aria-describedby="iv-say">
      <div className="modal-card iv-card">
        <div className="iv-icon"><Mascot mood="oops" size="3.6em" /></div>
        <h2 id="iv-title" className="iv-title">{L('잠깐만요', 'Hold on')}</h2>
        {/* 안내 말이 실수 문장으로 시작하면 같은 글을 두 번 보여 주지 않는다 */}
        {!iv.say.startsWith(iv.mistake.message) && <p className="iv-mistake">{iv.mistake.message}</p>}
        <p id="iv-say" className="iv-say">{iv.say}</p>
        {!iv.ai_ok && <p className="ai-note">{aiNote()}</p>}
        <button ref={btnRef} type="button" className="btn btn-primary btn-xl" onClick={startFixDemo}>
          <Icon name="eye" /> {L('시범 보기', 'Watch demo')} <span className="iv-count">{left}</span>
        </button>
      </div>
    </div>
  );
}

const tags = () => ({ hint: L('힌트', 'Hint'), answer: L('답변', 'Answer'), next: L('이제 직접 해 보세요', 'Now you try'), error: L('안내', 'Notice') });
type Tone = 'hint' | 'answer' | 'next' | 'error';
/** 힌트 패널의 봄이 표정 */
const COACH_MOOD: Record<Tone | 'loading', MascotMood> = { hint: 'think', loading: 'think', answer: 'happy', next: 'cheer', error: 'oops' };
const TAG_ICON: Record<Tone, IconName> = { hint: 'bulb', answer: 'chat', next: 'right', error: 'alert' };

export function CoachPanel() {
  const { view, practice, demoRun, pendingIv, coach, hintLoading, requestHint, clearCoach } = useKiosk();
  const [askOpen, setAskOpen] = useState(false);
  const [question, setQuestion] = useState('');
  const [listening, setListening] = useState(false);
  const [sttError, setSttError] = useState<string | null>(null);
  const listener = useRef<Listener | null>(null);
  const canStt = sttSupported();

  const onPractice = !!practice && ORDER_SCREENS.includes(view.screen);
  const canAsk = !isLocalHintScreen(view.screen); // 서버가 아는 화면(메뉴·주문 확인)에서만 질문을 받는다
  const busy = !!demoRun || !!pendingIv;

  useEffect(() => () => listener.current?.stop(), []);
  useEffect(() => {
    if (busy || !onPractice) { listener.current?.stop(); setListening(false); setAskOpen(false); }
  }, [busy, onPractice]);

  if (!onPractice || busy) return null;

  const ask = (text: string) => {
    const q = text.trim();
    if (!q) return;
    listener.current?.stop();
    setListening(false);
    setQuestion('');
    setAskOpen(false);
    requestHint(q);
  };

  const startListening = () => {
    setSttError(null);
    listener.current?.stop();
    const l = listen({
      onInterim: (t) => setQuestion(t),
      onFinal: (t) => { setQuestion(t); ask(t); },
      onError: (m) => setSttError(m),
      onEnd: () => setListening(false),
    });
    listener.current = l;
    setListening(!!l);
  };

  const showPanel = hintLoading || !!coach || askOpen;

  return (
    <>
      {showPanel && (
        <section className={`coach-panel tone-${hintLoading ? 'loading' : coach?.tone ?? 'hint'}`} aria-live="polite">
          <Mascot mood={COACH_MOOD[hintLoading ? 'loading' : coach?.tone ?? 'hint']} size="2.8em" bob={hintLoading} className="coach-mascot" />
          {hintLoading ? (
            <p className="coach-text"><span className="dots" aria-hidden><i /><i /><i /></span> {L('생각하는 중이에요…', 'Thinking…')}</p>
          ) : coach ? (
            <>
              <span className="coach-tag">
                <Icon name={TAG_ICON[coach.tone]} />
                {coach.tone === 'hint' && coach.level ? L(`힌트 ${coach.level}단계`, `Hint · level ${coach.level}`) : tags()[coach.tone]}
              </span>
              <p className="coach-text">{coach.text}</p>
              {coach.note && <p className="ai-note">{coach.note}</p>}
            </>
          ) : null}

          {askOpen && !hintLoading && (
            <div className="ask-box">
              {listening && <p className="listening"><Icon name="mic" /> {L('듣고 있어요… 말씀해 주세요', "I'm listening… go ahead")}</p>}
              {sttError && <p className="stt-error">{sttError}</p>}
              <form className="ask-row" onSubmit={(e) => { e.preventDefault(); ask(question); }}>
                {canStt && (
                  <button type="button" className={`btn mic-btn ${listening ? 'on' : ''}`} aria-label={listening ? L('듣기 멈추기', 'Stop listening') : L('말로 물어보기 시작', 'Start asking by voice')}
                    onClick={() => (listening ? (listener.current?.stop(), setListening(false)) : startListening())}>
                    <Icon name="mic" />
                  </button>
                )}
                <input className="ask-input" value={question} onChange={(e) => setQuestion(e.target.value)}
                  placeholder={L('궁금한 것을 적어 주세요', 'Type your question')} aria-label={L('질문 입력', 'Question')} />
                <button type="submit" className="btn btn-primary" disabled={!question.trim()}>{L('물어보기', 'Ask')}</button>
              </form>
            </div>
          )}

          {!hintLoading && (
            <div className="coach-actions">
              {coach?.tone === 'error' ? (
                <button type="button" className="btn btn-primary" onClick={() => requestHint()}>{L('다시 시도', 'Try again')}</button>
              ) : (
                <button type="button" className="btn btn-primary" onClick={() => requestHint()}><Icon name="bulb" /> {L('더 알려 주세요', 'Tell me more')}</button>
              )}
              {!askOpen && canAsk && (
                <button type="button" className="btn" onClick={() => { setAskOpen(true); setSttError(null); }}>
                  <Icon name="mic" /> {L('말로 물어보기', 'Ask by voice')}
                </button>
              )}
              <button type="button" className="btn btn-ghost" onClick={() => { clearCoach(); setAskOpen(false); listener.current?.stop(); setListening(false); }}>
                {L('닫기', 'Close')}
              </button>
            </div>
          )}
        </section>
      )}
    </>
  );
}

/** 눌러야 할 버튼을 깜빡여 짚어 준다 */
export function TargetPulse() {
  const { pulse, demoRun, pendingIv } = useKiosk();
  const [rect, setRect] = useState<ReturnType<typeof cssRect> | null>(null);
  const hidden = !pulse || !!demoRun || !!pendingIv;

  useEffect(() => {
    if (hidden || !pulse) { setRect(null); return; }
    let scrolled = false;
    const measure = () => {
      const el = findDemoEl(pulse);
      if (!el) { setRect(null); return; }
      if (!scrolled) { scrolled = true; el.scrollIntoView({ block: 'center', behavior: 'smooth' }); }
      setRect(cssRect(el.getBoundingClientRect()));
    };
    measure();
    const t = setInterval(measure, 250);
    return () => clearInterval(t);
  }, [pulse, hidden]);

  if (hidden || !rect) return null;
  const pad = 10;
  return (
    <div className="target-pulse" aria-hidden
      style={{ left: rect.left - pad, top: rect.top - pad, width: rect.width + pad * 2, height: rect.height + pad * 2 }} />
  );
}
