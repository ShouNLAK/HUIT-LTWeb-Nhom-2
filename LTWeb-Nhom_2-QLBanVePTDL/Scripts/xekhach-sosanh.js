(function () {
    "use strict";

    var STORAGE_KEY = "vth_bus_compare_v1";
    var MAX_COMPARE = 3;
    var MIN_COMPARE = 2;

    var barEl = document.getElementById("busCompareBar");
    var resultsPane = document.getElementById("vthResultsPane");
    if (!barEl || !resultsPane) {
        return;
    }

    var ui = {
        countBadge: document.getElementById("busCompareCountBadge"),
        routeInfo: document.getElementById("busCompareRouteInfo"),
        chipsWrap: document.getElementById("busCompareChips"),
        clearBtn: document.getElementById("busCompareClearBtn"),
        submitBtn: document.getElementById("busCompareSubmitBtn"),
        hintEl: document.getElementById("busCompareHint")
    };

    function notify(msg, type) {
        if (window.Vth && typeof window.Vth.toast === "function") {
            window.Vth.toast(msg, type || "warn");
        }
    }

    function isValidCalendarDate(raw) {
        var m = /^\s*(\d{4})-(\d{2})-(\d{2})\s*$/.exec(String(raw || ""));
        if (!m) return false;
        var y = parseInt(m[1], 10);
        var mo = parseInt(m[2], 10);
        var d = parseInt(m[3], 10);
        var dt = new Date(Date.UTC(y, mo - 1, d));
        return dt.getUTCFullYear() === y && (dt.getUTCMonth() + 1) === mo && dt.getUTCDate() === d;
    }

    function readCurrentMeta() {
        var metaEl = document.getElementById("busCompareMeta");
        var dateInput = document.querySelector("form[data-vth-sync-form] input[name='date'], #busSuggestForm input[name='NgayKhoiHanh']");
        var dateVal = (dateInput && dateInput.value)
            || (metaEl && metaEl.getAttribute("data-compare-date"))
            || resultsPane.getAttribute("data-compare-date")
            || "";
        var trimmed = String(dateVal || "").trim();
        var validDate = isValidCalendarDate(trimmed) ? trimmed : "";
        var compareUrl = (metaEl && metaEl.getAttribute("data-compare-url"))
            || resultsPane.getAttribute("data-compare-url")
            || "/XeKhach/SoSanh";

        return {
            date: validDate,
            compareUrl: compareUrl
        };
    }

    function createEmptyState(dateVal) {
        return {
            date: dateVal || "",
            from: "",
            to: "",
            routeLabel: "",
            items: []
        };
    }

    function loadState() {
        var meta = readCurrentMeta();
        try {
            var raw = window.sessionStorage ? window.sessionStorage.getItem(STORAGE_KEY) : null;
            if (!raw) {
                return createEmptyState(meta.date);
            }
            var parsed = JSON.parse(raw);
            if (!parsed || !Array.isArray(parsed.items)) {
                return createEmptyState(meta.date);
            }
            if (parsed.items.length === 0) {
                parsed.date = meta.date;
                return parsed;
            }
            return parsed;
        } catch (err) {
            return createEmptyState(meta.date);
        }
    }

    function saveState(state) {
        try {
            if (window.sessionStorage) {
                window.sessionStorage.setItem(STORAGE_KEY, JSON.stringify(state));
            }
        } catch (err) {
            // Bỏ qua nếu trình duyệt chặn sessionStorage
        }
    }

    function syncDateWithPage(state, silentIfEmpty) {
        var meta = readCurrentMeta();
        if (!meta.date) {
            if (state.items.length > 0) {
                state = createEmptyState("");
                saveState(state);
            }
            return state;
        }
        if (state.items.length > 0 && state.date && state.date !== meta.date) {
            state = createEmptyState(meta.date);
            saveState(state);
            if (!silentIfEmpty) {
                notify("Ngày khởi hành đã thay đổi, danh sách so sánh đã được làm mới.", "info");
            }
            return state;
        }
        if (!state.date) {
            state.date = meta.date;
            saveState(state);
        }
        return state;
    }

    function formatDisplayDate(isoDate) {
        if (!isoDate || !/^\d{4}-\d{2}-\d{2}$/.test(isoDate)) {
            return isoDate || "";
        }
        var parts = isoDate.split("-");
        return parts[2] + "/" + parts[1] + "/" + parts[0];
    }

    function renderBar(state) {
        var count = state.items.length;
        var hasItems = count > 0;

        barEl.classList.toggle("is-visible", hasItems);
        barEl.setAttribute("aria-hidden", hasItems ? "false" : "true");
        document.body.classList.toggle("has-bus-compare-bar", hasItems);

        if (ui.countBadge) {
            ui.countBadge.textContent = "So sánh (" + count + "/" + MAX_COMPARE + " chuyến)";
        }

        if (ui.routeInfo) {
            if (hasItems) {
                var dateLabel = state.date ? (" · Ngày " + formatDisplayDate(state.date)) : "";
                ui.routeInfo.textContent = (state.routeLabel || (state.from + " → " + state.to)) + dateLabel;
            } else {
                ui.routeInfo.textContent = "Chọn 2 đến 3 chuyến cùng tuyến";
            }
        }

        if (ui.chipsWrap) {
            ui.chipsWrap.textContent = "";
            state.items.forEach(function (item) {
                var chip = document.createElement("div");
                chip.className = "vth-compare-chip";

                var textWrap = document.createElement("div");
                textWrap.className = "vth-compare-chip-text";

                var titleEl = document.createElement("span");
                titleEl.className = "vth-compare-chip-title";
                titleEl.textContent = item.name || item.code || ("Chuyến #" + item.id);
                titleEl.title = titleEl.textContent;

                var subEl = document.createElement("span");
                subEl.className = "vth-compare-chip-sub";
                subEl.textContent = [item.code, item.depart].filter(Boolean).join(" · ");

                textWrap.appendChild(titleEl);
                textWrap.appendChild(subEl);

                var removeBtn = document.createElement("button");
                removeBtn.type = "button";
                removeBtn.className = "vth-compare-chip-remove";
                removeBtn.setAttribute("data-compare-remove", String(item.id));
                removeBtn.setAttribute("aria-label", "Xóa chuyến " + (item.code || item.id));
                removeBtn.title = "Xóa chuyến này";

                var icon = document.createElement("i");
                icon.className = "bi bi-x-lg";
                removeBtn.appendChild(icon);

                chip.appendChild(textWrap);
                chip.appendChild(removeBtn);
                ui.chipsWrap.appendChild(chip);
            });
        }

        if (ui.submitBtn) {
            ui.submitBtn.disabled = count < MIN_COMPARE || count > MAX_COMPARE;
        }

        if (ui.hintEl) {
            if (count === 1) {
                ui.hintEl.textContent = "Chọn thêm ít nhất 1 chuyến cùng tuyến để so sánh";
                ui.hintEl.classList.remove("d-none");
            } else {
                ui.hintEl.textContent = "";
                ui.hintEl.classList.add("d-none");
            }
        }
    }

    function syncCards(state) {
        var selectedIds = {};
        state.items.forEach(function (item) {
            selectedIds[String(item.id)] = true;
        });
        var hasRoute = state.items.length > 0;
        var limitReached = state.items.length >= MAX_COMPARE;

        document.querySelectorAll(".vth-compare-checkbox").forEach(function (cb) {
            var id = String(cb.getAttribute("data-id") || "");
            var from = String(cb.getAttribute("data-from") || "");
            var to = String(cb.getAttribute("data-to") || "");
            var isSelected = !!selectedIds[id];

            cb.checked = isSelected;

            var label = cb.closest(".vth-compare-toggle");
            if (label) {
                label.classList.toggle("is-checked", isSelected);
                var diffRoute = !isSelected && hasRoute && (from !== state.from || to !== state.to);
                var atLimit = !isSelected && !diffRoute && limitReached;
                label.classList.toggle("is-disabled-route", diffRoute);
                label.classList.toggle("is-disabled-limit", atLimit);
            }

            var card = cb.closest(".ticket-item");
            if (card) {
                card.classList.toggle("is-compare-selected", isSelected);
            }
        });
    }

    function refreshAll() {
        var state = loadState();
        state = syncDateWithPage(state, false);
        renderBar(state);
        syncCards(state);
        return state;
    }

    function handleCheckboxToggle(cb) {
        var id = parseInt(cb.getAttribute("data-id"), 10);
        if (!id || id <= 0) {
            cb.checked = false;
            return;
        }

        var meta = readCurrentMeta();
        var state = loadState();
        state = syncDateWithPage(state, true);

        var existingIdx = -1;
        for (var i = 0; i < state.items.length; i++) {
            if (state.items[i].id === id) {
                existingIdx = i;
                break;
            }
        }

        if (!cb.checked) {
            if (existingIdx >= 0) {
                state.items.splice(existingIdx, 1);
                if (state.items.length === 0) {
                    state = createEmptyState(meta.date);
                }
                saveState(state);
            }
            renderBar(state);
            syncCards(state);
            return;
        }

        // Chặn chọn trùng
        if (existingIdx >= 0) {
            cb.checked = true;
            notify("Chuyến xe này đã nằm trong danh sách so sánh.", "info");
            renderBar(state);
            syncCards(state);
            return;
        }

        // Chặn chọn quá 3 chuyến
        if (state.items.length >= MAX_COMPARE) {
            cb.checked = false;
            notify("Chỉ được chọn tối đa 3 chuyến xe khách để so sánh.", "warn");
            renderBar(state);
            syncCards(state);
            return;
        }

        var from = String(cb.getAttribute("data-from") || "").trim();
        var to = String(cb.getAttribute("data-to") || "").trim();
        var routeLabel = String(cb.getAttribute("data-route-label") || "").trim() || (from + " → " + to);
        var attrDate = String(cb.getAttribute("data-date") || "").trim();
        var itemDate = meta.date || (isValidCalendarDate(attrDate) ? attrDate : "");
        if (!itemDate) {
            cb.checked = false;
            notify("Vui lòng chọn ngày khởi hành hợp lệ trước khi thêm chuyến vào danh sách so sánh.", "warn");
            renderBar(state);
            syncCards(state);
            return;
        }

        // Chặn trộn ngày khác nhau
        if (state.items.length > 0 && state.date && state.date !== itemDate) {
            state = createEmptyState(itemDate);
        }

        // Chặn khác tuyến (điểm đi / điểm đến)
        if (state.items.length > 0 && (from !== state.from || to !== state.to)) {
            cb.checked = false;
            notify("Chỉ có thể so sánh các chuyến cùng điểm đi và điểm đến (" + (state.routeLabel || (state.from + " → " + state.to)) + ").", "warn");
            renderBar(state);
            syncCards(state);
            return;
        }

        if (state.items.length === 0) {
            state.date = itemDate;
            state.from = from;
            state.to = to;
            state.routeLabel = routeLabel;
        }

        state.items.push({
            id: id,
            name: String(cb.getAttribute("data-name") || "").trim(),
            code: String(cb.getAttribute("data-code") || "").trim(),
            carrier: String(cb.getAttribute("data-carrier") || "").trim(),
            depart: String(cb.getAttribute("data-depart") || "").trim()
        });

        saveState(state);
        renderBar(state);
        syncCards(state);
    }

    document.addEventListener("change", function (e) {
        var cb = e.target && e.target.classList && e.target.classList.contains("vth-compare-checkbox")
            ? e.target
            : null;
        if (cb) {
            handleCheckboxToggle(cb);
            return;
        }

        if (e.target && e.target.matches && e.target.matches("form[data-vth-sync-form] input[name='date'], #busSuggestForm input[name='NgayKhoiHanh']")) {
            var nextDate = String(e.target.value || "").trim();
            syncDateExplicit(nextDate);
        }
    });

    function syncDateExplicit(nextDateRaw) {
        var nextDate = isValidCalendarDate(nextDateRaw) ? String(nextDateRaw).trim() : "";
        var state = loadState();
        if (state.items.length > 0 && state.date !== nextDate) {
            state = createEmptyState(nextDate);
            saveState(state);
            renderBar(state);
            syncCards(state);
            notify(nextDate ? "Ngày khởi hành đã thay đổi, danh sách so sánh đã được làm mới." : "Ngày khởi hành không hợp lệ, danh sách so sánh đã được xóa.", "info");
        } else if (state.date !== nextDate) {
            state.date = nextDate;
            saveState(state);
            renderBar(state);
        }
    }

    window.VthBusCompare = {
        syncDate: syncDateExplicit
    };

    if (ui.chipsWrap) {
        ui.chipsWrap.addEventListener("click", function (e) {
            var btn = e.target.closest("[data-compare-remove]");
            if (!btn) {
                return;
            }
            var removeId = parseInt(btn.getAttribute("data-compare-remove"), 10);
            var meta = readCurrentMeta();
            var state = loadState();
            state.items = state.items.filter(function (item) {
                return item.id !== removeId;
            });
            if (state.items.length === 0) {
                state = createEmptyState(meta.date);
            }
            saveState(state);
            renderBar(state);
            syncCards(state);
        });
    }

    if (ui.clearBtn) {
        ui.clearBtn.addEventListener("click", function () {
            var meta = readCurrentMeta();
            var state = createEmptyState(meta.date);
            saveState(state);
            renderBar(state);
            syncCards(state);
        });
    }

    if (ui.submitBtn) {
        ui.submitBtn.addEventListener("click", function () {
            var meta = readCurrentMeta();
            var state = loadState();
            state = syncDateWithPage(state, false);
            if (state.items.length < MIN_COMPARE) {
                notify("Vui lòng chọn ít nhất 2 chuyến xe khách để so sánh.", "warn");
                renderBar(state);
                syncCards(state);
                return;
            }
            if (state.items.length > MAX_COMPARE) {
                notify("Chỉ được so sánh tối đa 3 chuyến xe khách.", "warn");
                return;
            }
            var ids = state.items.map(function (it) { return it.id; }).join(",");
            var url = meta.compareUrl + "?ids=" + encodeURIComponent(ids);
            if (state.date) {
                url += "&date=" + encodeURIComponent(state.date);
            }
            window.location.assign(url);
        });
    }

    // Đồng bộ lại mỗi khi vth.js thay thế DOM cục bộ trong #vthResultsPane
    if ("MutationObserver" in window) {
        var observer = new MutationObserver(function () {
            refreshAll();
        });
        observer.observe(resultsPane, { childList: true });
    }

    refreshAll();
})();

