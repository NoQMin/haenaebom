import { useLayoutEffect, useRef } from 'react';
import { CoachPanel, InterventionOverlay, MissionBanner, TargetPulse } from './Coach';
import { ErrorPanel, IdleGuard, Loading, ToastView, Toolbar } from './common';
import { ConfirmScreen } from './ConfirmScreen';
import { DemoPlayer } from './DemoPlayer';
import { MenuScreen } from './MenuScreen';
import { DineScreen, PayScreen, PointsScreen } from './OrderScreens';
import { MissionIntroScreen, MissionListScreen, MissionResultScreen } from './MissionScreens';
import { StartScreen } from './StartScreen';
import { KioskProvider, useKiosk } from './store';
import { L } from '../lib/i18n';

function Screen() {
  const { view, menu, menuError, loadMenu } = useKiosk();
  const needsMenu = view.screen === 'dine' || view.screen === 'menu' || view.screen === 'confirm' || view.screen === 'pay';
  if (needsMenu && !menu) {
    return menuError
      ? <ErrorPanel text={menuError} onRetry={loadMenu} />
      : <Loading text={L('메뉴를 불러오는 중이에요…', 'Loading the menu…')} />;
  }
  switch (view.screen) {
    case 'start': return <StartScreen />;
    case 'missions': return <MissionListScreen />;
    case 'missionIntro': return <MissionIntroScreen />;
    case 'dine': return <DineScreen />;
    case 'menu': return <MenuScreen />;
    case 'confirm': return <ConfirmScreen />;
    case 'points': return <PointsScreen />;
    case 'pay': return <PayScreen />;
    case 'missionResult': return <MissionResultScreen />;
  }
}

function Shell() {
  const { demoRun, view } = useKiosk();
  const rootRef = useRef<HTMLDivElement>(null);

  // 도구 막대 높이 → CSS 변수 (머리·시트·모달이 도구 막대 아래에 오도록)
  useLayoutEffect(() => {
    const tb = rootRef.current?.querySelector<HTMLElement>('.toolbar');
    if (!tb) return;
    const set = () => document.documentElement.style.setProperty('--tb-h', `${tb.offsetHeight}px`);
    set();
    const ro = new ResizeObserver(set);
    ro.observe(tb);
    return () => ro.disconnect();
  }, []);

  // 화면이 바뀌면 맨 위로
  useLayoutEffect(() => { window.scrollTo(0, 0); }, [view.screen]);

  const cls = ['kiosk', `screen-${view.screen}`];
  if (demoRun) cls.push('demo-running');

  return (
    <div ref={rootRef} className={cls.join(' ')}>
      <Toolbar />
      <div className="kiosk-head">
        <MissionBanner />
        <CoachPanel />
      </div>
      <main className="kiosk-main">
        <Screen />
      </main>
      <TargetPulse />
      <InterventionOverlay />
      <DemoPlayer />
      <ToastView />
      <IdleGuard />
    </div>
  );
}

export function KioskApp() {
  return (
    <KioskProvider>
      <Shell />
    </KioskProvider>
  );
}
