(function () {
    "use strict";

    var goc = document.getElementById("vthChat");
    if (!goc) {
        return;
    }

    var KHOA = "vthChat";
    var SO_TIN_GUI = 6;
    var SO_TIN_LUU = 30;

    var khung = document.getElementById("vthChatKhung");
    var nut = goc.querySelector("[data-chat-nut]");
    var vungTin = goc.querySelector("[data-chat-tin]");
    var goiY = goc.querySelector("[data-chat-goi-y]");
    var form = goc.querySelector("[data-chat-form]");
    var o = form.querySelector("input");
    var nutGui = form.querySelector("button");
    var dangCho = false;
    var trangThai = doc();

    function doc() {
        try {
            var luu = JSON.parse(sessionStorage.getItem(KHOA));
            if (luu && Array.isArray(luu.tin)) {
                return { mo: luu.mo === true, tin: luu.tin };
            }
        } catch (e) { }
        return { mo: false, tin: [] };
    }

    function luu() {
        try {
            sessionStorage.setItem(KHOA, JSON.stringify(trangThai));
        } catch (e) { }
    }

    function tao(the, lop, chu) {
        var el = document.createElement(the);
        if (lop) {
            el.className = lop;
        }
        if (chu) {
            el.textContent = chu;
        }
        return el;
    }

    function them(el) {
        vungTin.appendChild(el);
        vungTin.scrollTop = vungTin.scrollHeight;
        return el;
    }

    function hienTin(tin) {
        var dau = them(tao("p", tin.Vai === "bot" ? "vth-chat-bot" : "vth-chat-khach", tin.NoiDung));
        (tin.chuyen || []).forEach(function (c) {
            var the = tao("a", "vth-chat-the");
            the.href = c.url;
            var trai = tao("span");
            trai.appendChild(tao("strong", "", c.hang));
            trai.appendChild(tao("span", "vth-chat-phu", c.tuyen));
            trai.appendChild(tao("span", "vth-chat-phu", c.gioDi + " → " + c.gioDen + " · Giá từ " + c.gia + " đ"));
            the.appendChild(trai);
            the.appendChild(tao("span", "vth-chat-xem", "Xem chuyến"));
            them(the);
        });
        return dau;
    }

    function hienLoi(loi, kemLink) {
        them(tao("p", "vth-chat-bot", loi));
        if (!kemLink) {
            return;
        }
        var hang = tao("div", "vth-chat-link");
        [["Tìm vé máy bay", goc.dataset.mayBay], ["Tìm vé tàu", goc.dataset.tauHoa], ["Tìm vé xe", goc.dataset.xeKhach], ["Gọi 1900 1080", "tel:19001080"]].forEach(function (x) {
            var a = tao("a", "", x[0]);
            a.href = x[1];
            hang.appendChild(a);
        });
        them(hang);
    }

    function datMo(mo, dichFocus) {
        khung.hidden = !mo;
        goc.classList.toggle("is-open", mo);
        nut.setAttribute("aria-expanded", String(mo));
        trangThai.mo = mo;
        luu();
        if (mo) {
            vungTin.scrollTop = vungTin.scrollHeight;
        }
        if (dichFocus) {
            (mo ? o : nut).focus();
        }
    }

    function gui(cauHoi) {
        cauHoi = cauHoi.trim();
        if (dangCho || !cauHoi) {
            return;
        }
        dangCho = true;
        // Dùng aria-disabled thay cho disabled để người dùng bàn phím không mất focus khi vừa bấm nút Gửi.
        nutGui.setAttribute("aria-disabled", "true");
        goiY.hidden = true;
        o.value = "";
        hienTin({ Vai: "khach", NoiDung: cauHoi });
        var cho = them(tao("p", "vth-chat-bot vth-chat-cho", "Đang trả lời..."));

        var token = document.querySelector('#vthCsrfForm input[name="__RequestVerificationToken"]');
        var body = new URLSearchParams();
        body.append("cauHoi", cauHoi);
        body.append("lichSu", JSON.stringify(trangThai.tin.slice(-SO_TIN_GUI).map(function (t) {
            return { Vai: t.Vai, NoiDung: t.NoiDung };
        })));
        body.append("__RequestVerificationToken", token ? token.value : "");

        fetch(goc.dataset.url, {
            method: "POST",
            credentials: "same-origin",
            headers: { "X-Requested-With": "XMLHttpRequest" },
            body: body
        }).then(function (res) {
            if (!res.ok) {
                throw new Error("HTTP " + res.status);
            }
            return res.json();
        }).catch(function () {
            return { ok: false, ma: "BAN", loi: "Trợ lý đang bận." };
        }).then(function (kq) {
            cho.remove();
            if (kq.ok) {
                var tin = { Vai: "bot", NoiDung: kq.traLoi, chuyen: kq.chuyen };
                var dau = hienTin(tin);
                // Câu trả lời kèm nhiều thẻ thì cuộn về đầu câu để khách đọc từ đầu.
                vungTin.scrollTop = dau.offsetTop - vungTin.offsetTop - 16;
                trangThai.tin = trangThai.tin.concat({ Vai: "khach", NoiDung: cauHoi }, tin).slice(-SO_TIN_LUU);
                luu();
            } else {
                hienLoi(kq.loi, kq.ma === "BAN");
                if (!o.value) {
                    o.value = cauHoi;
                }
            }
            dangCho = false;
            nutGui.removeAttribute("aria-disabled");
        });
    }

    nut.addEventListener("click", function () {
        datMo(khung.hidden, true);
    });
    goc.querySelector("[data-chat-dong]").addEventListener("click", function () {
        datMo(false, true);
    });
    goc.addEventListener("keydown", function (e) {
        if (e.key === "Escape" && !khung.hidden) {
            datMo(false, true);
        }
    });
    form.addEventListener("submit", function (e) {
        e.preventDefault();
        gui(o.value);
    });
    goiY.addEventListener("click", function (e) {
        if (e.target.tagName === "BUTTON") {
            gui(e.target.textContent);
            o.focus();
        }
    });

    goiY.hidden = trangThai.tin.length > 0;
    trangThai.tin.forEach(hienTin);
    if (trangThai.mo) {
        datMo(true, false);
    }
})();
