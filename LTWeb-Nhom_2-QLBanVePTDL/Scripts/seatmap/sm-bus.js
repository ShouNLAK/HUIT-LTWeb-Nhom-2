(function () {
    var U = window.SeatMapModules.utils;
    var el = U.el;

    function pad2(n) {
        return n < 10 ? "0" + n : String(n);
    }

    function codeOf(prefix, num) {
        return prefix + pad2(num);
    }

    function buildBerthOrSeat(ctx, opts) {
        var taken = ctx.bookedSet.has(opts.id);
        var btn = U.buildSeatBtn({
            id: opts.id,
            label: opts.id,
            subLabel: opts.subLabel || "",
            price: ctx.meta.giaGoc,
            desc: opts.desc,
            tier: opts.tier || "std",
            pos: opts.pos,
            vip: !!opts.vip,
            tags: opts.tags,
            taken: taken,
            extraClass: opts.cls + " sm-enter"
        });
        if (ctx.selected.has(opts.id)) {
            btn.classList.add("selected");
        }
        return btn;
    }

    function buildChassisShell(profile, deckTitle, availText) {
        var box = el("div", "sm-bus-chassis" + (profile.wide ? " is-wide-limo" : "") + (profile.isRoyal ? " is-royal" : ""));
        box.appendChild(el("div", "sm-bus-mirror is-left"));
        box.appendChild(el("div", "sm-bus-mirror is-right"));
        box.appendChild(el("div", "sm-bus-windshield", "Kính chắn gió Panoramic"));

        var badge = el("div", "sm-bus-deck-badge");
        badge.appendChild(el("span", null, deckTitle));
        badge.appendChild(el("span", "is-count", availText));
        box.appendChild(badge);

        var cockpit = el("div", "sm-bus-cockpit");
        cockpit.appendChild(el("span", "sm-driver-pod", "Vô lăng · Tài xế"));
        cockpit.appendChild(el("span", "sm-bus-entry", "Cửa lên xuống"));
        box.appendChild(cockpit);
        return box;
    }

    function renderLimo11(ctx, profile) {
        var avail = 0;
        for (var k = 1; k <= 11; k++) {
            if (!ctx.bookedSet.has(codeOf("A", k))) { avail++; }
        }
        var chassis = buildChassisShell(profile, "Khoang VIP 11 Chỗ DCar Solati", "Còn " + avail + "/11 ghế");
        var grid = el("div", "sm-bus-grid");

        var r0 = el("div", "sm-bus-row is-2col-cabin");
        r0.appendChild(el("div", "sm-service-pod", "Khoang lái"));
        r0.appendChild(el("div", "sm-bus-aisle", ""));
        var frontPair = el("div", "sm-bus-row is-2col-cabin");
        frontPair.style.gridTemplateColumns = "1fr 1fr";
        frontPair.style.gap = "6px";
        frontPair.appendChild(buildBerthOrSeat(ctx, { id: "A01", cls: "is-bus-limo", desc: "Ghế Khoang Lái", subLabel: "Đầu xe", pos: "aisle", vip: true, tier: "gold", tags: ["Cạnh tài xế", "Tầm nhìn trước toàn cảnh"] }));
        frontPair.appendChild(buildBerthOrSeat(ctx, { id: "A02", cls: "is-bus-limo", desc: "Ghế Khoang Lái", subLabel: "Cửa sổ", pos: "window", vip: true, tier: "gold", tags: ["Cửa sổ phải đầu xe", "Cổng sạc USB"] }));
        r0.appendChild(frontPair);
        grid.appendChild(r0);

        var rows = [
            { l: "A03", r: "A04", zone: "Hàng VIP 1" },
            { l: "A05", r: "A06", zone: "Hàng VIP 2" },
            { l: "A07", r: "A08", zone: "Hàng VIP 3" }
        ];
        rows.forEach(function (rw) {
            var tr = el("div", "sm-bus-table-row");
            tr.appendChild(buildBerthOrSeat(ctx, { id: rw.l, cls: "is-bus-limo", desc: "Ghế Massage VIP", subLabel: "Massage", pos: "window", vip: true, tier: "gold", tags: [rw.zone, "Xoay 180° · Massage", "Cửa sổ trái"] }));
            tr.appendChild(el("div", "sm-bus-mini-bar", "Bàn mini"));
            tr.appendChild(buildBerthOrSeat(ctx, { id: rw.r, cls: "is-bus-limo", desc: "Ghế Massage VIP", subLabel: "Massage", pos: "window", vip: true, tier: "gold", tags: [rw.zone, "Xoay 180° · Massage", "Cửa sổ phải"] }));
            grid.appendChild(tr);
        });

        var rRear = el("div", "sm-bus-row is-3bench");
        ["A09", "A10", "A11"].forEach(function (id, i) {
            rRear.appendChild(buildBerthOrSeat(ctx, {
                id: id,
                cls: "is-bus-limo",
                desc: "Ghế Thương Gia Băng Sau",
                subLabel: "Ngả 160°",
                pos: i === 1 ? "mid" : "window",
                vip: true,
                tier: "gold",
                tags: ["Băng sau 3 ghế thương gia", "Cổng sạc USB"]
            }));
        });
        grid.appendChild(rRear);

        chassis.appendChild(grid);
        chassis.appendChild(el("div", "sm-bus-rear", "TV 32\" · Tủ lạnh mini · Khoang hành lý"));
        return [chassis];
    }

    function renderLimo20(ctx, profile) {
        var avail = 0;
        for (var k = 1; k <= 20; k++) {
            if (!ctx.bookedSet.has(codeOf("A", k))) { avail++; }
        }
        var chassis = buildChassisShell(profile, "Khoang Ghế VIP Cao Tốc 20 Chỗ", "Còn " + avail + "/20 ghế");
        var grid = el("div", "sm-bus-grid");

        var rHead = el("div", "sm-bus-row is-2col-cabin");
        rHead.appendChild(el("div", "sm-service-pod", "Bậc cửa lên"));
        rHead.appendChild(el("div", "sm-bus-aisle", ""));
        rHead.appendChild(buildBerthOrSeat(ctx, { id: "A01", cls: "is-bus-limo", desc: "Ghế VIP Đầu Xe", subLabel: "Đầu xe", pos: "window", vip: true, tier: "gold", tags: ["Hàng đầu cạnh lối lên", "Chỗ để chân rộng"] }));
        grid.appendChild(rHead);

        var rowNum = 1;
        for (var n = 2; n <= 14; n += 3) {
            var leftId = codeOf("A", n);
            var midId = codeOf("A", n + 1);
            var rightId = codeOf("A", n + 2);
            var rowEl = el("div", "sm-bus-row is-1-2");
            rowEl.appendChild(buildBerthOrSeat(ctx, { id: leftId, cls: "is-bus-limo", desc: "Ghế Đơn VIP 2-1", subLabel: "Ghế đơn", pos: "window", vip: true, tier: "gold", tags: ["Hàng " + rowNum, "Ghế đơn riêng biệt", "Cửa sổ trái"] }));
            rowEl.appendChild(el("div", "sm-bus-aisle", "▾"));
            rowEl.appendChild(buildBerthOrSeat(ctx, { id: midId, cls: "is-bus-limo", desc: "Ghế VIP 2-1", subLabel: "Lối đi", pos: "aisle", vip: true, tier: "gold", tags: ["Hàng " + rowNum, "Cặp 2 ghế · Sát lối đi"] }));
            rowEl.appendChild(buildBerthOrSeat(ctx, { id: rightId, cls: "is-bus-limo", desc: "Ghế VIP 2-1", subLabel: "Kính", pos: "window", vip: true, tier: "gold", tags: ["Hàng " + rowNum, "Cặp 2 ghế · Cửa sổ phải"] }));
            grid.appendChild(rowEl);
            rowNum++;
        }

        var rearEl = el("div", "sm-bus-row is-4bench");
        ["A17", "A18", "A19", "A20"].forEach(function (id, idx) {
            rearEl.appendChild(buildBerthOrSeat(ctx, {
                id: id,
                cls: "is-bus-bench",
                desc: "Băng Cuối VIP Cao Tốc",
                pos: idx === 0 || idx === 3 ? "window" : "mid",
                vip: true,
                tier: "gold",
                tags: ["Băng ghế sau cùng", "Điều hòa mát sâu"]
            }));
        });
        grid.appendChild(rearEl);

        chassis.appendChild(grid);
        chassis.appendChild(el("div", "sm-bus-rear", "Khoang hành lý lớn · Cổng sạc nhanh"));
        return [chassis];
    }

    function renderCabinDeck(ctx, profile, prefix, deckLabel, count) {
        var avail = 0;
        for (var i = 1; i <= count; i++) {
            if (!ctx.bookedSet.has(codeOf(prefix, i))) { avail++; }
        }
        var chassis = buildChassisShell(profile, deckLabel, "Còn " + avail + "/" + count + " phòng");
        var grid = el("div", "sm-bus-grid");
        var tierCls = "gold";
        var isDouble = profile.model === "CABIN_24";

        for (var n = 1; n <= count; n += 2) {
            if (n === count) {
                var rLast = el("div", "sm-bus-row is-1col-center");
                rLast.appendChild(buildBerthOrSeat(ctx, {
                    id: codeOf(prefix, n),
                    cls: "is-bus-cabin",
                    desc: (isDouble ? "Cabin Đôi Cuối Xe " : "Cabin Royal Cuối Xe ") + (prefix === "A" ? "Tầng Dưới" : "Tầng Trên"),
                    subLabel: "Phòng VIP · TV",
                    pos: "window",
                    vip: true,
                    tier: tierCls,
                    tags: [deckLabel, "Rèm che riêng tư", "TV + Massage + USB"]
                }));
                grid.appendChild(rLast);
            } else {
                var rw = el("div", "sm-bus-row is-2col-cabin");
                rw.appendChild(buildBerthOrSeat(ctx, {
                    id: codeOf(prefix, n),
                    cls: "is-bus-cabin",
                    desc: (isDouble ? "Cabin Đôi " : "Cabin Royal ") + (prefix === "A" ? "Tầng Dưới" : "Tầng Trên"),
                    subLabel: isDouble ? "2 Gối · TV" : "Rèm · TV",
                    pos: "window",
                    vip: true,
                    tier: tierCls,
                    tags: [deckLabel, "Dãy trái · Rèm che + TV riêng"]
                }));
                rw.appendChild(el("div", "sm-bus-aisle", n === 1 ? "▾" : ""));
                rw.appendChild(buildBerthOrSeat(ctx, {
                    id: codeOf(prefix, n + 1),
                    cls: "is-bus-cabin",
                    desc: (isDouble ? "Cabin Đôi " : "Cabin Royal ") + (prefix === "A" ? "Tầng Dưới" : "Tầng Trên"),
                    subLabel: isDouble ? "2 Gối · TV" : "Rèm · TV",
                    pos: "window",
                    vip: true,
                    tier: tierCls,
                    tags: [deckLabel, "Dãy phải · Rèm che + TV riêng"]
                }));
                grid.appendChild(rw);
            }
        }

        chassis.appendChild(grid);
        chassis.appendChild(el("div", "sm-bus-rear", prefix === "A" ? "WC trên xe · Hầm hành lý" : "Giếng trời · Cửa thoát hiểm nóc"));
        return chassis;
    }

    function renderSleeperDeck(ctx, profile, prefix, deckLabel, count) {
        var avail = 0;
        for (var i = 1; i <= count; i++) {
            if (!ctx.bookedSet.has(codeOf(prefix, i))) { avail++; }
        }
        var isLimo = profile.model === "LIMO_34";
        var chassis = buildChassisShell(profile, deckLabel, "Còn " + avail + "/" + count + " giường");
        var grid = el("div", "sm-bus-grid");

        for (var r = 0; r < 5; r++) {
            var base = r * 3 + 1;
            var rw = el("div", "sm-bus-row is-3col");
            var zone = r <= 1 ? "Khu đầu xe êm" : (r <= 3 ? "Khu giữa xe" : "Khu cuối xe");
            [0, 1, 2].forEach(function (cIdx) {
                var id = codeOf(prefix, base + cIdx);
                var pos = cIdx === 1 ? "aisle" : "window";
                var colTxt = cIdx === 0 ? "Dãy trái · Cửa sổ" : (cIdx === 1 ? "Dãy giữa · 2 lối đi" : "Dãy phải · Cửa sổ");
                rw.appendChild(buildBerthOrSeat(ctx, {
                    id: id,
                    cls: "is-bus-berth",
                    desc: (isLimo ? "Giường Limousine " : "Giường Nằm ") + (prefix === "A" ? "Tầng Dưới" : "Tầng Trên"),
                    subLabel: prefix === "A" ? "Tầng 1" : "Tầng 2",
                    pos: pos,
                    vip: isLimo,
                    tier: isLimo ? "prem" : "std",
                    tags: [deckLabel, zone, colTxt]
                }));
                if (cIdx < 2) {
                    rw.appendChild(el("div", "sm-bus-aisle", r === 0 ? "▾" : ""));
                }
            });
            grid.appendChild(rw);
        }

        if (isLimo) {
            var rear2 = el("div", "sm-bus-row is-2col-cabin");
            rear2.appendChild(buildBerthOrSeat(ctx, { id: codeOf(prefix, 16), cls: "is-bus-berth", desc: "Giường Limousine Cuối Xe", subLabel: "Rộng rãi", pos: "window", vip: true, tier: "prem", tags: [deckLabel, "Giường rộng hàng cuối trái"] }));
            rear2.appendChild(el("div", "sm-bus-aisle", ""));
            rear2.appendChild(buildBerthOrSeat(ctx, { id: codeOf(prefix, 17), cls: "is-bus-berth", desc: "Giường Limousine Cuối Xe", subLabel: "Rộng rãi", pos: "window", vip: true, tier: "prem", tags: [deckLabel, "Giường rộng hàng cuối phải"] }));
            grid.appendChild(rear2);
        } else {
            var rear5 = el("div", "sm-bus-row is-5bench");
            for (var b = 16; b <= 20; b++) {
                rear5.appendChild(buildBerthOrSeat(ctx, {
                    id: codeOf(prefix, b),
                    cls: "is-bus-bench",
                    desc: "Băng 5 Cuối Xe " + (prefix === "A" ? "Tầng Dưới" : "Tầng Trên"),
                    pos: (b === 16 || b === 20) ? "window" : "mid",
                    vip: false,
                    tier: "std",
                    tags: [deckLabel, "Băng 5 giường cuối xe"]
                }));
            }
            grid.appendChild(rear5);
        }

        chassis.appendChild(grid);
        chassis.appendChild(el("div", "sm-bus-rear", isLimo ? "WC khép kín · Rèm che từng giường" : "Cửa thoát hiểm · Khoang hành lý"));
        return chassis;
    }

    function renderBus(ctx) {
        var profile = window.SeatMapModules.profiles.resolveBus(ctx.meta);
        var stage = ctx.stage;
        stage.innerHTML = "";

        var scene = el("div", "sm-bus-scene");
        var decksRow = el("div", "sm-bus-decks");
        var mode = ctx.deckMode || "both";
        var cards = [];

        if (profile.model === "LIMO_11") {
            cards = renderLimo11(ctx, profile);
        } else if (profile.model === "LIMO_20") {
            cards = renderLimo20(ctx, profile);
        } else if (profile.model === "CABIN_22" || profile.model === "CABIN_24") {
            if (mode === "both" || mode === "lower") {
                cards.push(renderCabinDeck(ctx, profile, "A", "Tầng 1 (Dưới · Ký hiệu A)", profile.perDeck));
            }
            if (mode === "both" || mode === "upper") {
                cards.push(renderCabinDeck(ctx, profile, "B", "Tầng 2 (Trên · Ký hiệu B)", profile.perDeck));
            }
        } else {
            if (mode === "both" || mode === "lower") {
                cards.push(renderSleeperDeck(ctx, profile, "A", "Tầng 1 (Tầng Dưới · A)", profile.perDeck));
            }
            if (mode === "both" || mode === "upper") {
                cards.push(renderSleeperDeck(ctx, profile, "B", "Tầng 2 (Tầng Trên · B)", profile.perDeck));
            }
        }

        cards.forEach(function (c) {
            decksRow.appendChild(c);
        });
        scene.appendChild(decksRow);
        stage.appendChild(scene);

        var legendItems = [
            { cls: "free", txt: "Còn trống" },
            { cls: "active", txt: "Đang chọn" },
            { cls: "taken", txt: "Đã đặt" }
        ];
        if (profile.isRoyal) {
            legendItems.push({ cls: "gold", txt: profile.model.indexOf("CABIN") === 0 ? "Cabin VIP / Royal" : "Ghế VIP Limousine" });
        } else if (profile.model === "LIMO_34") {
            legendItems.push({ cls: "prem", txt: "Giường Limo rèm riêng" });
        }

        var tabDefs = profile.decks === 2
            ? [
                { key: "both", label: "Xem cả 2 tầng" },
                { key: "lower", label: "Chỉ Tầng 1 (A)" },
                { key: "upper", label: "Chỉ Tầng 2 (B)" }
            ]
            : [];

        return {
            profile: profile,
            legendItems: legendItems,
            showTabs: tabDefs.length > 0,
            busTabDefs: tabDefs
        };
    }

    window.SeatMapModules.bus = {
        render: renderBus
    };
})();

