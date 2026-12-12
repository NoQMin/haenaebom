// 선 아이콘 모음 (24×24, 둥근 선). 이모지는 기기마다 모양이 달라서 화면 틀에는 이것을 쓴다.
import type { ReactNode } from 'react';

const P: Record<string, ReactNode> = {
  sound: <><path d="M11 5 6 9H3v6h3l5 4V5z" /><path d="M15.5 8.5a5 5 0 0 1 0 7" /><path d="M18.5 5.5a9 9 0 0 1 0 13" /></>,
  mute: <><path d="M11 5 6 9H3v6h3l5 4V5z" /><path d="m22 9-6 6" /><path d="m16 9 6 6" /></>,
  home: <><path d="M3 10.5 12 3l9 7.5" /><path d="M5 9.5V20a1 1 0 0 0 1 1h4v-6h4v6h4a1 1 0 0 0 1-1V9.5" /></>,
  bulb: <><path d="M9 18h6" /><path d="M10 21.5h4" /><path d="M12 2.5a6.5 6.5 0 0 0-3.8 11.8c.5.4.8 1 .8 1.6V16h6v-.1c0-.6.3-1.2.8-1.6A6.5 6.5 0 0 0 12 2.5z" /></>,
  eye: <><path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z" /><circle cx="12" cy="12" r="3" /></>,
  play: <path d="M7 4.5v15a.8.8 0 0 0 1.2.7l12-7.5a.8.8 0 0 0 0-1.4l-12-7.5A.8.8 0 0 0 7 4.5z" />,
  pause: <><rect x="6" y="4.5" width="4" height="15" rx="1" /><rect x="14" y="4.5" width="4" height="15" rx="1" /></>,
  replay: <><path d="M3 12a9 9 0 1 0 2.6-6.4L3 8" /><path d="M3 3v5h5" /></>,
  skip: <><path d="M5 5v14l10-7z" /><path d="M19 5v14" /></>,
  mic: <><rect x="9" y="2.5" width="6" height="12" rx="3" /><path d="M19 10.5a7 7 0 0 1-14 0" /><path d="M12 17.5V21" /></>,
  check: <path d="M20 6.5 9.5 17 4 11.5" />,
  right: <><path d="M5 12h14" /><path d="m13 5 7 7-7 7" /></>,
  left: <><path d="M19 12H5" /><path d="m11 5-7 7 7 7" /></>,
  chevron: <path d="m9 5.5 6.5 6.5L9 18.5" />,
  cart: <><path d="M3 3.5h2.2l2.4 11.1a1.5 1.5 0 0 0 1.5 1.2h8.6a1.5 1.5 0 0 0 1.5-1.1L21 7.5H6.1" /><circle cx="9.5" cy="20" r="1.4" /><circle cx="17.5" cy="20" r="1.4" /></>,
  bag: <><path d="M5 7.5h14l-1 12.6a1.5 1.5 0 0 1-1.5 1.4h-9a1.5 1.5 0 0 1-1.5-1.4z" /><path d="M8.5 10V6.5a3.5 3.5 0 0 1 7 0V10" /></>,
  cup: <><path d="M4 9h13v6.5A5.5 5.5 0 0 1 11.5 21h-2A5.5 5.5 0 0 1 4 15.5z" /><path d="M17 11h1.5a2.75 2.75 0 0 1 0 5.5H17" /><path d="M8 2.5c-.8 1 .8 2-.1 3.4" /><path d="M12.5 2.5c-.8 1 .8 2-.1 3.4" /></>,
  card: <><rect x="2.5" y="5" width="19" height="14" rx="2.5" /><path d="M2.5 10h19" /><path d="M6.5 15h4" /></>,
  phone: <><rect x="6" y="2.5" width="12" height="19" rx="2.5" /><path d="M10.5 18h3" /><path d="M9.5 7h5v5h-5z" /></>,
  star: <path d="m12 3 2.7 5.6 6.1.9-4.4 4.3 1 6.1L12 17l-5.4 2.9 1-6.1-4.4-4.3 6.1-.9z" />,
  skipArrow: <><circle cx="12" cy="12" r="9" /><path d="M8 12h8" /><path d="m12.5 8.5 3.5 3.5-3.5 3.5" /></>,
  close: <><path d="M18 6 6 18" /><path d="m6 6 12 12" /></>,
  alert: <><circle cx="12" cy="12" r="9.5" /><path d="M12 7.5v5.5" /><path d="M12 16.5h.01" /></>,
  together: <><circle cx="9" cy="7.5" r="3.5" /><path d="M2.5 20.5v-1a5 5 0 0 1 5-5h3a5 5 0 0 1 5 5v1" /><path d="M16 4.2a3.5 3.5 0 0 1 0 6.6" /><path d="M18.5 14.6a5 5 0 0 1 3 4.4v1.5" /></>,
  solo: <><circle cx="12" cy="7.5" r="4" /><path d="M4.5 21v-1a6 6 0 0 1 6-6h3a6 6 0 0 1 6 6v1" /></>,
  note: <><rect x="8" y="2.5" width="8" height="4" rx="1" /><path d="M16 4.5h2a2 2 0 0 1 2 2V20a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6.5a2 2 0 0 1 2-2h2" /><path d="M8.5 12h7" /><path d="M8.5 16.5h5" /></>,
  chat: <path d="M21 11.5a8.4 8.4 0 0 1-12.3 7.5L3 21l1.9-5.4A8.4 8.4 0 1 1 21 11.5z" />,
  hand: <path d="M18 11V6.5a1.75 1.75 0 0 0-3.5 0V11m0-1.5v-5a1.75 1.75 0 0 0-3.5 0v5m0 0V5.5a1.75 1.75 0 0 0-3.5 0V14m11-3v4a7 7 0 0 1-7 7h-.6a7 7 0 0 1-5.4-2.6L3.6 17a1.8 1.8 0 0 1 2.8-2.3L7.5 16" />,
  sparkle: <><path d="M12 3v3" /><path d="M12 18v3" /><path d="M3 12h3" /><path d="M18 12h3" /><path d="m5.6 5.6 2.1 2.1" /><path d="m16.3 16.3 2.1 2.1" /><path d="m5.6 18.4 2.1-2.1" /><path d="m16.3 7.7 2.1-2.1" /></>,
  retry: <><path d="M20 11a8 8 0 1 0-2.3 5.7" /><path d="M20 4.5V11h-6.5" /></>,
  wifiOff: <><path d="M2 2l20 20" /><path d="M8.5 16.5a5 5 0 0 1 7 0" /><path d="M5 12.6a10 10 0 0 1 4.2-2.4" /><path d="M14.8 10.2A10 10 0 0 1 19 12.6" /><path d="M12 20h.01" /></>,
};

