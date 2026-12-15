(function () {
    "use strict";

    var form = document.getElementById("busSuggestForm");
    var resultsPane = document.getElementById("vthResultsPane");
    var loadingEl = document.getElementById("busSuggestLoading");
    var apiUrl = form ? (form.getAttribute("data-api-url") || "/XeKhach/DuLieuGoiY") : "";

    if (!form || !resultsPane) {
        return;
    }

    // Đồng bộ trạng thái chọn chế độ ưu tiên
    function syncModeCards() {
        form.querySelectorAll(".vth-suggest-mode-card").forEach(function (card) {
            var rb = card.querySelector("input[type='radio']");
            card.classList.toggle("is-selected", !!(rb && rb.checked));
        });
    }

    var dateInputEl = form.querySelector("[name='NgayKhoiHanh']");

    function isValidCalendarDate(raw) {
        var m = /^\s*(\d{4})-(\d{2})-(\d{2})\s*$/.exec(String(raw || ""));
        if (!m) return false;
        var y = parseInt(m[1], 10), mo = parseInt(m[2], 10), d = parseInt(m[3], 10);
        var dt = new Date(Date.UTC(y, mo - 1, d));
        return dt.getUTCFullYear() === y && (dt.getUTCMonth() + 1) === mo && dt.getUTCDate() === d;
    }

    function syncBackLinksDate(dateVal) {
        var clean = isValidCalendarDate(dateVal) ? String(dateVal).trim() : "";
        document.querySelectorAll(".js-goiy-back-link, .js-goiy-reset-link").forEach(function (link) {
            try {
                var u = new URL(link.getAttribute("href"), window.location.origin);
                if (clean) u.searchParams.set("date", clean);
                else u.searchParams.delete("date");
                link.setAttribute("href", u.pathname + u.search + u.hash);
            } catch (err) { }
        });
    }

    form.addEventListener("change", function (e) {
        if (e.target && e.target.name === "CheDoUuTien") {
            syncModeCards();
        }
        if (e.target && e.target.name === "NgayKhoiHanh") {
            var val = String(e.target.value || "").trim();
            syncBackLinksDate(val);
            if (window.VthBusCompare && typeof window.VthBusCompare.syncDate === "function") {
                window.VthBusCompare.syncDate(val);
            }
        }
    });

    function fmtVnd(v) {
        return Number(v || 0).toLocaleString("vi-VN") + " đ";
    }

    function el(tag, cls, txt) {
        var node = document.createElement(tag);
        if (cls) node.className = cls;
        if (txt !== undefined && txt !== null) node.textContent = String(txt);
        return node;
    }

    function clearEl(node) {
        while (node.firstChild) {
            node.removeChild(node.firstChild);
        }
    }

    function readFormParams() {
        var params = new URLSearchParams();
        var fields = [
            "MaDiemDi", "MaDiemDen", "NgayKhoiHanh", "SoHanhKhach",
            "NganSachToiDa", "KhungGio", "LoaiXeMongMuon", "MaHangUuTien"
        ];
        fields.forEach(function (name) {
            var input = form.querySelector("[name='" + name + "']");
            if (input && input.value !== "") {
                params.set(name, input.value);
            }
        });

        ["BatBuocNganSach", "BatBuocKhungGio", "BatBuocLoaiXe", "BatBuocNhaXe"].forEach(function (name) {
            var cb = form.querySelector("input[type='checkbox'][name='" + name + "']");
            params.set(name, cb && cb.checked ? "true" : "false");
        });

        var modeRb = form.querySelector("input[type='radio'][name='CheDoUuTien']:checked");
        params.set("CheDoUuTien", modeRb ? modeRb.value : "can_bang");
        return params;
    }

    function renderSummaryHeader(data) {
        var card = el("div", "vth-cmp-summary-card mb-4");
        var top = el("div", "d-flex flex-wrap justify-content-between align-items-center gap-3");

        var left = el("div");
        var badge = el("span", "badge-type badge-bus mb-2", "Đề xuất theo chế độ: " + (data.boTrongSoApDung ? data.boTrongSoApDung.tenCheDo : ""));
        left.appendChild(badge);

        var title = el("h2", "text-white fw-bold fs-4 mb-1");
        if (data.danhSachGoiY && data.danhSachGoiY.length > 0) {
            title.textContent = "Đề xuất " + data.danhSachGoiY.length + " chuyến phù hợp nhất (từ " + data.tongUngVienDatDieuKien + "/" + data.tongChuyenCungTuyen + " chuyến đạt điều kiện)";
        } else {
            title.textContent = "Không tìm thấy chuyến xe khách đáp ứng đầy đủ điều kiện bắt buộc";
        }
        left.appendChild(title);

        var sub = el("div", "small text-secondary", "Ngày khởi hành: " + data.ngayDaChonHienThi + " · Phương pháp: Weighted Scoring ("
            + Math.round((data.boTrongSoApDung.trongSoGia || 0) * 100) + "% Giá · "
            + Math.round((data.boTrongSoApDung.trongSoThoiGian || 0) * 100) + "% Thời gian · "
            + Math.round((data.boTrongSoApDung.trongSoLoaiXe || 0) * 100) + "% Loại xe · "
            + Math.round((data.boTrongSoApDung.trongSoChoTrong || 0) * 100) + "% Chỗ trống)");
        left.appendChild(sub);

        top.appendChild(left);
        card.appendChild(top);

        var note = el("div", "small text-secondary mt-2 pt-2 border-top border-secondary border-opacity-25", data.ghiChuMinhBach);
        card.appendChild(note);
        return card;
    }

    function renderEmptyState(data) {
        var box = el("div", "card-vth p-4 p-md-5 text-center");
        box.appendChild(el("h4", "text-white fw-bold mb-2", "Không có chuyến xe đáp ứng điều kiện bắt buộc"));
        box.appendChild(el("p", "text-secondary small mx-auto mb-4", "Hệ thống không tự động nới lỏng các điều kiện bắt buộc hoặc đổi tuyến/ngày đi của bạn. Bạn có thể chọn một gợi ý điều chỉnh bên dưới rồi xác nhận tìm lại:"));

        if (Array.isArray(data.goiYDieuChinh) && data.goiYDieuChinh.length > 0) {
            var list = el("div", "d-flex flex-column gap-2 mx-auto text-start mb-4");
            list.style.maxWidth = "680px";
            data.goiYDieuChinh.forEach(function (g) {
                var row = el("div", "d-flex flex-wrap justify-content-between align-items-center gap-2 p-3 rounded-3");
                row.style.background = "rgba(255,255,255,0.03)";
                row.style.border = "1px solid rgba(255,255,255,0.09)";
                row.appendChild(el("div", "small text-light", g.noiDung));

                if (g.loaiDieuChinh !== "giam_so_khach") {
                    var btn = el("button", "btn btn-gradient-brass btn-sm js-apply-suggest-adj", g.nhanNut || "Áp dụng");
                    btn.type = "button";
                    btn.setAttribute("data-adj-type", g.loaiDieuChinh);
                    if (g.giaTriNganSachDeXuat) {
                        btn.setAttribute("data-adj-budget", String(g.giaTriNganSachDeXuat));
                    }
                    row.appendChild(btn);
                }
                list.appendChild(row);
            });
            box.appendChild(list);
        } else {
            box.appendChild(el("p", "small text-warning mb-0", "Tuyến đường này hiện chưa có chuyến xe khách phù hợp với số hành khách hoặc chưa được mở bán."));
        }

        return box;
    }

    function renderSuggestionCard(item, data) {
        var card = el("div", "vth-suggest-card" + (item.hang === 1 ? " is-rank-1" : ""));

        // Header row
        var head = el("div", "d-flex flex-wrap justify-content-between align-items-start gap-3 mb-3");
        var headLeft = el("div", "d-flex align-items-center gap-3");

        var logoPill = el("div", "carrier-logo-pill");
        var img = document.createElement("img");
        img.src = item.logoHang || "/Content/img/Phuong-Trang.png";
        img.alt = item.tenHang || "";
        logoPill.appendChild(img);
        headLeft.appendChild(logoPill);

        var titleWrap = el("div");
        var badges = el("div", "d-flex flex-wrap align-items-center gap-2 mb-1");
        badges.appendChild(el("span", "vth-rank-badge " + (item.hang === 1 ? "is-top1" : "is-other"), "Đề xuất #" + item.hang));
        badges.appendChild(el("span", "badge-type badge-bus", item.soHieuChuyen));
        if (item.coLoTrinh) {
            badges.appendChild(el("span", "badge bg-info bg-opacity-25 text-info border border-info border-opacity-25", "Có lộ trình " + item.soDiemLoTrinh + " điểm"));
        }
        titleWrap.appendChild(badges);
        titleWrap.appendChild(el("div", "text-white fw-bold fs-5", item.tenChuyenDi));
        titleWrap.appendChild(el("div", "small text-secondary", item.tenHang + " · " + item.tenDiemDi + " → " + item.tenDiemDen));
        headLeft.appendChild(titleWrap);
        head.appendChild(headLeft);

        var meter = el("div", "vth-score-meter");
        var meterTop = el("div", "d-flex justify-content-between align-items-baseline gap-2");
        meterTop.appendChild(el("span", "small text-secondary fw-semibold", "Điểm phù hợp"));
        meterTop.appendChild(el("strong", "fs-4 text-brass", Number(item.diemTong || 0).toFixed(2) + "/100"));
        meter.appendChild(meterTop);
        var bar = el("div", "vth-score-bar");
        var fill = document.createElement("span");
        fill.style.width = Math.max(0, Math.min(100, Number(item.diemTong || 0))) + "%";
        bar.appendChild(fill);
        meter.appendChild(bar);
        head.appendChild(meter);
        card.appendChild(head);

        // Key trip facts row
        var infoRow = el("div", "row g-3 align-items-center py-2 px-3 rounded-3 mb-3");
        infoRow.style.background = "rgba(255,255,255,0.03)";
        var col1 = el("div", "col-md-4");
        col1.appendChild(el("div", "small text-secondary", "Giờ chạy & Thời gian"));
        col1.appendChild(el("div", "text-white fw-bold", item.gioKhoiHanh + " → " + item.gioDen + " (" + item.thoiGianDiChuyen + ")"));
        var col2 = el("div", "col-md-4");
        col2.appendChild(el("div", "small text-secondary", "Loại xe & Tồn chỗ hiện tại"));
        col2.appendChild(el("div", "text-white fw-semibold small", item.loaiXe + " (" + item.soTang + " tầng) · Còn " + item.soChoTrong + "/" + item.tongSoCho + " chỗ"));
        var col3 = el("div", "col-md-4 text-md-end");
        col3.appendChild(el("div", "small text-secondary", "Giá vé cơ bản"));
        col3.appendChild(el("div", "fs-4 fw-bold text-brass", fmtVnd(item.giaCoBan)));
        infoRow.appendChild(col1);
        infoRow.appendChild(col2);
        infoRow.appendChild(col3);
        card.appendChild(infoRow);

        // Criteria breakdown
        var critGrid = el("div", "vth-criteria-grid mb-3");
        (item.chiTietDiem || []).forEach(function (ct) {
            var cbox = el("div", "vth-criteria-box");
            cbox.appendChild(el("div", "small text-secondary", ct.tenTieuChi + " (" + Math.round((ct.trongSo || 0) * 100) + "%)"));
            cbox.appendChild(el("div", "text-white fw-bold small", ct.giaTriThucTe));
            cbox.appendChild(el("div", "small text-info mt-1", "Chuẩn hóa: " + Number(ct.diemChuanHoa || 0).toFixed(2) + " · Đóng góp: +" + Number(ct.diemDongGop || 0).toFixed(2)));
            critGrid.appendChild(cbox);
        });
        card.appendChild(critGrid);

        // Reasons
        var reasonBox = el("div", "p-3 rounded-3 mb-3");
        reasonBox.style.background = "rgba(16, 185, 129, 0.06)";
        reasonBox.style.border = "1px solid rgba(16, 185, 129, 0.22)";
        reasonBox.appendChild(el("div", "small text-success fw-bold mb-1", "Lý do được đề xuất"));
        var ul = el("ul", "vth-reason-list small text-light");
        (item.lyDoDeXuat || []).forEach(function (r) {
            ul.appendChild(el("li", null, r));
        });
        reasonBox.appendChild(ul);
        card.appendChild(reasonBox);

        // Actions: So sánh + Xem chi tiết & lộ trình + Chọn chuyến (seatmap)
        var actions = el("div", "d-flex flex-wrap justify-content-between align-items-center gap-2");

        var cmpLabel = el("label", "vth-compare-toggle");
        cmpLabel.title = "Chọn để so sánh chuyến xe";
        var cmpCb = document.createElement("input");
        cmpCb.type = "checkbox";
        cmpCb.className = "vth-compare-checkbox";
        cmpCb.setAttribute("data-id", String(item.maChuyenDi));
        cmpCb.setAttribute("data-name", item.tenChuyenDi || "");
        cmpCb.setAttribute("data-code", item.soHieuChuyen || "");
        cmpCb.setAttribute("data-carrier", item.tenHang || "");
        cmpCb.setAttribute("data-from", item.maDiemDi || "");
        cmpCb.setAttribute("data-to", item.maDiemDen || "");
        cmpCb.setAttribute("data-route-label", (item.tenDiemDi || item.maDiemDi) + " → " + (item.tenDiemDen || item.maDiemDen));
        cmpCb.setAttribute("data-depart", item.gioKhoiHanh || "");
        cmpCb.setAttribute("data-date", data.ngayDaChon || "");
        cmpLabel.appendChild(cmpCb);
        cmpLabel.appendChild(el("span", null, "So sánh"));

        var rightBtns = el("div", "d-flex flex-wrap gap-2");
        var detailLink = el("a", "btn btn-glass btn-sm", "Xem chi tiết & lộ trình");
        detailLink.href = item.urlLoTrinh || item.urlChiTiet;

        var bookBtn = el("button", "btn btn-gradient-brass btn-sm", "Chọn chuyến");
        bookBtn.type = "button";
        bookBtn.setAttribute("data-seatmap", "true");
        bookBtn.setAttribute("data-loai", "bus");
        bookBtn.setAttribute("data-id", String(item.maChuyenDi));
        bookBtn.setAttribute("data-sohieu", item.soHieuChuyen || "");
        bookBtn.setAttribute("data-ten", item.tenHang || "");
        bookBtn.setAttribute("data-tuyen", (item.maDiemDi || "") + " - " + (item.maDiemDen || ""));
        bookBtn.setAttribute("data-gia", String(item.giaCoBan || 0));
        bookBtn.setAttribute("data-ngay", data.ngayDaChon || "");

        rightBtns.appendChild(detailLink);
        rightBtns.appendChild(bookBtn);
        actions.appendChild(cmpLabel);
        actions.appendChild(rightBtns);
        card.appendChild(actions);

        return card;
    }

    function renderError(message) {
        clearEl(resultsPane);
        var meta = el("div", "d-none");
        meta.id = "busCompareMeta";
        resultsPane.appendChild(meta);

        var errCard = el("div", "card-vth p-4 text-center");
        errCard.appendChild(el("h5", "text-danger fw-bold mb-2", "Dữ liệu nhu cầu chưa hợp lệ"));
        errCard.appendChild(el("p", "text-secondary small mb-0", message || "Vui lòng kiểm tra lại thông tin."));
        resultsPane.appendChild(errCard);
    }

    function renderResults(data) {
        clearEl(resultsPane);

        var meta = el("div", "d-none");
        meta.id = "busCompareMeta";
        meta.setAttribute("data-compare-date", data.ngayDaChon || "");
        meta.setAttribute("data-compare-url", resultsPane.getAttribute("data-compare-url") || "/XeKhach/SoSanh");
        resultsPane.appendChild(meta);
        resultsPane.setAttribute("data-compare-date", data.ngayDaChon || "");

        resultsPane.appendChild(renderSummaryHeader(data));

        if (!data.danhSachGoiY || data.danhSachGoiY.length === 0) {
            resultsPane.appendChild(renderEmptyState(data));
            return;
        }

        var stack = el("div", "d-flex flex-column gap-3");
        data.danhSachGoiY.forEach(function (item) {
            stack.appendChild(renderSuggestionCard(item, data));
        });
        resultsPane.appendChild(stack);
    }

    function runSuggestAjax() {
        var params = readFormParams();
        var url = apiUrl + "?" + params.toString();

        if (dateInputEl) {
            var dVal = String(dateInputEl.value || "").trim();
            var minD = dateInputEl.getAttribute("min") || "";
            var maxD = dateInputEl.getAttribute("max") || "";
            if (dVal && (!isValidCalendarDate(dVal) || (minD && dVal < minD) || (maxD && dVal > maxD))) {
                renderError("Ngày khởi hành không hợp lệ hoặc nằm trong quá khứ. Vui lòng chọn lại ngày từ hôm nay trở đi.");
                return;
            }
        }

        if (loadingEl) loadingEl.classList.remove("d-none");
        resultsPane.classList.add("is-updating");

        fetch(url, { headers: { "X-Requested-With": "XMLHttpRequest" } })
            .then(function (res) {
                if (!res.ok) throw new Error("HTTP " + res.status);
                return res.json();
            })
            .then(function (data) {
                if (loadingEl) loadingEl.classList.add("d-none");
                resultsPane.classList.remove("is-updating");

                if (!data || !data.success) {
                    renderError(data ? data.message : "Không thể xử lý gợi ý.");
                    return;
                }
                if (dateInputEl && data.ngayDaChon && dateInputEl.value !== data.ngayDaChon) {
                    dateInputEl.value = data.ngayDaChon;
                }
                syncBackLinksDate(data.ngayDaChon || "");
                renderResults(data);

                if (window.history && window.history.replaceState) {
                    var pageUrl = (form.getAttribute("action") || "/XeKhach/GoiY") + "?" + params.toString();
                    window.history.replaceState({}, "", pageUrl);
                }
            })
            .catch(function () {
                if (loadingEl) loadingEl.classList.add("d-none");
                resultsPane.classList.remove("is-updating");
                form.submit();
            });
    }

    form.addEventListener("submit", function (e) {
        if (!window.fetch) return;
        e.preventDefault();
        runSuggestAjax();
    });

    document.addEventListener("click", function (e) {
        var btn = e.target.closest(".js-apply-suggest-adj");
        if (!btn) return;
        var type = btn.getAttribute("data-adj-type");
        if (type === "tang_ngan_sach") {
            var budget = btn.getAttribute("data-adj-budget");
            var budgetInput = form.querySelector("[name='NganSachToiDa']");
            if (budgetInput && budget) budgetInput.value = budget;
        } else if (type === "bo_khung_gio") {
            var cbGio = form.querySelector("input[type='checkbox'][name='BatBuocKhungGio']");
            if (cbGio) cbGio.checked = false;
        } else if (type === "mo_rong_loai_xe") {
            var selXe = form.querySelector("[name='LoaiXeMongMuon']");
            var cbXe = form.querySelector("input[type='checkbox'][name='BatBuocLoaiXe']");
            if (selXe) selXe.value = "";
            if (cbXe) cbXe.checked = false;
        } else if (type === "bo_nha_xe") {
            var cbHang = form.querySelector("input[type='checkbox'][name='BatBuocNhaXe']");
            if (cbHang) cbHang.checked = false;
        }
        runSuggestAjax();
    });

    syncModeCards();
})();

