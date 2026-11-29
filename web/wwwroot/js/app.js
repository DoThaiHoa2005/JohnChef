/* JOHN CHEF — core: api, offline outbox, realtime (SSE), UI helpers */
(() => {
const $ = (s, r = document) => r.querySelector(s), $$ = (s, r = document) => [...r.querySelectorAll(s)];
const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
const nf = new Intl.NumberFormat('vi-VN'), nf2 = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 2 });
const money = n => nf.format(Math.round(+n || 0)) + 'đ', num = n => nf2.format(+n || 0);
const dt = (s, o) => s ? new Date(s).toLocaleString('vi-VN', o || { day: '2-digit', month: '2-digit', hour: '2-digit', minute: '2-digit' }) : '';
const date = s => s ? new Date(String(s).length <= 10 ? s + 'T00:00:00' : s).toLocaleDateString('vi-VN') : '';
const uid = () => (crypto.randomUUID ? crypto.randomUUID() : Date.now().toString(36) + Math.random().toString(36).slice(2)).replace(/-/g, '').slice(0, 32);
const debounce = (f, ms = 250) => { let t; return (...a) => { clearTimeout(t); t = setTimeout(() => f(...a), ms); }; };
const todayStr = (d = new Date()) => new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 10);

/* ---------- event bus ---------- */
const bus = { m: {}, on(t, f) { (this.m[t] ||= []).push(f); }, emit(t, d) { (this.m[t] || []).forEach(f => { try { f(d); } catch (e) { console.error(e); } }); } };

/* ---------- IndexedDB outbox (hàng đợi thao tác khi mất mạng) ---------- */
const idb = () => new Promise((res, rej) => { const r = indexedDB.open('jc', 1); r.onupgradeneeded = () => r.result.createObjectStore('outbox', { keyPath: 'id' }); r.onsuccess = () => res(r.result); r.onerror = () => rej(r.error); });
async function ob(mode, fn) { const db = await idb(); return new Promise((res, rej) => { const t = db.transaction('outbox', mode); const rq = fn(t.objectStore('outbox')); t.oncomplete = () => res(rq && rq.result); t.onerror = () => rej(t.error); }); }
const obAll = () => ob('readonly', s => s.getAll()).then(r => r || []).catch(() => []);
const obPut = it => ob('readwrite', s => s.put(it)), obDel = id => ob('readwrite', s => s.delete(id));

let online = true, syncing = false, printing = false;
/* Kiểm tra mạng THẬT bằng /healthz (navigator.onLine hay báo sai trên Windows/VPN/Docker) */
async function ping() {
  for (let i = 0; i < 2; i++) {   // thử 2 lần (10s mỗi lần) để server khởi động chậm không bị coi là mất mạng
    try { const c = new AbortController(), t = setTimeout(() => c.abort(), 10000); const r = await fetch('/healthz?_=' + Date.now(), { cache: 'no-store', signal: c.signal }); clearTimeout(t); if (r.ok) return true; }
    catch { }
    if (i === 0) await new Promise(r => setTimeout(r, 1200));
  }
  return false;
}
async function checkNet() { if (printing) return online; const was = online; online = await ping(); updateNet(); if (online && !was) { sync(); bus.emit('online'); } return online; }
async function updateNet() {
  const n = $('#net'); if (!n) return;
  const c = (await obAll()).length;
  n.className = 'net' + (online ? '' : ' off');
  n.innerHTML = `<i></i><span class="nt">${online ? 'Trực tuyến' : 'Ngoại tuyến'}${c ? ` · ${c} chờ đồng bộ` : ''}</span>`;
}
async function sync(force) {
  if (syncing || (force !== true && !pref('autosync', true))) return; syncing = true; let did = 0;
  try {
    const items = (await obAll()).sort((a, b) => a.ts - b.ts);
    for (const it of items) {
      try {
        const r = await fetch(it.url, { method: it.method, headers: { 'X-JC': '1', 'Content-Type': 'application/json' }, body: JSON.stringify(it.body), credentials: 'same-origin' });
        if (r.status === 401 || r.status >= 500) break;
        await obDel(it.id); did++;
        if (!r.ok) { const d = await r.json().catch(() => ({})); toast('Thao tác offline bị từ chối: ' + (d.error || r.status), 'err'); }
      } catch { break; }
    }
  } finally { syncing = false; await updateNet(); if (did) { toast(`Đã đồng bộ ${did} thao tác offline`, 'ok'); bus.emit('synced'); } }
}
window.addEventListener('online', checkNet); window.addEventListener('offline', checkNet);
document.addEventListener('visibilitychange', () => { if (!document.hidden) checkNet(); });
setInterval(async () => { const n = (await obAll()).length; if (!online || n) checkNet().then(() => { if (online && n && pref('autosync', true)) sync(); }); }, 15000);

