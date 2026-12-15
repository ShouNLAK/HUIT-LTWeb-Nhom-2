(function () {
    window.SeatMapModules = window.SeatMapModules || {};

    function fmtVnd(v) {
        return Number(v || 0).toLocaleString("vi-VN") + "đ";
    }

    function roundK(v) {
        var n = v / 1000;
        var f = Math.floor(n);
        if (Math.abs(n - f - 0.5) < 0.0001) {
            return (f % 2 === 0 ? f : f + 1) * 1000;
        }
        return Math.round(n) * 1000;
    }

    function el(tag, cls, text) {
        var node = document.createElement(tag);
        if (cls) {
            node.className = cls;
        }
        if (text !== undefined && text !== null) {
            node.textContent = text;
        }
        return node;
    }

    function buildSeatBtn(spec) {
        var btn = el("button", "sm-seat " + (spec.extraClass || "") + (spec.tier === "gold" ? " gold" : (spec.tier === "prem" ? " prem" : "")));
        btn.type = "button";
        btn.dataset.id = spec.id;
        btn.dataset.price = String(spec.price);
        btn.dataset.desc = spec.desc;
        btn.dataset.tier = spec.tier || "std";
        btn.dataset.pos = spec.pos || "mid";
        btn.dataset.vip = spec.vip ? "1" : "0";
        btn.dataset.tags = (spec.tags || []).join("|");
        if (spec.isExitRow) {
            btn.classList.add("is-exit-row");
        }
        if (spec.taken) {
            btn.classList.add("taken");
            btn.disabled = true;
            btn.setAttribute("aria-label", spec.id + " đã đặt");
        } else {
            btn.setAttribute("aria-label", spec.desc + " " + spec.id + " giá " + fmtVnd(spec.price));
        }

        var codeSpan = el("span", null, spec.label || spec.id);
        btn.appendChild(codeSpan);
        if (spec.subLabel) {
            btn.appendChild(el("span", "sm-seat-sub", spec.subLabel));
        }
        return btn;
    }

    function detectFlightModel(meta) {
        var m = String((meta && meta.mauPhuongTien) || "").toUpperCase();
        if (m) {
            return m;
        }
        var pt = String((meta && meta.phuongTien) || "").toLowerCase();
        if (pt.indexOf("a350") >= 0) { return "A350"; }
        if (pt.indexOf("787-10") >= 0) { return "B787-10"; }
        if (pt.indexOf("787") >= 0) { return "B787-9"; }
        if (pt.indexOf("e190") >= 0 || pt.indexOf("embraer") >= 0) { return "E190"; }
        if (pt.indexOf("a321") >= 0) { return "A321"; }
        return "A320";
    }

    function resolveFlight(meta) {
        var model = detectFlightModel(meta);
        var isVj = Number(meta && meta.maHang) === 2;

        if (model === "A350") {
            return {
                model: "A350",
                fullName: "Airbus A350-900 XWB",
                hullType: "is-wide",
                noseType: "a350",
                layoutLabel: "1-2-1 · 2-4-2 · 3-3-3",
                wingRows: [18, 28],
                exits: [1, 10, 18, 30],
                galleyAfter: [8, 14],
                sections: [
                    { key: "biz", from: 1, to: 8, cols: ["A", "|", "D", "G", "|", "K"], tier: "gold", cls: "is-plane-biz-pod", title: "Hạng Thương Gia (1-2-1 Lie-flat)", surcharge: 800000, vip: true },
                    { key: "prem", from: 10, to: 14, cols: ["A", "C", "|", "D", "E", "F", "G", "|", "H", "K"], tier: "prem", cls: "is-plane-prem", title: "Phổ Thông Đặc Biệt (2-4-2)", surcharge: 350000, vip: false },
                    { key: "eco", from: 18, to: 38, cols: ["A", "B", "C", "|", "D", "E", "G", "|", "H", "J", "K"], tier: "std", cls: "is-plane-eco", title: "Hạng Phổ Thông (3-3-3)", surcharge: 0, vip: false }
                ]
            };
        }

        if (model === "B787-10" || model === "B787-9") {
            var is10 = model === "B787-10";
            return {
                model: model,
                fullName: is10 ? "Boeing 787-10 Dreamliner" : "Boeing 787-9 Dreamliner",
                hullType: "is-wide",
                noseType: "b787",
                layoutLabel: "1-2-1 · 3-3-3",
                wingRows: [15, 25],
                exits: [1, 10, 26],
                galleyAfter: [is10 ? 6 : 7],
                sections: [
                    { key: "biz", from: 1, to: is10 ? 6 : 7, cols: ["A", "|", "D", "G", "|", "K"], tier: "gold", cls: "is-plane-biz-pod", title: "Hạng Thương Gia (1-2-1 Suite)", surcharge: 800000, vip: true },
                    { key: "eco", from: 10, to: is10 ? 36 : 35, cols: ["A", "B", "C", "|", "D", "E", "G", "|", "H", "J", "K"], tier: "std", cls: "is-plane-eco", title: "Hạng Phổ Thông (3-3-3)", surcharge: 0, vip: false }
                ]
            };
        }

        if (model === "E190") {
            return {
                model: "E190",
                fullName: "Embraer E190 Regional Jet",
                hullType: "is-regional",
                noseType: "e190",
                layoutLabel: "1-2 · 2-2",
                wingRows: [10, 16],
                exits: [1, 11],
                galleyAfter: [2],
                sections: [
                    { key: "biz", from: 1, to: 2, cols: ["A", "|", "D", "F"], tier: "gold", cls: "is-plane-biz-narrow", title: "Hạng Thương Gia (1-2)", surcharge: 800000, vip: true },
                    { key: "eco", from: 3, to: 25, cols: ["A", "C", "|", "D", "F"], tier: "std", cls: "is-plane-eco", title: "Hạng Phổ Thông (2-2)", surcharge: 0, vip: false }
                ]
            };
        }

        if (model === "A321") {
            return {
                model: "A321",
                fullName: "Airbus A321 Neo",
                hullType: "is-narrow",
                noseType: "airbus",
                layoutLabel: "2-2 · 3-3",
                wingRows: [12, 22],
                exits: [1, 11, 23],
                galleyAfter: [4],
                sections: [
                    { key: "biz", from: 1, to: 4, cols: ["A", "C", "|", "D", "F"], tier: "gold", cls: "is-plane-biz-narrow", title: "Hạng Thương Gia (2-2)", surcharge: 800000, vip: true },
                    { key: "eco", from: 5, to: 34, cols: ["A", "B", "C", "|", "D", "E", "F"], tier: "std", cls: "is-plane-eco", title: "Hạng Phổ Thông (3-3)", surcharge: 0, vip: false },
                    { key: "tail", from: 35, to: 35, cols: ["A", "B", "C", "|", "D", "E"], tier: "std", cls: "is-plane-eco", title: "Hàng cuối (3-2)", surcharge: 0, vip: false }
                ]
            };
        }

        if (isVj) {
            return {
                model: "A320",
                fullName: "Airbus A320 (SkyBoss · Eco 3-3)",
                hullType: "is-narrow",
                noseType: "airbus",
                layoutLabel: "3-3 (180 ghế)",
                wingRows: [11, 18],
                exits: [1, 11, 12],
                galleyAfter: [2],
                sections: [
                    { key: "biz", from: 1, to: 2, cols: ["A", "B", "C", "|", "D", "E", "F"], tier: "gold", cls: "is-plane-biz-narrow", title: "SkyBoss / Hàng đầu (3-3)", surcharge: 800000, vip: true },
                    { key: "eco", from: 3, to: 30, cols: ["A", "B", "C", "|", "D", "E", "F"], tier: "std", cls: "is-plane-eco", title: "Hạng Phổ Thông (3-3)", surcharge: 0, vip: false }
                ]
            };
        }

        return {
            model: "A320",
            fullName: "Airbus A320 Neo (2-2 · 3-3)",
            hullType: "is-narrow",
            noseType: "airbus",
            layoutLabel: "2-2 · 3-3",
            wingRows: [11, 18],
            exits: [1, 11, 12],
            galleyAfter: [2],
            sections: [
                { key: "biz", from: 1, to: 2, cols: ["A", "C", "|", "D", "F"], tier: "gold", cls: "is-plane-biz-narrow", title: "Hạng Thương Gia (2-2)", surcharge: 800000, vip: true },
                { key: "eco", from: 3, to: 30, cols: ["A", "B", "C", "|", "D", "E", "F"], tier: "std", cls: "is-plane-eco", title: "Hạng Phổ Thông (3-3)", surcharge: 0, vip: false }
            ]
        };
    }

    function detectBusModel(meta) {
        var m = String((meta && meta.mauPhuongTien) || "").toUpperCase();
        if (m) {
            return m;
        }
        var txt = (String((meta && meta.phuongTien) || "") + " " + String((meta && meta.loaiChuyen) || "") + " " + String((meta && meta.tenChuyenDi) || "")).toLowerCase();
        if (txt.indexOf("11 chỗ") >= 0 || txt.indexOf("massage") >= 0) { return "LIMO_11"; }
        if (txt.indexOf("tràng an") >= 0 || (txt.indexOf("ghế vip") >= 0 && txt.indexOf("giường") < 0 && txt.indexOf("cabin") < 0)) { return "LIMO_20"; }
        if (txt.indexOf("cabin đôi") >= 0 || (txt.indexOf("cabin") >= 0 && txt.indexOf("24") >= 0) || txt.indexOf("cao tốc") >= 0) { return "CABIN_24"; }
        if (txt.indexOf("cabin") >= 0) { return "CABIN_22"; }
        if (txt.indexOf("34") >= 0 || txt.indexOf("vip") >= 0 || txt.indexOf("limo") >= 0) { return "LIMO_34"; }
        return "SLEEPER_40";
    }

    function resolveBus(meta) {
        var model = detectBusModel(meta);
        if (model === "LIMO_11") {
            return { model: "LIMO_11", fullName: "DCar Solati Limousine 11 Chỗ", layoutLabel: "11 ghế Massage VIP (1 tầng)", decks: 1, isRoyal: true, wide: true };
        }
        if (model === "LIMO_20") {
            return { model: "LIMO_20", fullName: "Limousine VIP Cao Tốc 20 Chỗ", layoutLabel: "2-1 Cao tốc (20 ghế · 1 tầng)", decks: 1, isRoyal: true, wide: false };
        }
        if (model === "CABIN_22") {
            return { model: "CABIN_22", fullName: "Cung Điện Cabin Royal 22 Phòng", layoutLabel: "22 Cabin riêng (2 tầng)", decks: 2, isRoyal: true, perDeck: 11 };
        }
        if (model === "CABIN_24") {
            return { model: "CABIN_24", fullName: "Cabin Đôi Cao Cấp 24 Phòng", layoutLabel: "24 Cabin đôi (2 tầng)", decks: 2, isRoyal: true, perDeck: 12 };
        }
        if (model === "LIMO_34") {
            return { model: "LIMO_34", fullName: "Limousine 34 Giường VIP", layoutLabel: "34 giường 3 dãy (2 tầng)", decks: 2, isRoyal: false, perDeck: 17 };
        }
        return { model: "SLEEPER_40", fullName: "Giường Nằm 40 Chỗ Tiêu Chuẩn", layoutLabel: "40 giường 3 dãy (2 tầng)", decks: 2, isRoyal: false, perDeck: 20 };
    }

    function resolveTrain(meta) {
        var cfg = String((meta && meta.mauPhuongTien) || "").toUpperCase();
        if (!cfg) {
            var sh = String((meta && meta.soHieu) || "").toUpperCase();
            var pt = String((meta && meta.phuongTien) || "").toLowerCase();
            if (sh.indexOf("HP") === 0 || sh.indexOf("SPT") === 0 || pt.indexOf("hoa phượng") >= 0 || pt.indexOf("spt") >= 0) {
                cfg = "HP";
            } else if (sh.indexOf("SP") === 0 || pt.indexOf("sapa") >= 0) {
                cfg = "SAPAVIP";
            } else {
                cfg = "SE";
            }
        }

        if (cfg === "HP") {
            var isSpt = String((meta && meta.soHieu) || "").toUpperCase().indexOf("SPT") === 0;
            return {
                model: "HP",
                fullName: isSpt ? "Đoàn tàu Du Lịch SPT" : "Đoàn tàu Hoa Phượng Đỏ",
                layoutLabel: "Ngồi mềm 64 & VIP 34",
                coaches: [
                    { toa: 1, name: "Toa 1", kindLabel: "Ngồi mềm 64", type: "soft64", count: 64, vip: false, wood: false },
                    { toa: 2, name: "Toa 2", kindLabel: "Ngồi mềm 64", type: "soft64", count: 64, vip: false, wood: false },
                    { toa: 3, name: "Toa 3 VIP", kindLabel: "VIP 2-1 (34G)", type: "vip34", count: 34, vip: true, wood: true }
                ]
            };
        }

        if (cfg === "SAPAVIP") {
            return {
                model: "SAPAVIP",
                fullName: "Tàu Đêm Du Lịch Sapa",
                layoutLabel: "Ngồi mềm · K6 · K4 Ốp gỗ · Cabin 2 VIP",
                coaches: [
                    { toa: 1, name: "Toa 1", kindLabel: "Ngồi mềm 64", type: "soft64", count: 64, vip: false, wood: false },
                    { toa: 2, name: "Toa 2", kindLabel: "Khoang 6 (42G)", type: "k6", count: 42, vip: false, wood: false },
                    { toa: 3, name: "Toa 3", kindLabel: "Khoang 4 Ốp gỗ", type: "k4", count: 28, vip: true, wood: true },
                    { toa: 4, name: "Toa 4", kindLabel: "Khoang 4 Ốp gỗ", type: "k4", count: 28, vip: true, wood: true },
                    { toa: 5, name: "Toa 5 VIP", kindLabel: "Cabin 2 VIP", type: "k2", count: 14, vip: true, wood: true }
                ]
            };
        }

        return {
            model: "SE",
            fullName: "Đoàn tàu Thống Nhất SE",
            layoutLabel: "Ngồi mềm 64 · Khoang 6 · Khoang 4",
            coaches: [
                { toa: 1, name: "Toa 1", kindLabel: "Ngồi mềm 64", type: "soft64", count: 64, vip: false, wood: false },
                { toa: 2, name: "Toa 2", kindLabel: "Ngồi mềm 64", type: "soft64", count: 64, vip: false, wood: false },
                { toa: 3, name: "Toa 3", kindLabel: "Khoang 6 (42G)", type: "k6", count: 42, vip: false, wood: false },
                { toa: 4, name: "Toa 4", kindLabel: "Khoang 6 (42G)", type: "k6", count: 42, vip: false, wood: false },
                { toa: 5, name: "Toa 5 VIP", kindLabel: "Khoang 4 (28G)", type: "k4", count: 28, vip: true, wood: false }
            ]
        };
    }

    window.SeatMapModules.utils = {
        fmtVnd: fmtVnd,
        roundK: roundK,
        el: el,
        buildSeatBtn: buildSeatBtn
    };

    window.SeatMapModules.profiles = {
        resolveFlight: resolveFlight,
        resolveBus: resolveBus,
        resolveTrain: resolveTrain
    };
})();

