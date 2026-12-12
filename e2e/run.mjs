// 실제 서버로 도는 브라우저 시험 (헤드리스 크롬 CDP). 의존성 없음 (Node 22+의 WebSocket 사용).
//   node e2e/run.mjs <앱 주소>            예: node e2e/run.mjs http://localhost:5173
//   CHROME_PATH 환경 변수로 크롬 위치를 지정할 수 있다.
import { spawn } from 'node:child_process';
import { existsSync, mkdtempSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const APP = process.argv[2] ?? 'http://localhost:5173';
const PORT = 9333 + Math.floor(Math.random() * 500);

function findChrome() {
  const c = [
    process.env.CHROME_PATH,
    'C:/Program Files/Google/Chrome/Application/chrome.exe',
    'C:/Program Files (x86)/Google/Chrome/Application/chrome.exe',
    'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
    '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',
    '/usr/bin/google-chrome', '/usr/bin/chromium', '/usr/bin/chromium-browser',
  ].filter(Boolean);
  const found = c.find((p) => existsSync(p));
  if (!found) throw new Error('크롬을 찾지 못했어요. CHROME_PATH를 지정해 주세요.');
  return found;
}

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

async function main() {
  const profile = mkdtempSync(join(tmpdir(), 'kiosk-e2e-'));
  const chrome = spawn(findChrome(), [
    '--headless=new', `--remote-debugging-port=${PORT}`, `--user-data-dir=${profile}`,
    '--no-first-run', '--no-default-browser-check', '--mute-audio', '--window-size=800,1100', 'about:blank',
  ], { stdio: 'ignore' });

  let version;
  for (let i = 0; i < 50 && !version; i++) {
    try { version = await (await fetch(`http://127.0.0.1:${PORT}/json/version`)).json(); } catch { await sleep(200); }
  }
  if (!version) throw new Error('크롬 디버깅 포트에 연결하지 못했어요.');
  const target = await (await fetch(`http://127.0.0.1:${PORT}/json/new?about:blank`, { method: 'PUT' })).json();
  const ws = new WebSocket(target.webSocketDebuggerUrl);
  await new Promise((res, rej) => { ws.onopen = res; ws.onerror = rej; });

  let id = 0;
  const pending = new Map();
  const consoleErrors = [];
  ws.onmessage = (ev) => {
    const msg = JSON.parse(ev.data);
    if (msg.id && pending.has(msg.id)) {
      const { resolve, reject } = pending.get(msg.id);
      pending.delete(msg.id);
      if (msg.error) reject(new Error(msg.error.message)); else resolve(msg.result);
    } else if (msg.method === 'Runtime.consoleAPICalled' && msg.params.type === 'error') {
      consoleErrors.push(msg.params.args.map((a) => a.value ?? a.description).join(' '));
    } else if (msg.method === 'Runtime.exceptionThrown') {
      consoleErrors.push(msg.params.exceptionDetails.exception?.description ?? msg.params.exceptionDetails.text);
    }
  };
  const send = (method, params = {}) => new Promise((resolve, reject) => {
    id += 1; pending.set(id, { resolve, reject }); ws.send(JSON.stringify({ id, method, params }));
  });
  const evaluate = async (expr) => {
    const r = await send('Runtime.evaluate', { expression: `(async () => { ${expr} })()`, awaitPromise: true, returnByValue: true });
    if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description ?? r.exceptionDetails.text);
    return r.result.value;
  };

  await send('Runtime.enable');
  await send('Page.enable');
  await send('Emulation.setDeviceMetricsOverride', { width: 800, height: 1100, deviceScaleFactor: 1, mobile: false });
  await send('Page.navigate', { url: APP });
  await sleep(2500);

  // 페이지 안에서 쓰는 도우미
  await evaluate(`
    window.__t = {
      sleep: (ms) => new Promise((r) => setTimeout(r, ms)),
      q: (s) => document.querySelector(s),
      d: (t) => document.querySelector('[data-demo="' + CSS.escape(t) + '"]'),
      btn: (t) => [...document.querySelectorAll('button')].find((b) => b.textContent.includes(t)),
      async until(fn, ms = 30000) { const s = Date.now(); while (Date.now() - s < ms) { const v = fn(); if (v) return v; await this.sleep(200); } throw new Error('기다리다 시간 초과: ' + fn); },
      async tap(t) { const el = await this.until(() => this.d(t)); el.click(); await this.sleep(250); },
      async click(text) { const el = await this.until(() => this.btn(text)); el.click(); await this.sleep(300); },
      text: (s) => document.querySelector(s)?.innerText ?? '',
    };
    try { localStorage.clear(); } catch {}
    return true;
  `);

  const results = [];
  const check = (name, ok, info = '') => { results.push({ name, ok }); console.log(`${ok ? '✅' : '❌'} ${name}${info ? ' — ' + info : ''}`); };

  // ---------- 도움 받으며 연습 (m1) ----------
  console.log('\n[도움 받으며 연습 · m1 아이스 아메리카노 1잔]');
  const a = await evaluate(`
    const t = window.__t;
    await t.click('연습 시작하기');
    await t.until(() => document.querySelectorAll('.mission-card').length >= 20);
    const count = document.querySelectorAll('.mission-card').length;
    await t.click('아이스 아메리카노 1잔');
    await t.click('도움 받으며 연습'); await t.tap('dine:dine_in');
    await t.tap('menu:americano'); await t.tap('option:temp:ice'); await t.tap('qty:plus'); await t.tap('add-to-cart');
    await t.until(() => t.q('.iv-card'), 40000);
    const ivText = t.text('.iv-mistake') || t.text('.iv-say');
    const before = t.text('.cart-toggle');
    t.d('menu:americano')?.click(); await t.sleep(200);
    const blocked = !t.q('.sheet') && t.text('.cart-toggle') === before;
    // 시범 재생
    await t.until(() => t.q('.demo-caption'), 15000);
    let important = false, sandbox1 = false;
    while (t.q('.demo-caption')) {
      if (t.text('.demo-caption').includes('여기가 중요해요')) important = true;
      if (t.text('.cart-toggle').includes('1잔')) sandbox1 = true;
      await t.sleep(200);
    }
    await t.sleep(400);
    const restored = t.text('.cart-toggle').includes('2잔');
    const pulse = !!t.q('.target-pulse');
    const pulseOnMinus = (() => { const p = t.q('.target-pulse')?.getBoundingClientRect(); const m = t.q('[data-demo^="cart:minus:americano."][data-demo$=".temp-ice"]')?.getBoundingClientRect(); return !!(p && m && Math.abs((p.x + p.width/2) - (m.x + m.width/2)) < 4); })();
    // 줄 이름에는 서버가 아는 기본 옵션(크기·샷·시럽)도 들어간다
    await t.tap(t.q('[data-demo^="cart:minus:americano."][data-demo$=".temp-ice"]')?.dataset.demo ?? 'cart:minus:americano.temp-ice');
    const good = (t.text('.toast-wrap')).includes('잘하셨어요');
    const pulseGone = !t.q('.target-pulse');
    await t.sleep(5000);
    const noIv = !t.q('.iv-card');
    // 힌트 1 → 2 → 3
    const hint = async () => { t.q('.hint-btn').click(); await t.sleep(300); await t.until(() => !t.q('.tone-loading'), 30000); await t.sleep(500); };
    await hint();
    const h1 = { tag: t.text('.coach-tag'), pulse: !!t.q('.target-pulse') };
    await hint();
    const h2 = { tag: t.text('.coach-tag'), pulse: !!t.q('.target-pulse') };
    t.q('.hint-btn').click();
    await t.until(() => t.q('.demo-caption'), 30000);
    await t.until(() => !t.q('.demo-caption'), 60000);
    await t.sleep(500);
    const h3 = { tag: t.text('.coach-tag'), pulse: !!t.q('.target-pulse') };
    await t.tap('cart:checkout'); await t.tap('upsell:no');
    await t.tap('confirm:submit'); await t.tap('points:skip'); await t.tap('pay:card'); await t.tap('pay:submit');
    await t.until(() => t.q('.result-screen'), 30000);
    return { count, ivText, blocked, important, sandbox1, restored, pulse, pulseOnMinus, good, pulseGone, noIv, h1, h2, h3, result: t.text('.result-screen') };
  `);
  check('미션 20개', a.count === 20, String(a.count));
  check('2잔 담기 → 개입 창 + 실수 문장', !!a.ivText, a.ivText);
  check('개입 중 입력 막힘', a.blocked);
  check('시범: 샌드박스 2잔 → 1잔', a.sandbox1);
  check('시범: "여기가 중요해요"', a.important);
  check('시범 뒤 2잔으로 복원', a.restored);
  check('빼기 버튼 깜빡임', a.pulse && a.pulseOnMinus);
  check('직접 빼기 → 깜빡임 해제 + 잘하셨어요', a.good && a.pulseGone);
  check('이후 개입 없음', a.noIv);
  check('힌트 1단계 (강조 없음)', a.h1.tag.includes('1단계') && !a.h1.pulse, a.h1.tag);
  check('힌트 2단계 (버튼 강조)', a.h2.tag.includes('2단계') && a.h2.pulse, a.h2.tag);
  check('힌트 3단계 (시범 → 복원 + 강조)', a.h3.tag.includes('이제 직접') && a.h3.pulse, a.h3.tag);
  check('성공 화면 + 주문번호', /주문번호\s*\d+번/.test(a.result));
  check('요약 "도전 1번, 힌트 3번"', /도전\s*1번/.test(a.result) && /힌트\s*3번/.test(a.result));

  // ---------- 혼자 해 보기 (m1) ----------
  console.log('\n[혼자 해 보기 · m1]');
  const b = await evaluate(`
    const t = window.__t;
    await t.click('미션 목록으로');
    await t.until(() => document.querySelectorAll('.mission-card').length >= 20);
    await t.click('아이스 아메리카노 1잔');
    await t.click('혼자 해 보기'); await t.tap('dine:dine_in');
    await t.tap('menu:americano'); await t.tap('option:temp:ice'); await t.tap('qty:plus'); await t.tap('add-to-cart');
    await t.sleep(8000);
    const noIv = !t.q('.iv-card');
    await t.tap('cart:checkout'); await t.tap('upsell:no');
    await t.tap('confirm:submit'); await t.tap('points:skip'); await t.tap('pay:card'); await t.tap('pay:submit');
    await t.until(() => t.q('.result-screen.fail'), 30000);
    const fail = t.text('.result-screen');
    await t.until(() => t.q('.demo-caption'), 30000);
    const full = t.text('.demo-caption').includes('처음부터 끝까지');
    await t.until(() => !t.q('.demo-caption'), 90000);
    await t.sleep(500);
    await t.tap('dine:dine_in');
    const emptyMenu = !!t.q('.menu-screen') && t.text('.cart-toggle').includes('0잔');
    const tryNow = t.text('.coach-panel').includes('이제 직접 해 보세요');
    await t.click('말로 물어보기');
    const inp = t.q('.ask-input');
    Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value').set.call(inp, '아메리카노는 어디 있어요?');
    inp.dispatchEvent(new Event('input', { bubbles: true }));
    await t.sleep(100);
    t.q('.ask-row button[type=submit]').click();
    await t.sleep(300);
    await t.until(() => !t.q('.tone-loading'), 30000);
    await t.sleep(500);
    const answer = { tag: t.text('.coach-tag'), text: t.text('.coach-text'), pulse: !!t.q('.target-pulse') };
    await t.tap('menu:americano'); await t.tap('option:temp:ice'); await t.tap('add-to-cart');
    await t.tap('cart:checkout'); await t.tap('upsell:no'); await t.tap('confirm:submit'); await t.tap('points:skip'); await t.tap('pay:card'); await t.tap('pay:submit');
    await t.until(() => t.q('.result-screen.success'), 30000);
    return { noIv, fail, full, emptyMenu, tryNow, answer, result: t.text('.result-screen') };
  `);
  check('2잔을 담아도 개입 없음', b.noIv);
  check('실패 화면 + 틀린 점', b.fail.includes('아쉬워요') && b.fail.split('\n').length > 3);
  check('전체 시범 자동 시작·종료', b.full);
  check('빈 장바구니 메뉴 화면 + "이제 직접 해 보세요"', b.emptyMenu && b.tryNow);
  check('글자로 질문 → 답 + 버튼 강조', b.answer.tag.includes('답변') && !!b.answer.text && b.answer.pulse, b.answer.text.slice(0, 40));
  check('재도전 성공, 요약 "도전 2번"', /도전\s*2번/.test(b.result));

  check('콘솔 오류 0개', consoleErrors.length === 0, consoleErrors.slice(0, 3).join(' / '));

  ws.close();
  chrome.kill();
  await sleep(300);
  try { rmSync(profile, { recursive: true, force: true }); } catch { /* 무시 */ }
  const failed = results.filter((r) => !r.ok);
  console.log(`\n${results.length - failed.length}/${results.length} 통과`);
  process.exit(failed.length ? 1 : 0);
}

main().catch((e) => { console.error('❌ 시험 실패:', e.message); process.exit(1); });
