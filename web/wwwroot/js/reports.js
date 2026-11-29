(() => {
const { $, esc, money, num, api, toast, todayStr, date, stars } = JC; let D = null, P = [];
const now = new Date(), d0 = (n) => todayStr(new Date(Date.now() - n * 864e5));
const PRE = [['Hôm nay', () => [d0(0), d0(0)]], ['7 ngày', () => [d0(6), d0(0)]], ['30 ngày', () => [d0(29), d0(0)]], ['Tháng này', () => [todayStr(new Date(now.getFullYear(), now.getMonth(), 1)), d0(0)]], ['Quý này', () => [todayStr(new Date(now.getFullYear(), Math.floor(now.getMonth() / 3) * 3, 1)), d0(0)]], ['Năm nay', () => [todayStr(new Date(now.getFullYear(), 0, 1)), d0(0)]]];
let pre = 2;
$('#presets').innerHTML = PRE.map((p, i) => `<button class="chip ${i === pre ? 'on' : ''}" data-p="${i}">${p[0]}</button>`).join('');
const set = i => { pre = i; [$('#f').value, $('#t').value] = PRE[i][1](); document.querySelectorAll('[data-p]').forEach(b => b.classList.toggle('on', +b.dataset.p === i)); return load(); };
document.addEventListener('click', e => { const b = e.target.closest('[data-p]'); if (b) set(+b.dataset.p); });
$('#f').onchange = $('#t').onchange = () => { document.querySelectorAll('[data-p]').forEach(b => b.classList.remove('on')); load(); };
$('#py').innerHTML = [0, 1, 2, 3].map(i => `<option>${now.getFullYear() - i}</option>`).join('');
const kp = (l, v, d = '', c = '') => `<div class="card kpi"><span class="l">${l}</span><span class="v" style="${c}">${v}</span><span class="d mut">${d}</span></div>`;
let ready = Promise.resolve();
async function load() {
  try { D = await api(`/api/reports/summary?from=${$('#f').value}&to=${$('#t').value}`); } catch (e) { $('#kpis').innerHTML = `<div class="empty" style="grid-column:1/-1">${esc(e.message)}</div>`; return; }
  const k = D.kpi, rev = +k.revenue, lp = +D.loi_nhuan;
  $('#rp-range').textContent = `Từ ${date(D.from)} đến ${date(D.to)}`; $('#rp-now').textContent = 'Xuất lúc ' + new Date().toLocaleString('vi-VN');
  $('#kpis').innerHTML = kp('💰 Tổng thu (doanh thu)', money(rev), `${k.bills} hóa đơn · TB ${money(k.bills ? rev / k.bills : 0)}`) + kp('📦 Tổng chi (nhập hàng)', money(D.chi), 'Theo phiếu nhập kho') +
    kp('📊 Lợi nhuận tạm tính', money(lp), 'Thu − Chi nhập hàng', `color:${lp >= 0 ? 'var(--ok)' : 'var(--bad)'}`) + kp('🎁 Giảm giá đã cấp', money(k.discount), D.rating.n ? `⭐ ${D.rating.avg}/5 từ ${D.rating.n} đánh giá` : 'Chưa có đánh giá');
  $('#daily').innerHTML = Charts.bars(D.daily.map(x => ({ l: x.d.slice(8) + '/' + x.d.slice(5, 7), v: +x.total })), { w: 900, h: 240 });
  $('#method').innerHTML = Charts.donut(D.method.map(x => ({ l: x.name, v: +x.total })));
  $('#cat').innerHTML = Charts.donut(D.cat.map(x => ({ l: x.name, v: +x.total })));
  $('#top').innerHTML = Charts.hbar(D.top.map(x => ({ l: x.ten_mon, v: +x.qty, s: x.qty + ' phần · ' + Charts.short(+x.total), i: JC.food(x, 'thumb') })));
  const hrs = Array.from({ length: 14 }, (_, i) => i + 9).map(h => ({ l: h + 'h', v: +(D.hour.find(x => x.hr === h)?.total || 0) }));
  $('#hour').innerHTML = Charts.bars(hrs, { w: 480, h: 200 });
  $('#staff').innerHTML = D.staff.map(s => `<tr><td data-l="Nhân viên" class="first">${esc(s.name)}</td><td data-l="Số hóa đơn" class="r">${s.bills}</td><td data-l="Doanh thu" class="r"><b>${money(s.total)}</b></td></tr>`).join('') || '<tr><td colspan="3"><div class="empty">Chưa có dữ liệu</div></td></tr>';
}
async function pivot() {
  try { P = await api(`/api/reports/pivot?by=${$('#pby').value}&year=${$('#py').value}`); } catch (e) { return toast(e.message, 'err'); }
  const tot = [1, 2, 3, 4].map(i => P.reduce((a, r) => a + +r['q' + i], 0)), all = tot.reduce((a, b) => a + b, 0);
  $('#pivot').innerHTML = P.map(r => `<tr><td data-l="Đối tượng" class="first">${esc(r.lbl)}</td>${[1, 2, 3, 4].map(i => `<td data-l="Quý ${i}" class="r">${+r['q' + i] ? money(r['q' + i]) : '—'}</td>`).join('')}<td data-l="Cả năm" class="r"><b>${money(r.tc)}</b></td></tr>`).join('') + (P.length ? `<tr style="background:#faf5ec;font-weight:800"><td class="first">Tổng</td>${tot.map(v => `<td class="r" data-l="Quý">${money(v)}</td>`).join('')}<td class="r" data-l="Cả năm">${money(all)}</td></tr>` : '<tr><td colspan="6"><div class="empty">Chưa có dữ liệu</div></td></tr>');
}
$('#pby').onchange = $('#py').onchange = pivot;
$('#pdf').onclick = async () => {
  const b = $('#pdf'); if (b.disabled) return; b.disabled = true; const old = b.innerHTML; b.textContent = 'Đang chuẩn bị…';
  try { await ready; document.title = `Bao-cao-doanh-thu_${$('#f').value}_${$('#t').value}`; await JC.printNow(); } finally { b.disabled = false; b.innerHTML = old; }
};
$('#csv').onclick = () => {
  if (!D) return; const rows = [['Báo cáo doanh thu John Chef', `${D.from} → ${D.to}`], [], ['Tổng thu', D.kpi.revenue], ['Tổng chi (nhập hàng)', D.chi], ['Lợi nhuận', D.loi_nhuan], ['Số hóa đơn', D.kpi.bills], [], ['Ngày', 'Doanh thu', 'Số HĐ'], ...D.daily.map(x => [x.d, x.total, x.bills]), [], ['Món', 'Số lượng', 'Doanh thu'], ...D.top.map(x => [x.ten_mon, x.qty, x.total])];
  JC.csv(rows.map(r => ({ a: r[0], b: r[1], c: r[2] })), [['a', ''], ['b', ''], ['c', '']], `bao-cao_${D.from}_${D.to}`);
};
JC.bus.on('dashboard', JC.debounce(() => { if (!JC.printing) load(); }, 1500));
ready = Promise.all([set(pre), pivot()]).catch(() => { });
})();