/* ---------- API ---------- */
async function api(url, o = {}) {
  const opt = { method: o.method || (o.body !== undefined ? 'POST' : 'GET'), headers: { 'X-JC': '1' }, credentials: 'same-origin' };
  if (o.body !== undefined) { opt.body = JSON.stringify(o.body); opt.headers['Content-Type'] = 'application/json'; }
  let r;
  try { r = await fetch(url, opt); }
  catch (e) { if (await ping()) { try { r = await fetch(url, opt); } catch { r = null; } } }   // lỗi thoáng qua: kiểm tra mạng thật rồi thử lại 1 lần
  if (r && r.headers.get('x-sw-cache')) { online = false; updateNet(); }                      // dữ liệu từ bản lưu → thực sự offline
  else if (r) { if (!online) { online = true; updateNet(); sync(); bus.emit('online'); } }
  else {
    online = false; updateNet();
    if (o.queue && opt.method !== 'GET') {
      const id = o.body?.clientId || uid(); await obPut({ id, url, method: opt.method, body: o.body, ts: Date.now() }); updateNet();
      return { queued: true, ok: true };
    }
    throw Object.assign(new Error('Không kết nối được tới máy chủ'), { offline: true });
  }
  if (r.status === 401) { location.href = '/dang-nhap?returnUrl=' + encodeURIComponent(location.pathname); throw new Error('401'); }
  const d = (r.headers.get('content-type') || '').includes('json') ? await r.json() : null;
  if (r.status === 503 && d?.error === 'offline') throw Object.assign(new Error('Đang ngoại tuyến và chưa có dữ liệu lưu sẵn'), { offline: true });
  if (!r.ok) throw Object.assign(new Error(d?.error || 'Lỗi ' + r.status), { status: r.status });
  return d;
}

/* ---------- Tùy chọn người dùng (lưu trên thiết bị) ---------- */
const pref = (k, d = true) => { try { const v = localStorage.getItem('jc_' + k); if (v == null) return d; if (v === '1') return true; if (v === '0') return false; return JSON.parse(v); } catch { return d; } };
const setPref = (k, v) => { try { localStorage.setItem('jc_' + k, typeof v === 'boolean' ? (v ? '1' : '0') : JSON.stringify(v)); } catch { } };
let actx; function beep() { try { actx ||= new (window.AudioContext || window.webkitAudioContext)(); actx.resume(); [660, 880].forEach((f, i) => { const o = actx.createOscillator(), g = actx.createGain(); o.frequency.value = f; o.type = 'sine'; g.gain.setValueAtTime(.0001, actx.currentTime + i * .16); g.gain.exponentialRampToValueAtTime(.18, actx.currentTime + i * .16 + .02); g.gain.exponentialRampToValueAtTime(.0001, actx.currentTime + i * .16 + .15); o.connect(g).connect(actx.destination); o.start(actx.currentTime + i * .16); o.stop(actx.currentTime + i * .16 + .16); }); } catch { } }

