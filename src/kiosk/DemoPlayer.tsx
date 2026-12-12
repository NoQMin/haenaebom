// 시범 재생기 (명세 12절): 샌드박스 상태에서 손가락 커서가 실제 버튼을 누른다
import { useEffect, useRef, useState } from 'react';
import { applyStep, captionPlaceFor, demoStart, demoTitle, importantPrefix, stepTiming } from '../lib/demo';
import { getLang, L } from '../lib/i18n';
import { speak, stopSpeaking } from '../lib/speech';
import { cssRect, viewH, viewW } from '../lib/screenFit';
import { findDemoEl } from './Coach';
import { Icon } from './Icon';
import { Mascot } from './Mascot';
import { useKiosk } from './store';

class Cancelled extends Error {}

type Rect = { left: number; top: number; width: number; height: number };

const nextFrame = () => new Promise<void>((r) => requestAnimationFrame(() => r()));

export function DemoPlayer() {
  const { demoRun, menu, setSandbox, endDemo } = useKiosk();
  const [box, setBox] = useState<Rect | null>(null);
  const [finger, setFinger] = useState<{ x: number; y: number; ms: number } | null>(null);
  const [pressing, setPressing] = useState(false);
  const [caption, setCaption] = useState('');
  const [index, setIndex] = useState(-1);
  const [important, setImportant] = useState(false);
  const [place, setPlace] = useState<{ atTop: boolean; offset: number }>({ atTop: false, offset: 0 });
  const [paused, setPaused] = useState(false);
  const [waitingNext, setWaitingNext] = useState(false);
  const [restartKey, setRestartKey] = useState(0);

  const pausedRef = useRef(false);
  const nextRef = useRef<(() => void) | null>(null);
  const captionRef = useRef<HTMLDivElement>(null);

  const runId = demoRun?.id;

  useEffect(() => {
    if (!demoRun || !menu) return;
    const run = demoRun;
    let cancelled = false;
    pausedRef.current = false;
    setPaused(false);

    const check = () => { if (cancelled) throw new Cancelled(); };
    // [멈춤] 중에는 시간이 흐르지 않는다
    const wait = async (ms: number) => {
      let left = ms;
      while (left > 0) {
        check();
        const chunk = Math.min(100, left);
        await new Promise((r) => setTimeout(r, chunk));
        if (!pausedRef.current) left -= chunk;
      }
      check();
    };
    const waitNext = () => new Promise<void>((resolve) => {
      setWaitingNext(true);
      nextRef.current = () => { nextRef.current = null; setWaitingNext(false); resolve(); };
    });
    const toolbarRect = () => {
      const el = document.querySelector('.toolbar');
      if (!el) return null;
      const r = cssRect(el.getBoundingClientRect());
      return { top: r.top, bottom: r.bottom, height: r.height };
    };

    const play = async () => {
      let sandbox = demoStart(run.start, run.demo.steps);
      setSandbox(run.id, sandbox);
      setBox(null);
      setIndex(-1);
      setImportant(false);
      setCaption('');
      setPressing(false);
      setFinger({ x: viewW() / 2, y: viewH() * 0.85, ms: 0 });

      if (run.opts.intro) {
        setCaption(run.opts.intro);
        setPlace(captionPlaceFor(null, viewH(), toolbarRect()));
        speak(run.opts.intro);
        await wait(Math.max(1500, run.opts.intro.length * (getLang() === 'en' ? 45 : 100)));
      }

      const steps = run.demo.steps;
      for (let i = 0; i < steps.length; i++) {
        const step = steps[i];
        const t = stepTiming(step, i, run.demo.focus_step, run.slow);
        await nextFrame(); await nextFrame(); check(); // 화면이 샌드박스를 그릴 때까지

        const el = findDemoEl(step.target);
        if (el) {
          el.scrollIntoView({ block: 'center', behavior: 'smooth' });
          await wait(450);
          const r = cssRect(el.getBoundingClientRect());
          setBox({ left: r.left, top: r.top, width: r.width, height: r.height });
          setFinger({ x: r.left + r.width / 2, y: r.top + r.height / 2, ms: t.moveMs });
          setPlace(captionPlaceFor({ y: r.top, h: r.height }, viewH(), toolbarRect()));
        } else {
          setBox(null); // 대상이 없어도 멈추지 않는다
          setPlace(captionPlaceFor(null, viewH(), toolbarRect()));
        }
        // 번호·설명·강조를 한꺼번에 바꿔 "4/8"에 3단계 설명이 남지 않게
        setIndex(i);
        setImportant(t.important);
        setCaption(step.say);
        speak((t.important ? importantPrefix() : '') + step.say);
        await wait(t.moveMs + t.dwellMs);
        if (t.waitForNext) { await waitNext(); check(); }

        setPressing(true);
        await wait(300);
        sandbox = applyStep(menu, sandbox, step);
        setSandbox(run.id, sandbox);
        setPressing(false);
        await wait(500);
      }
      await wait(800);
      stopSpeaking();
      endDemo(run.id);
    };

    play().catch((e) => { if (!(e instanceof Cancelled)) { stopSpeaking(); endDemo(run.id); } });
    return () => {
      cancelled = true;
      nextRef.current = null;
      setWaitingNext(false);
      setPressing(false);
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [runId, restartKey, menu]);

  // 스크롤·창 크기 변화에 강조 상자를 따라가게 한다
  useEffect(() => {
    if (!demoRun || index < 0) return;
    const target = demoRun.demo.steps[index]?.target;
    if (!target) return;
    const update = () => {
      const el = findDemoEl(target);
      if (!el) return;
      const r = cssRect(el.getBoundingClientRect());
      setBox({ left: r.left, top: r.top, width: r.width, height: r.height });
      setFinger((f) => f && { x: r.left + r.width / 2, y: r.top + r.height / 2, ms: 0 });
    };
    // capture: 옵션 창처럼 안쪽 상자가 스크롤돼도 받는다 (부드러운 스크롤이 0.45초보다 길 때 상자가 어긋나던 것)
    window.addEventListener('resize', update);
    window.addEventListener('scroll', update, true);
    return () => { window.removeEventListener('resize', update); window.removeEventListener('scroll', update, true); };
  }, [demoRun, index]);

  if (!demoRun) return null;
  const total = demoRun.demo.steps.length;
  const pad = 8;

  const togglePause = () => {
    pausedRef.current = !pausedRef.current;
    setPaused(pausedRef.current);
    if (pausedRef.current) stopSpeaking();
  };
  const replay = () => { stopSpeaking(); setRestartKey((k) => k + 1); };
  const skip = () => { stopSpeaking(); endDemo(demoRun.id); };

  return (
    <div className="demo-layer" aria-live="polite">
      <div className="demo-blocker" />
      {box && (
        <div className={`demo-box ${important ? 'important' : ''}`} aria-hidden
          style={{ left: box.left - pad, top: box.top - pad, width: box.width + pad * 2, height: box.height + pad * 2 }} />
      )}
      {finger && (
        <div className={`demo-finger ${pressing ? 'pressing' : ''}`} aria-hidden
          style={{ left: finger.x, top: finger.y, transitionDuration: `${finger.ms}ms` }}>
          <svg viewBox="0 0 64 64" width="64" height="64" aria-hidden>
            <circle className="finger-ring" cx="25" cy="8" r="10" />
            <path d="M21 10v24l-5.5-5.5a4.2 4.2 0 0 0-6 6L21 46.5C25 52 29.5 56 36 56h3a14 14 0 0 0 14-14V30a4 4 0 0 0-8 0v-2.5a4 4 0 0 0-8 0V25a4 4 0 0 0-8 0V10a4 4 0 0 0-8 0z"
              fill="#fff" stroke="#2b2119" strokeWidth="3" strokeLinejoin="round" />
          </svg>
        </div>
      )}
      <div ref={captionRef} className={`demo-caption ${place.atTop ? 'at-top' : 'at-bottom'}`}
        style={place.atTop ? { top: place.offset } : { bottom: place.offset }}>
        <div className="dc-head">
          <span className="dc-kind"><Mascot mood="happy" size="1.7em" /> {demoTitle(demoRun.kind)}</span>
          {important && <span className="dc-important"><Icon name="star" fill /> {L('여기가 중요해요', 'Important')}</span>}
          <span className="dc-progress">{Math.max(0, index + 1)} / {total}</span>
        </div>
        <p className="dc-text">{caption || L('시범을 준비하고 있어요…', 'Getting the demo ready…')}</p>
        <div className="dc-actions">
          {demoRun.slow && (
            <button type="button" className="btn btn-primary btn-next" disabled={!waitingNext} onClick={() => nextRef.current?.()}>
              {L('다음', 'Next')} <Icon name="play" fill />
            </button>
          )}
          <button type="button" className="btn" onClick={togglePause}>{paused ? <><Icon name="play" fill /> {L('계속', 'Resume')}</> : <><Icon name="pause" fill /> {L('멈춤', 'Pause')}</>}</button>
          <button type="button" className="btn" onClick={replay}><Icon name="replay" /> {L('다시 보기', 'Replay')}</button>
          <button type="button" className="btn btn-ghost" onClick={skip}>{L('건너뛰기', 'Skip')} <Icon name="skip" /></button>
        </div>
      </div>
    </div>
  );
}
