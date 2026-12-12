// 마스코트 '봄이': 새싹이 돋은 커피잔. 해내봄의 '봄'(새싹)과 카페(커피잔)를 합쳤다.
// 표정(mood)으로 화면의 분위기를 전한다: 반가움·칭찬·생각·실수.
// 꾸밈 그림이라 화면 읽기 프로그램에는 숨긴다(aria-hidden). 뜻은 늘 글자로 함께 보여 준다.

export type MascotMood = 'happy' | 'wave' | 'cheer' | 'think' | 'oops';

const INK = '#2b2119';
const CUP = '#fffaf2';
const COFFEE = '#8a5a2b';
const BLUSH = '#ffb4a2';
const LEAF = 'var(--coach-leaf, #6cc070)';
const LEAF_LINE = 'var(--coach, #1b6e50)';
const BAND = 'var(--go, #ffb224)';

type Props = { mood?: MascotMood; size?: string; className?: string; bob?: boolean };

export function Mascot({ mood = 'happy', size = '3em', className = '', bob = false }: Props) {
  return (
    <svg className={`mascot mascot-${mood}${bob ? ' mascot-bob' : ''} ${className}`} width={size} height={size}
      viewBox="0 0 120 120" aria-hidden focusable="false">
      {/* 그림자 */}
      <ellipse cx="60" cy="113" rx="28" ry="4.5" fill="rgba(43,33,25,.12)" />

      {/* 팔 (몸통 뒤) */}
      <Arms mood={mood} />

      {/* 손잡이 */}
      <path d="M90 58c13-1 15 21 1 23" fill="none" stroke={INK} strokeWidth="3.5" strokeLinecap="round" />

      {/* 몸통: 아래로 살짝 좁아지는 컵 */}
      <path d="M28 47h64l-5.6 49.5A11 11 0 0 1 75.5 106h-31A11 11 0 0 1 33.6 96.5z"
        fill={CUP} stroke={INK} strokeWidth="3.5" strokeLinejoin="round" />
      {/* 꿀색 컵 띠 */}
      <path d="M32.3 83h55.4l-1.4 12H33.7z" fill={BAND} />
      <path d="M28 47h64l-5.6 49.5A11 11 0 0 1 75.5 106h-31A11 11 0 0 1 33.6 96.5z"
        fill="none" stroke={INK} strokeWidth="3.5" strokeLinejoin="round" />

      {/* 컵 위: 테두리와 커피 */}
      <ellipse cx="60" cy="47" rx="32" ry="7" fill={CUP} stroke={INK} strokeWidth="3.5" />
      <ellipse cx="60" cy="47.5" rx="25.5" ry="4" fill={COFFEE} />

      {/* 새싹 */}
      <path d="M60 46V30" stroke={LEAF_LINE} strokeWidth="3.2" strokeLinecap="round" />
      <path d="M60 34c-2.5-8-10.5-11-17-9 1.5 7 8.5 11 17 9z" fill={LEAF} stroke={LEAF_LINE} strokeWidth="2.2" strokeLinejoin="round" />
      <path d="M60 30c2-9.5 10.5-13 18-11-1.5 8-9.5 12.5-18 11z" fill={LEAF} stroke={LEAF_LINE} strokeWidth="2.2" strokeLinejoin="round" />

      {/* 볼 */}
      <ellipse cx="41" cy="72" rx="5.5" ry="3.2" fill={BLUSH} opacity=".85" />
      <ellipse cx="79" cy="72" rx="5.5" ry="3.2" fill={BLUSH} opacity=".85" />

      <Face mood={mood} />
      {mood === 'cheer' && <Sparkles />}
      {mood === 'oops' && <path d="M97 32c3 5 5 8 5 10.5a5 5 0 0 1-10 0c0-2.5 2-5.5 5-10.5z" fill="#8cc4f2" stroke={INK} strokeWidth="2" />}
      {mood === 'think' && <text x="94" y="34" fontSize="20" fontWeight="900" fill={LEAF_LINE} fontFamily="system-ui, sans-serif">?</text>}
    </svg>
  );
}

function Face({ mood }: { mood: MascotMood }) {
  const line = { fill: 'none', stroke: INK, strokeWidth: 3.2, strokeLinecap: 'round' as const, strokeLinejoin: 'round' as const };
  const dotEyes = (dx = 0, dy = 0) => (
    <>
      <circle cx={48 + dx} cy={63 + dy} r="3.8" fill={INK} />
      <circle cx={72 + dx} cy={63 + dy} r="3.8" fill={INK} />
      <circle cx={49.3 + dx} cy={61.6 + dy} r="1.2" fill="#fff" />
      <circle cx={73.3 + dx} cy={61.6 + dy} r="1.2" fill="#fff" />
    </>
  );
  switch (mood) {
    case 'cheer':
      return (
        <>
          <path d="M43 64q5-6 10 0M67 64q5-6 10 0" {...line} />
          <path d="M52 70h16q-1.5 9-8 9t-8-9z" fill="#c9503a" stroke={INK} strokeWidth="3" strokeLinejoin="round" />
        </>
      );
    case 'wave':
      return (
        <>
          {dotEyes()}
          <path d="M53 70q7 8 14 0" {...line} />
        </>
      );
    case 'think':
      return (
        <>
          {dotEyes(-1.5, -2)}
          <path d="M55 73h8" {...line} />
        </>
      );
    case 'oops':
      return (
        <>
          <path d="M42.5 58.5l8-2.5M77.5 58.5l-8-2.5" {...line} strokeWidth={2.6} />
          {dotEyes(0, 1)}
          <path d="M53 74.5q3.5-3 7 0t7 0" {...line} />
        </>
      );
    default:
      return (
        <>
          {dotEyes()}
          <path d="M54 70q6 6 12 0" {...line} />
        </>
      );
  }
}

function Arms({ mood }: { mood: MascotMood }) {
  const arm = { fill: 'none', stroke: INK, strokeWidth: 3.5, strokeLinecap: 'round' as const };
  const hand = (x: number, y: number) => <circle cx={x} cy={y} r="4.6" fill={CUP} stroke={INK} strokeWidth="3" />;
  switch (mood) {
    case 'wave':
      return <g className="mascot-wave-arm"><path d="M31 72q-11-4-13-17" {...arm} />{hand(18, 53)}</g>;
    case 'cheer':
      return (
        <>
          <path d="M31 70q-12-6-12-20" {...arm} />{hand(19, 48)}
          <path d="M89 66q12-8 13-22" {...arm} />{hand(102, 42)}
        </>
      );
    case 'think':
      return <><path d="M32 86q-8 2-4 -10" {...arm} />{hand(29, 76)}</>;
    case 'oops':
      return <><path d="M31 74q-10 0-13 10" {...arm} />{hand(17, 86)}</>;
    default:
      return <><path d="M32 80q-9 3-11 11" {...arm} />{hand(20, 93)}</>;
  }
}

function Sparkles() {
  const star = (x: number, y: number, s: number, c: string) => (
    <path transform={`translate(${x} ${y}) scale(${s})`} d="M0-6L1.6-1.6 6 0 1.6 1.6 0 6-1.6 1.6-6 0-1.6-1.6z" fill={c} />
  );
  return <>{star(14, 30, 1.2, BAND)}{star(106, 22, 1, LEAF)}{star(24, 14, .8, '#ef7a5a')}</>;
}