/* ---------- UI: toast / modal / confirm ---------- */
function toast(msg, type = '') {
  let w = $('.toasts'); if (!w) { w = document.createElement('div'); w.className = 'toasts'; document.body.appendChild(w); }
  const t = document.createElement('div'); t.className = 'toast ' + type; t.textContent = msg; w.appendChild(t);
  setTimeout(() => { t.style.opacity = 0; t.style.transition = '.3s'; setTimeout(() => t.remove(), 300); }, type === 'err' ? 5000 : 2800);
}
const stack = [];
function modal(html, { cls = '', onClose } = {}) {
  const w = document.createElement('div'); w.className = 'mdl'; w.innerHTML = `<div class="mdl-b ${cls}" role="dialog" aria-modal="true">${html}</div>`;
  document.body.appendChild(w); document.documentElement.classList.add('mdl-open'); requestAnimationFrame(() => w.classList.add('on'));
  const m = { root: w, el: w.firstElementChild, close() { const i = stack.indexOf(m); if (i >= 0) stack.splice(i, 1); w.classList.remove('on'); setTimeout(() => { w.remove(); if (!stack.length) document.documentElement.classList.remove('mdl-open'); }, 200); onClose && onClose(); } };
  w.addEventListener('mousedown', e => { if (e.target === w) m.close(); });
  w.addEventListener('click', e => { if (e.target.closest('[data-x]')) m.close(); });
  stack.push(m); return m;
}
/* Xếp kết quả tìm kiếm: khớp chính xác > bắt đầu bằng > đầu từ > có chứa (không phân biệt dấu) */
const fold = s => String(s ?? '').normalize('NFD').replace(/[̀-ͯ]/g, '').replace(/đ/g, 'd').replace(/Đ/g, 'd').toLowerCase();
function rank(rows, q, keys) {
  q = fold(q).trim(); if (!q) return rows;
  const score = r => { let best = 9; for (const k of keys) { const v = fold(typeof k === 'function' ? k(r) : r[k]); const i = v.indexOf(q); if (i < 0) continue; best = Math.min(best, v === q ? 0 : i === 0 ? 1 : /\s/.test(v[i - 1]) ? 2 : 3); } return best; };
  return rows.map((r, i) => [score(r), i, r]).sort((a, b) => a[0] - b[0] || a[1] - b[1]).map(x => x[2]);
}
/* Chi tiết dạng chia đôi: bảng bên trái, panel chi tiết bên phải */
function sidePane(root) {
  const pane = root.querySelector('.dpane'); let cur = null;
  const mark = () => root.querySelectorAll('tr[data-id]').forEach(r => r.classList.toggle('sel', cur !== null && r.dataset.id === String(cur)));
  const S = {
    get cur() { return cur; },
    show(key, html) { cur = key; pane.innerHTML = html; root.classList.add('open'); mark(); },
    loading(key) { S.show(key, '<div class="dc"><div class="spin"></div></div><div class="df"><button class="btn" data-x>Đóng</button></div>'); },
    close() { cur = null; root.classList.remove('open'); mark(); },
  };
  pane.addEventListener('click', e => { if (e.target.closest('[data-x]')) S.close(); });
  new MutationObserver(mark).observe(root, { childList: true, subtree: true });
  document.addEventListener('keydown', e => { if (e.key === 'Escape' && cur !== null && !stack.length) S.close(); });
  return S;
}
document.addEventListener('keydown', e => { if (e.key === 'Escape' && stack.length) stack[stack.length - 1].close(); });
function confirmBox(msg, ok = 'Đồng ý', danger = false) {
  return new Promise(res => {
    const m = modal(`<div class="mc"><h2 style="margin-bottom:8px">Xác nhận</h2><p>${esc(msg)}</p></div><div class="mf"><button class="btn" data-x>Hủy</button><button class="btn ${danger ? 'dng' : 'pri'}" id="cfOk">${esc(ok)}</button></div>`, { onClose: () => res(false) });
    $('#cfOk', m.el).onclick = () => { res(true); stack.includes(m) && (m.root.classList.remove('on'), setTimeout(() => m.root.remove(), 200), stack.splice(stack.indexOf(m), 1)); };
  });
}

