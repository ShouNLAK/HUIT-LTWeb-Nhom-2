(function () {
    "use strict";

    var toastWrap = null;

    function damBaoToastWrap() {
        if (!toastWrap) {
            toastWrap = document.createElement("div");
            toastWrap.className = "vth-toasts";
            document.body.appendChild(toastWrap);
        }
        return toastWrap;
    }

    function hienThongBao(noiDung, loai, thoiGian) {
        var wrap = damBaoToastWrap();
        var item = document.createElement("div");
        var cls = "vth-toast-info";
        if (loai === "success") {
            cls = "vth-toast-success";
        } else if (loai === "warn" || loai === "danger") {
            cls = "vth-toast-warn";
        }
        item.className = "vth-toast " + cls;
        var textEl = document.createElement("div");
        textEl.textContent = String(noiDung || "");
        item.appendChild(textEl);
        wrap.appendChild(item);

        var tre = thoiGian || 3400;
        setTimeout(function () {
            item.classList.add("is-hiding");
            setTimeout(function () {
                if (item.parentNode) {
                    item.parentNode.removeChild(item);
                }
            }, 250);
        }, tre);
    }

    function khoiTaoReveal() {
        var targets = document.querySelectorAll(".reveal:not(.in)");
        if (!targets.length) {
            return;
        }
        if ("IntersectionObserver" in window) {
            var io = new IntersectionObserver(function (entries) {
                var batch = 0;
                entries.forEach(function (e) {
                    if (e.isIntersecting) {
                        e.target.style.transitionDelay = (batch * 45) + "ms";
                        e.target.classList.add("in");
                        io.unobserve(e.target);
                        batch = Math.min(batch + 1, 4);
                    }
                });
            }, { threshold: 0.08, rootMargin: "0px 0px -24px 0px" });

            targets.forEach(function (el) {
                io.observe(el);
            });
        } else {
            targets.forEach(function (el) {
                el.classList.add("in");
            });
        }
    }

    function khoiTaoScroll() {
        var nav = document.querySelector(".navbar-vth");
        var topBtn = document.createElement("button");
        topBtn.type = "button";
        topBtn.className = "vth-top";
        topBtn.setAttribute("aria-label", "Cuộn lên đầu trang");
        topBtn.innerHTML = "<i class='bi bi-arrow-up'></i>";
        document.body.appendChild(topBtn);

        topBtn.addEventListener("click", function () {
            window.scrollTo({ top: 0, behavior: "smooth" });
        });

        function capNhatScroll() {
            var y = window.scrollY || document.documentElement.scrollTop;
            if (nav) {
                nav.classList.toggle("is-scrolled", y > 24);
            }
            topBtn.classList.toggle("is-visible", y > 380);
        }

        window.addEventListener("scroll", capNhatScroll, { passive: true });
        capNhatScroll();
    }

    function khoiTaoChuyenTrang() {
        var bar = document.getElementById("vthProgress");
        var mainEl = document.getElementById("vthMain");
        var supportsCrossDocVT = "onpagereveal" in window && window.CSS && CSS.supports && CSS.supports("view-transition-name", "none");

        document.addEventListener("click", function (e) {
            var link = e.target.closest("a[href]");
            if (!link || link.hasAttribute("data-vth-partial")) {
                return;
            }
            var href = link.getAttribute("href");
            if (!href || href.charAt(0) === "#" || href.indexOf("javascript:") === 0 || href.indexOf("mailto:") === 0 || href.indexOf("tel:") === 0 || link.hasAttribute("data-bs-toggle") || link.getAttribute("target") === "_blank" || link.hasAttribute("download")) {
                return;
            }
            if (e.ctrlKey || e.metaKey || e.shiftKey || e.altKey || e.button !== 0) {
                return;
            }
            if (bar) {
                bar.classList.add("is-running");
                bar.style.transform = "scaleX(0.68)";
            }
            if (!supportsCrossDocVT && mainEl && link.origin === window.location.origin) {
                e.preventDefault();
                mainEl.classList.add("is-leaving");
                setTimeout(function () {
                    window.location.assign(link.href);
                }, 155);
            }
        });

        document.addEventListener("submit", function (e) {
            var form = e.target;
            if (!form || form.hasAttribute("data-vth-partial-form") || e.defaultPrevented) {
                return;
            }
            if (bar) {
                bar.classList.add("is-running");
                bar.style.transform = "scaleX(0.68)";
            }
        });

        window.addEventListener("pageshow", function () {
            if (bar) {
                bar.style.transform = "scaleX(0)";
                bar.classList.remove("is-running");
            }
            if (mainEl) {
                mainEl.classList.remove("is-leaving");
            }
        });
    }

    function dongBoFormTimKiem(zone, docZone) {
        var curForm = zone.querySelector("form[data-vth-sync-form]");
        var newForm = docZone.querySelector("form[data-vth-sync-form]");
        if (!curForm || !newForm) {
            return;
        }
        curForm.querySelectorAll("input[name], select[name]").forEach(function (field) {
            var name = field.getAttribute("name");
            var matched = newForm.querySelector("[name='" + name + "']");
            if (matched) {
                field.value = matched.value;
            }
        });
    }

    function ganAnimationCucBo(resultsEl) {
        resultsEl.querySelectorAll(".reveal").forEach(function (r) {
            r.style.transitionDelay = "0ms";
            r.classList.add("in");
        });
        var items = resultsEl.querySelectorAll(".ticket-item, tbody tr");
        items.forEach(function (item, idx) {
            item.classList.remove("vth-partial-item-in");
            item.style.setProperty("--vth-stagger", Math.min(idx, 6));
            item.classList.add("vth-partial-item-in");
        });
        resultsEl.classList.remove("vth-partial-entered");
        void resultsEl.offsetWidth;
        resultsEl.classList.add("vth-partial-entered");
    }

    function khoiTaoLocCucBo() {
        if (!window.fetch || !window.DOMParser) {
            return;
        }
        var controllers = new WeakMap();

        function apDungTrangThaiTam(triggerEl) {
            if (!triggerEl) {
                return;
            }
            if (triggerEl.classList.contains("filter-chip") && triggerEl.parentElement) {
                triggerEl.parentElement.querySelectorAll(".filter-chip").forEach(function (el) {
                    el.classList.remove("active");
                });
                triggerEl.classList.add("active");
            } else if (triggerEl.classList.contains("segmented-pill-item") && triggerEl.parentElement) {
                triggerEl.parentElement.querySelectorAll(".segmented-pill-item").forEach(function (el) {
                    el.classList.remove("active");
                });
                triggerEl.classList.add("active");
            }
        }

        function thucHienLocCucBo(zone, url, triggerEl, pushHistory) {
            var resultsEl = zone.querySelector('[data-vth-swap="results"]');
            if (!resultsEl) {
                window.location.assign(url);
                return;
            }

            apDungTrangThaiTam(triggerEl);

            var prevCtrl = controllers.get(zone);
            if (prevCtrl) {
                prevCtrl.abort();
            }
            var ctrl = new AbortController();
            controllers.set(zone, ctrl);

            resultsEl.classList.remove("vth-partial-entered");
            resultsEl.classList.add("is-updating");

            fetch(url, {
                signal: ctrl.signal,
                headers: { "X-Requested-With": "XMLHttpRequest" }
            })
                .then(function (res) {
                    if (!res.ok) {
                        throw new Error("HTTP " + res.status);
                    }
                    return res.text();
                })
                .then(function (htmlText) {
                    var doc = new DOMParser().parseFromString(htmlText, "text/html");
                    var docZone = doc.querySelector("[data-vth-partial-zone]");
                    var newResults = docZone ? docZone.querySelector('[data-vth-swap="results"]') : null;
                    if (!docZone || !newResults) {
                        window.location.assign(url);
                        return;
                    }

                    dongBoFormTimKiem(zone, docZone);

                    ["sidebar", "tabs", "count"].forEach(function (slot) {
                        var curSlot = zone.querySelector('[data-vth-swap="' + slot + '"]');
                        var newSlot = docZone.querySelector('[data-vth-swap="' + slot + '"]');
                        if (curSlot && newSlot) {
                            curSlot.innerHTML = newSlot.innerHTML;
                        }
                    });

                    resultsEl.innerHTML = newResults.innerHTML;
                    if (newResults.hasAttribute("data-compare-date")) {
                        resultsEl.setAttribute("data-compare-date", newResults.getAttribute("data-compare-date") || "");
                    }
                    var curSuggestBtn = zone.querySelector("#btnBusSuggestSearch");
                    var newSuggestBtn = docZone.querySelector("#btnBusSuggestSearch");
                    if (curSuggestBtn && newSuggestBtn) {
                        curSuggestBtn.setAttribute("href", newSuggestBtn.getAttribute("href") || curSuggestBtn.getAttribute("href"));
                    }
                    resultsEl.classList.remove("is-updating");
                    ganAnimationCucBo(resultsEl);
                    khoiTaoThoiTiet(resultsEl);

                    if (doc.title) {
                        document.title = doc.title;
                    }
                    if (pushHistory && window.history && window.history.pushState) {
                        window.history.pushState({ vthPartialUrl: url }, "", url);
                    }
                })
                .catch(function (err) {
                    if (err && err.name === "AbortError") {
                        return;
                    }
                    resultsEl.classList.remove("is-updating");
                    window.location.assign(url);
                });
        }

        document.addEventListener("click", function (e) {
            var link = e.target.closest('a[data-vth-partial="true"]');
            if (!link) {
                return;
            }
            if (e.ctrlKey || e.metaKey || e.shiftKey || e.altKey || e.button !== 0) {
                return;
            }
            var zone = link.closest("[data-vth-partial-zone]") || document.querySelector("[data-vth-partial-zone]");
            if (!zone) {
                return;
            }
            e.preventDefault();
            thucHienLocCucBo(zone, link.href, link, true);
        });

        document.addEventListener("submit", function (e) {
            var form = e.target;
            if (!form || !form.hasAttribute("data-vth-partial-form")) {
                return;
            }
            var zone = form.closest("[data-vth-partial-zone]") || document.querySelector("[data-vth-partial-zone]");
            if (!zone) {
                return;
            }
            e.preventDefault();
            var target = new URL(form.getAttribute("action") || window.location.href, window.location.origin);
            target.search = "";
            var fd = new FormData(form);
            fd.forEach(function (val, key) {
                target.searchParams.append(key, val);
            });
            thucHienLocCucBo(zone, target.toString(), null, true);
        });

        window.addEventListener("popstate", function () {
            var zone = document.querySelector("[data-vth-partial-zone]");
            if (!zone) {
                return;
            }
            thucHienLocCucBo(zone, window.location.href, null, false);
        });
    }

    function swapSearchLocations(btn) {
        var form = btn ? btn.closest("form") : null;
        if (!form) {
            return;
        }
        var tu = form.querySelector("select[name='from'], select[name='diemDi']");
        var den = form.querySelector("select[name='to'], select[name='diemDen']");
        if (!tu || !den) {
            return;
        }
        var tam = tu.value;
        tu.value = den.value;
        den.value = tam;
        btn.classList.toggle("is-rotating");
    }

    function setQuickDate(btn, offsetDays) {
        var form = btn ? btn.closest("form") : null;
        if (!form) {
            return;
        }
        var dateInput = form.querySelector("input[type='date']");
        if (!dateInput) {
            return;
        }
        var dt = new Date();
        dt.setDate(dt.getDate() + (offsetDays || 0));
        var yyyy = dt.getFullYear();
        var mm = String(dt.getMonth() + 1).padStart(2, "0");
        var dd = String(dt.getDate()).padStart(2, "0");
        dateInput.value = yyyy + "-" + mm + "-" + dd;

        var wrap = btn.closest(".vth-date-quick");
        if (wrap) {
            wrap.querySelectorAll(".vth-date-chip").forEach(function (c) {
                c.classList.remove("active");
            });
        }
        btn.classList.add("active");
    }

        function copyPromoCode(maCode, msg, btnEl) {
            if (!maCode) {
                return;
            }
            if (navigator.clipboard && navigator.clipboard.writeText) {
                navigator.clipboard.writeText(maCode);
            } else {
                var temp = document.createElement("textarea");
                temp.value = maCode;
                document.body.appendChild(temp);
                temp.select();
                document.execCommand("copy");
                document.body.removeChild(temp);
            }
            if (btnEl) {
                var oldHtml = btnEl.getAttribute("data-orig-html") || btnEl.innerHTML;
                btnEl.setAttribute("data-orig-html", oldHtml);
                btnEl.classList.add("is-copied");
                btnEl.textContent = "Đã lưu";
                setTimeout(function () {
                    btnEl.classList.remove("is-copied");
                    btnEl.innerHTML = oldHtml;
                }, 2200);
            }
            hienThongBao(msg || ("Đã sao chép mã ưu đãi " + maCode), "success");
        }

        function khoiTaoHeroSlides() {
            var slides = document.querySelectorAll(".hero-slide-item");
            var pills = document.querySelectorAll(".hero-slide-pill");
            var spotCard = document.getElementById("heroSpotlightCard");
            var spotTag = document.getElementById("heroSpotlightTag");
            var spotMeta = document.getElementById("heroSpotlightMeta");
            var spotDesc = document.getElementById("heroSpotlightDesc");
            var spotIcon = document.getElementById("heroSpotlightIcon");
            var spotLink = document.getElementById("heroSpotlightLink");
            if (!slides.length) {
                return;
            }
            var current = 0;
            var timer = null;

            function capNhatSpotlight(pill) {
                if (!pill || !spotCard) {
                    return;
                }
                var tag = pill.getAttribute("data-spot-tag");
                var meta = pill.getAttribute("data-spot-meta");
                var desc = pill.getAttribute("data-spot-desc");
                var icon = pill.getAttribute("data-spot-icon");
                var url = pill.getAttribute("data-spot-url");
                if (!tag) {
                    return;
                }
                spotCard.classList.add("is-switching");
                setTimeout(function () {
                    if (spotTag) {
                        spotTag.textContent = tag;
                    }
                    if (spotMeta) {
                        spotMeta.textContent = meta || "";
                    }
                    if (spotDesc) {
                        spotDesc.textContent = desc || "";
                    }
                    if (spotIcon && icon && /^bi-[a-z0-9-]+$/i.test(icon)) {
                        spotIcon.textContent = "";
                        var spI = document.createElement("i");
                        spI.className = "bi " + icon;
                        spotIcon.appendChild(spI);
                    }
                    if (spotLink && url) {
                        spotLink.setAttribute("href", url);
                    }
                    spotCard.classList.remove("is-switching");
                }, 140);
            }

            function chonSlide(idx) {
                current = idx % slides.length;
                slides.forEach(function (s, i) {
                    s.classList.toggle("is-active", i === current);
                });
                pills.forEach(function (p, i) {
                    p.classList.remove("is-active");
                    if (i === current) {
                        void p.offsetWidth;
                        p.classList.add("is-active");
                        capNhatSpotlight(p);
                    }
                });
            }

            function batTuDong() {
                if (timer) {
                    clearInterval(timer);
                }
                timer = setInterval(function () {
                    chonSlide(current + 1);
                }, 6000);
            }

            pills.forEach(function (pill, idx) {
                pill.addEventListener("click", function () {
                    chonSlide(idx);
                    batTuDong();
                });
            });

            batTuDong();
        }

        function khoiTaoTuongTacTrangChu() {
            var deck = document.getElementById("vthSearchDeck");
            if (deck) {
                document.querySelectorAll("#searchModeTab [data-tab-mode]").forEach(function (tabBtn) {
                    tabBtn.addEventListener("click", function () {
                        var mode = tabBtn.getAttribute("data-tab-mode") || "flight";
                        deck.setAttribute("data-active-mode", mode);
                    });
                });
            }

            var countEls = document.querySelectorAll("[data-countup]");
            if (countEls.length && "IntersectionObserver" in window) {
                var countIo = new IntersectionObserver(function (entries) {
                    entries.forEach(function (e) {
                        if (!e.isIntersecting) {
                            return;
                        }
                        var el = e.target;
                        countIo.unobserve(el);
                        var targetVal = parseInt(el.getAttribute("data-countup"), 10) || 0;
                        if (targetVal <= 0) {
                            return;
                        }
                        var start = 0;
                        var dur = 900;
                        var t0 = performance.now();
                        function step(now) {
                            var p = Math.min(1, (now - t0) / dur);
                            var eased = 1 - Math.pow(1 - p, 3);
                            el.textContent = Math.round(start + (targetVal - start) * eased);
                            if (p < 1) {
                                requestAnimationFrame(step);
                            } else {
                                el.textContent = targetVal;
                            }
                        }
                        requestAnimationFrame(step);
                    });
                }, { threshold: 0.4 });
                countEls.forEach(function (el) {
                    countIo.observe(el);
                });
            }

            var regionWrap = document.getElementById("bentoRegionFilter");
            var bentoGrid = document.getElementById("bentoDestGrid");
            if (regionWrap && bentoGrid) {
                regionWrap.addEventListener("click", function (e) {
                    var btn = e.target.closest("[data-region-filter]");
                    if (!btn) {
                        return;
                    }
                    var region = btn.getAttribute("data-region-filter") || "all";
                    regionWrap.querySelectorAll("[data-region-filter]").forEach(function (b) {
                        b.classList.toggle("active", b === btn);
                    });
                    bentoGrid.querySelectorAll(".bento-tile[data-region]").forEach(function (tile) {
                        var r = tile.getAttribute("data-region");
                        if (region === "all") {
                            tile.classList.remove("is-filtered-dim", "is-filtered-match");
                        } else if (r === region) {
                            tile.classList.remove("is-filtered-dim");
                            tile.classList.add("is-filtered-match");
                        } else {
                            tile.classList.remove("is-filtered-match");
                            tile.classList.add("is-filtered-dim");
                        }
                    });
                });
            }

            var flightFilter = document.getElementById("homeFlightFilter");
            var flightGrid = document.getElementById("homeFlightGrid");
            if (flightFilter && flightGrid) {
                flightFilter.addEventListener("click", function (e) {
                    var btn = e.target.closest("[data-flight-sort]");
                    if (!btn) {
                        return;
                    }
                    var mode = btn.getAttribute("data-flight-sort") || "all";
                    flightFilter.querySelectorAll("[data-flight-sort]").forEach(function (b) {
                        b.classList.toggle("active", b === btn);
                    });
                    var cols = Array.prototype.slice.call(flightGrid.querySelectorAll(".vth-flight-col"));
                    cols.sort(function (a, b) {
                        if (mode === "price-asc") {
                            return (parseFloat(a.getAttribute("data-price")) || 0) - (parseFloat(b.getAttribute("data-price")) || 0);
                        }
                        if (mode === "seats-desc") {
                            return (parseInt(b.getAttribute("data-seats"), 10) || 0) - (parseInt(a.getAttribute("data-seats"), 10) || 0);
                        }
                        return (parseInt(a.getAttribute("data-id"), 10) || 0) - (parseInt(b.getAttribute("data-id"), 10) || 0);
                    });
                    cols.forEach(function (col, idx) {
                        col.classList.remove("vth-partial-item-in");
                        col.style.setProperty("--vth-stagger", idx);
                        flightGrid.appendChild(col);
                        void col.offsetWidth;
                        col.classList.add("vth-partial-item-in");
                    });
                });
            }

            document.addEventListener("mousemove", function (e) {
                var card = e.target.closest(".vth-spotlight-card");
                if (!card) {
                    return;
                }
                var rect = card.getBoundingClientRect();
                card.style.setProperty("--spot-x", (e.clientX - rect.left) + "px");
                card.style.setProperty("--spot-y", (e.clientY - rect.top) + "px");
            }, { passive: true });

            var conveyor = document.getElementById("vthPartnerConveyor");
            if (conveyor) {
                conveyor.addEventListener("click", function (e) {
                    var item = e.target.closest(".vth-conveyor-item");
                    if (!item) {
                        return;
                    }
                    var clickedSubLink = e.target.closest(".vth-conveyor-sub");
                    if (!item.classList.contains("is-active") && !clickedSubLink) {
                        e.preventDefault();
                        conveyor.querySelectorAll(".vth-conveyor-item.is-active").forEach(function (other) {
                            other.classList.remove("is-active");
                        });
                        item.classList.add("is-active");
                        conveyor.classList.add("is-paused");
                    }
                });

                document.addEventListener("click", function (e) {
                    if (!conveyor.contains(e.target)) {
                        conveyor.classList.remove("is-paused");
                        conveyor.querySelectorAll(".vth-conveyor-item.is-active").forEach(function (other) {
                            other.classList.remove("is-active");
                        });
                    }
                });
            }
        }

        function khoiTaoFaq() {
            var buttons = document.querySelectorAll(".vth-faq-btn");
            if (!buttons.length) {
                return;
            }
            buttons.forEach(function (btn) {
                btn.addEventListener("click", function () {
                    var item = btn.closest(".vth-faq-item");
                    var body = item ? item.querySelector(".vth-faq-body") : null;
                    if (!item || !body) {
                        return;
                    }
                    var isOpen = item.classList.contains("is-open");
                    document.querySelectorAll(".vth-faq-item.is-open").forEach(function (other) {
                        if (other !== item) {
                            other.classList.remove("is-open");
                            var otherBtn = other.querySelector(".vth-faq-btn");
                            if (otherBtn) {
                                otherBtn.setAttribute("aria-expanded", "false");
                            }
                            var ob = other.querySelector(".vth-faq-body");
                            if (ob) {
                                ob.style.maxHeight = null;
                            }
                        }
                    });
                    item.classList.toggle("is-open", !isOpen);
                    btn.setAttribute("aria-expanded", !isOpen ? "true" : "false");
                    body.style.maxHeight = isOpen ? null : body.scrollHeight + "px";
                });
            });
        }

        var weatherCache = {};
        var weatherInFlight = {};
        var SAFE_WEATHER_ICONS = {
            "bi-sun-fill": true,
            "bi-moon-stars-fill": true,
            "bi-cloud-sun-fill": true,
            "bi-cloud-moon-fill": true,
            "bi-clouds-fill": true,
            "bi-cloud-fog2-fill": true,
            "bi-cloud-drizzle-fill": true,
            "bi-cloud-rain-fill": true,
            "bi-cloud-rain-heavy-fill": true,
            "bi-snow2": true,
            "bi-cloud-lightning-rain-fill": true,
            "bi-thermometer-half": true
        };
        var SAFE_WEATHER_TONES = {
            "warm": true,
            "cool": true,
            "rain": true,
            "storm": true,
            "night": true,
            "neutral": true
        };

        function apDungThoiTietNode(el, info) {
            if (!el || !info || typeof info.NhietDoTron !== "number") {
                return;
            }
            var mode = el.getAttribute("data-weather-mode") || "inline";
            var iconCls = SAFE_WEATHER_ICONS[info.Icon] ? info.Icon : "bi-thermometer-half";
            var tone = SAFE_WEATHER_TONES[info.Tone] ? info.Tone : "neutral";
            var tempLabel = Math.round(info.NhietDoTron) + "\u00b0C";
            var cityName = el.getAttribute("data-weather-name") || info.TenDiaDiem || info.MaDiaDiem || "";
            var desc = info.MoTa || "";
            var updated = info.CapNhatLuc ? " (" + info.CapNhatLuc + ")" : "";
            var exactTemp = (typeof info.NhietDo === "number" ? info.NhietDo.toFixed(1).replace(".", ",") : Math.round(info.NhietDoTron)) + "\u00b0C";

            el.textContent = "";
            el.classList.remove("d-none", "tone-warm", "tone-cool", "tone-rain", "tone-storm", "tone-night", "tone-neutral");
            el.classList.add("tone-" + tone);

            var iconEl = document.createElement("i");
            iconEl.className = "bi " + iconCls;
            iconEl.setAttribute("aria-hidden", "true");
            el.appendChild(iconEl);

            var textEl = document.createElement("span");
            textEl.textContent = mode === "detail" && desc ? (tempLabel + " \u00b7 " + desc) : tempLabel;
            el.appendChild(textEl);

            var tooltip = cityName + ": " + exactTemp + (desc ? " \u00b7 " + desc : "") + updated;
            el.setAttribute("title", tooltip);
            el.setAttribute("aria-label", tooltip);
        }

        function khoiTaoThoiTiet(rootEl) {
            var scope = rootEl || document;
            var nodes = scope.querySelectorAll("[data-weather-code]");
            if (!nodes.length) {
                return;
            }
            var apiUrl = document.body ? document.body.getAttribute("data-url-thoitiet") : null;
            if (!apiUrl) {
                return;
            }

            var missingMap = {};
            var missingList = [];
            nodes.forEach(function (el) {
                var code = String(el.getAttribute("data-weather-code") || "").trim().toUpperCase();
                if (!code) {
                    return;
                }
                if (Object.prototype.hasOwnProperty.call(weatherCache, code)) {
                    if (weatherCache[code]) {
                        apDungThoiTietNode(el, weatherCache[code]);
                    }
                    return;
                }
                if (!missingMap[code] && !weatherInFlight[code]) {
                    missingMap[code] = true;
                    missingList.push(code);
                }
            });

            if (!missingList.length) {
                return;
            }
            missingList.forEach(function (c) { weatherInFlight[c] = true; });

            var sep = apiUrl.indexOf("?") >= 0 ? "&" : "?";
            fetch(apiUrl + sep + "codes=" + encodeURIComponent(missingList.join(",")), {
                credentials: "same-origin",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            })
                .then(function (r) { return r.ok ? r.json() : null; })
                .then(function (res) {
                    var data = (res && res.success && res.data) ? res.data : {};
                    missingList.forEach(function (c) {
                        delete weatherInFlight[c];
                        weatherCache[c] = data[c] || null;
                    });
                    document.querySelectorAll("[data-weather-code]").forEach(function (el) {
                        var code = String(el.getAttribute("data-weather-code") || "").trim().toUpperCase();
                        if (weatherCache[code]) {
                            apDungThoiTietNode(el, weatherCache[code]);
                        }
                    });
                })
                .catch(function () {
                    missingList.forEach(function (c) { delete weatherInFlight[c]; });
                });
        }

        window.Vth = {
            toast: hienThongBao,
            swapLocations: swapSearchLocations,
            setQuickDate: setQuickDate,
            copyCode: copyPromoCode,
            loadWeather: khoiTaoThoiTiet
        };

        window.swapSearchLocations = swapSearchLocations;
        window.setQuickDate = setQuickDate;

        function khoiTaoMenuHaiCap() {
            var drops = document.querySelectorAll(".vth-nav-dropdown");
            if (!drops.length) {
                return;
            }
            function closeAll(except) {
                drops.forEach(function (d) {
                    if (d !== except) {
                        d.classList.remove("is-open");
                        var c = d.querySelector(".vth-nav-caret");
                        if (c) c.setAttribute("aria-expanded", "false");
                    }
                });
            }
            drops.forEach(function (drop) {
                var caret = drop.querySelector(".vth-nav-caret");
                if (!caret) return;
                function toggle(e) {
                    e.preventDefault();
                    e.stopPropagation();
                    var next = !drop.classList.contains("is-open");
                    closeAll(drop);
                    drop.classList.toggle("is-open", next);
                    caret.setAttribute("aria-expanded", next ? "true" : "false");
                }
                caret.addEventListener("click", toggle);
                caret.addEventListener("keydown", function (e) {
                    if (e.key === "Enter" || e.key === " ") toggle(e);
                });
            });
            document.addEventListener("click", function (e) {
                if (!e.target.closest(".vth-nav-dropdown")) closeAll(null);
            });
            document.addEventListener("keydown", function (e) {
                if (e.key === "Escape") closeAll(null);
            });
        }

        function khoiTaoModalPortal() {
            function moveToBody(modal) {
                if (modal && modal.parentNode && modal.parentNode !== document.body && !modal.closest("form")) {
                    document.body.appendChild(modal);
                }
            }
            document.querySelectorAll(".vth-main .modal").forEach(moveToBody);
            document.addEventListener("show.bs.modal", function (e) {
                moveToBody(e.target);
            });
        }

        function khoiTaoHanhViDataAttr() {
            document.addEventListener("submit", function (e) {
                var form = e.target;
                if (!form || !form.getAttribute) {
                    return;
                }
                var msg = form.getAttribute("data-vth-confirm");
                if (msg && !window.confirm(msg)) {
                    e.preventDefault();
                }
            });

            document.addEventListener("click", function (e) {
                var copyBtn = e.target.closest("[data-vth-copy-code]");
                if (copyBtn) {
                    var code = copyBtn.getAttribute("data-vth-copy-code");
                    var msg = copyBtn.getAttribute("data-vth-copy-msg") || null;
                    copyPromoCode(code, msg, copyBtn);
                    return;
                }
                var confirmEl = e.target.closest("a[data-vth-confirm], button[data-vth-confirm]");
                if (confirmEl && confirmEl.tagName !== "FORM") {
                    var cMsg = confirmEl.getAttribute("data-vth-confirm");
                    if (cMsg && !window.confirm(cMsg)) {
                        e.preventDefault();
                    }
                }
            });
        }

        document.addEventListener("DOMContentLoaded", function () {
            khoiTaoModalPortal();
            khoiTaoReveal();
            khoiTaoScroll();
            khoiTaoChuyenTrang();
            khoiTaoLocCucBo();
            khoiTaoHeroSlides();
            khoiTaoTuongTacTrangChu();
            khoiTaoFaq();
            khoiTaoMenuHaiCap();
            khoiTaoHanhViDataAttr();
            khoiTaoThoiTiet(document);
        });
    }) ();
