// TTS·STT 래퍼 (명세 15절). 브라우저가 지원하지 않으면 조용히 아무 일도 하지 않는다.

let muted = false;
let koVoice: SpeechSynthesisVoice | null = null;

function synth(): SpeechSynthesis | null {
  return typeof window !== 'undefined' && 'speechSynthesis' in window ? window.speechSynthesis : null;
}

function pickVoice() {
  const s = synth();
  if (!s) return;
  const voices = s.getVoices();
  koVoice = voices.find((v) => v.lang === 'ko-KR') ?? voices.find((v) => v.lang?.toLowerCase().startsWith('ko')) ?? null;
}
if (synth()) {
  pickVoice();
  synth()!.addEventListener?.('voiceschanged', pickVoice);
}

export function setMuted(m: boolean) {
  muted = m;
  if (m) stopSpeaking();
}
export function isMuted() { return muted; }

/** 이전 발화를 취소하고 읽는다 */
export function speak(text: string | null | undefined) {
  const s = synth();
  if (!s || muted || !text || !text.trim()) return;
  try {
    s.cancel();
    const u = new SpeechSynthesisUtterance(text);
    u.lang = 'ko-KR';
    if (koVoice) u.voice = koVoice;
    u.rate = 0.95;
    s.speak(u);
  } catch { /* 음성은 없어도 연습은 계속된다 */ }
}

export function stopSpeaking() {
  try { synth()?.cancel(); } catch { /* 무시 */ }
}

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

export const STT_DENIED = '마이크 사용이 허용되지 않았어요. 아래 글자 입력을 이용해 주세요.';
export const STT_NO_SPEECH = '말씀이 들리지 않았어요. 마이크 버튼을 누르고 다시 말씀해 주세요.';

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
  r.lang = 'ko-KR';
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
    if (e.error === 'not-allowed' || e.error === 'service-not-allowed') handlers.onError(STT_DENIED);
    else if (e.error === 'no-speech') handlers.onError(STT_NO_SPEECH);
    else if (e.error !== 'aborted') handlers.onError(STT_NO_SPEECH);
  };
  r.onend = () => { handlers.onEnd(); void gotFinal; };
  stopSpeaking();
  try { r.start(); } catch { return null; }
  return { stop: () => { try { r.abort(); } catch { /* 무시 */ } } };
}
