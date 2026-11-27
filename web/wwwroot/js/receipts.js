(() => {
const { $, esc, money, num, date, api, toast, modal, confirm: ask, debounce, todayStr } = JC; let R = [], NCC = [], NL = [];
async function load() {
  try { R = JC.rank(await api('/api/inv/receipts?q=' + encodeURIComponent($('#q').value)), $('#q').value, ['ma_phieu_nhap', 'ten_ncc']); }
  catch (e) { $('#rows').innerHTML = `<tr><td colspan="6"><div class="empty">${esc(e.message)}</div></td></tr>`; return; }
  $('#rows').innerHTML = R.map(r => `<tr class="click" data-id="${r.ma_phieu_nhap}"><td data-l="Mã phiếu" class="first"><b>${r.ma_phieu_nhap}</b></td><td data-l="Ngày nhập">${date(r.ngay_nhap)}</td><td data-l="Nhà cung cấp">${esc(r.ten_ncc || '')}</td><td data-l="Số dòng" class="r cx">${r.so_dong}</td><td data-l="Tổng tiền" class="r"><b>${money(r.tong_tien)}</b></td><td data-l="Trạng thái"><span class="badge ${r.trang_thai === 'Đã hủy' ? 'bad' : 'ok'}">${r.trang_thai}</span></td></tr>`).join('') || '<tr><td colspan="6"><div class="empty"><big>📦</big>Chưa có phiếu nhập</div></td></tr>';
}
async function refs() { if (!NCC.length || !NL.length) [NCC, NL] = await Promise.all([api('/api/crud/nha-cung-cap'), api('/api/crud/nguyen-lieu')]); }
async function create() {
  try { await refs(); } catch (e) { return toast(e.message, 'err'); }
  if (!NCC.length) return toast('Hãy thêm nhà cung cấp trước', 'warn');
  const rows = [], low = NL.filter(n => +n.so_luong_ton <= +n.muc_ton_toi_thieu);
  low.slice(0, 4).forEach(n => rows.push({ n: n.ma_nguyen_lieu, q: Math.max(1, Math.ceil(n.muc_ton_toi_thieu * 2 - n.so_luong_ton)), p: +n.gia_nhap }));
  const m = modal(`<div class="mh"><h2>Tạo phiếu nhập hàng</h2><button class="btn sm" data-x>Đóng</button></div><div class="mc"><div class="fg">
    <div><label class="f">Nhà cung cấp *</label><select class="sel" id="nc">${NCC.map(n => `<option value="${n.ma_ncc}">${esc(n.ten_ncc)}</option>`).join('')}</select></div><div><label class="f">Ngày nhập</label><input class="inp" id="nd" type="date" value="${todayStr()}"></div>
    <div class="full"><label class="f">Ghi chú</label><input class="inp" id="gc"></div></div>
    ${low.length ? `<div class="xs" style="margin:12px 0 0;color:#a96a00">💡 Đã gợi ý sẵn ${Math.min(4, low.length)} nguyên liệu sắp hết.</div>` : ''}
    <div id="ls" style="display:grid;gap:8px;margin-top:14px"></div><button class="btn sm" id="al" style="margin-top:10px">+ Thêm nguyên liệu</button>
    <div style="display:flex;justify-content:space-between;background:var(--side);color:#fff;border-radius:14px;padding:12px 16px;margin-top:16px"><span>Tổng tiền</span><b id="tt"></b></div></div>
    <div class="mf"><button class="btn" data-x>Hủy</button><button class="btn pri" id="sv">Lưu phiếu & nhập kho</button></div>`, { cls: 'mid' });
  const e = m.el;
  const draw = () => {
    $('#ls', e).innerHTML = rows.map((r, i) => { const n = NL.find(x => x.ma_nguyen_lieu === r.n); return `<div style="display:grid;grid-template-columns:1fr 84px 110px 34px;gap:6px;align-items:center">
      <select class="sel" data-i="${i}" data-k="n">${NL.map(x => `<option value="${x.ma_nguyen_lieu}" ${x.ma_nguyen_lieu === r.n ? 'selected' : ''}>${esc(x.ten_nguyen_lieu)} (${esc(x.don_vi_tinh)})</option>`).join('')}</select>
      <input class="inp" type="number" min="0" step="any" data-i="${i}" data-k="q" value="${r.q}" placeholder="SL"><input class="inp" type="number" min="0" step="any" data-i="${i}" data-k="p" value="${r.p}" placeholder="Đơn giá"><button class="btn sm ibtn dng" data-rm="${i}">×</button></div>`; }).join('') || '<div class="xs mut">Chưa có dòng nào.</div>';
    tot();
  };
  const tot = () => $('#tt', e).textContent = money(rows.reduce((a, r) => a + r.q * r.p, 0));
  e.addEventListener('input', ev => { const t = ev.target, i = t.dataset.i; if (i == null) return; rows[i][t.dataset.k] = t.dataset.k === 'n' ? t.value : +t.value; if (t.dataset.k === 'n') { rows[i].p = +NL.find(x => x.ma_nguyen_lieu === t.value).gia_nhap; draw(); } else tot(); });
  e.addEventListener('click', ev => { const r = ev.target.closest('[data-rm]'); if (r) { rows.splice(+r.dataset.rm, 1); draw(); } });
  $('#al', e).onclick = () => { const n = NL.find(x => !rows.some(r => r.n === x.ma_nguyen_lieu)) || NL[0]; rows.push({ n: n.ma_nguyen_lieu, q: 1, p: +n.gia_nhap }); draw(); };
  $('#sv', e).onclick = async () => {
    try { const r = await api('/api/inv/receipt', { body: { maNcc: $('#nc', e).value, ngayNhap: $('#nd', e).value, ghiChu: $('#gc', e).value, lines: rows.map(r => ({ maNguyenLieu: r.n, soLuong: r.q, donGia: r.p })) } }); toast('Đã lưu phiếu ' + r.id + ' và cộng kho', 'ok'); m.close(); NL = []; load(); } catch (er) { toast(er.message, 'err'); }
  };
  draw();
}
const S = JC.sidePane($('#split'));
document.addEventListener('click', async e => {
  const tr = e.target.closest('#rows tr[data-id]'); if (!tr) return;
  const id = tr.dataset.id; if (S.cur === id) return S.close();
  S.loading(id);
  try {
    const { phieu: p, lines } = await api('/api/inv/receipt/' + id); if (S.cur !== id) return;
    S.show(id, `<div class="dh"><h2>Phiếu ${esc(p.ma_phieu_nhap)}</h2><span class="badge ${p.trang_thai === 'Đã hủy' ? 'bad' : 'ok'}">${p.trang_thai}</span></div><div class="dc"><p class="mut sm" style="margin-top:0">${esc(p.ten_ncc || '')} · ${date(p.ngay_nhap)} ${p.ghi_chu ? '· ' + esc(p.ghi_chu) : ''}</p>
      <div class="tbl-w"><table class="t"><thead><tr><th>Nguyên liệu</th><th class="r">SL</th><th class="r">Đơn giá</th><th class="r">Thành tiền</th></tr></thead><tbody>${lines.map(l => `<tr><td>${esc(l.ten_nguyen_lieu)}</td><td class="r">${num(l.so_luong)} ${esc(l.don_vi_tinh)}</td><td class="r">${money(l.don_gia_nhap)}</td><td class="r">${money(l.thanh_tien)}</td></tr>`).join('')}</tbody><tfoot><tr><td colspan="3">Tổng cộng</td><td class="r">${money(p.tong_tien)}</td></tr></tfoot></table></div></div>
      <div class="df">${p.trang_thai !== 'Đã hủy' ? '<button class="btn dng" id="hp" style="margin-right:auto">Hủy phiếu (trừ lại kho)</button>' : ''}<button class="btn" data-x>Đóng</button></div>`);
    const h = $('#hp', $('#dp')); if (h) h.onclick = async () => { if (!await ask('Hủy phiếu nhập và trừ lại số lượng trong kho?', 'Hủy phiếu', true)) return; try { await api('/api/inv/receipt-cancel', { body: { id: p.ma_phieu_nhap } }); toast('Đã hủy phiếu', 'ok'); S.close(); NL = []; load(); } catch (er) { toast(er.message, 'err'); } };
  } catch (er) { S.close(); toast(er.message, 'err'); }
});
$('#add').onclick = create; $('#q').oninput = debounce(load, 250); load();
})();
