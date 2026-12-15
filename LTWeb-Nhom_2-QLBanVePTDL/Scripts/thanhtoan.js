(function () {
    'use strict';

    var giamChuyenDong = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    function haiChuSo(so) {
        return so < 10 ? '0' + so : String(so);
    }

    function dinhDangMmSs(tongGiay) {
        var giay = Math.max(0, Math.floor(tongGiay));
        var phut = Math.floor(giay / 60);
        var du = giay % 60;
        return haiChuSo(phut) + ':' + haiChuSo(du);
    }

    function khoaNutKhiGui(nut, chuoiDangGui) {
        if (!nut || nut.disabled) {
            return;
        }
        nut.disabled = true;
        nut.setAttribute('aria-busy', 'true');
        var nhan = chuoiDangGui || nut.getAttribute('data-busy-text') || 'Đang xử lý...';
        var spinner = '<span class="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true"></span>';
        nut.innerHTML = spinner + nhan;
    }

    function khoiTaoDemNguoc() {
        var danhSachDongHo = document.querySelectorAll('[data-dem-nguoc]');
        if (!danhSachDongHo.length) {
            return;
        }

        danhSachDongHo.forEach(function (dongHo) {
            var conLai = parseInt(dongHo.getAttribute('data-dem-nguoc'), 10);
            if (isNaN(conLai)) {
                return;
            }

            var khung = dongHo.closest('[data-vth-dem-nguoc-khung]') || document;
            var thanhTienTrinh = khung.querySelector('[data-tong-giay]');
            var tongGiay = thanhTienTrinh ? parseInt(thanhTienTrinh.getAttribute('data-tong-giay'), 10) : 0;
            var vungCanhBao = khung.querySelector('[data-canh-bao-het-gio]');
            var daHienCanhBao = vungCanhBao ? vungCanhBao.textContent.trim().length > 0 : false;

            if (thanhTienTrinh && giamChuyenDong) {
                thanhTienTrinh.style.transition = 'none';
            }

            function capNhat(soGiay) {
                dongHo.textContent = dinhDangMmSs(soGiay);

                if (thanhTienTrinh && tongGiay > 0) {
                    var phanTram = Math.max(0, Math.min(100, (soGiay / tongGiay) * 100));
                    thanhTienTrinh.style.width = phanTram.toFixed(2) + '%';
                    thanhTienTrinh.setAttribute('aria-valuenow', String(Math.round(phanTram)));
                }

                if (soGiay < 120) {
                    dongHo.classList.add('warn');
                    if (thanhTienTrinh) {
                        thanhTienTrinh.classList.add('warn');
                    }
                    if (vungCanhBao && !daHienCanhBao) {
                        daHienCanhBao = true;
                        var hopCanhBao = document.createElement('div');
                        hopCanhBao.className = 'alert alert-danger py-2 small mb-3';
                        hopCanhBao.textContent = 'Còn dưới 2 phút. Hãy hoàn tất thanh toán ngay.';
                        vungCanhBao.appendChild(hopCanhBao);
                    }
                }
            }

            if (conLai <= 0) {
                capNhat(0);
                return;
            }

            var mocHetHan = Date.now() + conLai * 1000;
            var daTaiLai = false;
            var boDem = null;

            function dongBoTheoMoc() {
                if (daTaiLai) {
                    return;
                }
                var giayCon = Math.max(0, Math.ceil((mocHetHan - Date.now()) / 1000));
                if (giayCon <= 0) {
                    daTaiLai = true;
                    capNhat(0);
                    if (boDem !== null) {
                        window.clearInterval(boDem);
                    }
                    window.location.reload();
                    return;
                }
                capNhat(giayCon);
            }

            capNhat(conLai);
            boDem = window.setInterval(dongBoTheoMoc, 1000);
            document.addEventListener('visibilitychange', function () {
                if (!document.hidden) {
                    dongBoTheoMoc();
                }
            });
        });
    }

    function khoiTaoSaoChepLink() {
        var nutSaoCheps = document.querySelectorAll('[data-sao-chep-link]');
        nutSaoCheps.forEach(function (nut) {
            nut.addEventListener('click', function () {
                var khung = nut.closest('[data-vth-link-khung]') || document;
                var oLink = khung.querySelector('[data-link-quay-lai]');
                var trangThai = khung.querySelector('[data-trang-thai-sao-chep]');
                if (!oLink) {
                    return;
                }

                var giaTri = oLink.value || '';
                function baoThanhCong() {
                    if (trangThai) {
                        trangThai.textContent = 'Đã sao chép đường dẫn.';
                    }
                }

                if (navigator.clipboard && navigator.clipboard.writeText) {
                    navigator.clipboard.writeText(giaTri).then(baoThanhCong, function () {
                        oLink.focus();
                        oLink.select();
                        document.execCommand('copy');
                        baoThanhCong();
                    });
                } else {
                    oLink.focus();
                    oLink.select();
                    document.execCommand('copy');
                    baoThanhCong();
                }
            });
        });
    }

    function khoiTaoAnHoanTac() {
        var khungHoanTac = document.querySelector('[data-vth-hoan-tac]');
        if (!khungHoanTac) {
            return;
        }
        window.setTimeout(function () {
            khungHoanTac.classList.add('d-none');
        }, 7000);
    }

    function khoiTaoKhoaFormChung() {
        var danhSachForm = document.querySelectorAll('form[data-lock-on-submit]');
        danhSachForm.forEach(function (form) {
            form.addEventListener('submit', function () {
                var nutGui = form.querySelector('button[type="submit"]');
                khoaNutKhiGui(nutGui);
            });
        });
    }

    function khoiTaoFormDatCho() {
        var form = document.getElementById('formCheckout');
        if (!form) {
            return;
        }

        var hopTomTat = document.getElementById('vthLoiTomTat');
        var oHoTen = document.getElementById('HoTen');
        var oSdt = document.getElementById('SoDienThoai');
        var oEmail = document.getElementById('Email');
        var oCccd = document.getElementById('CCCD');
        var oDongY = document.getElementById('DongYDieuKhoan');
        var nutDatCho = document.getElementById('btnDatCho');

        var regexSdt = null;
        if (oSdt && oSdt.getAttribute('data-pattern')) {
            try {
                regexSdt = new RegExp('^(' + oSdt.getAttribute('data-pattern') + ')$');
            } catch (e) {
                regexSdt = null;
            }
        }
        var regexCccd = null;
        if (oCccd && oCccd.getAttribute('data-pattern')) {
            try {
                regexCccd = new RegExp('^(' + oCccd.getAttribute('data-pattern') + ')$');
            } catch (e) {
                regexCccd = null;
            }
        }
        var regexEmail = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

        var cacMuc = [
            {
                id: 'HoTen',
                nhan: 'Họ tên',
                el: oHoTen,
                errId: 'HoTen-err',
                kiemTra: function (el) {
                    var v = (el.value || '').trim();
                    if (v.length < 2 || v.length > 100) {
                        return 'Nhập họ tên hành khách từ 2 đến 100 ký tự.';
                    }
                    return '';
                }
            },
            {
                id: 'SoDienThoai',
                nhan: 'Số điện thoại',
                el: oSdt,
                errId: 'SoDienThoai-err',
                kiemTra: function (el) {
                    var v = (el.value || '').trim();
                    if (!v || v.length > 20 || (regexSdt && !regexSdt.test(v))) {
                        return 'Số điện thoại phải thuộc đầu số hợp pháp tại Việt Nam (10-11 chữ số).';
                    }
                    return '';
                }
            },
            {
                id: 'Email',
                nhan: 'Email',
                el: oEmail,
                errId: 'Email-err',
                kiemTra: function (el) {
                    var v = (el.value || '').trim();
                    if (!v || v.length > 100 || !regexEmail.test(v)) {
                        return 'Địa chỉ email nhận vé không đúng định dạng.';
                    }
                    return '';
                }
            },
            {
                id: 'CCCD',
                nhan: 'Số CCCD',
                el: oCccd,
                errId: 'CCCD-err',
                kiemTra: function (el) {
                    var v = (el.value || '').trim();
                    if (!v || v.length > 20 || (regexCccd && !regexCccd.test(v))) {
                        return 'Số CCCD (12 số theo mã tỉnh thành) hoặc CMND (9 số) không hợp lệ.';
                    }
                    return '';
                }
            },
            {
                id: 'DongYDieuKhoan',
                nhan: 'Điều khoản',
                el: oDongY,
                errId: 'DongYDieuKhoan-err',
                kiemTra: function (el) {
                    if (!el.checked) {
                        return 'Cần đồng ý với điều khoản và chính sách huỷ, hoàn vé để tiếp tục.';
                    }
                    return '';
                }
            }
        ];

        function kiemTraMuc(muc) {
            if (!muc.el) {
                return '';
            }
            var loi = muc.kiemTra(muc.el);
            var vungLoi = document.getElementById(muc.errId);
            if (loi) {
                muc.el.classList.add('is-invalid');
                muc.el.setAttribute('aria-invalid', 'true');
                if (vungLoi) {
                    vungLoi.textContent = loi;
                }
            } else {
                muc.el.classList.remove('is-invalid');
                muc.el.removeAttribute('aria-invalid');
                if (vungLoi) {
                    vungLoi.textContent = '';
                }
            }
            return loi;
        }

        cacMuc.forEach(function (muc) {
            if (!muc.el) {
                return;
            }
            var suKien = muc.el.type === 'checkbox' ? 'change' : 'blur';
            muc.el.addEventListener(suKien, function () {
                kiemTraMuc(muc);
            });
        });

        form.addEventListener('submit', function (e) {
            var danhSachLoi = [];
            cacMuc.forEach(function (muc) {
                var loi = kiemTraMuc(muc);
                if (loi) {
                    danhSachLoi.push({ id: muc.id, nhan: muc.nhan, loi: loi });
                }
            });

            var ptttChon = form.querySelector('input[name="MaPTTT"]:checked');
            var ptttErr = document.getElementById('MaPTTT-err');
            if (!ptttChon) {
                var msgPttt = 'Vui lòng chọn phương thức thanh toán.';
                if (ptttErr) ptttErr.textContent = msgPttt;
                danhSachLoi.push({ id: 'vthPtttGroup', nhan: 'Phương thức thanh toán', loi: msgPttt });
            } else if (ptttErr) {
                ptttErr.textContent = '';
            }

            if (danhSachLoi.length > 0) {
                e.preventDefault();
                if (hopTomTat) {
                    hopTomTat.innerHTML = '';
                    var hop = document.createElement('div');
                    hop.className = 'alert alert-danger mb-3';
                    hop.setAttribute('role', 'alert');

                    var tieuDe = document.createElement('div');
                    tieuDe.className = 'fw-bold small mb-1';
                    tieuDe.textContent = 'Còn ' + danhSachLoi.length + ' mục cần sửa:';
                    hop.appendChild(tieuDe);

                    var ul = document.createElement('ul');
                    ul.className = 'mb-0 small ps-3';
                    danhSachLoi.forEach(function (item) {
                        var li = document.createElement('li');
                        var a = document.createElement('a');
                        a.href = '#' + item.id;
                        a.className = 'link-light';
                        a.textContent = item.nhan + ': ' + item.loi;
                        a.addEventListener('click', function (ev) {
                            ev.preventDefault();
                            var target = document.getElementById(item.id);
                            if (target) {
                                target.focus();
                            }
                        });
                        li.appendChild(a);
                        ul.appendChild(li);
                    });
                    hop.appendChild(ul);
                    hopTomTat.appendChild(hop);
                    hopTomTat.focus();
                }
                return;
            }

            if (hopTomTat) {
                hopTomTat.innerHTML = '';
            }
            khoaNutKhiGui(nutDatCho, 'Đang giữ chỗ...');
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        khoiTaoDemNguoc();
        khoiTaoSaoChepLink();
        khoiTaoAnHoanTac();
        khoiTaoKhoaFormChung();
        khoiTaoFormDatCho();
    });
})();
