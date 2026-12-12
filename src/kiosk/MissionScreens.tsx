import { useCallback, useEffect, useState } from 'react';
import { api, ApiError } from '../api/client';
import type { Mission } from '../api/types';
import { formatElapsed, groupByLevel, loadDone } from '../lib/missions';
import { stopSpeaking } from '../lib/speech';
import { ErrorPanel, Loading } from './common';
import { Icon } from './Icon';
import { Mascot } from './Mascot';
import { useKiosk } from './store';
import { L } from '../lib/i18n';

/** 단계 표시 점 개수 = 가장 높은 단계 */
const LEVEL_DOTS = [1, 2, 3, 4, 5];

export function MissionListScreen() {
  const { selectMission, lang } = useKiosk();
  const [missions, setMissions] = useState<Mission[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [done] = useState<string[]>(loadDone);

  const load = useCallback(() => {
    setError(null);
    setMissions(null);
    api.missions().then(setMissions).catch((e: unknown) => setError(e instanceof ApiError ? e.message : L('미션을 불러오지 못했어요.', "Couldn't load the missions.")));
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [lang]); // 언어가 바뀌면 그 언어로 다시 받는다
  useEffect(() => { load(); }, [load]);

  return (
    <section className="screen missions-screen">
      <header className="page-head with-mascot">
        <Mascot mood="happy" size="3.6em" className="head-mascot" />
        <p className="page-kicker">{L('오늘의 연습', "Today's practice")}</p>
        <h1 className="screen-title">{L('연습할 미션 고르기', 'Choose a mission')}</h1>
        <p className="screen-sub">{L('하나를 골라 연습해 보세요. 실제로 주문·결제되지 않아요.', 'Pick one to practice. Nothing is really ordered or paid.')}</p>
      </header>
      {error && <ErrorPanel text={error} onRetry={load} />}
      {!error && !missions && <Loading text={L('미션을 불러오는 중이에요…', 'Loading missions…')} />}
      {missions && groupByLevel(missions).map((g) => (
        <div key={g.level} className="level-group">
          <h2 className={`level-title level-${g.level}`}>
            <span className="level-dots" aria-hidden>{LEVEL_DOTS.map((n) => <i key={n} className={n <= g.level ? 'on' : ''} />)}</span>
            {g.label}
            <span className="level-count">{L(`${g.missions.length}개`, `${g.missions.length}`)}</span>
          </h2>
          <div className="mission-grid">
            {g.missions.map((m) => (
              <button key={m.id} type="button" className={`mission-card${done.includes(m.id) ? ' is-done' : ''}`} onClick={() => selectMission(m)}>
                <span className="mc-title">{m.title}</span>
                <span className="mc-text">{m.instruction}</span>
                {done.includes(m.id) && <span className="mc-done"><Icon name="check" /> {L('해냈어요', 'Done')}</span>}
                <span className="mc-go" aria-hidden><Icon name="chevron" /></span>
              </button>
            ))}
          </div>
        </div>
      ))}
    </section>
  );
}

export function MissionIntroScreen() {
  const { selectedMission: m, beginPractice, playPreview, previewLoading, goMissions, say } = useKiosk();
  const [starting, setStarting] = useState(false);

  useEffect(() => {
    if (m) say(L(`미션입니다. ${m.instruction}`, `Your mission: ${m.instruction}`));
  }, [m, say]);

  if (!m) return null;
  const start = async (assist: boolean) => {
    if (starting) return;
    setStarting(true);
    stopSpeaking();
    await beginPractice(assist);
    setStarting(false);
  };

  return (
    <section className="screen intro-screen">
      <div className="intro-ticket">
        <Mascot mood="wave" size="3.4em" className="intro-mascot" />
        <p className="intro-tag"><Icon name="note" /> {L(`오늘의 미션 · 단계 ${m.level}`, `Today's mission · Level ${m.level}`)}</p>
        <h1 className="intro-instruction">{m.instruction}</h1>
        <button type="button" className="btn btn-listen" onClick={() => say(L(`미션입니다. ${m.instruction}`, `Your mission: ${m.instruction}`))}><Icon name="sound" /> {L('다시 듣기', 'Listen again')}</button>
      </div>
      <p className="intro-ask">{L('어떻게 연습할까요?', 'How would you like to practice?')}</p>
      <div className="intro-choices">
        <button type="button" className="choice choice-assist" disabled={starting} onClick={() => start(true)}>
          <span className="choice-ico"><Icon name="together" /></span>
          <span className="choice-body">
            <span className="choice-title">{L('도움 받으며 연습', 'Practice with help')}</span>
            <span className="choice-desc">{L('실수하면 바로 시범을 보여 드려요', "If you slip, you'll see a demo right away")}</span>
          </span>
          <span className="choice-badge">{L('추천', 'Best')}</span>
        </button>
        <button type="button" className="choice choice-solo" disabled={starting} onClick={() => start(false)}>
          <span className="choice-ico"><Icon name="solo" /></span>
          <span className="choice-body">
            <span className="choice-title">{L('혼자 해 보기', 'Try on your own')}</span>
            <span className="choice-desc">{L('끝까지 해 본 뒤 결과를 알려 드려요', "You'll get your result at the end")}</span>
          </span>
        </button>
        <button type="button" className="choice choice-preview" disabled={previewLoading || starting} onClick={() => playPreview()}>
          <span className="choice-ico"><Icon name="eye" /></span>
          <span className="choice-body">
            <span className="choice-title">{L('시범 먼저 보기', 'Watch a demo first')}</span>
            <span className="choice-desc">{previewLoading ? L('시범을 불러오는 중이에요…', 'Loading the demo…') : L('처음부터 끝까지 어떻게 하는지 보여 드려요', 'See how it works from start to finish')}</span>
          </span>
        </button>
      </div>
      {starting && <Loading text={L('연습을 준비하고 있어요…', 'Getting ready…')} />}
      <button type="button" className="btn btn-ghost btn-back" onClick={goMissions}><Icon name="left" /> {L('미션 목록', 'Missions')}</button>
    </section>
  );
}

export function MissionResultScreen() {
  const { result, practice, playFullDemo, restartAttempt, nextMission, goMissions, demoRun } = useKiosk();
  const r = result;
  const firstMistake = r && !r.passed ? r.mistakes[0]?.message ?? '' : '';
  // 틀린 점을 듣고 읽을 시간만 주고 시범으로 (예전 6초+글자 수 → 짧게)
  const total = r && !r.passed && r.demo ? Math.min(6, 3 + Math.ceil(firstMistake.length / 20)) : 0;
  const [left, setLeft] = useState(total);
  const [counting, setCounting] = useState(total > 0);

  useEffect(() => {
    if (!r || r.passed || !r.demo || demoRun) return;
    setLeft(total);
    setCounting(true);
    const started = Date.now();
    const t = setInterval(() => {
      const remain = total - Math.floor((Date.now() - started) / 1000);
      setLeft(Math.max(0, remain));
      if (remain <= 0) { clearInterval(t); setCounting(false); playFullDemo(); }
    }, 250);
    return () => clearInterval(t);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [r]);

  if (!r || !practice) return null;

  if (r.passed) {
    const s = r.summary;
    return (
      <section className="screen result-screen success">
        <div className="result-badge success-badge" aria-hidden>
          <Mascot mood="cheer" size="2.5em" />
          <i /><i /><i /><i /><i /><i />
        </div>
        <h1 className="result-message">{r.message}</h1>
        <div className="receipt-slip">
          <p className="slip-store"><span>{L('해내봄 카페', 'Haenaebom Café')}</span><span>{L('연습 영수증', 'Practice receipt')}</span></p>
          <span className="order-label">{L('주문번호', 'Order number')}</span>
          <span className="order-number">{L(`${r.practice_order_number}번`, `#${r.practice_order_number}`)}</span>
          <p className="result-note">{L('실제 카페에서는 이 번호가 불리면 음료를 받으러 가요.', 'At a real café, pick up your order when this number is called.')}</p>
          <dl className="summary">
            <div><dt>{L('도전', 'Tries')}</dt><dd>{L(`${s.attempts}번`, `${s.attempts}`)}</dd></div>
            <div><dt>{L('힌트', 'Hints')}</dt><dd>{L(`${s.hints_used}번`, `${s.hints_used}`)}</dd></div>
            <div><dt>{L('걸린 시간', 'Time')}</dt><dd>{formatElapsed(s.elapsed_seconds)}</dd></div>
          </dl>
        </div>
        <div className="result-actions">
          {r.next_mission_id && (
            <button type="button" className="btn btn-primary btn-xl" onClick={() => nextMission()}>{L('다음 미션', 'Next mission')} <Icon name="right" /></button>
          )}
          <button type="button" className="btn btn-xl" onClick={goMissions}>{L('미션 목록으로', 'Back to missions')}</button>
        </div>
      </section>
    );
  }

  const shown = r.mistakes.slice(0, 3);
  const more = r.mistakes.length - shown.length;
  return (
    <section className="screen result-screen fail">
      <div className="result-badge fail-badge" aria-hidden><Mascot mood="oops" size="2.5em" /></div>
      <h1 className="result-message">{r.message}</h1>
      {shown.length > 0 && (
        <ul className="mistake-list">
          {shown.map((m, i) => <li key={i}><b>{i + 1}</b><span>{m.message}</span></li>)}
        </ul>
      )}
      {more > 0 && <p className="mistake-more">{L(`이 밖에도 ${more}가지가 달라요.`, `${more} more thing${more === 1 ? ' is' : 's are'} different.`)}</p>}
      {r.demo && counting && <p className="countdown">{L('', 'Demo starts in ')}<span className="countdown-num">{left}</span>{L('초 뒤에 시범을 보여 드릴게요', ' sec')}</p>}
      <div className="result-actions">
        {r.demo && (
          <button type="button" className="btn btn-primary btn-xl" onClick={() => { setCounting(false); playFullDemo(); }}><Icon name="eye" /> {L('시범 보기', 'Watch demo')}</button>
        )}
        <button type="button" className="btn btn-xl" onClick={() => restartAttempt(false)}><Icon name="replay" /> {L('시범 없이 다시 하기', 'Try again without demo')}</button>
        <button type="button" className="btn btn-ghost btn-xl" onClick={goMissions}><Icon name="left" /> {L('미션 목록', 'Missions')}</button>
      </div>
    </section>
  );
}
