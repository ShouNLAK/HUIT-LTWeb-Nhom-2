(() => {
    "use strict";
    // Delegation keeps the adviser active when vth.js replaces search results.
    const get = id => document.getElementById(id);
    document.addEventListener("input", e => {
        if (e.target.closest("#trainAdvisor")) get("railMatches").replaceChildren();
    });
    document.addEventListener("click", e => {
        if (!e.target.closest("#railSuggest")) return;
        const output = get("railMatches");
        output.replaceChildren();
        const budget = get("railBudget");
        if (!budget.reportValidity()) return;
        const goal = get("railGoal").value, kind = get("railKind").value;
        const candidates = [];
        for (const card of document.querySelectorAll("#vthResultsPane [data-profile]")) {
            const {profile, free, start, minutesText} = card.dataset;
            const {gia, sohieu, tuyen} = card.querySelector("[data-seatmap]").dataset;
            const match = minutesText.match(/(\d+)h\s*(\d+)p/i);
            if (!match || !(+free > 0) || !(+gia >= 0)) continue;
            if (budget.value && +gia > budget.valueAsNumber) continue;
            if (get("railNight").checked && !(start >= "18:00" || start < "06:00")) continue;
            if ((kind === "bed" && profile === "HP") || (kind === "vip" && profile !== "HP") ||
                (kind === "pair" && profile !== "SAPAVIP")) continue;
            candidates.push({price:+gia, time:+match[1]*60 + +match[2], start, minutesText,
                sohieu, tuyen, url:card.querySelector("a.btn-glass").href});
        }
        output.className = "mt-3 small";
        if (!candidates.length) {
            output.textContent = "Chưa có chuyến phù hợp. Hãy tăng ngân sách hoặc bỏ bớt điều kiện.";
            return;
        }
        const cost = key => {
            const values = candidates.map(c => c[key]);
            const min = Math.min(...values), range = Math.max(...values)-min;
            return c => range ? (c[key]-min)/range : 0;
        };
        const price = cost("price"), time = cost("time");
        const score = c => goal === "balanced" ? price(c)+time(c) : c[goal];
        candidates.sort((a,b) => score(a)-score(b) || a.price-b.price || a.time-b.time);
        output.textContent = (goal === "balanced" ? "Giá và thời lượng có trọng số bằng nhau." :
            goal === "price" ? "Ưu tiên giá cơ bản thấp, sau đó đến thời lượng." : "Ưu tiên thời gian đi ngắn, sau đó đến giá.") +
            " Kiểm tra chỗ trống và giá từng loại ghế ở bước chọn toa.";
        candidates.slice(0,3).forEach((c,i) => {
            const link = document.createElement("a");
            link.className = "d-block p-2 rounded-3 mt-2 text-light text-decoration-none bg-dark";
            link.href = c.url;
            const title = document.createElement("strong");
            title.className = "text-warning d-block";
            title.textContent = (i+1)+". "+c.sohieu+" · "+c.tuyen+" →";
            const reasons = [];
            if (!price(c)) reasons.push("Giá thấp nhất");
            if (!time(c)) reasons.push("Nhanh nhất");
            link.append(title, c.start+" · "+c.minutesText+" · "+c.price.toLocaleString("vi-VN")+" đ"+
                (reasons.length ? " · "+reasons.join(" · ") : ""));
            output.append(link);
        });
    });
})();