/* ---------- Helpers hiển thị ---------- */
const catEmoji = (n, ic = '') => Ico.cat(n, ic);
function food(m, cls = '') {
  const h = (m.hinh_anh || '').trim();
  if (Ico.isImg(h)) return `<div class="food t-warm ${cls}"><img src="${esc(h)}" alt="${esc(m.ten_mon)}" loading="lazy" decoding="async" onerror="JC.imgFail(this)"></div>`;
  return `<div class="food ${Ico.tint(h)} ${cls}">${Ico.foodSvg(h)}</div>`;
}
const imgFail = el => { const p = el.parentElement; if (p) p.innerHTML = Ico.foodSvg('🍽'); };
const stars = n => '★'.repeat(Math.round(n)) + '☆'.repeat(5 - Math.round(n));
function qr(text, cell = 4) { const q = qrcode(0, 'M'); q.addData(text); q.make(); return q.createSvgTag({ cellSize: cell, margin: 0, scalable: true }); }

function csv(rows, cols, name) {
  const e = v => { v = v == null ? '' : String(v); return /[",\n;]/.test(v) ? '"' + v.replace(/"/g, '""') + '"' : v; };
  const txt = '\uFEFF' + [cols.map(c => e(c[1])).join(',')].concat(rows.map(r => cols.map(c => e(typeof c[2] === 'function' ? c[2](r) : r[c[0]])).join(','))).join('\r\n');
  const a = Object.assign(document.createElement('a'), { href: URL.createObjectURL(new Blob([txt], { type: 'text/csv;charset=utf-8' })), download: name + '.csv' });
  document.body.appendChild(a); a.click(); a.remove();
}
/* In: tạm dừng ping/đồng bộ nền, chờ ảnh tải xong (tối đa 4s) rồi mới mở hộp thoại in -> không còn "bấm không phản hồi" */
const isWebView = /; wv\)|\bwv\b/i.test(navigator.userAgent);
function waitImages(ms = 4000) {
  const pend = [...document.images].filter(i => !i.complete);
  if (!pend.length) return Promise.resolve();
  return Promise.race([Promise.all(pend.map(i => new Promise(r => { i.addEventListener('load', r, { once: true }); i.addEventListener('error', r, { once: true }); }))), new Promise(r => setTimeout(r, ms))]);
}
async function printNow(after) {
  if (printing) return;
  if (isWebView) {
    try { await navigator.clipboard.writeText(location.href); } catch { }
    toast('App chưa hỗ trợ in/xuất PDF. Hãy mở link này bằng Chrome để in (đã sao chép link).', 'err'); after && after(); return;
  }
  printing = true;
  const done = () => { if (!printing) return; printing = false; window.removeEventListener('afterprint', done); after && after(); };
  window.addEventListener('afterprint', done);
  setTimeout(done, 120000);   // phòng trình duyệt không bắn afterprint
  try { await waitImages(); await new Promise(r => requestAnimationFrame(() => setTimeout(r, 60))); window.print(); } catch { done(); }
}
function printReceipt(html) {
  let p = $('#printArea'); if (!p) { p = document.createElement('div'); p.id = 'printArea'; p.className = 'print-only'; document.body.appendChild(p); }
  p.innerHTML = html; document.body.classList.add('print-receipt');
  printNow(() => document.body.classList.remove('print-receipt'));
}

/* Quét QR bằng camera (BarcodeDetector — Chrome/Android/Edge) */
async function scan() {
  if (!('BarcodeDetector' in window)) { toast('Trình duyệt chưa hỗ trợ quét QR, vui lòng nhập mã', 'warn'); return null; }
  let stream; try { stream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' } }); } catch { toast('Không mở được camera', 'err'); return null; }
  return new Promise(res => {
    const m = modal(`<div class="mh"><h2>Quét mã QR voucher</h2><button class="btn sm" data-x>Đóng</button></div><div class="mc"><video id="scv" playsinline muted style="width:100%;border-radius:16px;background:#000"></video></div>`, { onClose: () => { stop = true; stream.getTracks().forEach(t => t.stop()); res(null); } });
    const v = $('#scv', m.el); v.srcObject = stream; v.play(); let stop = false; const det = new BarcodeDetector({ formats: ['qr_code'] });
    (async function loop() { while (!stop) { try { const c = await det.detect(v); if (c[0]) { stop = true; const val = c[0].rawValue; m.close(); res(val); return; } } catch { } await new Promise(r => setTimeout(r, 250)); } })();
  });
}

/* ---------- Realtime SSE ---------- */
function startEvents() {
  if (!window.EventSource) return;
  /* Trình duyệt chỉ cho 6 kết nối HTTP/1.1 mỗi địa chỉ: mỗi tab giữ 1 SSE sẽ nghẽn hết → trang đơ, báo "Ngoại tuyến".
     Nên chỉ 1 tab (tab dẫn đầu) mở SSE rồi chuyển tiếp sự kiện cho các tab khác; tab đó đóng thì tab khác tự lên thay. */
  const bc = 'BroadcastChannel' in window ? new BroadcastChannel('jc-events') : null;
  const open = () => {
    const es = new EventSource('/api/events');
    es.onmessage = e => { try { const m = JSON.parse(e.data); bus.emit(m.type, m.data); bc && bc.postMessage({ t: m.type, d: m.data }); } catch { } };
    es.onopen = () => { bus.emit('sse-open'); bc && bc.postMessage({ open: 1 }); };
  };
  if (bc) bc.onmessage = e => { if (e.data?.open) bus.emit('sse-open'); else if (e.data?.t) bus.emit(e.data.t, e.data.d); };
  if (bc && navigator.locks) navigator.locks.request('jc-sse', () => new Promise(() => open()));
  else open();
}

/* ---------- Header: đồng hồ, lời chào, tìm kiếm nhanh, chuông món chờ bếp ---------- */
function chrome() {
  const clock = $('#clock'), subs = $$('.subDate'), gr = $('#greet');
  const tick = () => {
    const d = new Date(), h = d.getHours();
    if (clock) clock.textContent = d.toLocaleDateString('vi-VN', { weekday: 'short', day: '2-digit', month: '2-digit' }) + ' · ' + d.toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit' });
    subs.forEach(s => s.textContent = d.toLocaleDateString('vi-VN', { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' }));
    if (gr) gr.innerHTML = `${h < 11 ? 'Chào buổi sáng' : h < 14 ? 'Chào buổi trưa' : h < 18 ? 'Chào buổi chiều' : 'Chào buổi tối'}, <b>${esc(gr.dataset.name || '')}</b>! ☕`;
  };
  tick(); setInterval(tick, 20000);
  const gs = $('#gs');
  if (gs) {
    const q = new URLSearchParams(location.search).get('q'); if (q && $('#q')) { $('#q').value = q; $('#q').dispatchEvent(new Event('input', { bubbles: true })); gs.value = q; }
    gs.addEventListener('input', () => { const t = $('#q'); if (t && t !== gs) { t.value = gs.value; t.dispatchEvent(new Event('input', { bubbles: true })); } });
    gs.addEventListener('keydown', e => { if (e.key === 'Enter' && !$('#q')) location.href = '/invoices?q=' + encodeURIComponent(gs.value); });
    if ($('#q')) { gs.placeholder = 'Tìm trong trang này…'; $('#q').addEventListener('input', () => { if (gs.value !== $('#q').value) gs.value = $('#q').value; }); }
  }
  const bn = $('#bellN');
  let prev = null;
  const bell = async () => { try { const r = await api('/api/kitchen/count'); const n = +r.cho, all = +r.chua; bn.hidden = !all; bn.textContent = all > 99 ? '99+' : all; if (prev != null && n > prev && pref('snd', false)) beep(); prev = n; } catch { } };
  bus.on('kitchen', debounce(bell, 400)); bus.on('sse-open', bell); bus.on('synced', bell); bell();
}

/* ---------- Làm nóng bản lưu: tải sẵn trang + dữ liệu chính để mất mạng vẫn mở được ngay ---------- */
function warm() {
  try {
    if (!online || !('caches' in window)) return;
    const last = +(localStorage.getItem('jc_warm') || 0); if (Date.now() - last < 6 * 3600e3) return;
    const urls = [...new Set(['/api/pos/tables', '/api/pos/menu', '/api/kitchen', ...[...document.querySelectorAll('.side a[href^="/"]')].map(a => a.getAttribute('href'))])];
    const go = async () => {
      for (const u of urls) { try { await fetch(u, { credentials: 'same-origin', headers: { 'X-JC': '1' } }); } catch { return; } await new Promise(r => setTimeout(r, 500)); }
      try { localStorage.setItem('jc_warm', String(Date.now())); } catch { }
    };
    (window.requestIdleCallback || ((f) => setTimeout(f, 3000)))(go);
  } catch { }
}

/* ---------- Khởi động giao diện chung ---------- */
function init() {
  updateNet(); checkNet().then(() => { sync(); warm(); });
  const nav = (open) => document.body.classList.toggle('nav-open', open);
  document.addEventListener('click', e => {
    if (e.target.closest('[data-nav]')) nav(!document.body.classList.contains('nav-open'));
    else if (e.target.closest('.scrim') || e.target.closest('.side a')) nav(false);
  });
  $$('form[action="/dang-xuat"]').forEach(f => f.addEventListener('submit', () => { try { caches.keys().then(k => k.forEach(x => caches.delete(x))); } catch { } }));
  document.addEventListener('click', e => {
    const fb = e.target.closest('[data-fly]');
    $$('.ng.open').forEach(g => { if (!fb || g !== fb.closest('.ng')) g.classList.remove('open'); });
    if (fb) { const g = fb.closest('.ng'); g.classList.toggle('open'); const fl = g.querySelector('.fly'); const sd = g.closest('.side'); if (fl && sd) fl.style.left = Math.round(sd.getBoundingClientRect().right + 14) + 'px'; }
    const up = e.target.closest('.up-btn'); const pill = $('#userpill'); if (pill) { if (up) pill.classList.toggle('open'); else if (!e.target.closest('.umenu')) pill.classList.remove('open'); }
  });
  $('#net')?.addEventListener('click', () => { checkNet().then(() => sync(true)); });
  document.addEventListener('keydown', e => { if (e.key === 'Escape') { $$('.ng.open').forEach(g => g.classList.remove('open')); $('#userpill')?.classList.remove('open'); } });
  if (document.body.dataset.auth) { startEvents(); chrome(); }
  if ('serviceWorker' in navigator) navigator.serviceWorker.register('/sw.js').catch(() => { });
}

/* ---------- Quét QR để mở / cài app trên điện thoại ---------- */
document.addEventListener('click', e => {
  if (!e.target.closest('#installQr')) return;
  const imgA = '<img src="/icons/android.png" alt="Android" width="44" height="44" style="display:block;margin:0 auto 6px">';
  const imgI = '<img src="/icons/apple.png" alt="Apple" width="44" height="44" style="display:block;margin:0 auto 6px">';
  const m = modal(`<div class="mh"><h2>Cài app lên điện thoại</h2></div>
    <div class="mc" style="text-align:center">
      <div style="display:grid;grid-template-columns:1fr 1fr;gap:16px;margin-bottom:14px">
        <div class="qr-platform-card" id="qrAndroid" style="cursor:pointer;border:2px solid var(--line);border-radius:16px;padding:14px 10px;transition:.2s">
          ${imgA}<div style="font-weight:700;font-size:.92rem">Android</div>
          <div style="font-size:.76rem;color:var(--mut);margin-top:4px">Tải file APK<br>cài vào máy</div>
        </div>
        <div class="qr-platform-card" id="qrIos" style="cursor:pointer;border:2px solid var(--line);border-radius:16px;padding:14px 10px;transition:.2s">
          ${imgI}<div style="font-weight:700;font-size:.92rem">iPhone / iPad</div>
          <div style="font-size:.76rem;color:var(--mut);margin-top:4px">Thêm vào<br>Màn hình chính</div>
        </div>
      </div>
      <div id="qrPlatformInfo" style="margin-bottom:12px;padding:12px;border-radius:12px;background:var(--bg2);font-size:.85rem;text-align:left;display:none"></div>
      <div id="qrBox" style="width:230px;margin:0 auto 10px;background:#fff;padding:12px;border-radius:14px"></div>
      <p class="mut sm" style="margin:0" id="qrHint">Chọn nền tảng bên trên để xem hướng dẫn</p></div>
    <div class="mf"><button class="btn" data-x>Đóng</button></div>`, { cls: 'mid' });
  let platform = '';
  const base = location.origin;
  const draw = () => {
    const qrVal = platform === 'android' ? base + '/download-apk' : platform === 'ios' ? base + '/?install=1' : base + '/mobile';
    try { $('#qrBox', m.el).innerHTML = qr(qrVal, 4); } catch { $('#qrBox', m.el).textContent = 'Không tạo được mã QR'; }
  };
  const setPlatform = (p) => {
    platform = p;
    const info = $('#qrPlatformInfo', m.el), hint = $('#qrHint', m.el);
    $$('.qr-platform-card', m.el).forEach(c => { c.style.borderColor = 'var(--line)'; c.style.background = ''; });
    const sel = $(`#qr${p === 'android' ? 'Android' : 'Ios'}`, m.el);
    if (sel) { sel.style.borderColor = 'var(--brand)'; sel.style.background = 'rgba(232,128,58,.12)'; }
    info.style.display = 'block';
    if (p === 'android') {
      info.innerHTML = `<b style="color:var(--brand)">Android — Tải APK</b><br>
        <span style="color:var(--mut)">1. Quét mã QR bằng camera Android<br>
        2. File APK sẽ tải về máy<br>
        3. Mở file APK → nhấn <b>Cài đặt</b><br>
        <small>Nếu bị chặn: Cài đặt → Bảo mật → Cho phép nguồn không xác định</small></span>`;
      hint.textContent = 'Quét QR để tải APK về Android';
    } else {
      info.innerHTML = `<b>iPhone / iPad — Thêm vào Màn hình chính</b><br>
        <span style="color:var(--mut)">1. Quét mã QR bằng camera iPhone<br>
        2. Trang mở trong Safari<br>
        3. Nhấn nút <b>Chia sẻ</b> ở cuối Safari<br>
        4. Chọn <b>"Thêm vào Màn hình chính"</b><br>
        5. Nhấn <b>Thêm</b> → App xuất hiện trên Home Screen</span>`;
      hint.textContent = 'Quét QR → Safari → Chia sẻ → Thêm vào Màn hình chính';
    }
    draw();
  };
  $('#qrAndroid', m.el).onclick = () => setPlatform('android');
  $('#qrIos', m.el).onclick = () => setPlatform('ios');
  draw();
});

window.JC = { fold, rank, sidePane, imgFail, pref, setPref, beep, ic: (n, c) => Ico.ic(n, c), ico: Ico, $, $$, esc, money, num, dt, date, uid, debounce, todayStr, bus, api, toast, modal, confirm: confirmBox, food, catEmoji, stars, qr, csv, printReceipt, printNow, isWebView, get printing() { return printing; }, scan, init, sync, pending: obAll, updateNet, get online() { return online; }, checkNet };
document.addEventListener('DOMContentLoaded', init);
})();
