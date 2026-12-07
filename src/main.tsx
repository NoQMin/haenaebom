import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { HashRouter, Route, Routes } from 'react-router-dom';
import { KioskApp } from './kiosk/KioskApp';
import './styles.css';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <HashRouter>
      <Routes>
        <Route path="*" element={<KioskApp />} />
      </Routes>
    </HashRouter>
  </StrictMode>,
);