export type IconName = keyof typeof P;

export function Icon({ name, size = '1em', className = '', fill = false }: { name: IconName; size?: string | number; className?: string; fill?: boolean }) {
  return (
    <svg className={`ico ${className}`} width={size} height={size} viewBox="0 0 24 24" aria-hidden focusable="false"
      fill={fill ? 'currentColor' : 'none'} stroke="currentColor" strokeWidth={2} strokeLinecap="round" strokeLinejoin="round">
      {P[name]}
    </svg>
  );
}

/** 해내봄 로고: 꿀색 동그라미 안에 컵과 새싹 */
export function BrandMark({ size = '1.9em' }: { size?: string }) {
  return (
    <svg className="brand-mark" width={size} height={size} viewBox="0 0 40 40" aria-hidden focusable="false">
      <circle cx="20" cy="20" r="20" fill="var(--go)" />
      <path d="M11 17h15v5.5a6.5 6.5 0 0 1-6.5 6.5h-2a6.5 6.5 0 0 1-6.5-6.5z" fill="var(--ink)" />
      <path d="M26 19h1.2a2.8 2.8 0 0 1 0 5.6H25.6" fill="none" stroke="var(--ink)" strokeWidth="2.2" strokeLinecap="round" />
      <path d="M18.5 16.5c0-3 1.4-5.4 4.6-6.4.2 3.2-1.6 5.6-4.6 6.4z" fill="var(--coach-leaf)" />
      <path d="M18.5 16.5c-.3-2.2-1.6-3.6-3.7-4 .1 2.2 1.4 3.6 3.7 4z" fill="var(--coach-leaf)" />
    </svg>
  );
}
