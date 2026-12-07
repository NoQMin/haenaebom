import { useCallback, useEffect, useState } from 'react';
import { api, ApiError } from '../api/client';
import type { Mission } from '../api/types';
import { formatElapsed, groupByLevel, loadDone } from '../lib/missions';
import { stopSpeaking } from '../lib/speech';
import { ErrorPanel, Loading } from './common';
import { useKiosk } from './store';

export function MissionListScreen() {
  const { selectMission } = useKiosk();
  const [missions, setMissions] = useState<Mission[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [done] = useState<string[]>(loadDone);

  const load = useCallback(() => {
    setError(null);
    setMissions(null);
    api.missions().then(setMissions).catch((e: unknown) => setError(e instanceof ApiError ? e.message : '미션을 불러오지 못했어요.'));
  }, []);
  useEffect(() => { load(); }, [load]);

  return (
    <section className="screen missions-screen">
      <h1 className="screen-title">연습할 미션 고르기</h1>
      <p className="screen-sub">하나를 골라 연습해 보세요. 실제로 주문·결제되지 않아요.</p>
      {error && <ErrorPanel text={error} onRetry={load} />}
      {!error && !missions && <Loading text="미션을 불러오는 중이에요…" />}
      {missions && groupByLevel(missions).map((g) => (
        <div key={g.level} className="level-group">
          <h2 className={`level-title level-${g.level}`}>
            <span className="level-dots" aria-hidden>{[1, 2, 3].map((n) => <i key={n} className={n <= g.level ? 'on' : ''} />)}</span>
            {g.label}
          </h2>
          <div className="mission-grid">
            {g.missions.map((m) => (
              <button key={m.id} type="button" className="mission-card" onClick={() => selectMission(m)}>
                <span className="mc-title">{m.title}</span>
                <span className="mc-text">{m.instruction}</span>
                {done.includes(m.id) && <span className="mc-done">✅ 해냈어요</span>}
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
    if (m) say(`미션입니다. ${m.instruction}`);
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
      <p className="intro-tag">📝 미션 · 단계 {m.level}</p>
      <h1 className="intro-instruction">{m.instruction}</h1>
      <button type="button" className="btn btn-listen" onClick={() => say(`미션입니다. ${m.instruction}`)}>🔊 다시 듣기</button>
      <div className="intro-choices">
        <button type="button" className="choice choice-assist" disabled={starting} onClick={() => start(true)}>
          <span className="choice-title">🤝 도움 받으며 연습</span>
          <span className="choice-desc">실수하면 바로 시범을 보여 드려요</span>
        </button>
        <button type="button" className="choice choice-solo" disabled={starting} onClick={() => start(false)}>
          <span className="choice-title">💪 혼자 해 보기</span>
          <span className="choice-desc">끝까지 해 본 뒤 결과를 알려 드려요</span>
        </button>
        <button type="button" className="choice choice-preview" disabled={previewLoading || starting} onClick={() => playPreview()}>
          <span className="choice-title">👀 시범 먼저 보기</span>
          <span className="choice-desc">{previewLoading ? '시범을 불러오는 중이에요…' : '처음부터 끝까지 어떻게 하는지 보여 드려요'}</span>
        </button>
      </div>
      {starting && <Loading text="연습을 준비하고 있어요…" />}
      <button type="button" className="btn btn-ghost btn-back" onClick={goMissions}>← 미션 목록</button>
    </section>
  );
}

export function MissionResultScreen() {
  const { result, practice, playFullDemo, restartAttempt, nextMission, goMissions, demoRun } = useKiosk();
  const r = result;
  const firstMistake = r && !r.passed ? r.mistakes[0]?.message ?? '' : '';
  const total = r && !r.passed && r.demo ? 3 + Math.ceil(firstMistake.length / 8) : 0;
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
        <div className="result-emoji" aria-hidden>🎉</div>
        <h1 className="result-message">{r.message}</h1>
        <div className="receipt-slip">
          <p className="slip-store">해내봄 카페 · 연습 영수증</p>
          <span className="order-label">주문번호</span>
          <span className="order-number">{r.practice_order_number}번</span>
          <p className="result-note">실제 카페에서는 이 번호가 불리면 음료를 받으러 가요.</p>
          <dl className="summary">
            <div><dt>도전</dt><dd>{s.attempts}번</dd></div>
            <div><dt>힌트</dt><dd>{s.hints_used}번</dd></div>
            <div><dt>걸린 시간</dt><dd>{formatElapsed(s.elapsed_seconds)}</dd></div>
          </dl>
        </div>
        <div className="result-actions">
          {r.next_mission_id && (
            <button type="button" className="btn btn-primary btn-xl" onClick={() => nextMission()}>다음 미션 →</button>
          )}
          <button type="button" className="btn btn-xl" onClick={goMissions}>미션 목록으로</button>
        </div>
      </section>
    );
  }

  const shown = r.mistakes.slice(0, 3);
  const more = r.mistakes.length - shown.length;
  return (
    <section className="screen result-screen fail">
      <div className="result-emoji" aria-hidden>🤔</div>
      <h1 className="result-title">아쉬워요</h1>
      <p className="result-message">{r.message}</p>
      {shown.length > 0 && (
        <ul className="mistake-list">
          {shown.map((m, i) => <li key={i}>{m.message}</li>)}
        </ul>
      )}
      {more > 0 && <p className="mistake-more">이 밖에도 {more}가지가 달라요.</p>}
      {r.demo && counting && <p className="countdown">{left}초 뒤에 시범을 보여 드릴게요</p>}
      <div className="result-actions">
        {r.demo && (
          <button type="button" className="btn btn-primary btn-xl" onClick={() => { setCounting(false); playFullDemo(); }}>👀 시범 보기</button>
        )}
        <button type="button" className="btn btn-xl" onClick={() => restartAttempt(false)}>🔁 시범 없이 다시 하기</button>
        <button type="button" className="btn btn-ghost btn-xl" onClick={goMissions}>← 미션 목록</button>
      </div>
    </section>
  );
}
