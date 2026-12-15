(function () {
    var U = window.SeatMapModules.utils;
    var el = U.el;

    function coachPrefix(toa) {
        return "T" + toa + "-";
    }

    function countAvailableCoach(ctx, coach) {
        var booked = 0;
        var prefix = coachPrefix(coach.toa);
        var isSoft = coach.type === "soft" || coach.type === "hp_vip";
        var maxNum = coach.count || 64;
        var maxKhoang = coach.khoangCount || 7;
        var bedsPerKhoang = coach.type === "k6" ? 6 : (coach.type === "k4" ? 4 : (coach.type === "vip2" ? 2 : 6));
        ctx.bookedSet.forEach(function (raw) {
            var code = String(raw || "").trim().toUpperCase();
            if (code.indexOf(prefix) !== 0) {
                return;
            }
            var rest = code.substring(prefix.length);
            if (isSoft) {
                var n = parseInt(rest, 10);
                if (/^\d+$/.test(rest) && n >= 1 && n <= maxNum) {
                    booked++;
                }
            } else {
                var m = /^K(\d+)-G(\d+)$/.exec(rest);
                if (m) {
                    var k = parseInt(m[1], 10);
                    var g = parseInt(m[2], 10);
                    if (k >= 1 && k <= maxKhoang && g >= 1 && g <= bedsPerKhoang) {
                        booked++;
                    }
                }
            }
        });
        return Math.max(0, coach.count - booked);
    }

    function renderSoft64(ctx, coach) {
        var wrap = el("div", "sm-train-soft-wrap");
        for (var col = 1; col <= 16; col++) {
            var base = (col - 1) * 4;
            var isFacingRight = col <= 8;
            var colBox = el("div", "sm-train-col");

            var pairTop = el("div", "sm-train-pair");
            var pairBot = el("div", "sm-train-pair");

            [base + 1, base + 2].forEach(function (num, idx) {
                var id = coachPrefix(coach.toa) + num;
                var taken = ctx.bookedSet.has(id);
                var btn = U.buildSeatBtn({
                    id: id,
                    label: String(num),
                    price: ctx.meta.giaGoc,
                    desc: coach.name + " · Ngồi mềm điều hòa",
                    tier: "std",
                    pos: idx === 0 ? "window" : "aisle",
                    vip: false,
                    tags: [coach.name, idx === 0 ? "Cửa sổ" : "Lối đi", isFacingRight ? "Hướng về đầu tàu" : "Ngược chiều (Bàn giữa)"],
                    taken: taken,
                    extraClass: "is-train-soft " + (isFacingRight ? "is-facing-right" : "is-facing-left") + " sm-enter"
                });
                if (ctx.selected.has(id)) { btn.classList.add("selected"); }
                pairTop.appendChild(btn);
            });

            [base + 3, base + 4].forEach(function (num, idx) {
                var id = coachPrefix(coach.toa) + num;
                var taken = ctx.bookedSet.has(id);
                var btn = U.buildSeatBtn({
                    id: id,
                    label: String(num),
                    price: ctx.meta.giaGoc,
                    desc: coach.name + " · Ngồi mềm điều hòa",
                    tier: "std",
                    pos: idx === 1 ? "window" : "aisle",
                    vip: false,
                    tags: [coach.name, idx === 1 ? "Cửa sổ" : "Lối đi", isFacingRight ? "Hướng về đầu tàu" : "Ngược chiều (Bàn giữa)"],
                    taken: taken,
                    extraClass: "is-train-soft " + (isFacingRight ? "is-facing-right" : "is-facing-left") + " sm-enter"
                });
                if (ctx.selected.has(id)) { btn.classList.add("selected"); }
                pairBot.appendChild(btn);
            });

            colBox.appendChild(pairTop);
            colBox.appendChild(el("div", "sm-train-aisle-h", col === 1 || col === 16 ? "LỐI" : ""));
            colBox.appendChild(pairBot);
            wrap.appendChild(colBox);

            if (col === 8) {
                wrap.appendChild(el("div", "sm-train-table-bar", "BÀN ĂN GIỮA TOA"));
            }
        }
        return wrap;
    }

    function renderVip34(ctx, coach) {
        var wrap = el("div", "sm-train-soft-wrap");
        var price = U.roundK(ctx.meta.giaGoc * 1.35);

        for (var col = 1; col <= 11; col++) {
            var base = (col - 1) * 3;
            var colBox = el("div", "sm-train-col");
            var pairTop = el("div", "sm-train-pair");
            [base + 1, base + 2].forEach(function (num, idx) {
                var id = coachPrefix(coach.toa) + num;
                var taken = ctx.bookedSet.has(id);
                var btn = U.buildSeatBtn({
                    id: id,
                    label: String(num),
                    subLabel: "VIP",
                    price: price,
                    desc: coach.name + " · Toa VIP 2-1 Hoa Phượng",
                    tier: "gold",
                    pos: idx === 0 ? "window" : "aisle",
                    vip: true,
                    tags: ["Toa VIP 34 (+35%)", "Dãy đôi 2 ghế", idx === 0 ? "Cửa sổ" : "Lối đi"],
                    taken: taken,
                    extraClass: "is-train-vip sm-enter"
                });
                if (ctx.selected.has(id)) { btn.classList.add("selected"); }
                pairTop.appendChild(btn);
            });

            var soloNum = base + 3;
            var soloId = coachPrefix(coach.toa) + soloNum;
            var soloBtn = U.buildSeatBtn({
                id: soloId,
                label: String(soloNum),
                subLabel: "Đơn",
                price: price,
                desc: coach.name + " · Toa VIP 2-1 Hoa Phượng",
                tier: "gold",
                pos: "window",
                vip: true,
                tags: ["Toa VIP 34 (+35%)", "Ghế đơn riêng tư", "Cửa sổ toàn cảnh"],
                taken: ctx.bookedSet.has(soloId),
                extraClass: "is-train-vip sm-enter"
            });
            if (ctx.selected.has(soloId)) { soloBtn.classList.add("selected"); }

            colBox.appendChild(pairTop);
            colBox.appendChild(el("div", "sm-train-aisle-h", col === 1 ? "BAR" : ""));
            colBox.appendChild(soloBtn);
            wrap.appendChild(colBox);
        }

        var lastCol = el("div", "sm-train-col");
        lastCol.appendChild(el("div", "sm-service-pod", "Quầy Bar"));
        lastCol.appendChild(el("div", "sm-train-aisle-h", ""));
        var seat34Id = coachPrefix(coach.toa) + "34";
        var s34 = U.buildSeatBtn({
            id: seat34Id,
            label: "34",
            subLabel: "VIP",
            price: price,
            desc: coach.name + " · Toa VIP 2-1 Hoa Phượng",
            tier: "gold",
            pos: "window",
            vip: true,
            tags: ["Toa VIP 34 (+35%)", "Ghế đơn cạnh Quầy Bar"],
            taken: ctx.bookedSet.has(seat34Id),
            extraClass: "is-train-vip sm-enter"
        });
        if (ctx.selected.has(seat34Id)) { s34.classList.add("selected"); }
        lastCol.appendChild(s34);
        wrap.appendChild(lastCol);
        return wrap;
    }

    function renderSleepers(ctx, coach) {
        var grid = el("div", "sm-train-berth-grid");
        var bunksCount = coach.type === "k2" ? 2 : (coach.type === "k4" ? 4 : 6);

        for (var k = 1; k <= 7; k++) {
            var card = el("div", "sm-khoang" + (coach.wood ? " is-wood" : ""));
            var head = el("div", "sm-khoang-head");
            head.appendChild(el("span", null, "Khoang " + k));
            head.appendChild(el("span", "sm-khoang-win", coach.type === "k2" ? "Cabin Đôi" : "Cửa sổ"));
            card.appendChild(head);

            var bunks = el("div", "sm-khoang-bunks");
            var colLeft = el("div", "sm-khoang-col");
            var colRight = el("div", "sm-khoang-col");

            var pairs = [];
            if (bunksCount === 6) {
                pairs = [[5, 6], [3, 4], [1, 2]];
            } else if (bunksCount === 4) {
                pairs = [[3, 4], [1, 2]];
            } else {
                pairs = [[1, 2]];
            }

            pairs.forEach(function (pair) {
                pair.forEach(function (g, sideIdx) {
                    var tang = Math.floor((g + 1) / 2);
                    var mult = 1;
                    var desc = "";
                    var tier = "std";
                    var vip = false;

                    if (coach.type === "k2") {
                        mult = 2.1;
                        desc = "Cabin 2 Giường VIP Sapa";
                        tier = "gold";
                        vip = true;
                    } else if (coach.type === "k4") {
                        mult = tang === 1 ? 1.65 : 1.5;
                        desc = (coach.wood ? "Khoang 4 Ốp gỗ " : "Khoang 4 ") + "Tầng " + tang;
                        tier = "gold";
                        vip = true;
                    } else {
                        mult = tang === 1 ? 1.4 : (tang === 2 ? 1.3 : 1.25);
                        desc = "Khoang 6 Tầng " + tang;
                        tier = tang === 1 ? "prem" : "std";
                        vip = false;
                    }

                    var id = coachPrefix(coach.toa) + "K" + k + "-G" + g;
                    var price = U.roundK(ctx.meta.giaGoc * mult);
                    var taken = ctx.bookedSet.has(id);
                    var btn = U.buildSeatBtn({
                        id: id,
                        label: "G" + g + " · T" + tang,
                        subLabel: "+" + Math.round((mult - 1) * 100) + "%",
                        price: price,
                        desc: desc,
                        tier: tier,
                        pos: sideIdx === 0 ? "window" : "aisle",
                        vip: vip,
                        tags: ["Khoang số " + k, "Tầng " + tang + (tang === 1 ? " (Dưới rộng)" : (tang === 2 ? " (Giữa)" : " (Trên cao)")), sideIdx === 0 ? "Dãy trái" : "Dãy phải"],
                        taken: taken,
                        extraClass: "is-train-berth sm-enter"
                    });
                    if (ctx.selected.has(id)) { btn.classList.add("selected"); }
                    if (sideIdx === 0) {
                        colLeft.appendChild(btn);
                    } else {
                        colRight.appendChild(btn);
                    }
                });
            });

            bunks.appendChild(colLeft);
            bunks.appendChild(el("div", "sm-khoang-ladder", coach.type === "k2" ? "BÀN" : "THANG"));
            bunks.appendChild(colRight);
            card.appendChild(bunks);
            grid.appendChild(card);
        }

        return grid;
    }

    function renderTrain(ctx) {
        var profile = window.SeatMapModules.profiles.resolveTrain(ctx.meta);
        var activeToa = ctx.activeToa || 1;
        var coach = profile.coaches.find(function (c) { return c.toa === activeToa; }) || profile.coaches[0];
        ctx.activeToa = coach.toa;

        var stage = ctx.stage;
        stage.innerHTML = "";

        var shell = el("div", "sm-train-shell" + (coach.wood ? " is-wood" : ""));
        var headbar = el("div", "sm-train-headbar");
        headbar.appendChild(el("div", "sm-train-head-title", coach.name + " · " + coach.kindLabel));
        headbar.appendChild(el("div", "sm-train-endcap", "Cửa lên · Bồn rửa & WC 2 đầu toa"));
        shell.appendChild(headbar);

        if (coach.type === "soft64") {
            shell.appendChild(renderSoft64(ctx, coach));
        } else if (coach.type === "vip34") {
            shell.appendChild(renderVip34(ctx, coach));
        } else {
            shell.appendChild(renderSleepers(ctx, coach));
            shell.appendChild(el("div", "sm-corridor-bar", "Hành lang dọc tàu · Cửa sổ kính rộng toàn toa"));
        }

        stage.appendChild(shell);

        var legendItems = [
            { cls: "free", txt: "Còn trống" },
            { cls: "active", txt: "Đang chọn" },
            { cls: "taken", txt: "Đã đặt" }
        ];
        if (profile.model === "HP") {
            legendItems.push({ cls: "gold", txt: "Toa VIP 2-1 (+35%)" });
        } else {
            legendItems.push({ cls: "prem", txt: "Khoang 6 (+25% đến +40%)" });
            legendItems.push({ cls: "gold", txt: profile.model === "SAPAVIP" ? "Ốp gỗ K4 / Cabin VIP (+50%..+110%)" : "Khoang 4 VIP (+50%..+65%)" });
        }

        var coachTabs = profile.coaches.map(function (c) {
            return {
                toa: c.toa,
                name: c.name,
                sub: c.kindLabel + " · " + countAvailableCoach(ctx, c) + "/" + c.count,
                vip: c.vip
            };
        });

        return {
            profile: profile,
            legendItems: legendItems,
            showTabs: true,
            trainCoaches: coachTabs
        };
    }

    window.SeatMapModules.train = {
        render: renderTrain
    };
})();

