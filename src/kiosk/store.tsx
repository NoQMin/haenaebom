// 전역 상태(Context): 연습·시범·개입·힌트 흐름 (명세 8~11절)
import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { api, ApiError } from '../api/client';
import type { Demo, Intervention, Menu, Mission, SubmitResult } from '../api/types';
import { beep } from '../lib/beep';
import { A, initialUi, missionStartUi, orderStartUi, reduceUi, type UiAction, type UiState } from '../lib/kioskState';
import { isLocalHintScreen, localHint } from '../lib/localHint';
import { withMenuExtras } from '../lib/menuExtras';
import { markDone } from '../lib/missions';
import { cartOf, createSequencer, eventContext, eventScreen, restoreFor } from '../lib/practice';
import { loadPrefs, savePrefs, type Prefs } from '../lib/prefs';
import { prefetchSpeech, setMuted, speak, stopSpeaking } from '../lib/speech';
import { importantPrefix } from '../lib/demo';
import { getLang, L, onLangChange, setLang as setAppLang, type Lang } from '../lib/i18n';
import { postToUnity } from '../lib/unityBridge';

export const aiNote = () => L('AI 연결이 원활하지 않아 기본 안내를 보여 드려요.', "The AI is slow right now, so here's the basic guide.");
export const tryNow = () => L('이제 직접 해 보세요.', 'Now you try.');

/** 시범에서 읽을 문장을 미리 받아 둔다 (강조 단계는 앞말이 붙은 문장도) */
function prefetchDemo(demo: Demo | null | undefined, extra: (string | null | undefined)[] = []) {
  const steps = demo?.steps ?? [];
  prefetchSpeech([...extra, ...steps.flatMap((st) => [st.say, importantPrefix() + st.say])]);
}

export type Practice = { mission: Mission; practiceId: string; assist: boolean; attemptStartedAt: number };
export type DemoKind = 'preview' | 'full' | 'fix' | 'hint';
export type DemoOpts = { restore?: UiState; after?: string; expected?: string | null; intro?: string };
export type DemoRun = { id: number; kind: DemoKind; demo: Demo; slow: boolean; start: UiState; sandbox: UiState; opts: DemoOpts };
export type CoachTone = 'hint' | 'answer' | 'next' | 'error';
export type Coach = { tone: CoachTone; text: string; level?: 1 | 2 | 3 | null; note?: string | null };
export type Toast = { id: number; text: string };

type Store = {
  menu: Menu | null;
  menuError: string | null;
  loadMenu: () => void;
  ui: UiState;
  view: UiState; // 시범 중이면 샌드박스
  practice: Practice | null;
  selectedMission: Mission | null;
  demoRun: DemoRun | null;
  pendingIv: { iv: Intervention; snapshot: UiState } | null;
  coach: Coach | null;
  pulse: string | null;
  hintLoading: boolean;
  submitting: boolean;
  previewLoading: boolean;
  result: SubmitResult | null;
  toast: Toast | null;
  prefs: Prefs;
  lang: Lang;
  setLang: (l: Lang) => void;
  setPref: (k: keyof Prefs, v: boolean) => void;
  act: (target: string | null, ...actions: UiAction[]) => void;
  submit: () => void;
  requestHint: (question?: string) => void;
  showToast: (text: string) => void;
  clearCoach: () => void;
  selectMission: (m: Mission) => void;
  beginPractice: (assist: boolean) => Promise<void>;
  playPreview: () => Promise<void>;
  startFixDemo: () => void;
  playFullDemo: () => void;
  restartAttempt: (withCoach?: boolean) => void;
  nextMission: () => Promise<void>;
  goHome: () => void;
  goMissions: () => void;
  goScreen: (s: UiState['screen']) => void;
  setSandbox: (runId: number, s: UiState) => void;
  endDemo: (runId: number) => void;
  say: (text: string | null | undefined) => void;
};

const Ctx = createContext<Store | null>(null);

