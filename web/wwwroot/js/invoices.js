(() => {
const { $, esc, money, dt, api, toast, modal, debounce, todayStr, qr } = JC; let R = [];
$('#f').value = todayStr(new Date(Date.now() - 6 * 864e5)); $('#t').value = todayStr();
const ST = { 'Đã thanh toán': 'ok', 'Đang phục vụ': 'pri', 'Đã hủy': 'bad' };
async function load() {
  const p = new URLSearchParams({ from: $('#f').value, to: $('#t').value, q: $('#q').value, status: $('#s').value, method: $('#m').value });
  try { R = JC.rank(await api('/api/invoices?' + p), $('#q').value, ['ma_hoa_don', 'so_ban', 'ten_khach_hang', 'ten_nv']); render(); } catch (e) { $('#rows').innerHTML = `<tr><td colspan="10"><div class="empty">${esc(e.message)}</div></td></tr>`; }
}
function render() {
  $('#rows').innerHTML = R.map(r => `<tr class="click" data-id="${r.ma_hoa_don}"><td data-l="Mã HĐ" class="first"><b>${r.ma_hoa_don}</b></td><td data-l="Thời gian">${dt(r.ngay_lap)}</td><td data-l="Bàn">${esc(r.so_ban || '')}</td><td data-l="Nhân viên" class="cx">${esc(r.ten_nv || '')}</td><td data-l="Khách" class="cx">${esc(r.ten_khach_hang || '—')}</td>
    <td data-l="Tổng tiền" class="r cx">${money(r.tong_tien)}</td><td data-l="Giảm" class="r cx">${+r.giam_gia ? '-' + money(r.giam_gia) : '—'}</td><td data-l="Thành tiền" class="r"><b>${money(r.thanh_tien)}</b></td><td data-l="Thanh toán">${esc(r.phuong_thuc_thanh_toan || '—')}</td><td data-l="Trạng thái"><span class="badge ${ST[r.trang_thai] || ''}">${r.trang_thai}</span></td></tr>`).join('') || '<tr><td colspan="10"><div class="empty"><big>🧾</big>Không có hóa đơn</div></td></tr>';
  const paid = R.filter(r => r.trang_thai === 'Đã thanh toán');
  $('#foot').innerHTML = R.length ? `<tr><td colspan="7">Tổng ${paid.length} hóa đơn đã thanh toán</td><td class="r">${money(paid.reduce((a, r) => a + +r.thanh_tien, 0))}</td><td colspan="2"></td></tr>` : '';
}
const S = JC.sidePane($('#split'));
document.addEventListener('click', async e => {
  const tr = e.target.closest('#rows tr[data-id]'); if (!tr) return;
  const id = tr.dataset.id; if (S.cur === id) return S.close();
  S.loading(id);
  try {
    const { bill: b, lines } = await api('/api/invoices/' + id); if (S.cur !== id) return;
    const url = b.qr_token ? location.origin + '/r/' + b.qr_token : '';
    const html = `<div class="receipt"><h2>JOHN CHEF</h2><div class="ctr">Nhà hàng ẩm thực châu Âu<br>ĐT: 1900 8888</div><hr><div class="rw"><span>HĐ: ${esc(b.ma_hoa_don)}</span><span>${dt(b.ngay_lap, { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit' })}</span></div><div class="rw"><span>Bàn: ${esc(b.so_ban || '')}</span><span>NV: ${esc(b.ten_nv || '')}</span></div>${b.ten_khach_hang ? `<div>Khách: ${esc(b.ten_khach_hang)}</div>` : ''}<hr>
      ${lines.map(l => `<div>${esc(l.ten_mon)}</div><div class="rw"><span>&nbsp;&nbsp;${l.so_luong} x ${JC.num(l.don_gia)}</span><span>${JC.num(l.thanh_tien)}</span></div>`).join('')}<hr>
      <div class="rw"><span>Tạm tính</span><span>${JC.num(b.tong_tien)}</span></div>${+b.giam_gia ? `<div class="rw"><span>Giảm giá</span><span>-${JC.num(b.giam_gia)}</span></div>` : ''}<div class="rw" style="font-size:16px;font-weight:700"><span>THÀNH TIỀN</span><span>${JC.num(b.thanh_tien)}đ</span></div><div class="rw"><span>Thanh toán</span><span>${esc(b.phuong_thuc_thanh_toan || '')}</span></div><hr>
      ${url ? `<div class="ctr">Quét QR đánh giá &amp; nhận voucher</div><div class="qrb">${qr(url, 3)}</div>` : ''}<div class="ctr" style="margin-top:8px">Cảm ơn quý khách ❤</div></div>`;
    S.show(id, `<div class="dh"><h2>Hóa đơn ${esc(b.ma_hoa_don)}</h2><span class="badge ${ST[b.trang_thai] || ''}">${b.trang_thai}</span></div><div class="dc" style="background:#f3ece0">${html}</div><div class="df"><button class="btn" data-x>Đóng</button><button class="btn pri" id="pr">🖨 In hóa đơn</button></div>`);
    $('#pr', $('#dp')).onclick = () => JC.printReceipt(html);
  } catch (er) { S.close(); toast(er.message, 'err'); }
});
['f', 't', 's', 'm'].forEach(i => $('#' + i).onchange = load); $('#q').oninput = debounce(load, 300);
$('#exp').onclick = () => JC.csv(R, [['ma_hoa_don', 'Mã HĐ'], ['ngay_lap', 'Thời gian'], ['so_ban', 'Bàn'], ['ten_nv', 'Nhân viên'], ['ten_khach_hang', 'Khách'], ['tong_tien', 'Tổng tiền'], ['giam_gia', 'Giảm giá'], ['thanh_tien', 'Thành tiền'], ['phuong_thuc_thanh_toan', 'Thanh toán'], ['trang_thai', 'Trạng thái']], 'hoa-don-' + todayStr());
const idle = () => true;
JC.bus.on('dashboard', debounce(() => idle() && load(), 400)); JC.bus.on('synced', () => idle() && load());
load();
})();
