(function () {
    "use strict";

    var tbody = document.getElementById("routeRowsBody");
    var addBtn = document.getElementById("btnAddRouteRow");
    var autoOrderBtn = document.getElementById("btnAutoOrderRows");
    var previewWrap = document.getElementById("adminTimelinePreview");
    var validationBox = document.getElementById("adminRouteValidation");
    var stopTemplate = document.getElementById("stopOptionsTemplate");
    var departMeta = document.getElementById("adminRouteTripMeta");

    function parseHHMM(raw) {
        var m = /^\s*(\d{1,2}):(\d{2})\s*$/.exec(String(raw || ""));
        if (!m) return 0;
        var h = parseInt(m[1], 10);
        var p = parseInt(m[2], 10);
        if (isNaN(h) || isNaN(p) || h > 23 || p > 59) return 0;
        return h * 60 + p;
    }

    function fmtTimeFromStart(startMins, offsetMins) {
        var total = startMins + offsetMins;
        var dayOffset = Math.floor(total / 1440);
        var mod = total % 1440;
        if (mod < 0) mod += 1440;
        var hh = String(Math.floor(mod / 60)).padStart(2, "0");
        var mm = String(mod % 60).padStart(2, "0");
        return {
            time: hh + ":" + mm,
            dayOffset: dayOffset
        };
    }

    function loaiLabel(loai) {
        switch (loai) {
            case "XUAT_PHAT": return "Điểm xuất phát";
            case "DIEM_DUNG": return "Điểm dừng";
            case "TRAM_NGHI": return "Trạm nghỉ";
            case "DIEM_DEN": return "Điểm đến";
            default: return "Điểm dừng";
        }
    }

    function loaiClass(loai) {
        switch (loai) {
            case "XUAT_PHAT": return "is-start";
            case "TRAM_NGHI": return "is-rest";
            case "DIEM_DEN": return "is-end";
            default: return "is-stop";
        }
    }

    function loaiIcon(loai) {
        switch (loai) {
            case "XUAT_PHAT": return "bi bi-geo-alt-fill";
            case "TRAM_NGHI": return "bi bi-cup-hot-fill";
            case "DIEM_DEN": return "bi bi-flag-fill";
            default: return "bi bi-signpost-split-fill";
        }
    }

    function collectRows() {
        if (!tbody) return [];
        var rows = [];
        tbody.querySelectorAll("tr.vth-admin-route-row").forEach(function (tr) {
            var stopSel = tr.querySelector("select[name='maDiemDung']");
            var selectedOpt = stopSel && stopSel.selectedIndex >= 0 ? stopSel.options[stopSel.selectedIndex] : null;
            var orderInput = tr.querySelector("input[name='thuTu']");
            var offsetInput = tr.querySelector("input[name='phutTuLucKhoiHanh']");
            var dwellInput = tr.querySelector("input[name='thoiGianDungPhut']");
            var typeSel = tr.querySelector("select[name='loaiDiem']");
            var noteInput = tr.querySelector("input[name='ghiChu']");

            rows.push({
                tr: tr,
                maDiemDung: stopSel ? parseInt(stopSel.value, 10) || 0 : 0,
                tenDiemDung: selectedOpt ? (selectedOpt.getAttribute("data-name") || selectedOpt.textContent) : "",
                diaChi: selectedOpt ? (selectedOpt.getAttribute("data-addr") || "") : "",
                coToaDo: selectedOpt ? selectedOpt.getAttribute("data-coords") === "1" : false,
                thuTu: orderInput ? parseInt(orderInput.value, 10) : NaN,
                phut: offsetInput ? parseInt(offsetInput.value, 10) : NaN,
                dung: dwellInput ? parseInt(dwellInput.value, 10) : 0,
                loaiDiem: typeSel ? typeSel.value : "DIEM_DUNG",
                ghiChu: noteInput ? noteInput.value.trim() : ""
            });
        });
        return rows;
    }

    function renderAlert(box, errors, warnings) {
        if (!box) return;
        box.textContent = "";
        if (errors.length === 0 && warnings.length === 0) {
            box.className = "alert alert-success py-2 px-3 small mb-3";
            box.textContent = "Lộ trình hợp lệ, sẵn sàng lưu vào cơ sở dữ liệu.";
            return;
        }
        if (errors.length > 0) {
            box.className = "alert alert-danger py-2 px-3 small mb-3";
            var title = document.createElement("div");
            title.className = "fw-bold mb-1";
            title.textContent = "Cảnh báo lỗi lộ trình (chưa thể lưu):";
            box.appendChild(title);
            var ul = document.createElement("ul");
            ul.className = "mb-0 ps-3";
            errors.forEach(function (err) {
                var li = document.createElement("li");
                li.textContent = err;
                ul.appendChild(li);
            });
            box.appendChild(ul);
            return;
        }
        box.className = "alert alert-warning py-2 px-3 small mb-3";
        warnings.forEach(function (w) {
            var line = document.createElement("div");
            line.textContent = w;
            box.appendChild(line);
        });
    }

    function updatePreview() {
        if (!tbody || !previewWrap) return;
        var rows = collectRows();
        var errors = [];
        var warnings = [];

        if (rows.length < 2) {
            errors.push("Cần ít nhất 2 điểm dừng (1 điểm xuất phát và 1 điểm đến cuối cùng).");
        }

        var orderMap = {};
        rows.forEach(function (r, idx) {
            if (!r.maDiemDung) errors.push("Dòng #" + (idx + 1) + " chưa chọn điểm dừng.");
            if (isNaN(r.thuTu) || r.thuTu < 1) {
                errors.push("Dòng #" + (idx + 1) + " có thứ tự không hợp lệ.");
            } else if (orderMap[r.thuTu]) {
                errors.push("Trùng thứ tự điểm dừng: " + r.thuTu + ".");
            } else {
                orderMap[r.thuTu] = true;
            }
            if (isNaN(r.phut) || r.phut < 0) errors.push("Dòng #" + (idx + 1) + " có phút từ lúc khởi hành âm hoặc rỗng.");
            if (isNaN(r.dung) || r.dung < 0) errors.push("Dòng #" + (idx + 1) + " có thời gian dừng âm.");
        });

        var sorted = rows.slice().sort(function (a, b) {
            return (isNaN(a.thuTu) ? 9999 : a.thuTu) - (isNaN(b.thuTu) ? 9999 : b.thuTu);
        });

        if (sorted.length >= 1) {
            var starts = sorted.filter(function (r) { return r.loaiDiem === "XUAT_PHAT"; });
            var ends = sorted.filter(function (r) { return r.loaiDiem === "DIEM_DEN"; });
            if (starts.length !== 1) errors.push("Phải có đúng 1 điểm xuất phát.");
            else if (sorted[0].loaiDiem !== "XUAT_PHAT") errors.push("Điểm xuất phát phải có thứ tự nhỏ nhất.");
            else if (sorted[0].phut !== 0) errors.push("Điểm xuất phát phải có số phút khởi hành bằng 0.");

            if (ends.length !== 1) errors.push("Phải có đúng 1 điểm đến cuối cùng.");
            else if (sorted[sorted.length - 1].loaiDiem !== "DIEM_DEN") errors.push("Điểm đến cuối cùng phải có thứ tự lớn nhất.");
        }

        for (var i = 1; i < sorted.length; i++) {
            var prev = sorted[i - 1];
            var curr = sorted[i];
            if (!isNaN(prev.phut) && !isNaN(curr.phut) && !isNaN(prev.dung)) {
                var leavePrev = prev.phut + prev.dung;
                if (curr.phut <= prev.phut || curr.phut < leavePrev) {
                    errors.push("Điểm thứ tự " + curr.thuTu + " (" + curr.phut + "p) phải lớn hơn thời điểm rời điểm trước (" + leavePrev + "p).");
                }
            }
        }

        var missingCoords = sorted.filter(function (r) { return r.maDiemDung > 0 && !r.coToaDo; }).length;
        if (missingCoords > 0) {
            warnings.push("Lưu ý: Có " + missingCoords + " điểm dừng chưa có tọa độ (vẫn hiển thị trên timeline nhưng không có marker trên bản đồ).");
        }

        renderAlert(validationBox, errors, warnings);

        previewWrap.textContent = "";
        if (sorted.length === 0) {
            var empty = document.createElement("div");
            empty.className = "text-secondary small";
            empty.textContent = "Chưa có điểm nào để xem trước timeline.";
            previewWrap.appendChild(empty);
            return;
        }

        var startMins = parseHHMM(departMeta ? departMeta.getAttribute("data-depart") : "00:00");
        var timeline = document.createElement("div");
        timeline.className = "vth-itinerary-timeline";

        sorted.forEach(function (r) {
            var node = document.createElement("div");
            node.className = "vth-itinerary-node " + loaiClass(r.loaiDiem);

            var marker = document.createElement("span");
            marker.className = "vth-itinerary-marker";
            var icon = document.createElement("i");
            icon.className = loaiIcon(r.loaiDiem);
            marker.appendChild(icon);
            node.appendChild(marker);

            var top = document.createElement("div");
            top.className = "d-flex flex-wrap justify-content-between align-items-center gap-2 mb-1";

            var left = document.createElement("div");
            left.className = "d-flex flex-wrap align-items-center gap-2";
            var badge = document.createElement("span");
            badge.className = "vth-itinerary-type-badge";
            badge.textContent = "#" + (isNaN(r.thuTu) ? "?" : r.thuTu) + " · " + loaiLabel(r.loaiDiem);
            left.appendChild(badge);

            var nameEl = document.createElement("strong");
            nameEl.className = "text-white small";
            nameEl.textContent = r.tenDiemDung || "(Chưa chọn điểm dừng)";
            left.appendChild(nameEl);

            var right = document.createElement("div");
            right.className = "d-flex align-items-center gap-2";
            var info = fmtTimeFromStart(startMins, isNaN(r.phut) ? 0 : r.phut);
            var timeEl = document.createElement("span");
            timeEl.className = "fw-bold text-warning small";
            timeEl.textContent = info.time + " (+" + (isNaN(r.phut) ? 0 : r.phut) + "p)";
            right.appendChild(timeEl);

            if (info.dayOffset > 0) {
                var dayBadge = document.createElement("span");
                dayBadge.className = "vth-itinerary-day-badge";
                dayBadge.textContent = "+" + info.dayOffset + " ngày";
                right.appendChild(dayBadge);
            }

            top.appendChild(left);
            top.appendChild(right);
            node.appendChild(top);

            if (r.diaChi) {
                var addrEl = document.createElement("div");
                addrEl.className = "small text-secondary";
                addrEl.textContent = r.diaChi;
                node.appendChild(addrEl);
            }

            if (r.dung > 0 || r.ghiChu) {
                var subEl = document.createElement("div");
                subEl.className = "small text-info mt-1";
                var parts = [];
                if (r.dung > 0) parts.push("Nghỉ " + r.dung + " phút");
                if (r.ghiChu) parts.push(r.ghiChu);
                subEl.textContent = parts.join(" · ");
                node.appendChild(subEl);
            }

            timeline.appendChild(node);
        });

        previewWrap.appendChild(timeline);
    }

    function createRow(nextOrder) {
        var tr = document.createElement("tr");
        tr.className = "vth-admin-route-row";

        var tdOrder = document.createElement("td");
        tdOrder.style.width = "82px";
        var inOrder = document.createElement("input");
        inOrder.type = "number";
        inOrder.name = "thuTu";
        inOrder.min = "1";
        inOrder.required = true;
        inOrder.className = "form-control form-control-sm form-control-vth";
        inOrder.value = String(nextOrder);
        tdOrder.appendChild(inOrder);

        var tdStop = document.createElement("td");
        var selStop = document.createElement("select");
        selStop.name = "maDiemDung";
        selStop.required = true;
        selStop.className = "form-select form-select-sm form-select-vth";
        if (stopTemplate) {
            selStop.innerHTML = stopTemplate.innerHTML;
        }
        tdStop.appendChild(selStop);

        var tdLoai = document.createElement("td");
        tdLoai.style.width = "150px";
        var selLoai = document.createElement("select");
        selLoai.name = "loaiDiem";
        selLoai.className = "form-select form-select-sm form-select-vth";
        [
            ["XUAT_PHAT", "Điểm xuất phát"],
            ["DIEM_DUNG", "Điểm dừng"],
            ["TRAM_NGHI", "Trạm nghỉ"],
            ["DIEM_DEN", "Điểm đến"]
        ].forEach(function (pair) {
            var opt = document.createElement("option");
            opt.value = pair[0];
            opt.textContent = pair[1];
            if (pair[0] === "DIEM_DUNG") opt.selected = true;
            selLoai.appendChild(opt);
        });
        tdLoai.appendChild(selLoai);

        var tdOffset = document.createElement("td");
        tdOffset.style.width = "125px";
        var inOffset = document.createElement("input");
        inOffset.type = "number";
        inOffset.name = "phutTuLucKhoiHanh";
        inOffset.min = "0";
        inOffset.required = true;
        inOffset.className = "form-control form-control-sm form-control-vth";
        inOffset.value = String(nextOrder === 1 ? 0 : (nextOrder - 1) * 60);
        tdOffset.appendChild(inOffset);

        var tdDwell = document.createElement("td");
        tdDwell.style.width = "110px";
        var inDwell = document.createElement("input");
        inDwell.type = "number";
        inDwell.name = "thoiGianDungPhut";
        inDwell.min = "0";
        inDwell.required = true;
        inDwell.className = "form-control form-control-sm form-control-vth";
        inDwell.value = "0";
        tdDwell.appendChild(inDwell);

        var tdNote = document.createElement("td");
        var inNote = document.createElement("input");
        inNote.type = "text";
        inNote.name = "ghiChu";
        inNote.maxLength = 255;
        inNote.placeholder = "Ghi chú tùy chọn...";
        inNote.className = "form-control form-control-sm form-control-vth";
        tdNote.appendChild(inNote);

        var tdAct = document.createElement("td");
        tdAct.className = "text-nowrap";
        var btnUp = document.createElement("button");
        btnUp.type = "button";
        btnUp.className = "btn btn-glass btn-sm py-1 px-2 me-1 btn-row-up";
        btnUp.title = "Di chuyển lên";
        btnUp.innerHTML = '<i class="bi bi-arrow-up"></i>';

        var btnDown = document.createElement("button");
        btnDown.type = "button";
        btnDown.className = "btn btn-glass btn-sm py-1 px-2 me-1 btn-row-down";
        btnDown.title = "Di chuyển xuống";
        btnDown.innerHTML = '<i class="bi bi-arrow-down"></i>';

        var btnDel = document.createElement("button");
        btnDel.type = "button";
        btnDel.className = "btn btn-outline-danger btn-sm py-1 px-2 btn-row-del";
        btnDel.title = "Xóa điểm này";
        btnDel.innerHTML = '<i class="bi bi-trash"></i>';

        tdAct.appendChild(btnUp);
        tdAct.appendChild(btnDown);
        tdAct.appendChild(btnDel);

        tr.appendChild(tdOrder);
        tr.appendChild(tdStop);
        tr.appendChild(tdLoai);
        tr.appendChild(tdOffset);
        tr.appendChild(tdDwell);
        tr.appendChild(tdNote);
        tr.appendChild(tdAct);

        return tr;
    }

    function renumberRows() {
        if (!tbody) return;
        tbody.querySelectorAll("tr.vth-admin-route-row").forEach(function (tr, idx) {
            var inOrder = tr.querySelector("input[name='thuTu']");
            if (inOrder) inOrder.value = String(idx + 1);
        });
        updatePreview();
    }

    if (addBtn && tbody) {
        addBtn.addEventListener("click", function () {
            var count = tbody.querySelectorAll("tr.vth-admin-route-row").length;
            tbody.appendChild(createRow(count + 1));
            updatePreview();
        });
    }

    if (autoOrderBtn) {
        autoOrderBtn.addEventListener("click", renumberRows);
    }

    if (tbody) {
        tbody.addEventListener("input", updatePreview);
        tbody.addEventListener("change", updatePreview);
        tbody.addEventListener("click", function (e) {
            var up = e.target.closest(".btn-row-up");
            if (up) {
                var trUp = up.closest("tr");
                if (trUp && trUp.previousElementSibling) {
                    tbody.insertBefore(trUp, trUp.previousElementSibling);
                    renumberRows();
                }
                return;
            }
            var down = e.target.closest(".btn-row-down");
            if (down) {
                var trDown = down.closest("tr");
                if (trDown && trDown.nextElementSibling) {
                    tbody.insertBefore(trDown.nextElementSibling, trDown);
                    renumberRows();
                }
                return;
            }
            var del = e.target.closest(".btn-row-del");
            if (del) {
                var trDel = del.closest("tr");
                if (trDel) {
                    trDel.parentNode.removeChild(trDel);
                    updatePreview();
                }
            }
        });
    }

    window.moModalSuaDiemDung = function (btn) {
        if (!btn) return;
        document.getElementById("editMaDiemDung").value = btn.getAttribute("data-id") || "";
        document.getElementById("editTenDiemDung").value = btn.getAttribute("data-ten") || "";
        document.getElementById("editDiaChiDiemDung").value = btn.getAttribute("data-diachi") || "";
        document.getElementById("editViDo").value = btn.getAttribute("data-vido") || "";
        document.getElementById("editKinhDo").value = btn.getAttribute("data-kinhdo") || "";
        document.getElementById("editTrangThaiDiemDung").checked = btn.getAttribute("data-trangthai") === "true";

        var modalEl = document.getElementById("modalSuaDiemDung");
        if (modalEl && window.bootstrap) {
            bootstrap.Modal.getOrCreateInstance(modalEl).show();
        }
    };

    updatePreview();
})();

