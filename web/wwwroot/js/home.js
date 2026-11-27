/* Trang chủ dạng app (mobile-first): banner, truy cập nhanh, món bán chạy, voucher, bán chạy nhất */
(() => {
const { $, esc, money, api, bus, debounce, food, ic } = JC; const ROLE = document.body.dataset.role, MGR = ROLE !== 'nhanvien';
const QUICK = [['/pos', 'utensils', 'Bàn & Order', 1], ['/kitchen', 'flame', 'Bếp', 1], ['/invoices', 'receipt', 'Hóa đơn', 1], ['/thuc-don', 'book', 'Thực đơn', 0], ['/m/nguyen-lieu', 'box', 'Kho', 0], ['/nhap-hang', 'download', 'Nhập hàng', 0], ['/m/khach-hang', 'users', 'Khách hàng', 0], ['/m/khuyen-mai', 'tag', 'Voucher', 0], ['/bao-cao', 'chart', 'Báo cáo', 0], ['/dashboard', 'grid', 'Tổng quan', 0]];
$('#cats').innerHTML = QUICK.filter(q => q[3] || MGR).map(q => `<a class="cat" href="${q[0]}"><span class="ci"><svg class="ic"><use href="#i-${q[1]}"/></svg></span>${q[2]}</a>`).join('');
let timer, idx = 0;
function carousel(n) {
  const el = $('#slides'); $('#dots').innerHTML = Array.from({ length: n }, (_, i) => `<i class="${i ? '' : 'on'}" data-i="${i}"></i>`).join('');
  const go = i => { idx = (i + n) % n; el.scrollTo({ left: idx * el.clientWidth, behavior: 'smooth' }); };
  el.onscroll = debounce(() => { idx = Math.round(el.scrollLeft / el.clientWidth); [...$('#dots').children].forEach((d, k) => d.classList.toggle('on', k === idx)); }, 60);
  $('#dots').onclick = e => { const d = e.target.closest('[data-i]'); if (d) go(+d.dataset.i); };
  clearInterval(timer); timer = setInterval(() => { if (!document.hidden) go(idx + 1); }, 5500);
}
const stars = v => v == null ? '<span class="mut">Mới</span>' : `<span class="rate">★ ${v}</span>`;
async function load() {
  let d; try { d = await api('/api/home'); } catch (e) { $('#slides').innerHTML = `<div class="empty">${esc(e.message)}</div>`; return; }
  const k = d.kitchen, t = d.tables, pend = +k.cho + +k.nau;
  const slides = [
    { emo: Ico.foodSvg('🍜', 'xl'), cls: 's1', t: MGR && d.today ? `Doanh thu hôm nay<br><em>${money(d.today.revenue)}</em>` : `Hôm nay có<br><em>${t.busy} bàn</em> đang phục vụ`, p: MGR && d.today ? `${d.today.bills} hóa đơn · ${t.busy}/${t.total} bàn đang phục vụ` : `${t.total - t.busy - t.reserved - t.dirty} bàn trống · ${t.reserved} bàn đặt trước`, b: 'Mở sơ đồ bàn', h: '/pos' },
    { emo: Ico.ic('flame', 'xl'), cls: 's2', t: `Bếp đang có<br><em>${pend} món</em> chưa ra`, p: `${k.cho} chờ chế biến · ${k.nau} đang nấu · ${k.ra} đã ra`, b: 'Xem màn hình bếp', h: '/kitchen' },
    { emo: Ico.ic('gift', 'xl'), cls: 's3', t: d.qr ? `Tặng khách voucher<br><em>${d.qr.loai_giam === 'phantram' ? +d.qr.gia_tri_giam + '%' : money(d.qr.gia_tri_giam)}</em>` : 'Voucher & ưu đãi', p: 'Khách quét QR trên hóa đơn để đánh giá và nhận mã giảm giá.', b: MGR ? 'Quản lý voucher' : 'Xem hóa đơn', h: MGR ? '/m/khuyen-mai' : '/invoices' }
  ];
  $('#slides').innerHTML = slides.map(s => `<div class="slide ${s.cls}"><div class="tx"><h2>${s.t}</h2><p>${esc(s.p)}</p><a class="btn-w" href="${s.h}">${s.b} <svg class="ic" style="width:16px"><use href="#i-arrow"/></svg></a></div><div class="em">${s.emo}</div></div>`).join('');
  carousel(slides.length);
  const top = d.top;
  $('#pop').innerHTML = top.slice(0, 6).map(m => `<a class="pc" href="/pos?add=${m.ma_mon}">${food(m)}<b>${esc(m.ten_mon)}</b><div class="row"><span>${stars(m.avg)}</span><span class="p">${money(m.gia_ban)}</span></div></a>`).join('') || '<div class="empty">Chưa có dữ liệu</div>';
  const p = d.promo;
  $('#promo').innerHTML = p ? `<div class="promo"><div><h3>Nhận ngay <em>${p.loai_giam === 'phantram' ? +p.gia_tri_giam + '%' : money(p.gia_tri_giam)}</em><br>cho hóa đơn của khách</h3><div class="code">Mã: <b>${esc(p.ma_khuyen_mai)}</b></div></div><div class="em">${Ico.ic('ticket', 'xl')}</div></div>` : '';
  $('#best').innerHTML = top.map(m => `<div class="bi">${food(m, 'thumb')}<div class="nm"><b>${esc(m.ten_mon)}</b><span class="mut xs">Đã bán ${m.qty} phần</span></div><b class="pr">${money(m.gia_ban)}</b><a class="plus" href="/pos?add=${m.ma_mon}" aria-label="Thêm món"><svg class="ic"><use href="#i-plus"/></svg></a></div>`).join('');
}
const r = debounce(load, 600); bus.on('kitchen', r); bus.on('tables', r); bus.on('synced', r); load();
})();
