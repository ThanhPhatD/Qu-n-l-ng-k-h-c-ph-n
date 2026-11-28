// Tiện ích dùng chung cho mọi màn hình
const csrf = document.querySelector('meta[name="csrf"]')?.content ?? '';

async function api(url, body, method = 'POST') {
    const r = await fetch(url, {
        method,
        headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': csrf },
        body: body === undefined ? undefined : JSON.stringify(body),
    });
    if (!r.ok) throw new Error(`Máy chủ báo lỗi (${r.status}). Vui lòng thử lại.`);
    const txt = await r.text();
    return txt ? JSON.parse(txt) : null;
}

function escapeHtml(s) {
    return String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
}

function toast(noiDung, loai = 'success') {
    const icon = loai === 'success' ? 'bi-check-circle-fill' : loai === 'danger' ? 'bi-x-circle-fill' : 'bi-info-circle-fill';
    const el = document.createElement('div');
    el.className = `toast app-toast app-toast-${loai}`;
    el.setAttribute('role', 'status');
    el.innerHTML = `<div class="d-flex align-items-start gap-2 p-3"><i class="bi ${icon}"></i><div class="flex-grow-1">${escapeHtml(noiDung)}</div>
        <button type="button" class="btn-close btn-close-sm" data-bs-dismiss="toast" aria-label="Đóng"></button></div>`;
    document.getElementById('khungToast').appendChild(el);
    const t = new bootstrap.Toast(el, { delay: 4500 });
    el.addEventListener('hidden.bs.toast', () => el.remove());
    t.show();
}

// Hộp xác nhận: trả về Promise<boolean>
function xacNhan({ tieuDe, noiDung, nutDongY = 'Đồng ý', loaiNut = 'primary' }) {
    return new Promise(resolve => {
        const hop = document.getElementById('hopXacNhan');
        document.getElementById('xnTieuDe').textContent = tieuDe;
        document.getElementById('xnNoiDung').innerHTML = noiDung;
        const nut = document.getElementById('xnDongY');
        nut.textContent = nutDongY;
        nut.className = `btn btn-${loaiNut}`;
        const modal = bootstrap.Modal.getOrCreateInstance(hop);
        let ketQua = false;
        const dongY = () => { ketQua = true; modal.hide(); };
        nut.addEventListener('click', dongY, { once: true });
        hop.addEventListener('hidden.bs.modal', () => { nut.removeEventListener('click', dongY); resolve(ketQua); }, { once: true });
        modal.show();
    });
}

function taiLai() { window.location.reload(); }

// Chuông thông báo
(function () {
    const nut = document.getElementById('nutThongBao');
    if (!nut) return;
    const so = document.getElementById('soThongBao');
    const than = document.querySelector('#dsThongBao .notif-body');
    async function nap() {
        try {
            const d = await api('/ThongBao', undefined, 'GET');
            so.classList.toggle('d-none', d.chuaDoc === 0);
            so.textContent = d.chuaDoc > 9 ? '9+' : d.chuaDoc;
            than.innerHTML = d.items.length === 0
                ? '<div class="text-muted small p-3">Chưa có thông báo nào.</div>'
                : d.items.map(t => `<div class="notif-item ${t.daDoc ? '' : 'unread'}">
                        <div class="notif-title">${escapeHtml(t.tieuDe)}</div>
                        <div class="notif-text">${escapeHtml(t.noiDung)}</div>
                        <div class="notif-time">${escapeHtml(t.thoiGian)}</div></div>`).join('');
        } catch { /* bỏ qua, thử lại lần sau */ }
    }
    nut.addEventListener('shown.bs.dropdown', async () => {
        if (!so.classList.contains('d-none')) { await api('/ThongBao/DaDoc'); so.classList.add('d-none'); }
    });
    nap();
    setInterval(nap, 60000);
})();
