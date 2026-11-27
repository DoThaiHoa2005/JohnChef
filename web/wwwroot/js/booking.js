/* Khách đặt bàn + gọi món trước (trang công khai) */
(() => {
const $ = s => document.querySelector(s), $$ = s => [...document.querySelectorAll(s)];
const esc = s => String(s ?? '').replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]));
const money = n => Math.round(n).toLocaleString('vi-VN').replace(/,/g, '.') + 'đ';
const KEY = 'jc_book_v1', pad = n => String(n).padStart(2, '0');
const cards = new Map($$('.lcard[data-id]').map(c => [c.dataset.id, { id: c.dataset.id, name: c.dataset.name, price: +c.dataset.price, el: c }]));
let cart = {}, ppl = 2;

const store = {
  get() { try { return JSON.parse(localStorage.getItem(KEY) || '{}'); } catch { return {}; } },
  set(o) { try { localStorage.setItem(KEY, JSON.stringify(o)); } catch { /* bỏ qua */ } }
};
const saved = store.get();
Object.entries(saved.cart || {}).forEach(([id, q]) => { if (cards.has(id) && q > 0) cart[id] = Math.min(99, q); });
const persist = () => store.set({ ...store.get(), cart });

function ctl(id) {
  const q = cart[id] || 0;
  return q ? `<span class="stp"><button type="button" data-dec aria-label="Giảm">&minus;</button><b>${q}</b><button type="button" data-inc aria-label="Tăng">+</button></span>`
           : `<button type="button" class="addb" data-inc>+ Đặt trước</button>`;
}
function render() {
  cards.forEach(c => { const h = c.el.querySelector('.ctl'); if (h) h.innerHTML = ctl(c.id); c.el.classList.toggle('picked', !!cart[c.id]); });
  const ids = Object.keys(cart), n = ids.reduce((a, i) => a + cart[i], 0), tot = ids.reduce((a, i) => a + cart[i] * cards.get(i).price, 0);
  $('#bkBar').hidden = n === 0 || !$('#bkOv').hidden;
  $('#bkCount').textContent = n + ' món đặt trước'; $('#bkTotal').textContent = 'Tạm tính ' + money(tot);
  const box = $('#bkItems');
  box.innerHTML = ids.length ? `<h4>Món gọi trước</h4>` + ids.map(i => `<div class="bk-row" data-id="${esc(i)}"><span>${esc(cards.get(i).name)}</span><span class="stp"><button type="button" data-dec>&minus;</button><b>${cart[i]}</b><button type="button" data-inc>+</button></span><em>${money(cart[i] * cards.get(i).price)}</em></div>`).join('') + `<div class="bk-tot"><span>Tạm tính (thanh toán tại nhà hàng)</span><b>${money(tot)}</b></div>`
    : `<p class="bk-none">Chưa chọn món. Bạn có thể đặt bàn trước và gọi món sau khi đến, hoặc đóng cửa sổ này và bấm “+ Đặt trước” ở món muốn chọn.</p>`;
}
function change(id, d) { const q = (cart[id] || 0) + d; if (q <= 0) delete cart[id]; else cart[id] = Math.min(99, q); persist(); render(); }
document.addEventListener('click', e => {
  const b = e.target.closest('[data-inc],[data-dec]'); if (!b) return;
  const host = b.closest('[data-id]'); if (!host) return;
  change(host.dataset.id, b.hasAttribute('data-inc') ? 1 : -1);
});

