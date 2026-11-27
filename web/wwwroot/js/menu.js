/* Quản lý thực đơn + công thức món (định lượng nguyên liệu, hao hụt, giá vốn, lãi gộp) */
(() => {
const { $, $$, esc, money, num, api, toast, modal, confirm: ask, food, debounce, catEmoji } = JC;
let I = [], C = [], NL = [], cat = 'all';
const UNITS = ['g', 'kg', 'ml', 'l', 'con', 'quả', 'ổ', 'chai', 'lon', 'cái'];
async function load() {
  try { [I, C, NL] = await Promise.all([api('/api/menu/items'), api('/api/crud/loai-san-pham'), api('/api/crud/nguyen-lieu')]); render(); }
  catch (e) { $('#grid').innerHTML = `<div class="empty" style="grid-column:1/-1"><big>📡</big>${esc(e.message)}</div>`; }
}
function render() {
  $('#cats').innerHTML = `<button class="chip ${cat === 'all' ? 'on' : ''}" data-c="all">Tất cả<em>${I.length}</em></button>` + C.map(c => `<button class="chip ${cat === c.ma_loai_sp ? 'on' : ''}" data-c="${c.ma_loai_sp}">${catEmoji(c.ten_loai_sp, c.icon)} ${esc(c.ten_loai_sp)}<em>${I.filter(i => i.ma_loai === c.ma_loai_sp).length}</em></button>`).join('');
  const s = $('#q').value.trim().toLowerCase();
  $('#grid').innerHTML = JC.rank(I.filter(i => (cat === 'all' || i.ma_loai === cat) && (!s || JC.fold(i.ten_mon).includes(JC.fold(s)))), s, ['ten_mon']).map(i => {
    const cost = +i.gia_von, margin = +i.gia_ban ? Math.round((1 - cost / +i.gia_ban) * 100) : 0;
    return `<div class="dish" data-m="${i.ma_mon}" style="${+i.trang_thai ? '' : 'opacity:.55'}">${food(i)}<b>${esc(i.ten_mon)}</b><div style="display:flex;justify-content:space-between;align-items:center"><span class="p">${money(i.gia_ban)}</span>${+i.trang_thai ? '' : '<span class="badge">Ẩn</span>'}</div>
      <div class="xs mut">Vốn ${money(cost)} · <b style="color:${margin < 40 ? 'var(--bad)' : 'var(--ok)'}">lãi ${margin}%</b> · ${i.so_nl} NVL</div></div>`;
  }).join('') || '<div class="empty" style="grid-column:1/-1">Không có món</div>';
}
function editor(id) {
  const open = async () => {
    let it = { ma_loai: C[0]?.ma_loai_sp, ten_mon: '', gia_ban: '', mo_ta: '', hinh_anh: '🍽️', trang_thai: 1 }, rc = [];
    if (id) { const d = await api('/api/menu/item/' + id); it = d.item; rc = d.recipe; }
    const m = modal(`<div class="mh"><h2>${id ? 'Sửa món' : 'Thêm món mới'}</h2><button class="btn sm" data-x>Đóng</button></div><div class="mc">
      <div class="fg"><div class="full"><label class="f">Tên món *</label><input class="inp" id="tn" value="${esc(it.ten_mon)}"></div>
      <div><label class="f">Loại món</label><select class="sel" id="lo">${C.map(c => `<option value="${c.ma_loai_sp}" ${c.ma_loai_sp === it.ma_loai ? 'selected' : ''}>${esc(c.ten_loai_sp)}</option>`).join('')}</select></div>
      <div><label class="f">Giá bán (đ) *</label><input class="inp" id="gb" type="number" min="0" step="1000" value="${it.gia_ban ?? ''}"></div>
      <div class="full"><label class="f">Ảnh món</label><div class="imgbox"><div id="imgPrev">${food({ ma_mon: id || 'x', ten_mon: it.ten_mon, hinh_anh: it.hinh_anh })}</div><div class="imgside">
        <div class="imgbtns">${id ? '<button type="button" class="btn sm pri" id="imgUp">⬆ Tải ảnh từ máy lên</button><button type="button" class="btn sm dng" id="imgDel">Xóa ảnh</button>' : '<span class="xs mut">Lưu món trước, sau đó chọn ảnh thật cho món.</span>'}</div><input type="file" id="imgFile" accept="image/*" hidden>
        <label class="f" style="margin-top:10px">Hoặc emoji / link ảnh</label><input class="inp" id="ha" value="${esc(it.hinh_anh ?? '')}" placeholder="https://… hoặc 🍜"></div></div></div>
      <div><label class="f">Trạng thái</label><select class="sel" id="tt"><option value="1" ${+it.trang_thai ? 'selected' : ''}>Đang bán</option><option value="0" ${+it.trang_thai ? '' : 'selected'}>Tạm ngưng</option></select></div>
      <div class="full"><label class="f">Mô tả</label><input class="inp" id="mt" value="${esc(it.mo_ta ?? '')}"></div></div>
      <h3 style="margin:20px 0 8px">🥘 Công thức món <span class="xs mut" style="font-weight:500">— kho tự trừ theo định lượng khi thanh toán</span></h3>
      <div id="rcp" style="display:grid;gap:8px"></div><button class="btn sm" id="ra" style="margin-top:10px">+ Thêm nguyên liệu</button>
      <div class="card" style="margin-top:14px;background:#faf5ec;box-shadow:none;display:flex;justify-content:space-between;flex-wrap:wrap;gap:8px" id="sumry"></div></div>
      <div class="mf">${id ? '<button class="btn dng" id="dl" style="margin-right:auto">Xóa món</button>' : ''}<button class="btn" data-x>Hủy</button><button class="btn pri" id="sv">Lưu món</button></div>`, { cls: 'mid' });
    const e = m.el, rows = rc.map(r => ({ n: r.ma_nguyen_lieu, d: +r.dinh_luong, u: r.don_vi_tinh, h: +r.hao_hut }));
    const fac = (u, kho) => (['g', 'ml'].includes(u) && ['kg', 'l'].includes(kho)) ? 1000 : 1;
    function sum() {
      const cost = rows.reduce((a, r) => { const n = NL.find(x => x.ma_nguyen_lieu === r.n); return a + (n ? r.d / fac(r.u, n.don_vi_tinh) * (1 + r.h / 100) * +n.gia_nhap : 0); }, 0), gb = +$('#gb', e).value || 0;
      $('#sumry', e).innerHTML = `<span>Giá vốn: <b>${money(cost)}</b></span><span>Lãi gộp: <b style="color:var(--ok)">${money(gb - cost)}</b> (${gb ? Math.round((1 - cost / gb) * 100) : 0}%)</span>`;
    }
    function draw() {
      $('#rcp', e).innerHTML = rows.map((r, i) => `<div style="display:grid;grid-template-columns:1fr 84px 76px 70px 34px;gap:6px;align-items:center">
        <select class="sel" data-i="${i}" data-k="n">${NL.map(n => `<option value="${n.ma_nguyen_lieu}" ${n.ma_nguyen_lieu === r.n ? 'selected' : ''}>${esc(n.ten_nguyen_lieu)} (${esc(n.don_vi_tinh)})</option>`).join('')}</select>
        <input class="inp" type="number" min="0" step="any" data-i="${i}" data-k="d" value="${r.d}" title="Định lượng">
        <select class="sel" data-i="${i}" data-k="u">${UNITS.map(u => `<option ${u === r.u ? 'selected' : ''}>${u}</option>`).join('')}</select>
        <input class="inp" type="number" min="0" max="100" step="1" data-i="${i}" data-k="h" value="${r.h}" title="Hao hụt %" placeholder="%">
        <button class="btn sm ibtn dng" data-rm="${i}">×</button></div>`).join('') + (rows.length ? '<div class="xs mut">Cột: Nguyên liệu · Định lượng · Đơn vị · Hao hụt (%)</div>' : '<div class="xs mut">Chưa có công thức.</div>');
      sum();
    }
    e.addEventListener('input', ev => { const t = ev.target, i = t.dataset.i; if (i != null) { rows[i][t.dataset.k] = t.dataset.k === 'n' || t.dataset.k === 'u' ? t.value : +t.value; sum(); } else if (t.id === 'gb') sum(); });
    e.addEventListener('click', ev => { const r = ev.target.closest('[data-rm]'); if (r) { rows.splice(+r.dataset.rm, 1); draw(); } });
    $('#ra', e).onclick = () => { const n = NL.find(x => !rows.some(r => r.n === x.ma_nguyen_lieu)) || NL[0]; if (!n) return toast('Chưa có nguyên liệu nào', 'warn'); rows.push({ n: n.ma_nguyen_lieu, d: 100, u: ['kg', 'l'].includes(n.don_vi_tinh) ? (n.don_vi_tinh === 'kg' ? 'g' : 'ml') : n.don_vi_tinh, h: 0 }); draw(); };
    $('#sv', e).onclick = async () => {
      const body = { maMon: id || null, maLoai: $('#lo', e).value, tenMon: $('#tn', e).value, giaBan: +$('#gb', e).value || 0, moTa: $('#mt', e).value, hinhAnh: $('#ha', e).value.trim(), trangThai: +$('#tt', e).value,
        recipe: rows.map(r => ({ maNguyenLieu: r.n, dinhLuong: r.d, donViTinh: r.u, haoHut: r.h })) };
      if (!body.tenMon.trim()) return toast('Nhập tên món', 'err');
      try { await api('/api/menu/item', { body }); toast('Đã lưu món', 'ok'); m.close(); load(); } catch (er) { toast(er.message, 'err'); }
    };
    const dl = $('#dl', e); if (dl) dl.onclick = async () => { if (!await ask('Xóa món này? (Nếu đã từng bán, món sẽ được ẩn khỏi thực đơn)', 'Xóa', true)) return; try { const r = await api('/api/menu/item/' + id, { method: 'DELETE' }); toast(r.hidden ? 'Món đã từng bán nên được ẩn khỏi thực đơn' : 'Đã xóa món', 'ok'); m.close(); load(); } catch (er) { toast(er.message, 'err'); } };
    const prev = () => { $('#imgPrev', e).innerHTML = food({ ma_mon: id || 'x', ten_mon: $('#tn', e).value, hinh_anh: $('#ha', e).value }); };
    $('#ha', e).addEventListener('input', prev);
    const up = $('#imgUp', e); if (up) up.onclick = () => $('#imgFile', e).click();
    $('#imgFile', e).onchange = async ev => {
      const file = ev.target.files[0]; if (!file) return; toast('Đang xử lý ảnh…');
      try { const blob = await shrink(file); const r = await fetch('/api/img/upload?ma=' + id, { method: 'POST', headers: { 'X-JC': '1', 'Content-Type': 'application/octet-stream' }, body: blob }); const d = await r.json(); if (!r.ok) throw new Error(d.error || 'Lỗi tải ảnh'); $('#ha', e).value = d.url; prev(); toast('Đã lưu ảnh', 'ok'); load(); } catch (er) { toast(er.message, 'err'); }
    };
    const dl2 = $('#imgDel', e); if (dl2) dl2.onclick = async () => { try { await api('/api/img/' + id, { method: 'DELETE' }); $('#ha', e).value = '🍽️'; prev(); load(); toast('Đã xóa ảnh'); } catch (er) { toast(er.message, 'err'); } };
    draw();
  };
  open().catch(e => toast(e.message, 'err'));
}
/* Thu nhỏ ảnh trên trình duyệt (tối đa 1100px, JPEG) trước khi tải lên */
function shrink(file, max = 1100) {
  return new Promise((res, rej) => {
    const img = new Image(), url = URL.createObjectURL(file);
    img.onload = () => { const k = Math.min(1, max / Math.max(img.width, img.height)), c = document.createElement('canvas'); c.width = Math.round(img.width * k); c.height = Math.round(img.height * k); c.getContext('2d').drawImage(img, 0, 0, c.width, c.height); URL.revokeObjectURL(url); c.toBlob(b => b ? res(b) : rej(new Error('Không xử lý được ảnh')), 'image/jpeg', .86); };
    img.onerror = () => rej(new Error('Không đọc được file ảnh')); img.src = url;
  });
}
document.addEventListener('click', e => { const c = e.target.closest('[data-c]'); if (c) { cat = c.dataset.c; render(); } const d = e.target.closest('.dish[data-m]'); if (d) editor(d.dataset.m); });
$('#add').onclick = () => editor(null); $('#q').oninput = debounce(render, 150); load();
})();
