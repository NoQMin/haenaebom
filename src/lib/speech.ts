// 음성 안내 (명세 15절). 서버의 사람 목소리(Google Chirp 3 HD)를 먼저 쓰고,
// 서버가 안 되거나 늦으면 브라우저 음성으로 대신 읽는다. 둘 다 없으면 조용히 넘어간다.
import { ttsUrl } from '../api/client';
import { getLang, L, onLangChange } from './i18n';

let muted = false;

// ---------- 서버 음성 ----------
const SERVER_WAIT_MS = 2500; // 이보다 늦으면 이번 문장은 브라우저 음성으로
const CACHE_MAX = 200;
const audioCache = new Map<string, Promise<string | null>>(); // 언어|문장 → mp3 주소(blob:)
let serverDownUntil = 0; // 실패하면 1분 동안은 바로 브라우저 음성
let player: HTMLAudioElement | null = null;
let playSeq = 0;

const canUseServer = () => typeof window !== 'undefined' && typeof Audio !== 'undefined' && Date.now() > serverDownUntil;

function fetchAudio(text: string): Promise<string | null> {
  const key = `${getLang()}|${text}`;
  const hit = audioCache.get(key);
  if (hit) {
    audioCache.delete(key); // 최근에 쓴 것을 뒤로
    audioCache.set(key, hit);
    return hit;
  }
  const ctrl = new AbortController();
  const timer = setTimeout(() => ctrl.abort(), 8000);
  const p = fetch(ttsUrl(text, getLang()), { signal: ctrl.signal })
    .then((r) => (r.ok ? r.blob() : null))
    .then((b) => (b && b.size > 0 ? URL.createObjectURL(b) : null))
    .catch(() => null)
    .then((url) => {
      clearTimeout(timer);
      if (!url) {
        audioCache.delete(key);
        serverDownUntil = Date.now() + 60_000;
      }
      return url;
    });
  audioCache.set(key, p);
  while (audioCache.size > CACHE_MAX) {
    const [oldKey, old] = audioCache.entries().next().value as [string, Promise<string | null>];
    audioCache.delete(oldKey);
    void old.then((u) => u && URL.revokeObjectURL(u));
  }
  return p;
}

/** 곧 읽을 문장들을 미리 받아 둔다 (시범 단계, 개입 안내 등). 소리가 바로 나오게 */
export function prefetchSpeech(texts: (string | null | undefined)[]) {
  if (muted || !canUseServer()) return;
  for (const t of new Set(texts)) if (t && t.trim()) void fetchAudio(t.trim());
}

// ---------- 브라우저 음성 (대신 읽기) ----------
let voices: Record<string, SpeechSynthesisVoice | null> = {};

function synth(): SpeechSynthesis | null {
  return typeof window !== 'undefined' && 'speechSynthesis' in window ? window.speechSynthesis : null;
}

/** 기기에 있는 음성 중 사람 목소리에 가까운 것을 고른다 */
function pickVoices() {
  const s = synth();
  if (!s) return;
  const all = s.getVoices();
  const score = (v: SpeechSynthesisVoice) =>
    (/natural|neural|online/i.test(v.name) ? 40 : 0) + (/premium|enhanced|siri/i.test(v.name) ? 30 : 0)
    + (/google/i.test(v.name) ? 20 : 0) + (/yuna|sunhi|injoon|ava|samantha|jenny|aria/i.test(v.name) ? 10 : 0)
    + (v.localService ? 0 : 5);
  const best = (prefix: string, exact: string) => {
    const list = all.filter((v) => v.lang === exact || v.lang?.toLowerCase().startsWith(prefix));
    return list.sort((a, b) => score(b) - score(a))[0] ?? null;
  };
  voices = { ko: best('ko', 'ko-KR'), en: best('en', 'en-US') };
}
if (synth()) {
  pickVoices();
  synth()!.addEventListener?.('voiceschanged', pickVoices);
}

function browserSpeak(text: string) {
  const s = synth();
  if (!s) return;
  try {
    s.cancel();
    const lang = getLang();
    const u = new SpeechSynthesisUtterance(text);
    u.lang = lang === 'en' ? 'en-US' : 'ko-KR';
    const v = voices[lang];
    if (v) u.voice = v;
    u.rate = 0.95;
    s.speak(u);
  } catch { /* 음성은 없어도 연습은 계속된다 */ }
}