export function useKiosk(): Store {
  const s = useContext(Ctx);
  if (!s) throw new Error('KioskProvider가 필요합니다');
  return s;
}

declare global {
  interface Window {
    haenaebom?: { openMission: (id: string) => Promise<boolean>; setLang: (l: Lang) => void };
  }
}

export function KioskProvider({ children }: { children: ReactNode }) {
  const [menu, setMenu] = useState<Menu | null>(null);
  const [menuError, setMenuError] = useState<string | null>(null);
  const [ui, setUiState] = useState<UiState>(initialUi);
  const [practice, setPractice] = useState<Practice | null>(null);
  const [selectedMission, setSelectedMission] = useState<Mission | null>(null);
  const [demoRun, setDemoRun] = useState<DemoRun | null>(null);
  const [pendingIv, setPendingIv] = useState<{ iv: Intervention; snapshot: UiState } | null>(null);
  const [coach, setCoach] = useState<Coach | null>(null);
  const [pulse, setPulse] = useState<string | null>(null);
  const [hintLoading, setHintLoading] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [previewLoading, setPreviewLoading] = useState(false);
  const [result, setResult] = useState<SubmitResult | null>(null);
  const [toast, setToast] = useState<Toast | null>(null);
  const [prefs, setPrefs] = useState<Prefs>(loadPrefs);
  const [lang, setLangState] = useState<Lang>(getLang);

  // 비동기 콜백에서 최신 값을 읽기 위한 ref
  const uiRef = useRef(ui);
  const practiceRef = useRef(practice);
  const demoRef = useRef(demoRun);
  const ivRef = useRef(pendingIv);
  const pulseRef = useRef(pulse);
  const menuRef = useRef(menu);
  const hintLoadingRef = useRef(false);
  const localLevelRef = useRef(''); // 같은 도전·화면에서 힌트를 또 누르면 2단계(버튼 짚기). 연습 시작·채점 때 비운다
  // shortcut: 서버가 세지 않는 화면 힌트라 결과 화면에만 더하고 서버 기록엔 없음, 서버 통계를 쓰게 되면 submit에 보낼 것
  const localHintsRef = useRef(0);
  const submittingRef = useRef(false);
  const seq = useRef(createSequencer()).current;
  const demoIdRef = useRef(0);
  const toastIdRef = useRef(0);
  uiRef.current = ui;
  practiceRef.current = practice;
  demoRef.current = demoRun;
  ivRef.current = pendingIv;
  pulseRef.current = pulse;
  menuRef.current = menu;
  const selectedMissionRef = useRef(selectedMission);
  selectedMissionRef.current = selectedMission;

  const setUi = useCallback((s: UiState) => { uiRef.current = s; setUiState(s); }, []);
  const setPulseNow = useCallback((p: string | null) => { pulseRef.current = p; setPulse(p); }, []);
  const setPendingNow = useCallback((v: { iv: Intervention; snapshot: UiState } | null) => { ivRef.current = v; setPendingIv(v); }, []);
  const setDemoNow = useCallback((d: DemoRun | null) => { demoRef.current = d; setDemoRun(d); }, []);

  // ---------- 설정 ----------
  useEffect(() => { setMuted(!prefs.sound); savePrefs(prefs); }, [prefs]);
  const setPref = useCallback((k: keyof Prefs, v: boolean) => setPrefs((p) => ({ ...p, [k]: v })), []);
  const say = useCallback((text: string | null | undefined) => speak(text), []);

  const showToast = useCallback((text: string) => {
    toastIdRef.current += 1;
    setToast({ id: toastIdRef.current, text });
  }, []);

  // 학습자 상태의 알림(담았어요 등) → 토스트. 같은 객체면 다시 띄우지 않는다.
  useEffect(() => { if (ui.notice) showToast(ui.notice.text); }, [ui.notice, showToast]);

  // ---------- 메뉴 ----------
  const loadMenu = useCallback(() => {
    setMenuError(null);
    api.menu().then((m) => setMenu(withMenuExtras(m))).catch((e: unknown) => setMenuError(e instanceof ApiError ? e.message : L('메뉴를 불러오지 못했어요.', "Couldn't load the menu.")));
  }, []);
  useEffect(() => { loadMenu(); }, [loadMenu]);

  const clearCoach = useCallback(() => setCoach(null), []);

  // ---------- 시범 ----------
  const playDemo = useCallback((kind: DemoKind, demo: Demo, slow: boolean, start: UiState, opts: DemoOpts = {}) => {
    if (!opts.intro) stopSpeaking();
    setPulseNow(null);
    setCoach(null);
    demoIdRef.current += 1;
    prefetchDemo(demo, [opts.after]);
    setDemoNow({ id: demoIdRef.current, kind, demo, slow, start, sandbox: start, opts });
  }, [setDemoNow, setPulseNow]);

  const setSandbox = useCallback((runId: number, s: UiState) => {
    setDemoRun((d) => {
      if (!d || d.id !== runId) return d;
      const next = { ...d, sandbox: s };
      demoRef.current = next;
      return next;
    });
  }, []);

  const restartAttempt = useCallback((withCoach = true) => {
    seq.invalidate();
    stopSpeaking();
    setResult(null);
    setPendingNow(null);
    setPulseNow(null);
    setPractice((p) => (p ? { ...p, attemptStartedAt: Date.now() } : p));
    setUi(orderStartUi());
    if (withCoach) {
      const t = tryNow();
      setCoach({ tone: 'next', text: t });
      speak(t);
    } else setCoach(null);
  }, [seq, setPendingNow, setPulseNow, setUi]);

  const endDemo = useCallback((runId: number) => {
    const d = demoRef.current;
    if (!d || d.id !== runId) return;
    setDemoNow(null);
    if (d.kind === 'preview') {
      stopSpeaking();
      return; // 학습자 상태는 미션 소개 화면 그대로
    }
    if (d.kind === 'full') {
      restartAttempt(true);
      return;
    }
    // fix / hint
    setPendingNow(null);
    if (d.opts.restore) setUi(d.opts.restore);
    const after = d.opts.after ?? tryNow();
    setCoach({ tone: 'next', text: after });
    speak(after);
    setPulseNow(d.opts.expected ?? null);
  }, [restartAttempt, setDemoNow, setPendingNow, setPulseNow, setUi]);

  // ---------- 개입 ----------
  const beginIntervention = useCallback((iv: Intervention) => {
    if (demoRef.current || ivRef.current) return;
    setCoach(null);
    setPulseNow(null);
    setPendingNow({ iv, snapshot: uiRef.current });
    speak(iv.say);
    // 시범 문장을 지금 받아 두면 '시범 보기' 직후 바로 말한다
    prefetchDemo(iv.demo, [iv.after_demo]);
  }, [setPendingNow, setPulseNow]);

  const startFixDemo = useCallback(() => {
    const p = ivRef.current;
    if (!p || demoRef.current) return;
    const { iv, snapshot } = p;
    playDemo('fix', iv.demo, false, snapshot, {
      restore: restoreFor(snapshot, iv.expected_target),
      after: iv.after_demo,
      expected: iv.expected_target,
    });
  }, [playDemo]);

  // ---------- 조작 기록 ----------
  const sendEvent = useCallback((target: string, next: UiState) => {
    const p = practiceRef.current;
    const m = menuRef.current;
    if (!p || !m) return;
    const n = seq.next();
    const practiceId = p.practiceId;
    api.event(practiceId, { type: 'tap', target, screen: eventScreen(next), cart: cartOf(next), context: eventContext(next, m) })
      .then((r) => {
        if (!seq.isLatest(n) || practiceRef.current?.practiceId !== practiceId) return; // 늦게 온 응답은 버린다
        if (r.intervention) beginIntervention(r.intervention);
      })
      .catch(() => { /* 기록 실패는 조용히 넘긴다 */ });
  }, [beginIntervention, seq]);

  const act = useCallback((target: string | null, ...actions: UiAction[]) => {
    const m = menuRef.current;
    if (!m || demoRef.current || ivRef.current) return; // 시범·개입 중에는 입력을 막는다
    const next = actions.reduce((s, a) => reduceUi(m, s, a), uiRef.current);
    setUi(next);
    if (target && target === pulseRef.current) {
      setPulseNow(null);
      setCoach(null);
      showToast(L('잘하셨어요!', 'Well done!'));
    }
    if (target && target !== 'confirm:submit' && practiceRef.current && (next.screen === 'menu' || next.screen === 'confirm')) {
      sendEvent(target, next);
    }
  }, [sendEvent, setPulseNow, setUi, showToast]);

  // ---------- 힌트 ----------
  const requestHint = useCallback(async (question?: string) => {
    const p = practiceRef.current;
    const m = menuRef.current;
    if (!p || !m || hintLoadingRef.current || demoRef.current || ivRef.current) return;
    const snapshot = uiRef.current;
    // 매장/포장·적립·결제는 답이 미션 목표로 정해져 있어 서버에 묻지 않고 바로 알려 준다
    if (!question && isLocalHintScreen(snapshot.screen)) {
      const key = `${snapshot.screen}:${snapshot.points ?? ''}:${snapshot.payment ?? ''}`;
      const level: 1 | 2 = localLevelRef.current === key ? 2 : 1;
      localLevelRef.current = key;
      const h = localHint(snapshot, p.mission, level);
      if (!h) return;
      localHintsRef.current++;
      setCoach({ tone: 'hint', text: h.text, level, note: null });
      say(h.text);
      setPulseNow(h.target);
      return;
    }
    hintLoadingRef.current = true;
    setHintLoading(true);
    setPulseNow(null);
    try {
      const r = await api.hint(p.practiceId, {
        screen: eventScreen(snapshot), cart: cartOf(snapshot), context: eventContext(snapshot, m),
        question: question?.trim() || null,
      });
      if (practiceRef.current?.practiceId !== p.practiceId) return;
      // 기다리는 사이 개입이 떴거나 시범이 시작됐으면 힌트는 버린다
      if (demoRef.current || ivRef.current) return;
      if (r.level === 3 && r.demo && r.demo.steps.length) {
        // r.text는 시범 첫머리 자막으로 보여 주고 읽는다
        playDemo('hint', r.demo, false, snapshot, {
          restore: restoreFor(snapshot, r.highlight_target),
          after: tryNow(),
          expected: r.highlight_target,
          intro: r.text,
        });
        return;
      }
      setCoach({ tone: r.kind === 'answer' ? 'answer' : 'hint', text: r.text, level: r.level, note: r.ai_ok ? null : aiNote() });
      say(r.text);
      if (r.highlight_target) {
        // 휴대폰에서는 장바구니가 접혀 있을 수 있으니, 짚을 버튼이 줄 안에 있으면 펼친다
        if (/^cart:(minus|plus|remove):/.test(r.highlight_target) && !uiRef.current.cartOpen) {
          setUi({ ...uiRef.current, cartOpen: true, sheet: null });
        }
        setPulseNow(r.highlight_target);
      }
    } catch {
      setCoach({ tone: 'error', text: L('힌트를 불러오지 못했어요. 다시 눌러 주세요.', "Couldn't load a hint. Please try again.") });
    } finally {
      hintLoadingRef.current = false;
      setHintLoading(false);
    }
  }, [playDemo, say, setPulseNow, setUi]);

  // ---------- 채점 ----------
  const submit = useCallback(async () => {
    const p = practiceRef.current;
    if (!p || submittingRef.current || demoRef.current || ivRef.current) return;
    submittingRef.current = true;
    setSubmitting(true);
    const cart = cartOf(uiRef.current);
    const elapsed = Math.max(0, Math.round((Date.now() - p.attemptStartedAt) / 1000));
    seq.invalidate(); // 늦게 오는 개입 무시
    try {
      const { points, payment } = uiRef.current;
      const r = await api.submit(p.practiceId, {
        cart, elapsed_seconds: elapsed,
        points_saved: points === 'saved' ? true : points === 'skipped' ? false : null,
        payment_method: payment,
      });
      if (practiceRef.current?.practiceId !== p.practiceId) return;
      seq.invalidate();
      setCoach(null);
      setPulseNow(null);
      localLevelRef.current = ''; // 다시 도전하면 첫 힌트는 1단계부터
      const local = localHintsRef.current;
      setResult(local ? { ...r, summary: { ...r.summary, hints_used: r.summary.hints_used + local } } : r);
      setUi({ ...uiRef.current, screen: 'missionResult', sheet: null, cartOpen: false });
      if (r.passed) {
        markDone(p.mission.id);
        beep(3, prefs.sound);
        speak(L(`${r.message} 주문번호는 ${r.practice_order_number ?? ''}번입니다.`, `${r.message} Your order number is ${r.practice_order_number ?? ''}.`));
        // Unity 페이지가 이 앱을 iframe으로 띄우므로 바깥 페이지에 알린다. Unity KioskBridge가 받는다.
        postToUnity('haenaebom:orderComplete', { mission_id: p.mission.id, practice_order_number: r.practice_order_number });
      } else {
        prefetchDemo(r.demo);
        beep(1, prefs.sound);
        speak(`${r.message} ${r.mistakes[0]?.message ?? ''}`);
      }
    } catch {
      showToast(L('채점하지 못했어요. 다시 눌러 주세요.', "Couldn't check your order. Please try again."));
    } finally {
      submittingRef.current = false;
      setSubmitting(false);
    }
  }, [prefs.sound, seq, setPulseNow, setUi, showToast]);

  const playFullDemo = useCallback(() => {
    if (!result?.demo || demoRef.current) return;
    playDemo('full', result.demo, result.attempt_no >= 2, missionStartUi());
  }, [playDemo, result]);

  // ---------- 화면 이동 ----------
  const resetFlow = useCallback(() => {
    stopSpeaking();
    seq.invalidate();
    setDemoNow(null);
    setPendingNow(null);
    setCoach(null);
    setPulseNow(null);
    setResult(null);
  }, [seq, setDemoNow, setPendingNow, setPulseNow]);

  const goHome = useCallback(() => {
    resetFlow();
    setPractice(null);
    setUi(initialUi);
  }, [resetFlow, setUi]);
  const goHomeRef = useRef(goHome);
  goHomeRef.current = goHome;

  const goMissions = useCallback(() => {
    resetFlow();
    setPractice(null);
    setUi({ ...initialUi, screen: 'missions' });
  }, [resetFlow, setUi]);

  const goScreen = useCallback((s: UiState['screen']) => {
    stopSpeaking();
    setUi({ ...uiRef.current, screen: s, sheet: null, cartOpen: false });
  }, [setUi]);

  const selectMission = useCallback((m: Mission) => {
    resetFlow();
    setPractice(null);
    setSelectedMission(m);
    setUi({ ...initialUi, screen: 'missionIntro' });
  }, [resetFlow, setUi]);

  const beginPractice = useCallback(async (assist: boolean) => {
    const m = selectedMission;
    if (!m) return;
    if (!menuRef.current) loadMenu();
    try {
      const r = await api.startPractice(m.id, assist);
      api.warmup(); // 기다리지 않는다
      resetFlow();
      localLevelRef.current = '';
      localHintsRef.current = 0;
      setPractice({ mission: r.mission ?? m, practiceId: r.practice_id, assist: r.assist, attemptStartedAt: Date.now() });
      setUi(orderStartUi());
    } catch {
      showToast(L('연습을 시작하지 못했어요.', "Couldn't start the practice."));
    }
  }, [loadMenu, resetFlow, selectedMission, setUi, showToast]);

  const playPreview = useCallback(async () => {
    const m = selectedMission;
    if (!m || previewLoading || demoRef.current || ivRef.current) return;
    if (!menuRef.current) { loadMenu(); showToast(L('메뉴를 불러오는 중이에요. 잠시 후 다시 눌러 주세요.', 'Loading the menu. Please try again in a moment.')); return; }
    setPreviewLoading(true);
    try {
      const demo = await api.missionDemo(m.id);
      // 소개 화면 또는 주문 중(메뉴·확인)에서. 끝나면 학습자 상태(장바구니 포함)는 그대로 돌아온다
      const from = uiRef.current.screen;
      if (from !== 'missionIntro' && from !== 'menu' && from !== 'confirm' && !isLocalHintScreen(from)) return;
      if (demoRef.current || ivRef.current) return;
      playDemo('preview', demo, false, missionStartUi());
    } catch (e) {
      showToast(e instanceof ApiError ? e.message : L('시범을 불러오지 못했어요.', "Couldn't load the demo."));
    } finally {
      setPreviewLoading(false);
    }
  }, [loadMenu, playDemo, previewLoading, selectedMission, showToast]);

  const nextMission = useCallback(async () => {
    const id = result?.next_mission_id;
    if (!id) return;
    try {
      const m = await api.mission(id);
      selectMission(m);
    } catch {
      showToast(L('다음 미션을 불러오지 못했어요.', "Couldn't load the next mission."));
      goMissions();
    }
  }, [goMissions, result, selectMission, showToast]);

  // ---------- Unity 연결 지점 (18절) ----------
  useEffect(() => {
    window.haenaebom = {
      openMission: async (id: string) => {
        try {
          const m = await api.mission(id);
          selectMission(m);
          return true;
        } catch {
          return false;
        }
      },
      setLang: (l: Lang) => setAppLang(l),
    };
    return () => { delete window.haenaebom; };
  }, [selectMission]);

  // ---------- 언어 ----------
  // 바뀌면 메뉴·고른 미션을 그 언어로 다시 받는다. 연습 중이던 흐름은 처음 화면으로 돌린다(문장이 섞이지 않게).
  const setLang = useCallback((l: Lang) => setAppLang(l), []);
  useEffect(() => onLangChange((l) => {
    setLangState(l);
    stopSpeaking();
    loadMenu();
    const sm = selectedMissionRef.current;
    if (sm) api.mission(sm.id).then(setSelectedMission).catch(() => { /* 이전 글자 유지 */ });
    if (practiceRef.current || demoRef.current) goHomeRef.current();
  }), [loadMenu]);

  const view = demoRun?.sandbox ?? ui;

  const value = useMemo<Store>(() => ({
    menu, menuError, loadMenu, ui, view, practice, selectedMission, demoRun, pendingIv, coach, pulse,
    hintLoading, submitting, previewLoading, result, toast, prefs, lang, setLang, setPref, act, submit, requestHint, showToast,
    clearCoach, selectMission, beginPractice, playPreview, startFixDemo, playFullDemo, restartAttempt, nextMission,
    goHome, goMissions, goScreen, setSandbox, endDemo, say,
  }), [menu, menuError, loadMenu, ui, view, practice, selectedMission, demoRun, pendingIv, coach, pulse,
    hintLoading, submitting, previewLoading, result, toast, prefs, lang, setLang, setPref, act, submit, requestHint, showToast,
    clearCoach, selectMission, beginPractice, playPreview, startFixDemo, playFullDemo, restartAttempt, nextMission,
    goHome, goMissions, goScreen, setSandbox, endDemo, say]);

  return <Ctx.Provider value={value}>{children}</Ctx.Provider>;
}

export { A };
