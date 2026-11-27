/* Biểu đồ SVG nhẹ, không phụ thuộc thư viện — phong cách trắng/đen tối giản */
(() => {
const { esc, money } = JC, PAL = ['#e8803a', '#26c3a7', '#4aa3df', '#f0b43c', '#7466e0', '#ff6b5e', '#8a9aab'];
const short = n => n >= 1e9 ? (n / 1e9).toFixed(1) + ' tỷ' : n >= 1e6 ? (n / 1e6).toFixed(n >= 1e7 ? 0 : 1) + 'tr' : n >= 1e3 ? Math.round(n / 1e3) + 'k' : String(Math.round(n));
function smooth(pts) {
  if (pts.length < 2) return `M${pts[0][0]},${pts[0][1]}`;
  let d = `M${pts[0][0]},${pts[0][1]}`;
  for (let i = 0; i < pts.length - 1; i++) {
    const p0 = pts[i - 1] || pts[i], p1 = pts[i], p2 = pts[i + 1], p3 = pts[i + 2] || p2;
    d += ` C${p1[0] + (p2[0] - p0[0]) / 6},${p1[1] + (p2[1] - p0[1]) / 6} ${p2[0] - (p3[0] - p1[0]) / 6},${p2[1] - (p3[1] - p1[1]) / 6} ${p2[0]},${p2[1]}`;
  }
  return d;
}
function line(data, { w = 640, h = 240, label = d => d.l, value = d => d.v } = {}) {
  if (!data.length) return '<div class="empty">Chưa có dữ liệu</div>';
  const mx = Math.max(...data.map(value), 1) * 1.08, pl = 44, pr = 14, pb = 28, pt = 16, W = w - pl - pr, H = h - pt - pb;
  const X = i => pl + (data.length === 1 ? W / 2 : W * i / (data.length - 1)), Y = v => pt + H - H * v / mx;
  const pts = data.map((d, i) => [X(i), Y(value(d))]), path = smooth(pts);
  let s = `<svg class="chart" style="color:var(--chart-ink,#111214)" viewBox="0 0 ${w} ${h}" role="img"><defs><linearGradient id="lgA" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="currentColor" stop-opacity=".14"/><stop offset="1" stop-color="currentColor" stop-opacity="0"/></linearGradient></defs>`;
  for (let i = 0; i <= 4; i++) { const y = pt + H * i / 4; s += `<line x1="${pl}" x2="${w - pr}" y1="${y}" y2="${y}" class="ch-grid" stroke-dasharray="2 5"/><text x="${pl - 8}" y="${y + 4}" text-anchor="end" class="ch-tx" font-size="10">${short(mx * (1 - i / 4))}</text>`; }
  s += `<path d="${path} L${pts[pts.length - 1][0]},${pt + H} L${pts[0][0]},${pt + H} Z" fill="url(#lgA)"/><path d="${path}" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round"/>`;
  const every = Math.ceil(data.length / 10);
  data.forEach((d, i) => {
    const last = i === data.length - 1;
    s += `<circle cx="${pts[i][0]}" cy="${pts[i][1]}" r="${last ? 5.5 : 3}" fill="${last ? '#e8742a' : '#fff'}" stroke="${last ? '#fff' : 'currentColor'}" stroke-width="${last ? 2 : 1.6}"><title>${esc(label(d))}: ${money(value(d))}</title></circle>`;
    if (i % every === 0 || last) s += `<text x="${pts[i][0]}" y="${h - 8}" text-anchor="middle" class="ch-tx" font-size="10">${esc(label(d))}</text>`;
  });
  return s + '</svg>';
}
function spark(vals, { w = 140, h = 38 } = {}) {
  if (vals.length < 2) return '';
  const mx = Math.max(...vals, 1), mn = Math.min(...vals), pts = vals.map((v, i) => [w * i / (vals.length - 1), h - 4 - (h - 8) * (v - mn) / ((mx - mn) || 1)]);
  return `<svg viewBox="0 0 ${w} ${h}" width="${w}" height="${h}" class="spark"><path d="${smooth(pts)}" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"/></svg>`;
}
function bars(data, { w = 640, h = 230, label = d => d.l, value = d => d.v } = {}) {
  if (!data.length) return '<div class="empty">Chưa có dữ liệu</div>';
  const mx = Math.max(...data.map(value), 1), pl = 44, pb = 28, pt = 12, bw = (w - pl) / data.length;
  let s = `<svg class="chart" style="color:var(--chart-ink,#111214)" viewBox="0 0 ${w} ${h}" role="img"><defs><linearGradient id="bT" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#2fd0b5"/><stop offset="1" stop-color="#16806f"/></linearGradient><linearGradient id="bO" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#ffb066"/><stop offset="1" stop-color="#e8803a"/></linearGradient></defs>`;
  const imx = data.map(value).indexOf(mx);
  for (let i = 0; i <= 4; i++) { const y = pt + (h - pb - pt) * i / 4; s += `<line x1="${pl}" x2="${w}" y1="${y}" y2="${y}" class="ch-grid" stroke-dasharray="2 5"/><text x="${pl - 6}" y="${y + 4}" text-anchor="end" class="ch-tx" font-size="10">${short(mx * (1 - i / 4))}</text>`; }
  const every = Math.ceil(data.length / 12);
  data.forEach((d, i) => {
    const v = value(d), bh = (h - pb - pt) * v / mx, x = pl + i * bw + bw * .16, y = h - pb - bh;
    s += `<rect x="${x}" y="${y}" width="${bw * .68}" height="${Math.max(bh, 0)}" rx="${Math.min(7, bw * .25)}" fill="url(#${i === imx ? 'bO' : 'bT'})"><title>${esc(label(d))}: ${money(v)}</title></rect>`;
    if (i % every === 0) s += `<text x="${x + bw * .34}" y="${h - 9}" text-anchor="middle" class="ch-tx" font-size="10">${esc(label(d))}</text>`;
  });
  return s + '</svg>';
}
function donut(data, { size = 170 } = {}) {
  const tot = data.reduce((a, d) => a + d.v, 0); if (!tot) return '<div class="empty">Chưa có dữ liệu</div>';
  const r = 60, c = 2 * Math.PI * r; let off = 0;
  const arcs = data.map((d, i) => { const len = c * d.v / tot, a = `<circle r="${r}" cx="80" cy="80" fill="none" stroke="${PAL[i % PAL.length]}" stroke-width="22" stroke-dasharray="${len} ${c - len}" stroke-dashoffset="${-off}" transform="rotate(-90 80 80)"><title>${esc(d.l)}: ${money(d.v)}</title></circle>`; off += len; return a; }).join('');
  const leg = data.map((d, i) => `<div class="legend-i" style="display:flex;margin:5px 0"><i style="background:${PAL[i % PAL.length]}"></i><span style="flex:1">${esc(d.l)}</span><b style="margin-left:10px">${Math.round(d.v / tot * 100)}%</b></div>`).join('');
  return `<div style="display:flex;gap:18px;align-items:center;flex-wrap:wrap"><svg class="ch-svg" viewBox="0 0 160 160" width="${size}" height="${size}">${arcs}<text x="80" y="78" text-anchor="middle" class="ch-tx" font-size="11">Tổng</text><text x="80" y="96" text-anchor="middle" class="ch-b" font-size="15" font-weight="800">${short(tot)}</text></svg><div style="flex:1;min-width:140px">${leg}</div></div>`;
}
function hbar(data, { sub = d => d.s } = {}) {
  if (!data.length) return '<div class="empty">Chưa có dữ liệu</div>';
  const mx = Math.max(...data.map(d => d.v), 1);
  return `<div class="hbar">${data.map(d => `<div class="row"><div>${d.i || ''}</div><div><div class="sm b" style="display:flex;justify-content:space-between;gap:8px"><span>${esc(d.l)}</span></div><div class="tr"><i style="width:${d.v / mx * 100}%"></i></div></div><div class="r sm"><b>${esc(sub(d))}</b></div></div>`).join('')}</div>`;
}
window.Charts = { bars, line, spark, donut, hbar, short, PAL };
})();
