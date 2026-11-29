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
/* ---------- Xuất PDF: bấm là tải file .pdf về luôn (không mở hộp thoại in) ---------- */
const CDN = { h2c: 'https://cdnjs.cloudflare.com/ajax/libs/html2canvas/1.4.1/html2canvas.min.js', pdf: 'https://cdnjs.cloudflare.com/ajax/libs/jspdf/2.5.1/jspdf.umd.min.js' };
const loadJs = src => new Promise((ok, bad) => { const el = document.createElement('script'); el.src = src; el.onload = ok; el.onerror = () => bad(new Error('Không tải được thư viện PDF')); document.head.appendChild(el); });
let libs = null;
const getLibs = () => libs || (libs = Promise.all([window.html2canvas || loadJs(CDN.h2c), (window.jspdf && window.jspdf.jsPDF) || loadJs(CDN.pdf)]).catch(e => { libs = null; throw e; }));
(window.requestIdleCallback || (f => setTimeout(f, 2000)))(() => { getLibs().catch(() => { }); });   // tải sẵn thư viện khi trang rảnh -> bấm là chạy ngay
let busy = false;
async function makePdf() {
  await ready; await getLibs(); try { await document.fonts.ready; } catch { }
  const root = document.querySelector('main.page'), SC = 1.5; let marks = [];
  const canvas = await window.html2canvas(root, {
    scale: SC, backgroundColor: '#ffffff', useCORS: true, logging: false, windowWidth: 1100,
    ignoreElements: el => !!(el.classList && (el.classList.contains('no-print') || el.classList.contains('toasts'))),
    onclone: (doc, cl) => {
      const w = doc.defaultView, r = doc.querySelector('main.page');
      const h = doc.querySelector('.report-head'); if (h) h.style.display = 'flex';
      // icon <use href="#..."> không hiển thị khi chụp -> chép nội dung symbol vào thẳng SVG
      doc.querySelectorAll('svg use').forEach(u => {
        const id = (u.getAttribute('href') || u.getAttribute('xlink:href') || '').replace('#', ''), sym = id && doc.getElementById(id), svg = u.ownerSVGElement;
        if (!sym || !svg) return;
        if (!svg.getAttribute('viewBox') && sym.getAttribute('viewBox')) svg.setAttribute('viewBox', sym.getAttribute('viewBox'));
        const g = doc.createElementNS('http://www.w3.org/2000/svg', 'g'); g.innerHTML = sym.innerHTML; u.replaceWith(g);
      });
      // chốt màu/nét từ CSS vào từng phần tử SVG (SVG chụp riêng không còn biết CSS của trang)
      doc.querySelectorAll('svg *').forEach(n => {
        const cs = w.getComputedStyle(n);
        ['fill', 'stroke', 'stroke-width', 'stroke-linecap', 'stroke-linejoin', 'opacity', 'font-family', 'font-size', 'font-weight', 'text-anchor'].forEach(k => { const v = cs.getPropertyValue(k); if (v) n.style.setProperty(k, v); });
      });
      // vị trí các khối để ngắt trang không cắt ngang thẻ
      const top = r.getBoundingClientRect().top;
      marks = [...r.children].filter(c => !c.classList.contains('no-print') && c.getBoundingClientRect().height > 0).map(c => c.getBoundingClientRect().bottom - top);
    }
  });
  const { jsPDF } = window.jspdf, pdf = new jsPDF({ unit: 'mm', format: 'a4', orientation: 'portrait', compress: true });
  const PW = 210, PH = 297, M = 8, FW = PW - 2 * M, FH = PH - 2 * M - 4;
  const totalCss = canvas.height / SC, mm = FW / (canvas.width / SC), pageCss = FH / mm;
  let y = 0, pages = 0;
  while (y < totalCss - 1) {
    const lim = y + pageCss; let end;
    if (lim >= totalCss) end = totalCss;
    else { const cut = marks.filter(m => m > y + 120 && m <= lim).pop(); end = cut || lim; }
    const sy = Math.round(y * SC), sh = Math.max(1, Math.round((end - y) * SC));
    const c = document.createElement('canvas'); c.width = canvas.width; c.height = sh;
    const cx = c.getContext('2d'); cx.fillStyle = '#fff'; cx.fillRect(0, 0, c.width, sh); cx.drawImage(canvas, 0, sy, canvas.width, sh, 0, 0, c.width, sh);
    if (pages++) pdf.addPage();
    pdf.addImage(c.toDataURL('image/jpeg', 0.88), 'JPEG', M, M, FW, (end - y) * mm);
    c.width = c.height = 0; y = end;
  }
  const n = pdf.getNumberOfPages();
  for (let i = 1; i <= n; i++) { pdf.setPage(i); pdf.setFontSize(8); pdf.setTextColor(120); pdf.text(`John Chef - Trang ${i}/${n}`, PW / 2, PH - 5, { align: 'center' }); }
  pdf.save(`Bao-cao-doanh-thu_${$('#f').value}_${$('#t').value}.pdf`);
}
$('#pdf').onclick = async () => {
  const b = $('#pdf'); if (b.disabled) return;
  if (JC.isWebView) return JC.printNow();   // WebView của app không tải được file blob -> nhắc mở bằng Chrome
  b.disabled = true; busy = true; const old = b.innerHTML; b.textContent = 'Đang tạo PDF…';
  try { await makePdf(); toast('Đã tạo file PDF', 'ok'); }
  catch (e) { console.error(e); toast('Không tạo được PDF trực tiếp, chuyển sang chế độ in…', 'err'); await ready; await JC.printNow(); }
  finally { busy = false; b.disabled = false; b.innerHTML = old; }
};
$('#csv').onclick = () => {
  if (!D) return; const rows = [['Báo cáo doanh thu John Chef', `${D.from} → ${D.to}`], [], ['Tổng thu', D.kpi.revenue], ['Tổng chi (nhập hàng)', D.chi], ['Lợi nhuận', D.loi_nhuan], ['Số hóa đơn', D.kpi.bills], [], ['Ngày', 'Doanh thu', 'Số HĐ'], ...D.daily.map(x => [x.d, x.total, x.bills]), [], ['Món', 'Số lượng', 'Doanh thu'], ...D.top.map(x => [x.ten_mon, x.qty, x.total])];
  JC.csv(rows.map(r => ({ a: r[0], b: r[1], c: r[2] })), [['a', ''], ['b', ''], ['c', '']], `bao-cao_${D.from}_${D.to}`);
};
JC.bus.on('dashboard', JC.debounce(() => { if (!JC.printing && !busy) load(); }, 1500));
ready = Promise.all([set(pre), pivot()]).catch(() => { });
})();
