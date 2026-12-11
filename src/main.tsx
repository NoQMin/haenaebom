import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { HashRouter, Route, Routes } from 'react-router-dom';
import { KioskApp } from './kiosk/KioskApp';
import { fitToScreen } from './lib/screenFit';
import './styles.css';

fitToScreen();
window.addEventListener('resize', fitToScreen);

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <HashRouter>
      <Routes>
        <Route path="*" element={<KioskApp />} />
      </Routes>
    </HashRouter>
  </StrictMode>,
);