// ---------- 공통 ----------
export function setMuted(m: boolean) {
  muted = m;
  if (m) stopSpeaking();
}
export function isMuted() { return muted; }

/** 이전 발화를 멈추고 읽는다 */
export function speak(text: string | null | undefined) {
  stopSpeaking();
  if (muted || !text || !text.trim()) return;
  const t = text.trim();
  const seq = ++playSeq;
  if (!canUseServer()) { browserSpeak(t); return; }
  let fellBack = false;
  const slow = setTimeout(() => { if (seq === playSeq) { fellBack = true; browserSpeak(t); } }, SERVER_WAIT_MS);
  void fetchAudio(t).then((url) => {
    clearTimeout(slow);
    if (seq !== playSeq || muted || fellBack) return; // 그사이 다른 말을 시작했거나 이미 대신 읽는 중
    if (!url) { browserSpeak(t); return; }
    const a = new Audio(url);
    player = a;
    a.play().catch(() => { if (seq === playSeq) browserSpeak(t); }); // 자동 재생이 막히면 대신 읽기
  });
}

export function stopSpeaking() {
  playSeq++;
  try { player?.pause(); } catch { /* 무시 */ }
  player = null;
  try { synth()?.cancel(); } catch { /* 무시 */ }
}

onLangChange(() => stopSpeaking());

// ---------- STT ----------
type RecognitionLike = {
  lang: string; interimResults: boolean; continuous: boolean;
  onresult: ((e: { resultIndex: number; results: ArrayLike<ArrayLike<{ transcript: string }> & { isFinal: boolean }> }) => void) | null;
  onerror: ((e: { error: string }) => void) | null;
  onend: (() => void) | null;
  start(): void; stop(): void; abort(): void;
};

function recognitionCtor(): (new () => RecognitionLike) | null {
  if (typeof window === 'undefined') return null;
  const w = window as unknown as { SpeechRecognition?: new () => RecognitionLike; webkitSpeechRecognition?: new () => RecognitionLike };
  return w.SpeechRecognition ?? w.webkitSpeechRecognition ?? null;
}

export function sttSupported(): boolean { return recognitionCtor() !== null; }

const sttDenied = () => L('마이크 사용이 허용되지 않았어요. 아래 글자 입력을 이용해 주세요.', "The microphone isn't allowed. Please type your question below.");
const sttNoSpeech = () => L('말씀이 들리지 않았어요. 마이크 버튼을 누르고 다시 말씀해 주세요.', "I couldn't hear you. Tap the microphone button and try again.");

export type Listener = { stop(): void };

export function listen(handlers: {
  onInterim: (text: string) => void;
  onFinal: (text: string) => void;
  onError: (message: string) => void;
  onEnd: () => void;
}): Listener | null {
  const Ctor = recognitionCtor();
  if (!Ctor) return null;
  const r = new Ctor();
  r.lang = getLang() === 'en' ? 'en-US' : 'ko-KR';
  r.interimResults = true;
  r.continuous = false;
  let gotFinal = false;
  r.onresult = (e) => {
    let interim = '';
    let final = '';
    for (let i = e.resultIndex; i < e.results.length; i++) {
      const res = e.results[i];
      if (res.isFinal) final += res[0].transcript;
      else interim += res[0].transcript;
    }
    if (final.trim()) { gotFinal = true; handlers.onFinal(final.trim()); }
    else if (interim) handlers.onInterim(interim);
  };
  r.onerror = (e) => {
    if (e.error === 'not-allowed' || e.error === 'service-not-allowed') handlers.onError(sttDenied());
    else if (e.error === 'no-speech') handlers.onError(sttNoSpeech());
    else if (e.error !== 'aborted') handlers.onError(sttNoSpeech());
  };
  r.onend = () => { handlers.onEnd(); void gotFinal; };
  stopSpeaking();
  try { r.start(); } catch { return null; }
  return { stop: () => { try { r.abort(); } catch { /* 무시 */ } } };
}
