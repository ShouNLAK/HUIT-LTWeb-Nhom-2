(function () {
    'use strict';

    var form = document.getElementById('formKiemVe');
    if (!form) {
        return;
    }

    var oMaVe = document.getElementById('maVe');
    var khungCamera = document.getElementById('khungCamera');
    var video = document.getElementById('videoSoat');
    var canvas = document.getElementById('canvasSoat');
    var btnBat = document.getElementById('btnBatCamera');
    var btnTat = document.getElementById('btnTatCamera');
    var trangThaiCamera = document.getElementById('trangThaiCamera');
    var vungHopLe = document.getElementById('ketQuaHopLe');
    var vungLoi = document.getElementById('ketQuaLoi');
    var dsHanhKhach = document.getElementById('dsHanhKhach');

    var CHO_QUET_LAI_MS = 3000;
    var stream = null;
    var henGio = null;
    var dangGui = false;
    var maCuoi = null;
    var lucCuoi = 0;

    function taoKhoiKetQua(hopLe, tieuDe, chiTiet) {
        var khoi = document.createElement('div');
        khoi.className = 'vth-kq ' + (hopLe ? 'vth-kq-ok' : 'vth-kq-loi');
        var icon = document.createElement('i');
        icon.className = 'bi fs-2 ' + (hopLe ? 'bi-check-circle-fill' : 'bi-x-octagon-fill');
        icon.setAttribute('aria-hidden', 'true');
        var noiDung = document.createElement('div');
        var dong1 = document.createElement('div');
        dong1.className = 'fw-bold fs-5';
        dong1.textContent = tieuDe;
        var dong2 = document.createElement('div');
        dong2.textContent = chiTiet;
        noiDung.appendChild(dong1);
        noiDung.appendChild(dong2);
        khoi.appendChild(icon);
        khoi.appendChild(noiDung);
        return khoi;
    }

    function hienKetQua(data) {
        vungHopLe.innerHTML = '';
        vungLoi.innerHTML = '';
        if (data && data.hopLe) {
            var chiTiet = data.thongBao || '';
            if (data.ngoaiKhungGio) {
                chiTiet += ' (soát ngoài khung giờ)';
            }
            vungHopLe.appendChild(taoKhoiKetQua(true, 'Vé hợp lệ', chiTiet));
            taiLaiDanhSach();
        } else {
            vungLoi.appendChild(taoKhoiKetQua(false, 'Không cho qua', (data && data.thongBao) || 'Không kiểm được vé.'));
        }
    }

    function taiLaiDanhSach() {
        var url = form.getAttribute('data-ds-url');
        if (!url || !dsHanhKhach) {
            return;
        }
        fetch(url, { credentials: 'same-origin', headers: { 'X-Requested-With': 'XMLHttpRequest' } })
            .then(function (r) { return r.ok ? r.text() : null; })
            .then(function (html) {
                if (html !== null) {
                    dsHanhKhach.innerHTML = html;
                }
            })
            .catch(function () { });
    }

    function guiMaVe(maVe) {
        if (dangGui || !maVe) {
            return;
        }
        dangGui = true;
        oMaVe.value = maVe;
        var duLieu = new FormData(form);
        fetch(form.action, {
            method: 'POST',
            body: duLieu,
            credentials: 'same-origin',
            headers: { 'X-Requested-With': 'XMLHttpRequest' }
        })
            .then(function (r) {
                var loaiNoiDung = r.headers.get('Content-Type') || '';
                if (loaiNoiDung.indexOf('application/json') < 0) {
                    return { hopLe: false, thongBao: 'Máy chủ gặp lỗi (mã ' + r.status + '). Thử lại hoặc tải lại trang.' };
                }
                return r.json();
            })
            .then(hienKetQua)
            .catch(function () {
                hienKetQua({ hopLe: false, thongBao: 'Mất kết nối tới máy chủ. Thử lại.' });
            })
            .then(function () {
                dangGui = false;
            });
    }

    form.addEventListener('submit', function (e) {
        e.preventDefault();
        var ma = (oMaVe.value || '').trim();
        if (!ma) {
            oMaVe.focus();
            return;
        }
        maCuoi = ma.toUpperCase();
        lucCuoi = Date.now();
        guiMaVe(ma);
    });

    function quetKhungHinh() {
        henGio = null;
        if (!stream) {
            return;
        }
        if (video.readyState === video.HAVE_ENOUGH_DATA && typeof window.jsQR === 'function') {
            var w = video.videoWidth;
            var h = video.videoHeight;
            if (w && h) {
                canvas.width = w;
                canvas.height = h;
                var ctx = canvas.getContext('2d', { willReadFrequently: true });
                ctx.drawImage(video, 0, 0, w, h);
                var anh = ctx.getImageData(0, 0, w, h);
                var ma = window.jsQR(anh.data, w, h, { inversionAttempts: 'dontInvert' });
                if (ma && ma.data) {
                    var giaTri = ma.data.trim();
                    var bayGio = Date.now();
                    if (giaTri.toUpperCase() !== maCuoi || bayGio - lucCuoi > CHO_QUET_LAI_MS) {
                        maCuoi = giaTri.toUpperCase();
                        lucCuoi = bayGio;
                        guiMaVe(giaTri);
                    }
                }
            }
        }
        henGio = window.setTimeout(quetKhungHinh, 200);
    }

    function tatCamera() {
        if (henGio) {
            window.clearTimeout(henGio);
            henGio = null;
        }
        if (stream) {
            stream.getTracks().forEach(function (t) { t.stop(); });
            stream = null;
        }
        video.srcObject = null;
        khungCamera.hidden = true;
        btnTat.hidden = true;
        btnBat.hidden = false;
        trangThaiCamera.textContent = 'Camera đã tắt.';
    }

    function batCamera() {
        if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
            trangThaiCamera.textContent = 'Trình duyệt không mở được camera (cần chạy trên localhost hoặc HTTPS). Dùng ô nhập mã vé.';
            oMaVe.focus();
            return;
        }
        btnBat.disabled = true;
        trangThaiCamera.textContent = 'Đang mở camera...';
        navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' }, audio: false })
            .then(function (s) {
                stream = s;
                video.srcObject = s;
                khungCamera.hidden = false;
                btnBat.hidden = true;
                btnTat.hidden = false;
                trangThaiCamera.textContent = 'Đưa mã QR trên vé vào khung hình.';
                return video.play();
            })
            .then(function () {
                quetKhungHinh();
            })
            .catch(function (err) {
                tatCamera();
                trangThaiCamera.textContent = err && err.name === 'NotAllowedError'
                    ? 'Camera bị từ chối quyền. Cho phép camera trong trình duyệt hoặc dùng ô nhập mã vé.'
                    : 'Không mở được camera. Dùng ô nhập mã vé.';
                oMaVe.focus();
            })
            .then(function () {
                btnBat.disabled = false;
            });
    }

    btnBat.addEventListener('click', batCamera);
    btnTat.addEventListener('click', tatCamera);
    window.addEventListener('pagehide', function () {
        if (stream) {
            stream.getTracks().forEach(function (t) { t.stop(); });
        }
    });
})();
