/* Tổng quan — bố cục NexHome: thời tiết→doanh thu, chất lượng không khí→lấp đầy bàn, nhiệt độ→mục tiêu, hero ảnh quán, tile bật/tắt, biểu đồ cột */
(() => {
const { $, $$, esc, money, api, bus, debounce, pref, setPref, ic } = JC;
let range = 'week', tab = 'all', D = null, T = [], ping = null;
const DOW = ['CN', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7'];
const fm = n => n >= 1e9 ? { v: (n / 1e9).toFixed(2).replace('.', ','), u: 'tỷ' } : n >= 1e6 ? { v: (n / 1e6).toFixed(2).replace('.', ','), u: 'tr' } : n >= 1e3 ? { v: Math.round(n / 1e3), u: 'k' } : { v: Math.round(n), u: 'đ' };
const area = t => ((t.ghi_chu || '').split(' - ')[0] || 'Khác').trim();
const pt = (cx, cy, r, a) => [cx + r * Math.cos(a * Math.PI / 180), cy + r * Math.sin(a * Math.PI / 180)];
const arc = (cx, cy, r, a0, a1) => { const [x0, y0] = pt(cx, cy, r, a0), [x1, y1] = pt(cx, cy, r, a1); return `M${x0.toFixed(1)} ${y0.toFixed(1)}A${r} ${r} 0 ${a1 - a0 > 180 ? 1 : 0} 1 ${x1.toFixed(1)} ${y1.toFixed(1)}`; };

function weatherArt() {
  return `<svg class="art" viewBox="0 0 400 220" preserveAspectRatio="xMidYMax slice" aria-hidden="true"><defs><radialGradient id="sunG"><stop offset="0" stop-color="#ffb066" stop-opacity=".85"/><stop offset="1" stop-color="#ffb066" stop-opacity="0"/></radialGradient></defs>
  <circle cx="338" cy="84" r="78" fill="url(#sunG)"/><circle cx="338" cy="84" r="24" fill="#ff9a4d"/>
  <path d="M0 220V160l56-44 52 32 72-66 84 74 66-42 70 52v54z" fill="#1d2f57" opacity=".6"/><path d="M0 220v-34l86-34 72 26 94-48 148 52v38z" fill="#0f1b38" opacity=".78"/>
  <path d="M0 196c70-14 130-8 210-5s140 8 190-2v31H0z" fill="#4a6aa0" opacity=".42"/></svg>`;
}
const sunCloud = `<svg class="w-ico" viewBox="0 0 84 70" aria-hidden="true"><circle cx="30" cy="27" r="17" fill="#ffb347"/><path d="M30 3v7M7 27h7M13 10l5 5M47 10l-5 5" stroke="#ffb347" stroke-width="3" stroke-linecap="round"/><path d="M24 64h40a14.5 14.5 0 0 0 1.6-28.9A19 19 0 0 0 29 40a12.200 12.200 0 0 0-5 24z" fill="#f1f5fc"/><path d="M24 64h40a14.500 14.500 0 0 0 5-1.200c-9 .2-14-4-14-10.500 0-5 3-9 7-11a19 19 0 0 0-33 3A12.200 12.200 0 0 0 24 64z" fill="#cdd8ea" opacity=".7"/></svg>`;

function gauge(p) {
  const f = Math.max(0, Math.min(1, p / 100)), a1 = 135 + 270 * Math.max(f, .004), [kx, ky] = pt(100, 100, 78, a1);
  return `<svg viewBox="0 0 200 200"><defs><linearGradient id="gg" x1="0" y1="1" x2="1" y2="0"><stop offset="0" stop-color="#3fcf86"/><stop offset="1" stop-color="#c8f5a8"/></linearGradient></defs>
    <path d="${arc(100, 100, 78, 135, 405)}" fill="none" stroke="rgba(255,255,255,.14)" stroke-width="13" stroke-linecap="round"/>
    <path d="${arc(100, 100, 78, 135, a1)}" fill="none" stroke="url(#gg)" stroke-width="13" stroke-linecap="round"/><circle cx="${kx}" cy="${ky}" r="6" fill="#fff"/></svg>`;
}
function dial(p) {
  const f = Math.max(0, Math.min(1, p / 100)), a1 = 150 + 240 * Math.max(f, .004), [kx, ky] = pt(130, 122, 94, a1);
  return `<svg viewBox="0 0 260 220"><defs><linearGradient id="dg" x1="0" y1="0" x2="1" y2="0"><stop offset="0" stop-color="#ffb066"/><stop offset=".55" stop-color="#ff7a3a"/><stop offset="1" stop-color="#2ed3b7"/></linearGradient></defs>
    <path d="${arc(130, 122, 94, 150, 390)}" fill="none" stroke="rgba(255,255,255,.13)" stroke-width="17" stroke-linecap="round"/>
    <path d="${arc(130, 122, 94, 150, a1)}" fill="none" stroke="url(#dg)" stroke-width="17" stroke-linecap="round"/><circle cx="${kx}" cy="${ky}" r="11" fill="#fff" stroke="rgba(0,0,0,.18)" stroke-width="2"/></svg>`;
}
function areaChart(vals) {
  if (vals.length < 2) vals = [0, 1, .6, 1.4, 1];
  const w = 160, h = 74, mx = Math.max(...vals, 1), pts = vals.map((v, i) => [w * i / (vals.length - 1), h - 8 - (h - 16) * v / mx]);
  let d = `M${pts[0][0]},${pts[0][1]}`; for (let i = 0; i < pts.length - 1; i++) { const p0 = pts[i - 1] || pts[i], p1 = pts[i], p2 = pts[i + 1], p3 = pts[i + 2] || p2; d += ` C${p1[0] + (p2[0] - p0[0]) / 6},${p1[1] + (p2[1] - p0[1]) / 6} ${p2[0] - (p3[0] - p1[0]) / 6},${p2[1] - (p3[1] - p1[1]) / 6} ${p2[0]},${p2[1]}`; }
  return `<svg class="area" viewBox="0 0 ${w} ${h}" preserveAspectRatio="none"><defs><linearGradient id="ag" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#7be0a4" stop-opacity=".55"/><stop offset="1" stop-color="#7be0a4" stop-opacity="0"/></linearGradient></defs><path d="${d} L${w},${h} L0,${h} Z" fill="url(#ag)"/><path d="${d}" fill="none" stroke="#7be0a4" stroke-width="2" stroke-linecap="round"/></svg>`;
}
const hills = `<svg class="hills" viewBox="0 0 300 110" preserveAspectRatio="none" aria-hidden="true"><path d="M0 110V62c40-26 78-30 120-10s84 18 180-18v76z" fill="#45210f" opacity=".6"/><path d="M0 110V80c50-22 100-24 150-8s100 4 150-16v54z" fill="#2c140a" opacity=".7"/></svg>`;

function bars(series) {
  const W = 400, H = 210, pl = 34, pb = 26, pt0 = 30, n = series.length || 1, vals = series.map(x => +x.total), mx = Math.max(...vals, 1), step = mx > 8e6 ? 5e6 : mx > 3e6 ? 2e6 : mx > 1.2e6 ? 1e6 : 5e5;
  const top = Math.ceil(mx / step) * step, bw = (W - pl - 6) / n, Y = v => pt0 + (H - pb - pt0) * (1 - v / top), imax = vals.indexOf(Math.max(...vals));
  const lab = (k, i) => range === 'day' ? (+k) + 'h' : range === 'year' ? 'T' + (+k.slice(5)) : range === 'month' ? (i % 3 === 0 ? k.slice(8) : '') : DOW[new Date(k + 'T00:00:00').getDay()];
  let s = `<svg viewBox="0 0 ${W} ${H}" preserveAspectRatio="none"><defs><linearGradient id="bg" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#2fd0b5"/><stop offset="1" stop-color="#16806f"/></linearGradient><linearGradient id="bo" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#ffb066"/><stop offset="1" stop-color="#e8803a"/></linearGradient></defs>`;
  for (let v = 0; v <= top; v += step) { const y = Y(v); s += `<line x1="${pl}" x2="${W}" y1="${y}" y2="${y}" stroke="rgba(255,255,255,.08)"/><text x="${pl - 7}" y="${y + 3.500}" text-anchor="end" font-size="10" fill="#8497ab">${v >= 1e6 ? (v / 1e6).toFixed(v % 1e6 ? 1 : 0).replace('.', ',') : v ? Math.round(v / 1e3) + 'k' : 0}</text>`; }
  series.forEach((x, i) => {
    const v = +x.total, bx = pl + i * bw + bw * .2, w = bw * .6, y = Y(v), hot = i === imax && v > 0;
    s += `<rect x="${bx}" y="${y}" width="${w}" height="${Math.max(H - pb - y, 0)}" rx="${Math.min(7, w / 2)}" fill="url(#${hot ? 'bo' : 'bg'})"><title>${esc(lab(x.k, i) || x.k)}: ${money(v)}</title></rect>`;
    const l = lab(x.k, i); if (l) s += `<text x="${bx + w / 2}" y="${H - 8}" text-anchor="middle" font-size="10.500" fill="#8497ab">${l}</text>`;
    if (hot) { const t = fm(v), tx = Math.min(Math.max(bx + w / 2, pl + 34), W - 34); s += `<g><rect x="${tx - 31}" y="${Math.max(y - 32, 2)}" width="62" height="22" rx="11" fill="#e8803a"/><path d="M${tx - 5} ${Math.max(y - 10, 24)}h10l-5 6z" fill="#e8803a"/><text x="${tx}" y="${Math.max(y - 17, 17)}" text-anchor="middle" font-size="11" font-weight="700" fill="#fff">${t.v} ${t.u}</text></g>`; }
  });
  return s + '</svg>';
}

function areaStats(name) {
  const l = T.filter(t => name === 'all' || area(t) === name);
  return { total: l.length, busy: l.filter(t => t.trang_thai === 'Đang phục vụ').length, rsv: l.filter(t => t.trang_thai === 'Đặt trước').length, dirty: l.filter(t => t.trang_thai === 'Đã thanh toán').length, pend: l.reduce((a, t) => a + (+t.mon_cho || 0) + (+t.mon_nau || 0), 0) };
}
function hero() {
  const areas = ['all', ...[...new Set(T.map(area))]], a = areaStats(tab), occ = a.total ? Math.round(a.busy / a.total * 100) : 0, bills = +D.today.bills;
  const N = [['table', 'Đang phục vụ', a.busy, 27, 16, '/pos'], ['flame', 'Món chờ bếp', a.pend, 64, 18, '/kitchen'], ['cal', 'Đặt trước', a.rsv, 12, 56, '/pos'], ['clock', 'Cần dọn', a.dirty, 72, 56, '/pos'], ['receipt', 'Hóa đơn hôm nay', bills, 44, 80, '/invoices']];
  return `<div class="nx-card nx-hero"><div class="h-tabs">${areas.map((x, i) => `<button data-tab="${esc(x)}" class="${x === tab ? 'on' : ''}">${i === 0 ? ic('home') : ''}${x === 'all' ? 'Toàn nhà hàng' : esc(x)}</button>`).join('')}</div>
    <div class="h-diag"><svg class="lines" viewBox="0 0 100 100" preserveAspectRatio="none">${N.map(n => `<path d="M46 47 L${n[3]} ${n[4]}" stroke="rgba(255,255,255,.4)" stroke-width="1.200" fill="none" vector-effect="non-scaling-stroke" stroke-dasharray="3 4"/>`).join('')}</svg>
      ${N.map(n => `<a class="node" href="${n[5]}" style="left:${n[3]}%;top:${n[4]}%">${ic(n[0])}<em>${n[2]}</em><span class="nl2">${n[1]}</span></a>`).join('')}
      <div class="node c" style="left:46%;top:47%">${ic('hat')}</div></div>
    <div class="h-slider">${ic('sun')}<b>${occ}%</b><div class="trk"><i style="height:${occ}%"></i></div><a class="pw" href="/pos" aria-label="Mở sơ đồ bàn">${ic('power')}</a></div>
    <div class="h-foot"><span class="chip-g"><i class="rec"></i>Trực tiếp</span><span class="sp"></span><a class="chip-g" href="/pos">${ic('table')} Sơ đồ bàn</a><button type="button" class="chip-g" id="fs">${ic('fullscreen')} Toàn màn hình</button></div></div>`;
}
function tiles() {
  const mk = (cls, icon, key, def, title, sub, on, off, extra = '') => { const v = pref(key, def); return `<button type="button" class="tile ${cls} ${v ? 'on' : ''}" data-pref="${key}"><span class="ti">${ic(icon)}</span><span class="sw"></span><b>${title}</b><small>${sub}</small><span class="st"><i></i>${v ? on : off}${extra}</span></button>`; };
  return `<div class="nx-tiles">${mk('t1', 'bell', 'snd', false, 'Âm báo bếp', 'Nhà bếp', 'Bật · báo khi có món mới', 'Tắt')}${mk('t2', 'print', 'autoprint', false, 'In tự động', 'Quầy thu ngân', 'Bật · in sau thanh toán', 'Tắt')}${mk('t3', 'qr', 'qrbill', true, 'QR đánh giá', 'Hóa đơn', 'Bật · in mã QR', 'Tắt')}${mk('t4', 'wifi', 'autosync', true, 'Đồng bộ offline', 'Hệ thống', 'Tự động · ' + (ping == null ? '…' : ping + ' ms'), 'Tạm dừng', '<span class="sig"><i></i><i></i><i></i><i></i></span>')}</div>`;
}
function render() {
  const d = D, t = d.today, rev = +t.revenue, y = +d.yesterday, pc = y ? Math.round((rev - y) / y * 100) : null, tb = d.tables, r = d.rating, f = fm(rev);
  const sum = d.series.reduce((a, x) => a + +x.total, 0), bills = d.series.reduce((a, x) => a + +x.bills, 0), fs = fm(sum);
  const occ = tb.total ? Math.round(tb.busy / tb.total * 100) : 0, free = tb.total - tb.busy - tb.reserved - tb.dirty;
  const tgt = pref('target', 3e6), pct = Math.round(rev / tgt * 100), ft = fm(tgt), avg = +t.bills ? rev / +t.bills : 0;
  const st = occ < 40 ? 'Thoáng' : occ < 75 ? 'Vừa phải' : 'Đông khách';
  const dt = new Date(), dstr = dt.toLocaleDateString('vi-VN', { weekday: 'long', day: '2-digit', month: 'short', year: 'numeric' });
  $('#dash').innerHTML = `<div class="nx">
  <div class="nx-left">
    <div class="nx-card nx-w">${weatherArt()}<div class="w-top"><span>${ic('pin')}TP. Hồ Chí Minh</span><span>${esc(dstr)}</span></div>
      <div class="w-mid">${sunCloud}<div><div class="w-val">${f.v}<small>${f.u}</small></div><div class="w-cap">Doanh thu hôm nay${pc == null ? '' : ' · ' + (pc >= 0 ? 'tăng ' : 'giảm ') + Math.abs(pc) + '%'}</div></div></div>
      <div class="w-stats"><div>${ic('receipt')}<span><small>Hóa đơn</small><b>${t.bills}</b></span></div><div>${ic('table')}<span><small>Bàn</small><b>${tb.busy}/${tb.total}</b></span></div><div>${ic('star')}<span><small>Đánh giá</small><b>${r.n ? r.avg : '—'}</b></span></div></div></div>
    <div class="nx-card nx-a"><div class="a-h"><span class="lic">${ic('table')}</span><div><b>Lấp đầy bàn</b><small>Nhà hàng</small></div><span class="pill-g">${st}</span></div>
      <div class="a-body"><div class="gauge">${gauge(occ)}<div class="gv">${ic('leaf')}<small>BÀN</small><b>${occ}</b><span>Còn ${Math.max(free, 0)} bàn trống</span></div></div>
        <div class="a-side"><div class="pm25">${ic('sparkle')}<span>Trung bình / hóa đơn<b>${money(avg)}</b></span></div>${areaChart(d.series.map(x => +x.total))}</div></div></div>
    <div class="nx-card nx-t">${hills}<div class="t-h"><span class="lic">${ic('thermo')}</span><div><b>Mục tiêu doanh thu</b><small>Hôm nay</small></div><span class="pill-eco">${ic('leaf')}Chỉ tiêu ngày</span></div>
      <div class="dial">${dial(Math.min(pct, 100))}<div class="dv"><b>${pct}<small>%</small></b><span>${ic('trend')} Đã đạt ${f.v} ${f.u} / ${ft.v} ${ft.u}</span></div>
        <button type="button" class="stp l" data-tg="-5e5" aria-label="Giảm chỉ tiêu">${ic('minus')}</button><button type="button" class="stp r" data-tg="5e5" aria-label="Tăng chỉ tiêu">${ic('plus')}</button></div></div>
  </div>
  <div class="nx-right">${hero()}
    <div class="nx-bottom">${tiles()}
      <div class="nx-card nx-chart"><div class="c-h">${ic('bolt')}<b>Doanh thu</b><div class="rng"><select id="rng">${[['day', 'Hôm nay'], ['week', '7 ngày'], ['month', '30 ngày'], ['year', '12 tháng']].map(([v, l]) => `<option value="${v}" ${v === range ? 'selected' : ''}>${l}</option>`).join('')}</select>${ic('chev')}</div></div>
        <div class="c-big">${fs.v}<small>${fs.u}</small></div><div class="c-delta">${pc == null ? '' : `<span class="${pc >= 0 ? 'up' : 'dn'}">${pc >= 0 ? '▲' : '▼'} ${Math.abs(pc)}%</span>so với hôm qua · ${bills} hóa đơn`}</div><div class="bars">${bars(d.series)}</div></div></div>
    <div class="nx-foot">${ic('leaf')}<span>Tiết kiệm nguyên liệu</span><span>|</span><span>Ẩm thực bền vững cho ngày mai</span><i class="ln2"></i><i class="dt"></i></div></div></div>`;
}
async function measure() { const s = performance.now(); try { await fetch('/healthz?_=' + Date.now(), { cache: 'no-store' }); ping = Math.round(performance.now() - s); } catch { ping = null; } }
async function load() {
  try { [D, T] = await Promise.all([api('/api/dashboard?range=' + range), api('/api/pos/tables')]); }
  catch (e) { $('#dash').innerHTML = `<div class="empty"><big>📡</big>${esc(e.message)}</div>`; return; }
  if (!T.some(t => area(t) === tab) && tab !== 'all') tab = 'all';
  render(); measure().then(() => { const t4 = $('.tile.t4 .st'); if (t4 && ping != null) t4.firstChild.nextSibling && (t4.innerHTML = `<i></i>${pref('autosync', true) ? 'Tự động · ' + ping + ' ms' : 'Tạm dừng'}<span class="sig"><i></i><i></i><i></i><i></i></span>`); });
}
document.addEventListener('click', e => {
  const tb = e.target.closest('.h-tabs [data-tab]'); if (tb && D) { tab = tb.dataset.tab; $('.nx-hero')?.replaceWith(Object.assign(document.createElement('div'), { innerHTML: hero() }).firstChild); return; }
  const tg = e.target.closest('[data-tg]'); if (tg) { setPref('target', Math.min(5e7, Math.max(5e5, pref('target', 3e6) + +tg.dataset.tg))); render(); return; }
  const pf = e.target.closest('[data-pref]'); if (pf) { const k = pf.dataset.pref, v = !pref(k, k === 'qrbill' || k === 'autosync'); setPref(k, v); if (k === 'snd' && v) JC.beep(); render(); return; }
  if (e.target.closest('#fs')) { document.fullscreenElement ? document.exitFullscreen() : document.documentElement.requestFullscreen?.(); }
});
document.addEventListener('change', e => { if (e.target.id === 'rng') { range = e.target.value; load(); } });
const rl = debounce(load, 800); bus.on('dashboard', rl); bus.on('review', rl); bus.on('tables', rl); bus.on('kitchen', rl); bus.on('synced', rl);
load();
})();
