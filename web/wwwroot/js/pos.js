/* POS: sơ đồ bàn, gọi món, thanh toán, hóa đơn QR — hoạt động offline (hàng đợi) */
(() => {
const { $, $$, esc, money, api, toast, modal, food, bus, confirm: ask, dt, uid, debounce, catEmoji } = JC;
const ROLE = document.body.dataset.role, BANK = window.POS_CFG || {};
const SC = { 'Trống': ['Trong', 'ok', 'Trống'], 'Đặt trước': ['Dat', 'warn', 'Đặt trước'], 'Đang phục vụ': ['Phuc', 'pri', 'Đang phục vụ'], 'Đã thanh toán': ['Paid', 'info', 'Cần dọn'] };
const IS = { 'Chờ': ['warn', 'Chờ bếp'], 'Đang nấu': ['info', 'Đang nấu'], 'Đã ra': ['ok', 'Đã ra'] };
let T = [], M = { cats: [], items: [] }, flt = 'all', sheet = null, cur = null, order = { bill: null, lines: [] }, cart = {}, cat = 'all', q = '';
const pend = {}; let pendingAdd = new URLSearchParams(location.search).get('add'), tq = '';   // món đã gọi khi offline, chờ đồng bộ

/* ---------- Sơ đồ bàn ---------- */
async function loadTables() {
  try { T = await api('/api/pos/tables'); renderTables(); }
  catch (e) { if (!T.length) $('#tables').innerHTML = `<div class="empty" style="grid-column:1/-1"><big>📡</big>${esc(e.message)}</div>`; }
}
function renderTables() {
  const cnt = { all: T.length }; T.forEach(t => cnt[t.trang_thai] = (cnt[t.trang_thai] || 0) + 1);
  $('#flt').innerHTML = [['all', 'Tất cả'], ['Trống', 'Trống'], ['Đặt trước', 'Đặt trước'], ['Đang phục vụ', 'Đang phục vụ'], ['Đã thanh toán', 'Cần dọn']]
    .map(([k, l]) => `<button class="chip ${flt === k ? 'on' : ''}" data-f="${k}">${l}<em>${cnt[k] || 0}</em></button>`).join('');
  const list = T.filter(t => (flt === 'all' || t.trang_thai === flt) && (!tq || ('ban ' + t.so_ban + ' ' + (t.dat_ten || '')).toLowerCase().includes(tq)));
  $('#tables').innerHTML = list.map(t => {
    const [cls, bc, lb] = SC[t.trang_thai] || SC['Trống']; const p = pend[t.ma_ban];
    let body = '';
    if (t.trang_thai === 'Đang phục vụ') {
      const tot = +t.so_mon || 1, ra = +t.mon_ra || 0, nau = +t.mon_nau || 0, cho = +t.mon_cho || 0;
      body = `<div class="amt">${money(t.tong_tien)}</div><div class="prog" title="Tiến độ món"><i style="width:${ra / tot * 100}%;background:var(--ok)"></i><i style="width:${nau / tot * 100}%;background:var(--info)"></i><i style="width:${cho / tot * 100}%;background:var(--warn)"></i></div>
        <div class="xs mut">${ra}/${t.so_mon} món đã ra${cho + nau ? ` · <b style="color:var(--brand-d)">${cho + nau} chưa ra</b>` : ' ✓'}</div>`;
    } else if (t.trang_thai === 'Đặt trước') body = `<div class="sm"><b>${esc(t.dat_ten || '')}</b></div><div class="xs mut">🕖 ${dt(t.dat_gio, { hour: '2-digit', minute: '2-digit' })} · ${t.dat_nguoi || ''} người${+t.dat_mon > 0 ? ' · ' + t.dat_mon + ' món đặt trước' : ''}</div>`;
    else if (t.trang_thai === 'Đã thanh toán') body = `<div class="xs mut">Khách đã thanh toán.<br>Chạm để dọn bàn.</div>`;
    else body = `<div class="xs mut">${esc(t.ghi_chu || '')}</div>`;
    return `<div class="tb ${cls}" data-b="${t.ma_ban}"><div style="display:flex;justify-content:space-between;align-items:start"><div><div class="no">Bàn ${esc(t.so_ban)}</div><div class="seat">${t.so_cho} chỗ</div></div><span class="badge ${bc}">${lb}</span></div>
      <div class="st"><div style="flex:1">${body}${p ? '<div class="xs" style="color:#a96a00;font-weight:700">☁ Có món chờ đồng bộ</div>' : ''}</div></div></div>`;
  }).join('') || '<div class="empty" style="grid-column:1/-1"><big>🪑</big>Không có bàn nào</div>';
}
document.addEventListener('click', e => {
  const f = e.target.closest('[data-f]'); if (f) { flt = f.dataset.f; renderTables(); }
  const b = e.target.closest('.tb'); if (b) openTable(T.find(t => t.ma_ban === b.dataset.b));
});

async function openTable(t) {
  if (!t) return;
  if (t.trang_thai === 'Đã thanh toán') {
    const m = modal(`<div class="mh"><h2>Bàn ${esc(t.so_ban)} · đã thanh toán</h2><button class="btn sm" data-x>Đóng</button></div><div class="mc"><p style="margin:0 0 6px">${t.last_hd ? 'Hóa đơn gần nhất: <b>' + esc(t.last_hd) + '</b>' : 'Khách đã thanh toán.'}</p><p class="mut sm" style="margin:0">Xem / in lại hóa đơn, hoặc xác nhận bàn đã dọn xong.</p></div>
      <div class="mf">${t.last_hd ? '<button class="btn" id="vi">🧾 Xem hóa đơn</button>' : ''}<button class="btn pri" id="dn">Đã dọn xong</button></div>`);
    const vi = $('#vi', m.el); if (vi) vi.onclick = () => showInvoice(t.last_hd);
    $('#dn', m.el).onclick = async () => { m.close(); const r = await act('/api/pos/table-status', { maBan: t.ma_ban, trangThai: 'Trống' }, { queue: true }); toast(r?.queued ? 'Đã lưu, sẽ đồng bộ khi có mạng' : 'Bàn đã sẵn sàng', r?.queued ? 'warn' : 'ok'); };
    return;
  }
  if (t.trang_thai === 'Đặt trước') {
    const m = modal(`<div class="mc"><h2>Bàn ${esc(t.so_ban)} đã được đặt trước</h2><p style="margin:10px 0 4px"><b>${esc(t.dat_ten || '')}</b> · ${t.dat_nguoi || ''} người</p><p class="mut" style="margin:0">🕖 ${dt(t.dat_gio, { hour: '2-digit', minute: '2-digit', day: '2-digit', month: '2-digit' })} ${t.dat_sdt ? '· 📞 ' + esc(t.dat_sdt) : ''}</p></div>
      <div class="mf"><button class="btn dng" id="rx">Hủy đặt bàn</button><button class="btn pri" id="rg">Khách đã đến → Mở bàn</button></div>`);
    $('#rg', m.el).onclick = () => { m.close(); openSheet(t); };
    $('#rx', m.el).onclick = async () => { m.close(); const r = await act('/api/pos/table-status', { maBan: t.ma_ban, trangThai: 'Trống', maDat: t.ma_dat }, { queue: true }); toast(r?.queued ? 'Đã lưu, sẽ đồng bộ khi có mạng' : 'Đã hủy đặt bàn', r?.queued ? 'warn' : undefined); };
    return;
  }
  openSheet(t);
}
async function act(url, body, opt = {}) {
  try { const r = await api(url, { body, ...opt }); await loadTables(); return r; } catch (e) { toast(e.message, 'err'); throw e; }
}

/* ---------- Thực đơn: dùng bản đã có ngay, đồng thời làm mới nền (không để màn hình trống) ---------- */
let menuAt = 0, menuErr = '';
async function ensureMenu(force) {
  if (!force && M.items.length && Date.now() - menuAt < 60000) return;
  try { const m = await api('/api/pos/menu'); if (m && Array.isArray(m.items)) { M = m; menuAt = Date.now(); menuErr = ''; } }
  catch (e) { menuErr = e.message || 'Lỗi mạng'; }
}
async function reloadMenu() { await ensureMenu(true); if (sheet) { renderCats(); renderDishes(); } }

/* ---------- Sheet gọi món ---------- */
async function openSheet(t) {
  cur = t; cart = {}; cat = 'all'; q = '';
  await ensureMenu();
  sheet = modal(`<div class="mh"><div style="flex:1"><h2>Bàn ${esc(t.so_ban)} <span class="badge ${(SC[t.trang_thai] || [])[1]}" id="shSt"></span></h2><div class="xs mut" id="shSub"></div></div>
    <button class="btn sm" id="shRes" title="Đặt trước"><svg class="ic" style="width:16px;height:16px"><use href="#i-cal"/></svg><span class="hide-m">Đặt trước</span></button><button class="btn sm" data-x>Đóng</button></div>
    <div class="tabs2"><button class="on" data-tab="menu">🍽 Thực đơn</button><button data-tab="cart" id="tabCart">🧾 Đơn</button></div>
    <div class="pos-grid" data-tab="menu"><div class="pos-menu"><div class="search" style="margin-bottom:10px"><svg class="ic"><use href="#i-search"/></svg><input class="inp" id="mq" placeholder="Tìm món…" autocomplete="off"></div><div class="chips" id="mc"></div><div class="dishes" id="dishes"></div></div><div class="pos-cart" id="cartP"></div></div>`,
    { cls: 'wide full', onClose: () => { sheet = null; cur = null; } });
  const el = sheet.el;
  el.addEventListener('click', onSheetClick);
  $('#mq', el).oninput = debounce(e => { q = e.target.value; renderDishes(); }, 120);
  $('#shRes', el).onclick = reserveModal;
  renderCats(); renderDishes(); await loadOrder();
  if (t.ma_dat && +t.dat_mon > 0 && !order.bill) preorderBanner(t);
  $('#dishes', el).addEventListener('click', e => { if (e.target.closest('[data-retry]')) reloadMenu(); });
  if (pendingAdd) { addCart(pendingAdd, 1); pendingAdd = null; history.replaceState(null, '', '/pos'); }
}
/* Khách đặt bàn online kèm món: hiện nút thêm toàn bộ vào đơn (nhân viên vẫn bấm Gửi bếp để xác nhận) */
async function preorderBanner(t) {
  let items = [];
  try { items = await api('/api/pos/booking/' + t.ma_dat); } catch { return; }
  if (!items.length || !sheet) return;
  const box = document.createElement('div');
  box.style.cssText = 'display:flex;gap:10px;align-items:center;justify-content:space-between;margin:0 0 10px;padding:10px 12px;border-radius:12px;background:rgba(232,116,42,.12);border:1px solid rgba(232,116,42,.4)';
  box.innerHTML = `<div class="sm"><b>Khách đặt trước ${items.reduce((a, i) => a + i.so_luong, 0)} món</b><div class="xs mut">${items.map(i => esc(i.so_luong + '× ' + i.ten_mon)).join(', ')}</div></div><button class="btn pri sm" type="button">Thêm vào đơn</button>`;
  $('button', box).onclick = () => { items.forEach(i => addCart(i.ma_mon, i.so_luong)); box.remove(); renderDishes(); renderCart(); toast('Đã thêm món khách đặt trước. Bấm Gửi bếp để xác nhận.', 'ok'); };
  const pm = $('.pos-menu', sheet.el); pm.insertBefore(box, pm.firstChild);
}
function showTab(k) {
  if (!sheet) return; $$('.tabs2 button', sheet.el).forEach(b => b.classList.toggle('on', b.dataset.tab === k)); $('.pos-grid', sheet.el).dataset.tab = k;
}
function onSheetClick(e) {
  const tab = e.target.closest('[data-tab]'); if (tab && tab.tagName === 'BUTTON') { $$('.tabs2 button', sheet.el).forEach(b => b.classList.toggle('on', b === tab)); $('.pos-grid', sheet.el).dataset.tab = tab.dataset.tab; return; }
  const c = e.target.closest('[data-cat]'); if (c) { cat = c.dataset.cat; renderCats(); renderDishes(); return; }
  const d = e.target.closest('.dish'); if (d) { addCart(d.dataset.m, 1); return; }
  const a = e.target.closest('[data-a]'); if (!a) return;
  const m = a.dataset.m, k = a.dataset.a;
  if (k === 'cinc') addCart(m, 1); else if (k === 'cdec') addCart(m, -1); else if (k === 'cnote') note(m);
  else if (k === 'sinc') setLine(m, +a.dataset.q + 1); else if (k === 'sdec') setLine(m, +a.dataset.q - 1);
  else if (k === 'send') send(); else if (k === 'pay') payModal(); else if (k === 'cancel') cancelBill();
}
function renderCats() {
  $('#mc', sheet.el).innerHTML = `<button class="chip ${cat === 'all' ? 'on' : ''}" data-cat="all">Tất cả</button>` + M.cats.map(c => `<button class="chip ${cat === c.ma_loai_sp ? 'on' : ''}" data-cat="${c.ma_loai_sp}">${catEmoji(c.ten_loai_sp, c.icon)} ${esc(c.ten_loai_sp)}</button>`).join('');
}
function renderDishes() {
  const s = q.trim().toLowerCase();
  const list = JC.rank(M.items.filter(i => (cat === 'all' || i.ma_loai === cat) && (!s || JC.fold(i.ten_mon).includes(JC.fold(s)))), s, ['ten_mon']);
  $('#dishes', sheet.el).innerHTML = list.map(i => `<div class="dish" data-m="${i.ma_mon}" role="button">${food(i)}<b>${esc(i.ten_mon)}</b><span class="p">${money(i.gia_ban)}</span>${cart[i.ma_mon] ? `<span class="q">${cart[i.ma_mon].q}</span>` : ''}</div>`).join('') || (M.items.length ? '<div class="empty">Không tìm thấy món</div>' : `<div class="empty" style="grid-column:1/-1"><big>🍽</big>${menuErr ? 'Chưa tải được thực đơn: ' + esc(menuErr) : 'Thực đơn đang trống hoặc đang tải…'}<div style="margin-top:10px"><button class="btn pri" data-retry>Tải lại thực đơn</button></div></div>`);
}
function badge(m) {
  const el = sheet && $(`.dish[data-m="${m}"]`, sheet.el); if (!el) return;
  let b = $('.q', el); const c = cart[m];
  if (!c) { b && b.remove(); return; }
  if (!b) { b = document.createElement('span'); b.className = 'q'; el.appendChild(b); }
  b.textContent = c.q;
}
function addCart(m, d) {
  const c = cart[m] || (cart[m] = { q: 0, n: '' }); c.q += d; if (c.q <= 0) delete cart[m];
  badge(m); renderCart();   // chỉ cập nhật huy hiệu số lượng, không dựng lại toàn bộ lưới món + ảnh
}
function note(m) {
  const mm = modal(`<div class="mc"><h2 style="margin-bottom:10px">Ghi chú món</h2><input class="inp" id="nt" maxlength="100" placeholder="VD: không hành, ít cay, chín vừa…" value="${esc(cart[m]?.n || '')}"></div><div class="mf"><button class="btn" data-x>Hủy</button><button class="btn pri" id="ntOk">Lưu</button></div>`);
  $('#nt', mm.el).focus(); $('#ntOk', mm.el).onclick = () => { if (cart[m]) cart[m].n = $('#nt', mm.el).value.trim(); mm.close(); renderCart(); };
}
async function loadOrder() {
  if (!cur) return;
  try { order = await api('/api/pos/order/' + cur.ma_ban); } catch { order = { bill: null, lines: [] }; }
  renderCart();
}
const sub = () => order.lines.reduce((a, l) => a + +l.thanh_tien, 0);
function renderCart() {
  if (!sheet) return;
  const itemOf = m => M.items.find(i => i.ma_mon === m) || { ten_mon: m, gia_ban: 0 };
  const cl = Object.entries(cart), pl = pend[cur.ma_ban] || [];
  const cartTot = cl.reduce((a, [m, c]) => a + c.q * itemOf(m).gia_ban, 0) + pl.reduce((a, p) => a + p.soLuong * itemOf(p.maMon).gia_ban, 0);
  const total = sub() + cartTot, nSent = order.lines.length, nCart = cl.length;
  const canEdit = l => l.trang_thai === 'Chờ' || ROLE !== 'nhanvien';
  const b = order.bill;
  $('#shSt', sheet.el).textContent = b ? 'Đang phục vụ' : 'Trống'; $('#shSt', sheet.el).className = 'badge ' + (b ? 'pri' : 'ok');
  $('#shSub', sheet.el).textContent = b ? `Hóa đơn ${b.ma_hoa_don} · mở lúc ${dt(b.ngay_lap, { hour: '2-digit', minute: '2-digit' })}${b.ten_nv ? ' · ' + b.ten_nv : ''}` : `${cur.so_cho} chỗ · ${cur.ghi_chu || ''}`;
  $('#tabCart', sheet.el).textContent = `🧾 Đơn (${nSent + nCart + pl.length})`;
  $('#shRes', sheet.el).style.display = b ? 'none' : '';
  const sentHtml = order.lines.map(l => `<div class="ln">${food(l, 'thumb')}
      <div class="nm"><b>${esc(l.ten_mon)}</b><span class="badge ${(IS[l.trang_thai] || IS['Chờ'])[0]}">${(IS[l.trang_thai] || IS['Chờ'])[1]}</span> <span class="xs mut">${money(l.don_gia)}</span>${l.ghi_chu ? `<div class="xs" style="color:#a96a00">✎ ${esc(l.ghi_chu)}</div>` : ''}</div>
      ${canEdit(l) ? `<div class="qty"><button data-a="sdec" data-m="${l.ma_mon}" data-q="${l.so_luong}">−</button><span>${l.so_luong}</span><button data-a="sinc" data-m="${l.ma_mon}" data-q="${l.so_luong}">+</button></div>` : `<b>×${l.so_luong}</b>`}</div>`).join('');
  const cartHtml = cl.map(([m, c]) => { const i = itemOf(m); return `<div class="ln"><div class="nm"><b>${esc(i.ten_mon)}</b><span class="xs mut">${money(i.gia_ban)}</span> <a href="#" data-a="cnote" data-m="${m}" class="xs" style="color:var(--brand-d);font-weight:700" onclick="return false">✎ ghi chú</a>${c.n ? `<div class="xs" style="color:#a96a00">${esc(c.n)}</div>` : ''}</div>
      <div class="qty"><button data-a="cdec" data-m="${m}">−</button><span>${c.q}</span><button data-a="cinc" data-m="${m}">+</button></div></div>`; }).join('');
  const pendHtml = pl.map(p => `<div class="ln"><div class="nm"><b>${esc(itemOf(p.maMon).ten_mon)}</b><span class="badge warn">☁ Chờ đồng bộ</span></div><b>×${p.soLuong}</b></div>`).join('');
  $('#cartP', sheet.el).innerHTML = `<div class="cl">
    ${sentHtml ? `<div class="xs mut b" style="padding:8px 0 0;text-transform:uppercase;letter-spacing:.08em">Đã gọi</div>${sentHtml}` : ''}
    ${pendHtml ? `<div class="xs mut b" style="padding:10px 0 0;text-transform:uppercase;letter-spacing:.08em">Đang chờ mạng</div>${pendHtml}` : ''}
    ${cartHtml ? `<div class="xs b" style="padding:10px 0 0;text-transform:uppercase;letter-spacing:.08em;color:var(--brand-d)">Món mới (chưa gửi bếp)</div>${cartHtml}` : ''}
    ${!sentHtml && !cartHtml && !pendHtml ? '<div class="empty"><big>🛒</big>Chọn món từ thực đơn để bắt đầu</div>' : ''}</div>
    <div class="cf"><div class="tot"><span>Tạm tính</span><span>${money(total)}</span></div>
      <div style="display:flex;gap:8px;flex-wrap:wrap">
        ${b && ROLE !== 'nhanvien' || (b && !order.lines.some(l => l.trang_thai !== 'Chờ')) ? '<button class="btn dng" data-a="cancel" title="Hủy hóa đơn">Hủy</button>' : ''}
        ${nCart ? `<button class="btn pri lg" style="flex:1" data-a="send">🔥 Gửi bếp (${cl.reduce((a, [, c]) => a + c.q, 0)})</button>` : ''}
        ${b && !nCart ? `<button class="btn ok lg" style="flex:1" data-a="pay">💳 Thanh toán ${money(sub())}</button>` : ''}
      </div></div>`;
}
async function send() {
  const items = Object.entries(cart).map(([maMon, c]) => ({ maMon, soLuong: c.q, ghiChu: c.n || null }));
  const body = { clientId: uid(), maBan: cur.ma_ban, items };
  try {
    const r = await api('/api/pos/order', { body, queue: true });
    cart = {};
    if (r.queued) { (pend[cur.ma_ban] ||= []).push(...items); toast('Mất mạng: đã lưu order, sẽ tự gửi bếp khi có mạng', 'warn'); renderCart(); renderDishes(); }
    else { toast('Đã gửi bếp 🔥', 'ok'); await loadOrder(); renderDishes(); showTab('cart'); }
    loadTables();
  } catch (e) { toast(e.message, 'err'); }
}
async function setLine(m, qty) {
  try { await api('/api/pos/line', { body: { maHoaDon: order.bill.ma_hoa_don, maMon: m, soLuong: qty } }); await loadOrder(); loadTables(); } catch (e) { toast(e.message, 'err'); }
}
async function cancelBill() {
  if (!await ask('Hủy hóa đơn này? Các món đã gọi sẽ bị xóa.', 'Hủy hóa đơn', true)) return;
  try { await api('/api/pos/cancel', { body: { maHoaDon: order.bill.ma_hoa_don } }); toast('Đã hủy hóa đơn'); sheet.close(); loadTables(); } catch (e) { toast(e.message, 'err'); }
}
function reserveModal() {
  const d = new Date(Date.now() + 3600e3); d.setMinutes(0, 0, 0);
  const v = new Date(d.getTime() - d.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
  const m = modal(`<div class="mh"><h2>Đặt trước bàn ${esc(cur.so_ban)}</h2><button class="btn sm" data-x>Đóng</button></div><div class="mc"><div class="fg">
    <div><label class="f">Tên khách *</label><input class="inp" id="rn"></div><div><label class="f">Số điện thoại</label><input class="inp" id="rp" type="tel"></div>
    <div><label class="f">Giờ đến</label><input class="inp" id="rt" type="datetime-local" value="${v}"></div><div><label class="f">Số người</label><input class="inp" id="rs" type="number" min="1" value="2"></div>
    <div class="full"><label class="f">Ghi chú</label><input class="inp" id="rg"></div></div></div><div class="mf"><button class="btn" data-x>Hủy</button><button class="btn pri" id="rok">Xác nhận đặt bàn</button></div>`);
  $('#rok', m.el).onclick = async () => {
    try { await api('/api/pos/reserve', { body: { maBan: cur.ma_ban, tenKhach: $('#rn', m.el).value, sdt: $('#rp', m.el).value, gioDen: $('#rt', m.el).value, soNguoi: +$('#rs', m.el).value || 2, ghiChu: $('#rg', m.el).value } }); toast('Đã đặt bàn', 'ok'); m.close(); sheet && sheet.close(); loadTables(); } catch (e) { toast(e.message, 'err'); }
  };
}

/* ---------- Thanh toán ---------- */
function payModal() {
  const b = order.bill, tong = sub(); let giam = 0, vlabel = '', vcode = '', method = 'Tiền mặt';
  const m = modal(`<div class="mh"><h2>Thanh toán · Bàn ${esc(cur.so_ban)}</h2><button class="btn sm" data-x>Đóng</button></div><div class="mc" style="display:grid;gap:16px">
    <div style="background:#faf5ec;border-radius:14px;padding:12px 14px">${order.lines.map(l => `<div style="display:flex;justify-content:space-between;gap:8px" class="sm"><span>${l.so_luong}× ${esc(l.ten_mon)}</span><span>${money(l.thanh_tien)}</span></div>`).join('')}</div>
    <div><label class="f">Mã voucher (nhập tay hoặc quét QR của khách)</label><div style="display:flex;gap:8px"><input class="inp" id="vc" placeholder="VD: WELCOME10 / JCXXXXXX" style="text-transform:uppercase"><button class="btn" id="vq" title="Quét QR">📷</button><button class="btn" id="vk">Áp dụng</button></div><div id="vm" class="xs" style="margin-top:6px"></div></div>
    <div class="fg"><div><label class="f">SĐT khách (tích điểm, tuỳ chọn)</label><input class="inp" id="kp" type="tel" inputmode="numeric"></div><div><label class="f">Tên khách</label><input class="inp" id="kt"></div><div class="full xs mut" id="km"></div></div>
    <div><label class="f">Phương thức thanh toán</label><div class="pm"><label><input type="radio" name="pm" value="Tiền mặt" checked><span>💵 Tiền mặt</span></label><label><input type="radio" name="pm" value="Chuyển khoản"><span>📲 Online / CK</span></label><label><input type="radio" name="pm" value="Thẻ"><span>💳 Thẻ</span></label></div></div>
    <div id="pmx"></div>
    <div style="display:flex;justify-content:space-between;align-items:center;background:var(--side);color:#fff;border-radius:16px;padding:14px 18px"><span>Khách cần trả</span><b style="font-size:1.6rem" id="pt">${money(tong)}</b></div></div>
    <div class="mf"><button class="btn" data-x>Hủy</button><button class="btn ok lg" id="pok">Xác nhận thanh toán</button></div>`, { cls: 'mid' });
  const e = m.el, due = () => Math.max(tong - giam, 0);
  const upd = () => { $('#pt', e).textContent = money(due()); pmx(); };
  function pmx() {
    const x = $('#pmx', e);
    if (method === 'Tiền mặt') x.innerHTML = `<label class="f">Khách đưa</label><input class="inp" id="gv" type="number" inputmode="numeric" placeholder="${due()}"><div class="quick" style="margin-top:8px">${[due(), 100000, 200000, 500000].map(v => `<button class="btn sm" data-v="${v}">${money(v)}</button>`).join('')}</div><div class="b" id="gc" style="margin-top:8px"></div>`;
    else if (method === 'Chuyển khoản' && BANK.id && BANK.acc) x.innerHTML = `<div class="c"><img alt="VietQR" style="width:230px;max-width:100%;border-radius:14px;border:1px solid var(--line)" src="https://img.vietqr.io/image/${encodeURIComponent(BANK.id)}-${encodeURIComponent(BANK.acc)}-compact2.png?amount=${due()}&addInfo=${encodeURIComponent(b.ma_hoa_don)}&accountName=${encodeURIComponent(BANK.name || '')}" onerror="this.outerHTML='<div class=mut>Không tải được mã QR (cần Internet)</div>'"><div class="xs mut">Quét mã để chuyển khoản · nội dung: ${esc(b.ma_hoa_don)}</div></div>`;
    else if (method === 'Chuyển khoản') x.innerHTML = `<div class="xs mut">Thanh toán online/chuyển khoản. (Cấu hình tài khoản ngân hàng để hiện mã VietQR — xem hướng dẫn.)</div>`; else x.innerHTML = '';
  }
  e.addEventListener('input', ev => { if (ev.target.id === 'gv') { const c = +ev.target.value - due(); $('#gc', e).textContent = ev.target.value ? (c >= 0 ? `Tiền thừa: ${money(c)}` : `Còn thiếu: ${money(-c)}`) : ''; } });
  e.addEventListener('click', ev => { const v = ev.target.closest('[data-v]'); if (v) { $('#gv', e).value = v.dataset.v; $('#gv', e).dispatchEvent(new Event('input', { bubbles: true })); } });
  e.addEventListener('change', ev => { if (ev.target.name === 'pm') { method = ev.target.value; pmx(); } });
  async function check() {
    const code = $('#vc', e).value.trim(); vcode = ''; giam = 0; $('#vm', e).textContent = '';
    if (!code) return upd();
    try { const r = await api('/api/pos/voucher-check', { body: { maHoaDon: b.ma_hoa_don, code, khPhone: $('#kp', e).value } }); giam = r.giam; vcode = code; $('#vm', e).innerHTML = `<span style="color:var(--ok);font-weight:700">✓ ${esc(r.label)}: giảm ${money(r.giam)}</span>`; }
    catch (er) { $('#vm', e).innerHTML = `<span style="color:var(--bad);font-weight:700">✗ ${esc(er.message)}</span>`; }
    upd();
  }
  $('#vk', e).onclick = check;
  $('#vq', e).onclick = async () => { const t = await JC.scan(); if (t) { $('#vc', e).value = t.trim().toUpperCase(); check(); } };
  $('#kp', e).onchange = async ev => { const p = ev.target.value.trim(); if (p.length < 8) return; try { const r = await api('/api/pos/customer?phone=' + encodeURIComponent(p)); if (r.customer) { $('#kt', e).value = r.customer.ten_khach_hang; $('#km', e).textContent = `Khách quen · ${r.customer.diem_tich_luy} điểm`; } else $('#km', e).textContent = 'Khách mới — sẽ được tạo khi thanh toán'; } catch { } };
  $('#pok', e).onclick = async () => {
    const code = $('#vc', e).value.trim(), btn = $('#pok', e);
    if (code && !vcode && JC.online) { await check(); if (!vcode) return; }
    if (!JC.online && code) return toast('Voucher cần có mạng để kiểm tra. Hãy xóa mã hoặc chờ có mạng.', 'warn');
    btn.disabled = true;
    const body = { clientId: uid(), maHoaDon: b.ma_hoa_don, phuongThuc: method, voucher: vcode || null, khPhone: $('#kp', e).value.trim() || null, khTen: $('#kt', e).value.trim() || null };
    try {
      const r = await api('/api/pos/pay', { body, queue: !vcode });
      m.close();
      const inv = r.queued ? { ma_hoa_don: b.ma_hoa_don, tong, giam: 0, thanh_tien: tong, phuong_thuc: method, queued: true } : r;
      if (r.queued) toast('Mất mạng: thanh toán đã lưu, sẽ tự đồng bộ khi có mạng', 'warn');
      const soBan = cur?.so_ban, ls = order.lines.slice();
      sheet && sheet.close(); loadTables();
      try { receipt(inv, ls, b, soBan); } catch (e2) { console.error(e2); toast('Đã thanh toán ' + inv.ma_hoa_don + '. Mở lại hóa đơn từ sơ đồ bàn (bàn "Cần dọn").', 'ok'); }
    } catch (er) { toast(er.message, 'err'); btn.disabled = false; }
  };
  pmx();
}

async function showInvoice(id) {
  try {
    const { bill: b, lines } = await api('/api/invoices/' + encodeURIComponent(id));
    receipt({ ma_hoa_don: b.ma_hoa_don, tong: b.tong_tien, giam: b.giam_gia, thanh_tien: b.thanh_tien, phuong_thuc: b.phuong_thuc_thanh_toan, qr_token: b.qr_token }, lines, { ngay_lap: b.ngay_lap, ten_nv: b.ten_nv }, b.so_ban);
  } catch (e) { toast('Không mở được hóa đơn: ' + e.message, 'err'); }
}
function receiptHtml(inv, lines, b, soBan) {
  const url = inv.qr_token && JC.pref('qrbill', true) ? location.origin + '/r/' + inv.qr_token : '';
  return `<div class="receipt"><h2>JOHN CHEF</h2><div class="ctr">Nhà hàng ẩm thực châu Âu<br>ĐT: 1900 8888</div><hr>
    <div class="rw"><span>HĐ: ${esc(inv.ma_hoa_don)}</span><span>${dt(b?.ngay_lap || new Date(), { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit' })}</span></div>
    <div class="rw"><span>Bàn: ${esc(soBan ?? cur?.so_ban ?? '')}</span><span>NV: ${esc(b?.ten_nv || '')}</span></div><hr>
    ${lines.map(l => `<div>${esc(l.ten_mon)}</div><div class="rw"><span>&nbsp;&nbsp;${l.so_luong} x ${JC.num(l.don_gia)}</span><span>${JC.num(l.thanh_tien)}</span></div>`).join('')}<hr>
    <div class="rw"><span>Tạm tính</span><span>${JC.num(inv.tong)}</span></div>${+inv.giam ? `<div class="rw"><span>Giảm giá</span><span>-${JC.num(inv.giam)}</span></div>` : ''}
    <div class="rw" style="font-size:16px;font-weight:700"><span>THÀNH TIỀN</span><span>${JC.num(inv.thanh_tien)}đ</span></div>
    <div class="rw"><span>Thanh toán</span><span>${esc(inv.phuong_thuc || '')}</span></div><hr>
    ${url ? `<div class="ctr">Quét QR để đánh giá &amp; nhận voucher ưu đãi</div><div class="qrb">${(() => { try { return JC.qr(url, 3); } catch { return ''; } })()}</div>` : (inv.queued ? '<div class="ctr">Đã lưu offline — QR đánh giá sẽ có sau khi đồng bộ</div>' : '')}
    <div class="ctr" style="margin-top:8px">Cảm ơn quý khách ❤</div></div>`;
}
function receipt(inv, lines, b, soBan) {
  const html = receiptHtml(inv, lines, b, soBan);
  const m = modal(`<div class="mh"><h2>${inv.queued ? '☁ Đã lưu — chờ đồng bộ' : '✅ Thanh toán thành công'}</h2><button class="btn sm" data-x>Đóng</button></div><div class="mc" style="background:#f3ece0">${html}</div>
    <div class="mf"><button class="btn" data-x>Xong</button><button class="btn pri" id="rp">🖨 In hóa đơn</button></div>`);
  $('#rp', m.el).onclick = () => JC.printReceipt(html);
  if (JC.pref('autoprint', false) && !inv.queued) setTimeout(() => JC.printReceipt(html), 300);
}

/* ---------- Realtime + offline ---------- */
const refresh = debounce(() => { loadTables(); if (sheet) loadOrder(); }, 250);
bus.on('tables', refresh); bus.on('kitchen', refresh); bus.on('sse-open', refresh);
bus.on('synced', () => { for (const k in pend) delete pend[k]; refresh(); if (sheet) renderDishes(); });
bus.on('online', refresh); bus.on('menu', debounce(reloadMenu, 300));
loadTables();
api('/api/pos/menu').then(m => { M = m; menuAt = Date.now(); if (pendingAdd) { const it = m.items.find(i => i.ma_mon === pendingAdd); if (it) toast('Chọn bàn để thêm: ' + it.ten_mon, 'ok'); } }).catch(() => { });
const qi = $('#q'); if (qi) qi.addEventListener('input', () => { tq = qi.value.trim().toLowerCase(); renderTables(); });
})();
