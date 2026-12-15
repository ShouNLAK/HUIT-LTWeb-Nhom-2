(function () {
    "use strict";

    var dataEl = document.getElementById("busItineraryData");
    if (!dataEl) {
        return;
    }

    var itinerary = null;
    try {
        itinerary = JSON.parse(dataEl.textContent || "{}");
    } catch (err) {
        return;
    }

    if (!itinerary || !itinerary.coLoTrinh || !Array.isArray(itinerary.danhSachDiem) || itinerary.danhSachDiem.length === 0) {
        return;
    }

    var mapEl = document.getElementById("busItineraryMap");
    var fallbackEl = document.getElementById("busItineraryMapFallback");
    var tileNoticeEl = document.getElementById("busItineraryTileNotice");
    var dateDisplayEl = document.getElementById("busItineraryDateDisplay");
    var dateInputEl = document.getElementById("detailDepartureDate");

    var mapInstance = null;
    var markersByOrder = {};

    function parseYyyyMmDd(raw) {
        var m = /^\s*(\d{4})-(\d{2})-(\d{2})\s*$/.exec(String(raw || ""));
        if (!m) return null;
        var y = parseInt(m[1], 10);
        var mo = parseInt(m[2], 10);
        var d = parseInt(m[3], 10);
        var dt = new Date(Date.UTC(y, mo - 1, d));
        if (dt.getUTCFullYear() !== y || (dt.getUTCMonth() + 1) !== mo || dt.getUTCDate() !== d) {
            return null;
        }
        return {
            year: y,
            month: mo,
            day: d
        };
    }

    function parseHHMM(raw) {
        var m = /^\s*(\d{1,2}):(\d{2})\s*$/.exec(String(raw || ""));
        if (!m) return { hour: 0, minute: 0 };
        var h = parseInt(m[1], 10);
        var p = parseInt(m[2], 10);
        if (isNaN(h) || isNaN(p) || h > 23 || p > 59) return { hour: 0, minute: 0 };
        return { hour: h, minute: p };
    }

    function pad2(n) {
        return String(n).padStart(2, "0");
    }

    function formatUtcDate(ms) {
        var d = new Date(ms);
        return pad2(d.getUTCDate()) + "/" + pad2(d.getUTCMonth() + 1) + "/" + d.getUTCFullYear();
    }

    function formatUtcTime(ms) {
        var d = new Date(ms);
        return pad2(d.getUTCHours()) + ":" + pad2(d.getUTCMinutes());
    }

    function utcDayNumber(ms) {
        var d = new Date(ms);
        return Math.floor(Date.UTC(d.getUTCFullYear(), d.getUTCMonth(), d.getUTCDate()) / 86400000);
    }

    function computeSchedule(dateStr) {
        var dPart = parseYyyyMmDd(dateStr);
        var tPart = parseHHMM(itinerary.gioKhoiHanh);
        if (!dPart) {
            return;
        }

        var baseMs = Date.UTC(dPart.year, dPart.month - 1, dPart.day, tPart.hour, tPart.minute, 0);
        var baseDayNum = utcDayNumber(baseMs);

        if (dateDisplayEl) {
            dateDisplayEl.textContent = formatUtcDate(baseMs);
        }

        itinerary.danhSachDiem.forEach(function (stop) {
            var arrMs = baseMs + (Number(stop.phutTuLucKhoiHanh) || 0) * 60000;
            var leaveMs = arrMs + (Number(stop.thoiGianDungPhut) || 0) * 60000;
            var diffDays = utcDayNumber(arrMs) - baseDayNum;

            stop.gioDenDuKien = formatUtcTime(arrMs);
            stop.ngayDenDuKien = formatUtcDate(arrMs);
            stop.lechNgayDen = diffDays;
            stop.nhanLechNgayDen = diffDays > 0 ? ("+" + diffDays + " ngày") : "";
            stop.gioRoiDuKien = formatUtcTime(leaveMs);
            stop.ngayRoiDuKien = formatUtcDate(leaveMs);
        });
    }

    function buildPopupNode(stop) {
        var wrap = document.createElement("div");

        var title = document.createElement("div");
        title.className = "vth-map-popup-title";
        title.textContent = "#" + stop.thuTu + " · " + stop.tenDiemDung;
        wrap.appendChild(title);

        var typeLine = document.createElement("div");
        typeLine.className = "vth-map-popup-meta";
        typeLine.textContent = stop.tenLoaiDiem + " · Dự kiến: " + stop.gioDenDuKien + " (" + stop.ngayDenDuKien + ")"
            + (stop.nhanLechNgayDen ? (" [" + stop.nhanLechNgayDen + "]") : "");
        wrap.appendChild(typeLine);

        if (stop.thoiGianDungPhut > 0) {
            var restLine = document.createElement("div");
            restLine.className = "vth-map-popup-meta";
            restLine.textContent = "Thời gian dừng/nghỉ: " + stop.thoiGianDungPhut + " phút (rời lúc " + stop.gioRoiDuKien + ")";
            wrap.appendChild(restLine);
        }

        if (stop.diaChi) {
            var addrLine = document.createElement("div");
            addrLine.className = "vth-map-popup-meta";
            addrLine.textContent = "Địa chỉ: " + stop.diaChi;
            wrap.appendChild(addrLine);
        }

        return wrap;
    }

    function refreshTimelineDom() {
        itinerary.danhSachDiem.forEach(function (stop) {
            var node = document.querySelector("[data-stop-order='" + stop.thuTu + "']");
            if (node) {
                var timeEl = node.querySelector(".js-itinerary-time");
                var dateEl = node.querySelector(".js-itinerary-date");
                var dayBadgeEl = node.querySelector(".js-itinerary-daybadge");
                var leaveEl = node.querySelector(".js-itinerary-leave");

                if (timeEl) timeEl.textContent = stop.gioDenDuKien;
                if (dateEl) dateEl.textContent = stop.ngayDenDuKien;
                if (dayBadgeEl) {
                    if (stop.nhanLechNgayDen) {
                        dayBadgeEl.textContent = stop.nhanLechNgayDen;
                        dayBadgeEl.classList.remove("d-none");
                    } else {
                        dayBadgeEl.textContent = "";
                        dayBadgeEl.classList.add("d-none");
                    }
                }
                if (leaveEl && stop.thoiGianDungPhut > 0) {
                    leaveEl.textContent = "Nghỉ " + stop.thoiGianDungPhut + " phút (rời lúc " + stop.gioRoiDuKien + " · " + stop.ngayRoiDuKien + ")";
                }
            }

            var marker = markersByOrder[stop.thuTu];
            if (marker) {
                marker.setPopupContent(buildPopupNode(stop));
            }
        });
    }

    function pinClass(loaiDiem) {
        switch (loaiDiem) {
            case "XUAT_PHAT": return "is-start";
            case "TRAM_NGHI": return "is-rest";
            case "DIEM_DEN": return "is-end";
            default: return "is-stop";
        }
    }

    function showMapFallback(message) {
        if (mapEl) mapEl.classList.add("d-none");
        if (fallbackEl) {
            fallbackEl.textContent = message;
            fallbackEl.classList.remove("d-none");
        }
    }

    function initMap() {
        if (!mapEl) {
            return;
        }

        var validStops = itinerary.danhSachDiem.filter(function (s) {
            return s.coToaDoHopLe && typeof s.viDo === "number" && typeof s.kinhDo === "number"
                && s.viDo >= -90 && s.viDo <= 90 && s.kinhDo >= -180 && s.kinhDo <= 180;
        });

        if (validStops.length === 0) {
            showMapFallback("Các điểm dừng trong lộ trình hiện chưa có tọa độ hợp lệ nên không hiển thị bản đồ. Timeline vẫn hiển thị đầy đủ.");
            return;
        }

        if (typeof window.L === "undefined") {
            showMapFallback("Không thể tải thư viện bản đồ OpenStreetMap (có thể do mất kết nối mạng). Danh sách lộ trình bên trên vẫn hoạt động bình thường.");
            return;
        }

        try {
            mapInstance = window.L.map(mapEl, { scrollWheelZoom: false });
            var tileLayer = window.L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
                attribution: "&copy; OpenStreetMap contributors",
                maxZoom: 18
            });

            var tileErrShown = false;
            tileLayer.on("tileerror", function () {
                if (!tileErrShown && tileNoticeEl) {
                    tileErrShown = true;
                    tileNoticeEl.textContent = "Không tải được nền bản đồ OpenStreetMap do kết nối mạng. Các mốc tọa độ và timeline vẫn được giữ nguyên.";
                    tileNoticeEl.classList.remove("d-none");
                }
            });
            tileLayer.addTo(mapInstance);

            var latLngs = [];
            validStops.forEach(function (stop) {
                var latLng = [stop.viDo, stop.kinhDo];
                latLngs.push(latLng);

                var icon = window.L.divIcon({
                    className: "",
                    html: '<div class="vth-leaflet-pin ' + pinClass(stop.loaiDiem) + '">' + stop.thuTu + "</div>",
                    iconSize: [28, 28],
                    iconAnchor: [14, 14],
                    popupAnchor: [0, -14]
                });

                var marker = window.L.marker(latLng, { icon: icon }).addTo(mapInstance);
                marker.bindPopup(buildPopupNode(stop));
                markersByOrder[stop.thuTu] = marker;
            });

            if (latLngs.length >= 2) {
                window.L.polyline(latLngs, {
                    color: "#f59e0b",
                    weight: 3,
                    opacity: 0.85,
                    dashArray: "8, 8"
                }).addTo(mapInstance);
                mapInstance.fitBounds(latLngs, { padding: [36, 36] });
            } else {
                mapInstance.setView(latLngs[0], 13);
            }
        } catch (e) {
            showMapFallback("Không thể khởi tạo bản đồ lúc này. Timeline lộ trình bên trên vẫn hiển thị đầy đủ.");
        }
    }

    document.addEventListener("click", function (e) {
        var focusBtn = e.target.closest("[data-focus-stop]");
        if (!focusBtn || !mapInstance) return;
        var order = parseInt(focusBtn.getAttribute("data-focus-stop"), 10);
        var marker = markersByOrder[order];
        if (marker) {
            mapEl.scrollIntoView({ behavior: "smooth", block: "nearest" });
            mapInstance.setView(marker.getLatLng(), Math.max(mapInstance.getZoom(), 12), { animate: true });
            marker.openPopup();
        }
    });

    function updateDate(newDate) {
        if (!newDate) return;
        computeSchedule(newDate);
        refreshTimelineDom();
    }

    if (dateInputEl) {
        dateInputEl.addEventListener("change", function () {
            updateDate(dateInputEl.value);
        });
    }

    window.VthBusItinerary = {
        updateDate: updateDate
    };

    if (dateInputEl && dateInputEl.value) {
        computeSchedule(dateInputEl.value);
    }
    initMap();
    refreshTimelineDom();
})();