/* ----- Form ----- */
const SLOTS = []; for (let h = 10; h <= 21; h++) { SLOTS.push(pad(h) + ':00'); SLOTS.push(pad(h) + ':30'); }
const ymd = d => d.getFullYear() + '-' + pad(d.getMonth() + 1) + '-' + pad(d.getDate());
function fillTimes() {
  const sel = $('#bkTime'), keep = sel.value, today = $('#bkDate').value === ymd(new Date()), lim = new Date(Date.now() + 35 * 60000);
  sel.innerHTML = SLOTS.map(s => { const [h, m] = s.split(':').map(Number), past = today && (h * 60 + m) <= lim.getHours() * 60 + lim.getMinutes(); return `<option value="${s}" ${past ? 'disabled' : ''}>${s}</option>`; }).join('');
  const first = [...sel.options].find(o => !o.disabled);
  sel.value = keep && !sel.querySelector(`option[value="${keep}"]`)?.disabled ? keep : (first ? first.value : '');
}
function openForm() {
  const now = new Date(), dEl = $('#bkDate'), max = new Date(now.getTime() + 30 * 864e5);
  dEl.min = ymd(now); dEl.max = ymd(max);
  if (!dEl.value || dEl.value < dEl.min) dEl.value = (now.getHours() * 60 + now.getMinutes() > 21 * 60) ? ymd(new Date(now.getTime() + 864e5)) : ymd(now);
  const sv = store.get(); if (sv.name && !$('#bkName').value) $('#bkName').value = sv.name; if (sv.phone && !$('#bkPhone').value) $('#bkPhone').value = sv.phone;
  fillTimes(); $('#bkErr').textContent = ''; $('#bkForm').hidden = false; $('#bkOk').hidden = true;
  $('#bkOv').hidden = false; document.body.style.overflow = 'hidden'; render(); setTimeout(() => $('#bkName').focus(), 50);
}
function closeForm() { $('#bkOv').hidden = true; document.body.style.overflow = ''; render(); }
document.addEventListener('click', e => {
  if (e.target.closest('[data-book]')) { openForm(); return; }
  if (e.target.closest('[data-bkx]') || e.target === $('#bkOv')) closeForm();
  const p = e.target.closest('[data-ppl]'); if (p) { ppl = Math.max(1, Math.min(20, ppl + +p.dataset.ppl)); $('#bkPpl').textContent = ppl; }
});
document.addEventListener('keydown', e => { if (e.key === 'Escape' && !$('#bkOv').hidden) closeForm(); });
$('#bkDate').addEventListener('change', fillTimes);

$('#bkGo').addEventListener('click', async () => {
  const err = $('#bkErr'), btn = $('#bkGo'); err.textContent = '';
  const ten = $('#bkName').value.trim(), sdt = $('#bkPhone').value.trim(), d = $('#bkDate').value, t = $('#bkTime').value;
  if (ten.length < 2) return err.textContent = 'Vui lòng nhập họ tên';
  if (sdt.replace(/\D/g, '').length < 9) return err.textContent = 'Số điện thoại chưa đúng';
  if (!d || !t) return err.textContent = 'Vui lòng chọn ngày và giờ đến';
  btn.disabled = true; btn.textContent = 'Đang gửi…';
  try {
    const r = await fetch('/api/public/book', { method: 'POST', headers: { 'Content-Type': 'application/json', 'X-JC': '1' },
      body: JSON.stringify({ ten, sdt, gioDen: d + 'T' + t, soNguoi: ppl, ghiChu: $('#bkNote').value.trim() || null, website: $('#bkWeb').value,
        items: Object.entries(cart).map(([maMon, soLuong]) => ({ maMon, soLuong })) }) });
    const j = await r.json().catch(() => ({}));
    if (!r.ok) throw new Error(j.error || 'Không gửi được, vui lòng thử lại hoặc gọi 1900 8888');
    const n = Object.values(cart).reduce((a, b) => a + b, 0);
    cart = {}; store.set({ name: ten, phone: sdt, cart }); 
    $('#bkForm').hidden = true; const ok = $('#bkOk'); ok.hidden = false;
    ok.innerHTML = `<div class="bk-done"><div class="tick">✓</div><h3>Đặt bàn thành công</h3><p class="code">Mã đặt bàn <b>DB${String(j.ma_dat).padStart(5, '0')}</b></p>
      <ul><li>Khách: <b>${esc(ten)}</b> · ${ppl} người</li><li>Thời gian: <b>${esc(j.gio)}</b></li><li>Bàn số: <b>${esc(j.so_ban)}</b></li>${n ? `<li>Món gọi trước: <b>${n}</b> (thanh toán tại nhà hàng)</li>` : ''}</ul>
      <p class="bk-note">Hãy chụp lại màn hình này và đọc mã khi đến nhà hàng. Cần đổi lịch: 1900 8888.</p><button type="button" class="lx-btn gold" data-bkx>Đóng</button></div>`;
    render();
  } catch (e) { err.textContent = e.message; }
  finally { btn.disabled = false; btn.textContent = 'Xác nhận đặt bàn'; }
});

render();
})();
