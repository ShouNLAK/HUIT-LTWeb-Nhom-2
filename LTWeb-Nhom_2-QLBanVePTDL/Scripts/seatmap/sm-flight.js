(function () {
    var U = window.SeatMapModules.utils;
    var el = U.el;

    function buildNoseSvg(noseType) {
        var accent = noseType === "b787" ? "#38bdf8" : (noseType === "a350" ? "#0f172a" : "#1e293b");
        var glassStroke = noseType === "a350" ? "#f59e0b" : "#38bdf8";
        var modelLabel = noseType === "a350" ? "A350 XWB COCKPIT" : (noseType === "b787" ? "B787 DREAMLINER" : (noseType === "e190" ? "E190 COCKPIT" : "FLIGHT DECK"));
        return '<svg viewBox="0 0 360 116" fill="none">'
            + '<path d="M180 6 C112 6 38 56 6 116 L354 116 C322 56 248 6 180 6 Z" fill="#132138" stroke="#475569" stroke-width="3"/>'
            + '<path d="M180 18 C134 18 82 44 62 72 L298 72 C278 44 226 18 180 18 Z" fill="' + accent + '" stroke="' + glassStroke + '" stroke-width="1.6" stroke-opacity="0.65"/>'
            + '<path d="M84 62 L172 34 L172 60 Z" fill="#38bdf8" fill-opacity="0.28" stroke="#7dd3fc" stroke-width="1.2"/>'
            + '<path d="M276 62 L188 34 L188 60 Z" fill="#38bdf8" fill-opacity="0.28" stroke="#7dd3fc" stroke-width="1.2"/>'
            + '<line x1="180" y1="30" x2="180" y2="62" stroke="#94a3b8" stroke-width="1.5"/>'
            + '<text x="180" y="96" text-anchor="middle" fill="#7dd3fc" font-size="11" font-weight="800" letter-spacing="2">' + modelLabel + '</text>'
            + '</svg>';
    }

    function buildWingSvg(isWide, side) {
        var navColor = side === "right" ? "#22c55e" : "#ef4444";
        var wingGradId = "smWingGrad_" + side;
        var engGradId = "smEngGrad_" + side;
        var plumeGradId = "smPlumeGrad_" + side;
        var engX = isWide ? 105 : 110;
        var engW = isWide ? 46 : 38;
        var engY = isWide ? 28 : 34;
        var engH = isWide ? 72 : 64;
        var engCx = engX + engW / 2;
        var chevronPath = isWide
            ? '<path d="M' + (engX + 5) + ' ' + (engY + engH) + ' L' + (engX + 11) + ' ' + (engY + engH + 9) + ' L' + (engX + 17) + ' ' + (engY + engH + 1) + ' L' + engCx + ' ' + (engY + engH + 10) + ' L' + (engX + engW - 17) + ' ' + (engY + engH + 1) + ' L' + (engX + engW - 11) + ' ' + (engY + engH + 9) + ' L' + (engX + engW - 5) + ' ' + (engY + engH) + ' Z" fill="#1e293b" stroke="#64748b" stroke-width="1"/>'
            : '<path d="M' + (engX + 7) + ' ' + (engY + engH) + ' L' + (engX + 11) + ' ' + (engY + engH + 10) + ' L' + (engX + engW - 11) + ' ' + (engY + engH + 10) + ' L' + (engX + engW - 7) + ' ' + (engY + engH) + ' Z" fill="#1e293b" stroke="#64748b" stroke-width="1.1"/>';

        return '<svg viewBox="0 0 210 340" fill="none">'
            + '<defs>'
            + '<linearGradient id="' + wingGradId + '" x1="0%" y1="0%" x2="100%" y2="100%">'
            + '<stop offset="0%" stop-color="#334155"/>'
            + '<stop offset="45%" stop-color="#1e293b"/>'
            + '<stop offset="100%" stop-color="#0f172a"/>'
            + '</linearGradient>'
            + '<linearGradient id="' + engGradId + '" x1="0%" y1="0%" x2="100%" y2="0%">'
            + '<stop offset="0%" stop-color="#1e293b"/>'
            + '<stop offset="32%" stop-color="#475569"/>'
            + '<stop offset="50%" stop-color="#64748b"/>'
            + '<stop offset="68%" stop-color="#334155"/>'
            + '<stop offset="100%" stop-color="#0f172a"/>'
            + '</linearGradient>'
            + '<linearGradient id="' + plumeGradId + '" x1="0%" y1="0%" x2="0%" y2="100%">'
            + '<stop offset="0%" stop-color="#38bdf8" stop-opacity="0.28"/>'
            + '<stop offset="100%" stop-color="#38bdf8" stop-opacity="0"/>'
            + '</linearGradient>'
            + '</defs>'
            + '<ellipse cx="' + engCx + '" cy="' + (engY + engH + 34) + '" rx="' + (engW * 0.28) + '" ry="24" fill="url(#' + plumeGradId + ')"/>'
            + '<path d="M62 194 L68 194 L71 218 C67 224 63 224 59 218 Z" fill="#1e293b" stroke="#475569" stroke-width="1.2"/>'
            + '<path d="M104 191 L111 191 L114 218 C110 225 105 225 101 218 Z" fill="#1e293b" stroke="#475569" stroke-width="1.2"/>'
            + '<path d="M153 196 L161 196 L164 226 C159 234 155 234 150 226 Z" fill="#1e293b" stroke="#475569" stroke-width="1.2"/>'
            + '<path d="M208 8 C197 16 193 30 193 48 L193 224 C193 236 199 246 208 252 Z" fill="#152238" stroke="#475569" stroke-width="1.3"/>'
            + '<path d="M206 22 L18 174 L7 198 L11 218 L28 206 L132 198 L206 222 Z" fill="url(#' + wingGradId + ')" stroke="#64748b" stroke-width="1.8" stroke-linejoin="round"/>'
            + '<path d="M204 24 L20 175 L25 184 L204 38 Z" fill="#94a3b8" fill-opacity="0.16" stroke="#64748b" stroke-width="0.9"/>'
            + '<path d="M180 44 L184 52 M154 65 L158 73 M102 108 L106 116 M74 131 L78 139 M46 154 L50 162" stroke="#64748b" stroke-width="1" opacity="0.6"/>'
            + '<path d="M202 82 L64 178 M202 142 L34 190" stroke="#475569" stroke-width="1" stroke-dasharray="4 3" opacity="0.55"/>'
            + '<path d="M202 192 L134 180 L134 196 L202 218 Z" fill="#0f172a" fill-opacity="0.52" stroke="#475569" stroke-width="1.1"/>'
            + '<path d="M130 180 L52 187 L52 201 L130 196 Z" fill="#0f172a" fill-opacity="0.52" stroke="#475569" stroke-width="1.1"/>'
            + '<path d="M48 188 L19 191 L16 206 L48 201 Z" fill="#1e293b" fill-opacity="0.72" stroke="#64748b" stroke-width="1"/>'
            + '<path d="M188 180 L170 177 L170 185 L188 188 Z M166 177 L148 174 L148 182 L166 185 Z M124 172 L106 173 L106 181 L124 180 Z M102 174 L84 175 L84 183 L102 182 Z M80 176 L62 177 L62 185 L80 184 Z" fill="#334155" fill-opacity="0.55" stroke="#475569" stroke-width="0.8"/>'
            + '<path d="M18 174 L7 198 L11 218 L24 205 L26 184 Z" fill="#0ea5e9" fill-opacity="0.28" stroke="#38bdf8" stroke-width="1.3"/>'
            + '<circle cx="9" cy="201" r="4.5" fill="' + navColor + '" fill-opacity="0.28"/>'
            + '<circle cx="9" cy="201" r="2.2" fill="' + navColor + '"/>'
            + '<path d="M' + (engCx - 7) + ' ' + (engY + engH - 12) + ' L' + (engCx + 7) + ' ' + (engY + engH - 12) + ' L' + (engCx + 10) + ' ' + (engY + 98) + ' L' + (engCx - 10) + ' ' + (engY + 98) + ' Z" fill="#334155" stroke="#64748b" stroke-width="1.2"/>'
            + chevronPath
            + '<path d="M' + (engCx - 6) + ' ' + (engY + engH + 9) + ' L' + (engCx + 6) + ' ' + (engY + engH + 9) + ' L' + (engCx + 3) + ' ' + (engY + engH + 20) + ' L' + (engCx - 3) + ' ' + (engY + engH + 20) + ' Z" fill="#0f172a" stroke="#475569" stroke-width="1"/>'
            + '<rect x="' + engX + '" y="' + engY + '" width="' + engW + '" height="' + engH + '" rx="' + (engW * 0.42) + '" fill="url(#' + engGradId + ')" stroke="#94a3b8" stroke-width="1.5"/>'
            + '<path d="M' + (engX + 2) + ' ' + (engY + 26) + ' L' + (engX + engW - 2) + ' ' + (engY + 26) + ' M' + (engX + 3) + ' ' + (engY + engH - 16) + ' L' + (engX + engW - 3) + ' ' + (engY + engH - 16) + '" stroke="#1e293b" stroke-width="1.1"/>'
            + '<ellipse cx="' + engCx + '" cy="' + (engY + 7) + '" rx="' + (engW * 0.44) + '" ry="7" fill="#020617" stroke="#cbd5e1" stroke-width="1.8"/>'
            + '<ellipse cx="' + engCx + '" cy="' + (engY + 6) + '" rx="' + (engW * 0.14) + '" ry="3.2" fill="#94a3b8"/>'
            + '</svg>';
    }

    function buildTailSvg() {
        return '<svg viewBox="0 0 600 185" fill="none">'
            + '<defs>'
            + '<linearGradient id="smTailBodyGrad" x1="0%" y1="0%" x2="100%" y2="0%">'
            + '<stop offset="0%" stop-color="#1e293b"/>'
            + '<stop offset="22%" stop-color="#0f172a"/>'
            + '<stop offset="50%" stop-color="#16233a"/>'
            + '<stop offset="78%" stop-color="#0f172a"/>'
            + '<stop offset="100%" stop-color="#1e293b"/>'
            + '</linearGradient>'
            + '<linearGradient id="smStabGrad" x1="0%" y1="0%" x2="0%" y2="100%">'
            + '<stop offset="0%" stop-color="#334155"/>'
            + '<stop offset="100%" stop-color="#0f172a"/>'
            + '</linearGradient>'
            + '</defs>'
            + '<path d="M168 38 L14 118 L10 146 L124 134 L218 114 Z" fill="url(#smStabGrad)" stroke="#64748b" stroke-width="1.8" stroke-linejoin="round"/>'
            + '<path d="M166 40 L15 118 L21 125 L170 52 Z" fill="#94a3b8" fill-opacity="0.18"/>'
            + '<path d="M212 102 L14 134 L11 145 L124 133 L216 112 Z" fill="#0f172a" fill-opacity="0.58" stroke="#475569" stroke-width="1.1"/>'
            + '<path d="M432 38 L586 118 L590 146 L476 134 L382 114 Z" fill="url(#smStabGrad)" stroke="#64748b" stroke-width="1.8" stroke-linejoin="round"/>'
            + '<path d="M434 40 L585 118 L579 125 L430 52 Z" fill="#94a3b8" fill-opacity="0.18"/>'
            + '<path d="M388 102 L586 134 L589 145 L476 133 L384 112 Z" fill="#0f172a" fill-opacity="0.58" stroke="#475569" stroke-width="1.1"/>'
            + '<path d="M100 0 L500 0 C492 52 442 114 316 156 L284 156 C158 114 108 52 100 0 Z" fill="url(#smTailBodyGrad)" stroke="#475569" stroke-width="3"/>'
            + '<path d="M132 34 Q300 62 468 34" stroke="#334155" stroke-width="1.4" stroke-dasharray="5 4"/>'
            + '<path d="M285 154 L315 154 L308 174 L292 174 Z" fill="#334155" stroke="#94a3b8" stroke-width="1.3"/>'
            + '<ellipse cx="300" cy="174" rx="7" ry="2.6" fill="#020617" stroke="#64748b" stroke-width="1"/>'
            + '<path d="M300 26 C309 38 312 64 311 102 L307 166 L300 182 L293 166 L289 102 C288 64 291 38 300 26 Z" fill="#1e293b" stroke="#64748b" stroke-width="1.5"/>'
            + '<path d="M300 32 C304 42 306 66 305 102 L302 162 L300 176 L298 162 L295 102 C294 66 296 42 300 32 Z" fill="#0284c7" fill-opacity="0.45"/>'
            + '<line x1="291" y1="138" x2="309" y2="138" stroke="#94a3b8" stroke-width="1.1"/>'
            + '<circle cx="300" cy="92" r="4.2" fill="#ef4444" fill-opacity="0.32"/>'
            + '<circle cx="300" cy="92" r="2" fill="#ef4444"/>'
            + '<text x="300" y="21" text-anchor="middle" fill="#64748b" font-size="10.5" font-weight="800" letter-spacing="1.8">REAR GALLEY · LAVATORY</text>'
            + '</svg>';
    }

    function renderLegend(profile) {
        var items = [
            { cls: "free", txt: "Còn trống" },
            { cls: "active", txt: "Đang chọn" },
            { cls: "taken", txt: "Đã đặt" },
            { cls: "gold", txt: profile.sections[0].title.indexOf("SkyBoss") >= 0 ? "SkyBoss (+800k)" : "Thương gia (+800k)" }
        ];
        if (profile.model === "A350") {
            items.push({ cls: "prem", txt: "PT Đặc biệt (+350k)" });
        }
        items.push({ cls: "exit", txt: "Hàng thoát hiểm" });
        return items;
    }

    function resolveSeatPos(cols, idx) {
        var isLeftEdge = idx === 0;
        var isRightEdge = idx === cols.length - 1;
        var touchesAisle = (idx > 0 && cols[idx - 1] === "|") || (idx < cols.length - 1 && cols[idx + 1] === "|");
        if (isLeftEdge || isRightEdge) {
            return { pos: "window", label: isLeftEdge ? "Cửa sổ trái" : "Cửa sổ phải" };
        }
        if (touchesAisle) {
            return { pos: "aisle", label: "Ghế lối đi" };
        }
        return { pos: "mid", label: "Ghế giữa" };
    }

    function renderFlight(ctx) {
        var profile = window.SeatMapModules.profiles.resolveFlight(ctx.meta);
        var stage = ctx.stage;
        stage.innerHTML = "";

        var scene = el("div", "sm-plane-scene");
        var jumpBar = el("div", "sm-plane-jump");
        profile.sections.forEach(function (sec) {
            if (sec.key === "tail") {
                return;
            }
            var jb = el("button", "sm-jump-btn", sec.title);
            jb.type = "button";
            jb.addEventListener("click", function () {
                var target = scene.querySelector('[data-cabin-sec="' + sec.key + '"]');
                if (target) {
                    target.scrollIntoView({ behavior: "smooth", block: "center" });
                }
            });
            jumpBar.appendChild(jb);
        });
        scene.appendChild(jumpBar);

        var hull = el("div", "sm-plane-hull " + profile.hullType);
        var nose = el("div", "sm-plane-nose");
        nose.innerHTML = buildNoseSvg(profile.noseType);
        hull.appendChild(nose);

        var cabinWrap = el("div", "sm-plane-cabin-wrap");
        var isWide = profile.hullType === "is-wide";
        var wingL = el("div", "sm-plane-wing is-left");
        wingL.innerHTML = buildWingSvg(isWide, "left");
        var wingR = el("div", "sm-plane-wing is-right");
        wingR.innerHTML = buildWingSvg(isWide, "right");
        cabinWrap.appendChild(wingL);
        cabinWrap.appendChild(wingR);

        var bowDoors = el("div", "sm-plane-door-row");
        bowDoors.appendChild(el("span", "sm-door-tag", "Cửa 1L"));
        bowDoors.appendChild(el("span", "sm-door-tag", "Cửa 1R"));
        cabinWrap.appendChild(bowDoors);

        var bowService = el("div", "sm-facade-bay");
        bowService.appendChild(el("div", "sm-service-pod", "Bếp Galley"));
        bowService.appendChild(el("div", "sm-service-pod", "WC"));
        bowService.appendChild(el("div", "sm-service-pod", "Tiếp viên"));
        cabinWrap.appendChild(bowService);

        var seatAnimIdx = 0;

        profile.sections.forEach(function (sec) {
            if (sec.key !== "tail") {
                var div = el("div", "sm-class-divider");
                div.dataset.cabinSec = sec.key;
                var badgeCls = "sm-class-badge" + (sec.tier === "gold" ? " is-gold" : (sec.tier === "prem" ? " is-prem" : ""));
                div.appendChild(el("span", badgeCls, sec.title));
                cabinWrap.appendChild(div);

                var colHead = el("div", "sm-plane-col-head");
                var leftPad = el("span", "sm-row-num");
                colHead.appendChild(leftPad);
                sec.cols.forEach(function (c) {
                    if (c === "|") {
                        colHead.appendChild(el("span", "sm-aisle-gap" + (sec.cls.indexOf("pod") >= 0 ? " is-biz" : ""), ""));
                    } else {
                        colHead.appendChild(el("span", "sm-col-lbl" + (sec.cls.indexOf("pod") >= 0 ? " is-biz-pod" : ""), c));
                    }
                });
                cabinWrap.appendChild(colHead);
            }

            for (var r = sec.from; r <= sec.to; r++) {
                var isExit = profile.exits.indexOf(r) >= 0;
                var isWing = r >= profile.wingRows[0] && r <= profile.wingRows[1];

                if (isExit && r > 1) {
                    var exitBar = el("div", "sm-plane-door-row");
                    exitBar.appendChild(el("span", "sm-door-tag is-exit", "EXIT L"));
                    exitBar.appendChild(el("span", "sm-door-tag is-exit", "EXIT R"));
                    cabinWrap.appendChild(exitBar);
                }

                var rowEl = el("div", "sm-plane-row" + (isWing ? " is-wing-zone" : ""));
                rowEl.appendChild(el("span", "sm-row-num" + (isExit ? " is-exit" : ""), String(r)));

                sec.cols.forEach(function (c, cIdx) {
                    if (c === "|") {
                        rowEl.appendChild(el("span", "sm-aisle-gap" + (sec.cls.indexOf("pod") >= 0 ? " is-biz" : ""), r % 4 === 0 ? "▾" : ""));
                        return;
                    }
                    var code = String(r) + c;
                    var taken = ctx.bookedSet.has(code);
                    var posInfo = resolveSeatPos(sec.cols, cIdx);
                    var price = ctx.meta.giaGoc + sec.surcharge;
                    var tags = [posInfo.label];
                    if (sec.tier === "gold") {
                        tags.push(sec.cls.indexOf("pod") >= 0 ? "Ghế Lie-flat 180°" : "Ghế rộng Thương gia");
                    } else if (sec.tier === "prem") {
                        tags.push("Tựa chân +350k");
                    } else {
                        tags.push(isWing ? "Gần cánh máy bay" : "Khoang tiêu chuẩn");
                    }
                    if (isExit) {
                        tags.push("Lối thoát hiểm · Duỗi chân rộng");
                    }

                    var btn = U.buildSeatBtn({
                        id: code,
                        label: code,
                        subLabel: sec.tier === "gold" ? "VIP" : (sec.tier === "prem" ? "PE" : ""),
                        price: price,
                        desc: sec.title.split("(")[0].trim(),
                        tier: sec.tier,
                        pos: posInfo.pos,
                        vip: sec.vip,
                        isExitRow: isExit,
                        tags: tags,
                        taken: taken,
                        extraClass: sec.cls + " sm-enter"
                    });
                    btn.style.animationDelay = Math.min(seatAnimIdx * 6, 180) + "ms";
                    seatAnimIdx++;
                    if (ctx.selected.has(code)) {
                        btn.classList.add("selected");
                    }
                    rowEl.appendChild(btn);
                });

                cabinWrap.appendChild(rowEl);

                if (profile.galleyAfter.indexOf(r) >= 0) {
                    var midGalley = el("div", "sm-facade-bay");
                    midGalley.appendChild(el("div", "sm-service-pod", "WC"));
                    midGalley.appendChild(el("div", "sm-service-pod", "Khu vực tiếp viên"));
                    midGalley.appendChild(el("div", "sm-service-pod", "Bếp Galley"));
                    cabinWrap.appendChild(midGalley);
                }
            }
        });

        hull.appendChild(cabinWrap);
        var tail = el("div", "sm-plane-tail");
        tail.innerHTML = buildTailSvg();
        hull.appendChild(tail);
        scene.appendChild(hull);
        stage.appendChild(scene);

        return {
            profile: profile,
            legendItems: renderLegend(profile),
            showTabs: false
        };
    }

    window.SeatMapModules.flight = {
        render: renderFlight
    };
})();

