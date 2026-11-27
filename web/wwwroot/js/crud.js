/* CRUD tổng quát: danh sách + tìm kiếm + thêm/sửa/xóa + xuất CSV, sinh từ metadata */
(() => {
const { $, esc, money, num, date, dt, api, toast, modal, confirm: ask, debounce } = JC;
const E = window.CRUD, ROLE = document.body.dataset.role; let R = [];

/* ---- Icon picker cho field type="icon" (Loại món ăn) ---- */
const ICON_LIST = [
  ['salad','Khai vị'],['steak','Món chính'],['pizza','Pizza'],['pasta','Mì Ý'],
  ['burger','Burger'],['bowl','Phở / Bún'],['soup','Súp'],['pot','Món hầm / Lẩu'],
  ['rice','Cơm'],['bread','Bánh mì'],['crab','Hải sản / Cua'],['shrimp','Tôm'],
  ['fish','Cá'],['squid','Mực'],['shell','Ốc / Hàu'],['meat','Thịt nướng'],
  ['drumstick','Gà'],['sausage','Xúc xích'],['duck','Vịt'],['skewer','Xiên nướng'],
  ['fries','Món phụ'],['leaf','Rau xanh'],['mountain','Tây Bắc'],['bamboo','Món tre'],
  ['pancake','Bánh crepe'],['cake','Tráng miệng'],['flan','Bánh flan'],['icecream','Kem'],
  ['chocolate','Sô-cô-la'],['cocktail','Đồ uống'],['wine','Rượu vang'],['wineset','Tiệc rượu'],
  ['coffee','Cà phê'],['tea','Trà'],['juice','Nước ép'],['smoothie','Sinh tố'],
  ['beer','Bia'],['cola','Nước ngọt'],['water','Nước suối'],['star','Món đặc biệt'],
  ['chef','Đầu bếp'],['basket','Tươi sạch'],['plate','Đĩa mặc định']
];
function iconPickerInput(id, currentVal) {
  const cur = currentVal || 'plate';
  return `<div class="icon-pick-wrap">
    <div class="icon-pick-preview" id="${id}_prev" data-val="${esc(cur)}">
      <svg class="fd" viewBox="0 0 48 48" aria-hidden="true"><use href="#fd-${esc(cur)}"/></svg>
      <span>${esc((ICON_LIST.find(x=>x[0]===cur)||['plate','Đĩa mặc định'])[1])}</span>
      <svg class="ic" style="width:14px;margin-left:auto"><use href="#i-chev"/></svg>
    </div>
    <input type="hidden" id="${id}" value="${esc(cur)}">
    <div class="icon-pick-grid" id="${id}_grid" hidden>
      ${ICON_LIST.map(([k,l])=>`<button type="button" class="icon-pick-item${k===cur?' sel':''}" data-k="${k}" title="${esc(l)}">
        <svg class="fd" viewBox="0 0 48 48" aria-hidden="true"><use href="#fd-${k}"/></svg>
        <span>${esc(l)}</span>
      </button>`).join('')}
    </div>
  </div>`;
}
document.addEventListener('click', ev => {
  const prev = ev.target.closest('.icon-pick-preview');
  if (prev) {
    const grid = document.getElementById(prev.id.replace('_prev','_grid'));
    if (grid) { grid.hidden = !grid.hidden; return; }
  }
  const item = ev.target.closest('.icon-pick-item');
  if (item) {
    const grid = item.closest('.icon-pick-grid');
    const wrap = item.closest('.icon-pick-wrap');
    if (!wrap || !grid) return;
    const inp = wrap.querySelector('input[type=hidden]');
    const pv = wrap.querySelector('.icon-pick-preview');
    if (inp) inp.value = item.dataset.k;
    if (pv) {
      pv.dataset.val = item.dataset.k;
      const svg = pv.querySelector('svg'); if(svg) svg.innerHTML = `<use href="#fd-${item.dataset.k}"/>`;
      const sp = pv.querySelector('span'); if(sp) sp.textContent = item.title;
    }
    grid.querySelectorAll('.icon-pick-item').forEach(b=>b.classList.toggle('sel', b===item));
    grid.hidden = true;
    return;
  }
  // Đóng grid nếu click ra ngoài
  document.querySelectorAll('.icon-pick-grid:not([hidden])').forEach(g=>{
    if(!g.contains(ev.target) && !ev.target.closest('.icon-pick-preview')) g.hidden=true;
  });
});
const cols = E.fields.filter(f => f.list && f.t !== 'password');
const opts = f => (f.o || '').split(';').filter(Boolean).map(x => x.split('|'));
const lbl = (f, v) => (opts(f).find(o => o[0] === String(v)) || [0, v ?? ''])[1];
function fmt(f, r) {
  const v = r[f.n]; if (v == null || v === '') return '<span class="mut">—</span>';
  switch (f.t) {
    case 'money': return money(v); case 'num': case 'int': {
      if (E.key === 'nguyen-lieu' && f.n === 'so_luong_ton') { const low = +v <= +r.muc_ton_toi_thieu; return `<b style="color:${low ? 'var(--bad)' : 'inherit'}">${num(v)}</b> ${esc(r.don_vi_tinh)} ${low ? '<span class="badge bad">Sắp hết</span>' : ''}`; }
      if (f.n === 'so_sao') return `<span class="stars">${'★'.repeat(v)}${'☆'.repeat(5 - v)}</span>`; return num(v);
    }
    case 'date': return date(v); case 'datetime': return dt(v);
    case 'status': return `<span class="badge ${+v ? 'ok' : ''}">${lbl(f, v)}</span>`;
    case 'bool': case 'select': return f.n === 'vai_tro' ? `<span class="badge ${v === 'admin' ? 'bad' : v === 'quanly' ? 'info' : 'ok'}">${esc(lbl(f, v))}</span>` : esc(lbl(f, v));
    case 'icon': return `<span style="display:inline-flex;align-items:center;gap:7px"><span style="width:34px;height:34px;border-radius:10px;display:grid;place-items:center;background:linear-gradient(135deg,#fde6cf,#f5c896)"><svg class="fd" viewBox="0 0 48 48" style="width:24px;height:24px" aria-hidden="true"><use href="#fd-${esc(v)}"/></svg></span><span style="font-size:.85rem;color:var(--mut)">${esc(v)}</span></span>`;
    default: return esc(v);
  }
}
async function load() {
  try { const q = $('#q').value; R = JC.rank(await api(`/api/crud/${E.key}?q=${encodeURIComponent(q)}`), q, cols.map(f => f.n)); render(); document.querySelector('.tbl-w')?.scrollTo?.(0, 0); }
  catch (e) { $('#rows').innerHTML = `<tr><td><div class="empty"><big>📡</big>${esc(e.message)}</div></td></tr>`; }
}
function render() {
  $('#head').innerHTML = `<tr>${cols.map(f => `<th class="${['money', 'num', 'int'].includes(f.t) ? 'r' : ''}">${esc(f.l)}</th>`).join('')}${E.edit || E.delete ? '<th></th>' : ''}</tr>`;
  $('#rows').innerHTML = R.map((r, i) => `<tr>${cols.map((f, j) => `<td data-l="${esc(f.l)}" class="${j === 0 ? 'first ' : ''}${['money', 'num', 'int'].includes(f.t) ? 'r' : ''}">${fmt(f, r)}</td>`).join('')}
    ${E.edit || E.delete ? `<td class="act">${E.edit ? `<button class="btn sm ibtn" data-e="${i}" title="Sửa"><svg class="ic" style="width:16px"><use href="#i-edit"/></svg></button> ` : ''}${E.delete ? `<button class="btn sm ibtn dng" data-d="${i}" title="Xóa"><svg class="ic" style="width:16px"><use href="#i-trash"/></svg></button>` : ''}</td>` : ''}</tr>`).join('') || `<tr><td colspan="${cols.length + 1}"><div class="empty"><big>📭</big>Chưa có dữ liệu</div></td></tr>`;
}
function form(r) {
  const isNew = !r, fs = E.fields.filter(f => !f.ro && !(f.admin && ROLE !== 'admin') && (f.t !== 'pk' || (isNew && !E.prefix)));
  const input = f => {
    const v = r ? r[f.n] : null, id = 'f_' + f.n;
    if (f.t === 'pk') return `<input class="inp" id="${id}" value="" ${E.upper ? 'style="text-transform:uppercase"' : ''} placeholder="Nhập mã">`;
    if (f.t === 'icon') return iconPickerInput(id, v);
    if (f.t === 'select' || f.t === 'bool' || f.t === 'status') return `<select class="sel" id="${id}">${opts(f).map(o => `<option value="${o[0]}" ${String(v ?? opts(f)[0][0]) === o[0] ? 'selected' : ''}>${esc(o[1])}</option>`).join('')}</select>`;
    if (f.t === 'date') return `<input class="inp" id="${id}" type="date" value="${v ? String(v).slice(0, 10) : ''}">`;
    if (f.t === 'password') return `<input class="inp" id="${id}" type="password" autocomplete="new-password" placeholder="${isNew ? 'Tối thiểu 5 ký tự' : 'Để trống nếu không đổi'}">`;
    if (['int', 'num', 'money'].includes(f.t)) return `<input class="inp" id="${id}" type="number" step="${f.t === 'int' ? 1 : 'any'}" min="0" inputmode="decimal" value="${v ?? ''}">`;
    return `<input class="inp" id="${id}" value="${esc(v ?? '')}" maxlength="255">`;
  };
  const m = modal(`<div class="mh"><h2>${isNew ? 'Thêm' : 'Sửa'} ${esc(E.title.toLowerCase())}</h2><button class="btn sm" data-x>Đóng</button></div><div class="mc"><div class="fg">${fs.map(f => `<div class="${f.n.includes('dia_chi') || f.n.includes('ghi_chu') || f.n.includes('ten_') ? 'full' : ''}"><label class="f" for="f_${f.n}">${esc(f.l)}${f.req ? ' *' : ''}</label>${input(f)}</div>`).join('')}</div>
    ${isNew && E.prefix ? '<p class="xs mut" style="margin:12px 0 0">Mã sẽ được tạo tự động.</p>' : ''}</div><div class="mf"><button class="btn" data-x>Hủy</button><button class="btn pri" id="sv">Lưu</button></div>`);
  const first = m.el.querySelector('input,select'); first && setTimeout(() => first.focus(), 50);
  $('#sv', m.el).onclick = async () => {
    const body = { _new: isNew }; if (r) body[E.pk] = r[E.pk];
    for (const f of E.fields) { const el = $('#f_' + f.n, m.el); if (el) body[f.n] = el.value; }
    for (const f of fs) if (f.req && !String(body[f.n] ?? '').trim()) { toast(f.l + ' là bắt buộc', 'err'); return; }
    try { await api(`/api/crud/${E.key}`, { body }); toast(isNew ? 'Đã thêm' : 'Đã cập nhật', 'ok'); m.close(); load(); } catch (e) { toast(e.message, 'err'); }
  };
  m.el.addEventListener('keydown', e => { if (e.key === 'Enter' && e.target.tagName === 'INPUT') $('#sv', m.el).click(); });
}
document.addEventListener('click', async e => {
  const ed = e.target.closest('[data-e]'), de = e.target.closest('[data-d]');
  if (ed) form(R[+ed.dataset.e]);
  if (de) { const r = R[+de.dataset.d]; if (await ask(`Xóa "${r[cols[1]?.n] ?? r[E.pk]}"? Hành động này không thể hoàn tác.`, 'Xóa', true)) { try { await api(`/api/crud/${E.key}/${encodeURIComponent(r[E.pk])}`, { method: 'DELETE' }); toast('Đã xóa', 'ok'); load(); } catch (er) { toast(er.message, 'err'); } } }
});
const add = $('#add'); if (add) add.onclick = () => form(null);
$('#q').oninput = debounce(load, 250);
$('#exp').onclick = () => JC.csv(R, cols.map(f => [f.n, f.l, r => ['status', 'bool', 'select'].includes(f.t) ? lbl(f, r[f.n]) : r[f.n]]), E.key + '-' + JC.todayStr());
JC.bus.on('synced', load); load();
})();
