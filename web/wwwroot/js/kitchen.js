/* Kitchen Display System: hàng đợi order + 3 cột Chờ / Đang nấu / Đã ra (realtime) */
(() => {
const { $, esc, api, toast, bus, food, debounce } = JC;
let L = [], srv = 0, got = Date.now();
const mins = t => Math.max(0, Math.round((srv + (Date.now() - got) - new Date(t).getTime()) / 60000));
async function load() {
  try { const r = await api('/api/kitchen'); L = r.lines; if (L[0]) { srv = new Date(L[0].now).getTime(); got = Date.now(); } render(); }
  catch (e) { if (!L.length) $('#kds').innerHTML = `<div class="empty" style="grid-column:1/-1"><big>📡</big>${esc(e.message)}</div>`; }
}
function render() {
  const col = (st, title, cls) => {
    const items = L.filter(l => l.trang_thai === st);
    const showItems = st === 'Đã ra' ? items.slice(-12).reverse() : items;
    return `<div class="col"><h3><span>${title}</span><span class="badge ${cls}">${items.reduce((a, l) => a + l.so_luong, 0)}</span></h3>${showItems.map(l => ticket(l, st)).join('') || '<div class="empty sm" style="padding:20px">—</div>'}</div>`;
  };
  $('#kds').innerHTML = col('Chờ', '⏳ Chờ chế biến', 'warn') + col('Đang nấu', '🔥 Đang nấu', 'info') + col('Đã ra', '✅ Đã ra món', 'ok');
  // hàng đợi theo bàn
  const bills = {}; L.forEach(l => { (bills[l.ma_hoa_don] ||= { so_ban: l.so_ban, n: 0, done: 0, t: l.ngay_goi }).n += l.so_luong; if (l.trang_thai === 'Đã ra') bills[l.ma_hoa_don].done += l.so_luong; });
  const qs = Object.values(bills);
  $('#queue').innerHTML = qs.map(b => { const p = Math.round(b.done / b.n * 100); return `<div class="qc"><div class="ring" style="--p:${p}"><i>${p}%</i></div><div><b>Bàn ${esc(b.so_ban)}</b><div class="xs mut">${b.n - b.done} món chưa ra · ${b.n} món</div></div></div>`; }).join('') || '<div class="xs mut">Chưa có order nào đang phục vụ.</div>';
}
function ticket(l, st) {
  const m = mins(l.ngay_goi), late = st !== 'Đã ra' && m >= 15;
  const next = st === 'Chờ' ? ['Đang nấu', '🔥 Bắt đầu nấu', 'pri'] : st === 'Đang nấu' ? ['Đã ra', '✅ Đã ra món', 'ok'] : ['Chờ', '↩ Hoàn tác', ''];
  return `<div class="tk ${late ? 'late' : ''}"><div class="hd"><span class="tb-no">Bàn ${esc(l.so_ban)}</span><span class="xs ${late ? 'dn b' : 'mut'}">🕒 ${m} phút trước</span></div>
    <div style="display:flex;gap:10px;align-items:center">${food(l, 'thumb')}<div style="flex:1"><b>${esc(l.ten_mon)}</b></div><b style="font-size:1.4rem">×${l.so_luong}</b></div>
    ${l.ghi_chu ? `<div class="note">✎ ${esc(l.ghi_chu)}</div>` : ''}
    <button class="btn sm ${next[2]} blk" data-h="${l.ma_hoa_don}" data-m="${l.ma_mon}" data-s="${next[0]}">${next[1]}</button></div>`;
}
document.addEventListener('click', async e => {
  const b = e.target.closest('[data-h]'); if (!b) return; b.disabled = true;
  const l = L.find(x => x.ma_hoa_don === b.dataset.h && x.ma_mon === b.dataset.m); if (l) { l.trang_thai = b.dataset.s; render(); }
  try { await api('/api/pos/item-status', { body: { maHoaDon: b.dataset.h, maMon: b.dataset.m, trangThai: b.dataset.s }, queue: true }); } catch (er) { toast(er.message, 'err'); load(); }
});
const r = debounce(load, 200); bus.on('kitchen', r); bus.on('sse-open', r); bus.on('online', r); bus.on('synced', r);
setInterval(() => { if (L.length) render(); }, 30000);
load();
})();
