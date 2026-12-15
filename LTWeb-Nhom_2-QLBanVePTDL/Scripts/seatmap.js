document.addEventListener("DOMContentLoaded", function () {
    var modalEl = document.getElementById("modalSoDo");
    var modules = window.SeatMapModules;
    if (!modalEl || !modules || !window.bootstrap) {
        return;
    }

    var U = modules.utils;
    var modal = bootstrap.Modal.getOrCreateInstance(modalEl);

    var ui = {
        logoWrap: document.getElementById("smLogoWrap"),
        logoImg: document.getElementById("smLogoImg"),
        iconFallback: document.getElementById("smIconFallback"),
        title: document.getElementById("smTieuDe"),
        sub: document.getElementById("smPhuDe"),
        badges: document.getElementById("smSpecBadges"),
        legend: document.getElementById("smLegend"),
        filters: document.getElementById("smFilters"),
        tabs: document.getElementById("smTabs"),
        inspCode: document.getElementById("smInspCode"),
        inspTitle: document.getElementById("smInspTitle"),
        inspTags: document.getElementById("smInspTags"),
        inspPrice: document.getElementById("smInspPrice"),
        stage: document.getElementById("smStage"),
        count: document.getElementById("smSoLuong"),
        chips: document.getElementById("smChips"),
        total: document.getElementById("smTong"),
        addBtn: document.getElementById("smThem")
    };

    var urlGhe = modalEl.getAttribute("data-url-ghe") || "/SoDo/LayGheDaDat";
    var urlThem = modalEl.getAttribute("data-url-them") || "/Cart/ThemVe";

    var state = {
        loai: "flight",
        maChuyen: 0,
        soHieu: "",
        ten: "",
        tuyen: "",
        ngay: "",
        meta: {},
        bookedSet: new Set(),
        selected: new Map(),
        activeFilter: "all",
        deckMode: "both",
        activeToa: 1
    };

    function normalizeLogoPath(raw) {
        if (!raw) {
            return "";
        }
        if (raw.charAt(0) === "/" || raw.indexOf("data:") === 0) {
            return raw;
        }
        return "/" + raw;
    }

    function todayIsoLocal() {
        var now = new Date();
        var y = now.getFullYear();
        var m = String(now.getMonth() + 1).padStart(2, "0");
        var d = String(now.getDate()).padStart(2, "0");
        return y + "-" + m + "-" + d;
    }

    function isValidFutureIsoDate(raw) {
        var m = /^\s*(\d{4})-(\d{2})-(\d{2})\s*$/.exec(String(raw || ""));
        if (!m) {
            return false;
        }
        var y = parseInt(m[1], 10);
        var mo = parseInt(m[2], 10);
        var d = parseInt(m[3], 10);
        var dt = new Date(Date.UTC(y, mo - 1, d));
        if (dt.getUTCFullYear() !== y || (dt.getUTCMonth() + 1) !== mo || dt.getUTCDate() !== d) {
            return false;
        }
        var iso = m[1] + "-" + m[2] + "-" + m[3];
        return iso >= todayIsoLocal();
    }

    function formatDisplayDate(iso) {
        var m = /^\s*(\d{4})-(\d{2})-(\d{2})\s*$/.exec(String(iso || ""));
        return m ? (m[3] + "/" + m[2] + "/" + m[1]) : (iso || "");
    }

    window.VthSeatMap = {
        onDateChanged: function (newDate) {
            var next = String(newDate || "").trim();
            state.selected = new Map();
            state.ngay = isValidFutureIsoDate(next) ? next : "";
            ui.stage.querySelectorAll(".sm-seat.selected").forEach(function (seatBtn) {
                seatBtn.classList.remove("selected");
            });
            updateFooter();
            if (ui.sub) {
                ui.sub.textContent = (state.tuyen ? state.tuyen + " · " : "") + (state.ngay ? "Ngày " + formatDisplayDate(state.ngay) : "");
            }
            if (modalEl.classList.contains("show")) {
                modal.hide();
                showToast(state.ngay ? "Ngày khởi hành đã đổi, vui lòng mở lại sơ đồ để chọn chỗ." : "Ngày khởi hành không hợp lệ, vui lòng chọn lại ngày.", !state.ngay);
            }
        }
    };

    function setHeaderVisual(loai, logoPath) {
        var iconCls = loai === "train" ? "bi bi-train-front-fill" : (loai === "bus" ? "bi bi-bus-front-fill" : "bi bi-airplane-engines-fill");
        ui.iconFallback.className = iconCls + " sm-icon-fallback";

        var src = normalizeLogoPath(logoPath);
        if (!src) {
            ui.logoWrap.classList.add("is-fallback");
            ui.logoImg.classList.add("d-none");
            ui.iconFallback.classList.remove("d-none");
            return;
        }

        ui.logoImg.onerror = function () {
            ui.logoWrap.classList.add("is-fallback");
            ui.logoImg.classList.add("d-none");
            ui.iconFallback.classList.remove("d-none");
        };
        ui.logoImg.onload = function () {
            ui.logoWrap.classList.remove("is-fallback");
            ui.iconFallback.classList.add("d-none");
            ui.logoImg.classList.remove("d-none");
        };
        ui.logoImg.src = src;
    }

    function renderSpecBadges(profile) {
        ui.badges.innerHTML = "";
        var modelPill = U.el("span", "sm-spec-pill", profile.fullName || state.meta.phuongTien || "");
        var layoutPill = U.el("span", "sm-spec-pill is-gold", profile.layoutLabel || "");
        var totalCount = Number(state.meta.tongSoCho || 0);
        var freeCount = Math.max(0, Number(state.meta.soChoTrong || 0));
        var freeText = totalCount > 0
            ? (freeCount > 0 ? ("Còn " + freeCount + "/" + totalCount + " chỗ") : ("Hết chỗ (0/" + totalCount + ")"))
            : ("Còn " + freeCount + " chỗ");
        var freePill = U.el("span", "sm-spec-pill " + (freeCount > 0 ? "is-green" : "is-gold"), freeText);
        if (profile.fullName) { ui.badges.appendChild(modelPill); }
        if (profile.layoutLabel) { ui.badges.appendChild(layoutPill); }
        if (totalCount > 0 || freeCount > 0) { ui.badges.appendChild(freePill); }
    }

    function renderLegend(items) {
        ui.legend.innerHTML = "";
        (items || []).forEach(function (it) {
            var span = U.el("span", "sm-leg");
            var box = U.el("i", "sm-box " + it.cls);
            span.appendChild(box);
            span.appendChild(document.createTextNode(" " + it.txt));
            ui.legend.appendChild(span);
        });
    }

    function resetInspector() {
        ui.inspCode.textContent = "Sơ đồ";
        ui.inspTitle.textContent = "Di chuột hoặc chạm vào một chỗ để xem thông tin chi tiết";
        ui.inspTags.innerHTML = "";
        ui.inspPrice.textContent = U.fmtVnd(state.meta.giaGoc) + " (giá gốc)";
        ui.inspPrice.className = "sm-insp-price";
    }

    function inspectSeat(btn) {
        if (!btn) {
            return;
        }
        var isTaken = btn.classList.contains("taken");
        ui.inspCode.textContent = btn.dataset.id || "";
        ui.inspTitle.textContent = btn.dataset.desc || "";
        ui.inspTags.innerHTML = "";
        var rawTags = (btn.dataset.tags || "").split("|").filter(Boolean);
        rawTags.forEach(function (t) {
            ui.inspTags.appendChild(U.el("span", "sm-insp-tag", t));
        });
        if (isTaken) {
            ui.inspPrice.textContent = "Đã có hành khách";
            ui.inspPrice.className = "sm-insp-price is-booked";
        } else {
            ui.inspPrice.textContent = U.fmtVnd(btn.dataset.price);
            ui.inspPrice.className = "sm-insp-price";
        }
    }

    function applyFilter() {
        var mode = state.activeFilter;
        var seats = ui.stage.querySelectorAll(".sm-seat");
        seats.forEach(function (btn) {
            btn.classList.remove("is-dimmed", "is-match-glow");
            if (mode === "all") {
                return;
            }
            var taken = btn.classList.contains("taken");
            var matched = false;
            if (mode === "available") {
                matched = !taken;
            } else if (mode === "window") {
                matched = !taken && btn.dataset.pos === "window";
            } else if (mode === "aisle") {
                matched = !taken && btn.dataset.pos === "aisle";
            } else if (mode === "vip") {
                matched = !taken && btn.dataset.vip === "1";
            }
            if (matched) {
                btn.classList.add("is-match-glow");
            } else {
                btn.classList.add("is-dimmed");
            }
        });
    }

    function updateFooter() {
        var entries = Array.from(state.selected.entries());
        ui.count.textContent = String(entries.length);
        ui.chips.innerHTML = "";

        var sum = 0;
        entries.forEach(function (pair) {
            var id = pair[0];
            var info = pair[1];
            sum += info.price;

            var chip = U.el("span", "sm-chip" + (info.tier === "gold" ? " is-gold" : ""));
            chip.appendChild(document.createTextNode(id + " · " + U.fmtVnd(info.price) + " "));
            var rm = U.el("button", "sm-chip-x", "×");
            rm.type = "button";
            rm.setAttribute("aria-label", "Bỏ chọn " + id);
            rm.addEventListener("click", function () {
                state.selected.delete(id);
                var safeId = (window.CSS && CSS.escape) ? CSS.escape(id) : id.replace(/["\\]/g, "\\$&");
                var btn = ui.stage.querySelector('.sm-seat[data-id="' + safeId + '"]');
                if (btn) {
                    btn.classList.remove("selected");
                }
                updateFooter();
            });
            chip.appendChild(rm);
            ui.chips.appendChild(chip);
        });

        ui.total.textContent = U.fmtVnd(sum);
        ui.addBtn.disabled = entries.length === 0;
    }

    function renderTabs(renderMeta) {
        ui.tabs.innerHTML = "";

        if (state.loai === "bus" && renderMeta.busTabDefs && renderMeta.busTabDefs.length > 0) {
            renderMeta.busTabDefs.forEach(function (td) {
                var tb = U.el("button", "sm-tab" + (state.deckMode === td.key ? " active" : ""), td.label);
                tb.type = "button";
                tb.addEventListener("click", function () {
                    state.deckMode = td.key;
                    renderCurrentStage();
                });
                ui.tabs.appendChild(tb);
            });
            return;
        }

        if (state.loai === "train" && renderMeta.trainCoaches) {
            var consist = U.el("div", "sm-train-consist");
            var loco = U.el("div", "sm-loco-badge");
            loco.innerHTML = '<i class="bi bi-train-front-fill"></i> Đầu máy D19E';
            consist.appendChild(loco);

            renderMeta.trainCoaches.forEach(function (c) {
                consist.appendChild(U.el("span", "sm-coupler"));
                var btn = U.el("button", "sm-coach-tab" + (state.activeToa === c.toa ? " active" : "") + (c.vip ? " is-vip" : ""));
                btn.type = "button";
                btn.appendChild(U.el("span", "sm-coach-tab-title", c.name));
                btn.appendChild(U.el("span", "sm-coach-tab-sub", c.sub));
                btn.addEventListener("click", function () {
                    state.activeToa = c.toa;
                    ui.stage.scrollTop = 0;
                    ui.stage.scrollLeft = 0;
                    renderCurrentStage();
                });
                consist.appendChild(btn);
            });
            ui.tabs.appendChild(consist);
        }
    }

    function renderCurrentStage() {
        var ctx = {
            stage: ui.stage,
            meta: state.meta,
            bookedSet: state.bookedSet,
            selected: state.selected,
            deckMode: state.deckMode,
            activeToa: state.activeToa
        };

        var result;
        if (state.loai === "flight") {
            result = modules.flight.render(ctx);
        } else if (state.loai === "train") {
            result = modules.train.render(ctx);
        } else {
            result = modules.bus.render(ctx);
        }

        renderSpecBadges(result.profile);
        renderLegend(result.legendItems);
        renderTabs(result);
        applyFilter();
        updateFooter();
    }

    function showToast(msg, isErr) {
        var old = document.querySelector(".sm-toast");
        if (old) {
            old.remove();
        }
        var toast = U.el("div", "sm-toast" + (isErr ? " is-error" : ""));
        var icon = U.el("i", isErr ? "bi bi-exclamation-circle-fill" : "bi bi-check-circle-fill");
        toast.appendChild(icon);
        toast.appendChild(document.createTextNode(" " + msg));
        document.body.appendChild(toast);
        setTimeout(function () {
            toast.remove();
        }, 3200);
    }

    function renderLoading() {
        ui.stage.innerHTML = "";
        var wrap = U.el("div", "sm-loading");
        var spin = U.el("span", "spinner-border spinner-border-sm text-info");
        spin.setAttribute("role", "status");
        wrap.appendChild(spin);
        wrap.appendChild(U.el("span", null, "Đang dựng sơ đồ khoang thực tế..."));
        ui.stage.appendChild(wrap);
    }

    modalEl.addEventListener("shown.bs.modal", function () {
        ui.stage.scrollTop = 0;
        ui.stage.scrollLeft = 0;
    });

    modalEl.addEventListener("hide.bs.modal", function () {
        if (document.activeElement && modalEl.contains(document.activeElement) && typeof document.activeElement.blur === "function") {
            document.activeElement.blur();
        }
    });

    document.addEventListener("click", function (e) {
        var trigger = e.target.closest("[data-seatmap]");
        if (!trigger) {
            return;
        }
        e.preventDefault();

        state.loai = trigger.getAttribute("data-loai") || "flight";
        state.maChuyen = Number(trigger.getAttribute("data-id") || 0);
        state.soHieu = trigger.getAttribute("data-sohieu") || "";
        state.ten = trigger.getAttribute("data-ten") || "Chọn vị trí";
        state.tuyen = trigger.getAttribute("data-tuyen") || "";

        var attrNgay = String(trigger.getAttribute("data-ngay") || "").trim();
        if (trigger.id === "btnDetailSeatMap") {
            var detailDateEl = document.getElementById("detailDepartureDate");
            if (detailDateEl) {
                attrNgay = String(detailDateEl.value || "").trim();
                trigger.setAttribute("data-ngay", attrNgay);
            }
        }
        if (!isValidFutureIsoDate(attrNgay)) {
            showToast("Vui lòng chọn ngày khởi hành hợp lệ (từ hôm nay trở đi) trước khi chọn chỗ.", true);
            return;
        }
        state.ngay = attrNgay;
        state.meta = {
            giaGoc: Number(trigger.getAttribute("data-gia") || 0),
            phuongTien: trigger.getAttribute("data-phuongtien") || "",
            loaiChuyen: trigger.getAttribute("data-loaichuyen") || ""
        };
        state.bookedSet = new Set();
        state.selected = new Map();
        state.activeFilter = "all";
        state.deckMode = "both";
        state.activeToa = 1;

        var filterBtns = ui.filters.querySelectorAll(".sm-filter-btn");
        filterBtns.forEach(function (fb) {
            fb.classList.toggle("is-active", fb.getAttribute("data-sm-filter") === "all");
        });

        setHeaderVisual(state.loai, "");
        ui.title.textContent = state.ten + (state.soHieu ? " (" + state.soHieu + ")" : "");
        ui.sub.textContent = (state.tuyen ? state.tuyen + " · " : "") + (state.ngay ? "Ngày " + formatDisplayDate(state.ngay) : "");
        ui.badges.innerHTML = "";
        ui.tabs.innerHTML = "";
        resetInspector();
        updateFooter();
        renderLoading();
        ui.stage.scrollTop = 0;
        ui.stage.scrollLeft = 0;
        modal.show();

        fetch(urlGhe + "?id=" + encodeURIComponent(state.maChuyen) + "&date=" + encodeURIComponent(state.ngay), {
            credentials: "same-origin"
        })
        .then(function (res) { return res.json(); })
        .then(function (data) {
            if (!data || !data.success) {
                ui.stage.innerHTML = "";
                ui.addBtn.disabled = true;
                ui.stage.appendChild(U.el("div", "sm-loading", (data && data.message) ? data.message : "Không tải được sơ đồ chỗ ngồi của chuyến này."));
                return;
            }
            if (data.maLoaiPT === 1) { state.loai = "flight"; }
            else if (data.maLoaiPT === 2) { state.loai = "train"; }
            else if (data.maLoaiPT === 3) { state.loai = "bus"; }

            if (data.ngayDi) {
                state.ngay = data.ngayDi;
            }
            state.meta = data;
            state.bookedSet = new Set((data.daDat || []).map(function (c) { return String(c || "").trim().toUpperCase(); }));
            setHeaderVisual(state.loai, data.logoHang);
            ui.title.textContent = (data.tenHang || state.ten) + (data.soHieu ? " · " + data.soHieu : "");
            ui.sub.textContent = (state.tuyen ? state.tuyen + " · " : "") + (state.ngay ? "Ngày " + formatDisplayDate(state.ngay) : "");
            resetInspector();
            renderCurrentStage();
            ui.stage.scrollTop = 0;
            ui.stage.scrollLeft = 0;
        })
        .catch(function () {
            ui.stage.innerHTML = "";
            var errBox = document.createElement("div");
            errBox.className = "alert alert-danger m-3 text-center";
            errBox.textContent = "Không tải được sơ đồ chỗ ngồi mới nhất từ máy chủ. Vui lòng đóng hộp thoại và thử lại.";
            ui.stage.appendChild(errBox);
            ui.addBtn.disabled = true;
            showToast("Không tải được trạng thái ghế từ máy chủ.", true);
        });
    });

    ui.filters.addEventListener("click", function (e) {
        var btn = e.target.closest(".sm-filter-btn");
        if (!btn) {
            return;
        }
        state.activeFilter = btn.getAttribute("data-sm-filter") || "all";
        ui.filters.querySelectorAll(".sm-filter-btn").forEach(function (b) {
            b.classList.toggle("is-active", b === btn);
        });
        applyFilter();
    });

    ui.stage.addEventListener("mouseover", function (e) {
        var seat = e.target.closest(".sm-seat");
        if (seat) {
            inspectSeat(seat);
        }
    });

    ui.stage.addEventListener("focusin", function (e) {
        var seat = e.target.closest(".sm-seat");
        if (seat) {
            inspectSeat(seat);
        }
    });

    ui.stage.addEventListener("click", function (e) {
        var btn = e.target.closest(".sm-seat");
        if (!btn) {
            return;
        }
        inspectSeat(btn);
        if (btn.classList.contains("taken") || btn.disabled) {
            return;
        }

        var id = btn.dataset.id;
        var price = Number(btn.dataset.price || 0);
        var desc = btn.dataset.desc || "";
        var tier = btn.dataset.tier || "std";

        if (state.selected.has(id)) {
            state.selected.delete(id);
            btn.classList.remove("selected");
        } else {
            if (state.selected.size >= 8) {
                showToast("Mỗi lần chọn tối đa 8 chỗ cùng lúc.", true);
                return;
            }
            state.selected.set(id, { price: price, desc: desc, tier: tier });
            btn.classList.add("selected");
        }
        updateFooter();
    });

    ui.addBtn.addEventListener("click", function () {
        var ids = Array.from(state.selected.keys());
        if (!ids.length) {
            return;
        }
        var detailDateInput = document.getElementById("detailDepartureDate");
        var detailBtn = document.getElementById("btnDetailSeatMap");
        if (detailDateInput && detailBtn && Number(detailBtn.getAttribute("data-id") || 0) === state.maChuyen) {
            var latestDetailDate = String(detailDateInput.value || "").trim();
            if (latestDetailDate !== state.ngay) {
                showToast("Ngày khởi hành trên trang chi tiết đã thay đổi, vui lòng chọn lại chỗ theo ngày mới.", true);
                modal.hide();
                return;
            }
        }
        if (!isValidFutureIsoDate(state.ngay)) {
            showToast("Ngày khởi hành không hợp lệ hoặc nằm trong quá khứ. Vui lòng chọn lại ngày.", true);
            return;
        }

        ui.addBtn.disabled = true;
        var origHtml = ui.addBtn.innerHTML;
        ui.addBtn.innerHTML = '<span class="spinner-border spinner-border-sm"></span> Đang giữ chỗ...';

        var lastCount = null;
        var lastError = "";
        var addedIds = [];

        var tokenInput = document.querySelector('#vthCsrfForm input[name="__RequestVerificationToken"], input[name="__RequestVerificationToken"]');
        var csrfToken = tokenInput ? tokenInput.value : "";

        var chain = Promise.resolve();
        ids.forEach(function (soGhe) {
            chain = chain.then(function () {
                var body = new URLSearchParams();
                body.append("maChuyen", String(state.maChuyen));
                body.append("soGhe", soGhe);
                body.append("ngayDi", state.ngay || "");
                if (csrfToken) {
                    body.append("__RequestVerificationToken", csrfToken);
                }
                return fetch(urlThem, {
                    method: "POST",
                    credentials: "same-origin",
                    headers: {
                        "Content-Type": "application/x-www-form-urlencoded; charset=UTF-8",
                        "X-Requested-With": "XMLHttpRequest"
                    },
                    body: body.toString()
                })
                .then(function (r) {
                    return r.text().then(function (txt) {
                        var parsed = null;
                        try { parsed = JSON.parse(txt); } catch (e) { }
                        if (!r.ok) {
                            return { success: false, message: (parsed && parsed.message) ? parsed.message : ("Lỗi máy chủ (HTTP " + r.status + ").") };
                        }
                        return parsed || { success: false, message: "Phản hồi máy chủ không hợp lệ." };
                    });
                })
                .then(function (res) {
                    if (res && res.success) {
                        addedIds.push(soGhe);
                        lastCount = res.totalCount !== undefined ? res.totalCount : res.cartCount;
                    } else if (res && res.message && !lastError) {
                        lastError = res.message;
                    }
                });
            });
        });

        chain.then(function () {
            ui.addBtn.innerHTML = origHtml;
            if (lastCount !== null && lastCount !== undefined) {
                var badge = document.getElementById("cartBadge");
                if (badge) {
                    badge.textContent = String(lastCount);
                    badge.classList.toggle("d-none", Number(lastCount) <= 0);
                    badge.classList.remove("bump");
                    void badge.offsetWidth;
                    badge.classList.add("bump");
                }
            }
            if (addedIds.length > 0) {
                modal.hide();
                if (addedIds.length === ids.length) {
                    showToast("Đã thêm " + addedIds.length + " chỗ (" + addedIds.join(", ") + ") vào giỏ vé!");
                } else {
                    showToast("Đã thêm " + addedIds.length + "/" + ids.length + " chỗ (" + addedIds.join(", ") + "). " + (lastError || "Một số chỗ không thêm được."), true);
                }
                if (window.location.pathname.toLowerCase().indexOf("/cart") >= 0) {
                    setTimeout(function () { window.location.reload(); }, 450);
                }
            } else {
                ui.addBtn.disabled = false;
                showToast(lastError || "Không thể thêm chỗ đã chọn.", true);
            }
        }).catch(function () {
            ui.addBtn.innerHTML = origHtml;
            ui.addBtn.disabled = false;
            showToast("Kết nối tạm gián đoạn, vui lòng thử lại.", true);
        });
    });
});
