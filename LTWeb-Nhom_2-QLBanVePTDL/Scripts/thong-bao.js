(() => {
    "use strict";
    const get = id => document.getElementById("notice" + id);
    const center = get("Center"), bell = get("Bell"), list = get("List");
    let items = [], unreadOnly = false, queue = Promise.resolve();
    function draw() {
        const unread = items.filter(i => !i.Read);
        get("Count").hidden = !unread.length;
        get("Count").textContent = unread.length > 99 ? "99+" : unread.length;
        bell.setAttribute("aria-label", "Thông báo, " + unread.length + " chưa đọc");
        get("Unread").textContent = "Chưa đọc (" + unread.length + ")";
        get("Mark").disabled = !unread.length;
        for (const id of ["All","Unread"]) {
            const active = (id === "Unread") === unreadOnly;
            get(id).setAttribute("aria-pressed", active);
            get(id).classList.toggle("btn-warning",active);
            get(id).classList.toggle("btn-outline-light",!active);
        }
        list.replaceChildren();
        const shown = unreadOnly ? unread : items;
        if (!shown.length) {
            const empty = document.createElement("p");
            empty.className = "p-4 text-center text-light opacity-75";
            empty.textContent = unreadOnly ? "Bạn đã đọc hết thông báo." : "Chưa có thông báo về chuyến đi.";
            list.append(empty);
        }
        for (const item of shown) {
            const row = document.createElement("div");
            row.className = "d-flex align-items-center border-top border-secondary px-3 py-2 gap-3";
            if (!item.Read) row.style.background = "#203550";
            const icon = document.createElement("i");
            icon.className = "fs-5 bi bi-" + item.Icon + (item.Read ? " text-light opacity-50" : " text-warning");
            const link = document.createElement("a");
            link.className = "flex-grow-1 text-decoration-none text-light py-1";
            link.href = item.Url;
            const title = document.createElement("span");
            title.className = item.Read ? "opacity-75" : "fw-bold";
            title.textContent = item.Title;
            const detail = document.createElement("small");
            detail.className = "d-block opacity-75";
            detail.textContent = item.Detail;
            link.append(title,detail);
            row.append(icon,link);
            if (!item.Read) {
                link.onclick = async event => {
                    if (event.ctrlKey || event.metaKey || event.shiftKey) return;
                    event.preventDefault();
                    await update(item.Key);
                    location.assign(item.Url);
                };
                const mark = document.createElement("button");
                mark.type = "button";
                mark.title = "Đánh dấu đã đọc";
                mark.setAttribute("aria-label", mark.title + " · " + item.Detail);
                mark.className = "btn btn-sm btn-outline-info rounded-circle";
                mark.innerHTML = '<i class="bi bi-check2"></i>';
                mark.onclick = () => update(item.Key);
                row.append(mark);
            }
            list.append(row);
        }
    }
    function update(key = "") {
        queue = queue.then(() => request(key));
        return queue;
    }
    async function request(key) {
        const token = document.querySelector("#vthCsrfForm input").value;
        try {
            const response = await fetch(center.dataset.url, {
                method:"POST", body:new URLSearchParams({ owner:center.dataset.owner, key, __RequestVerificationToken:token })
            });
            if (response.status === 403) {
                items = [];
                draw();
                throw new Error();
            }
            if (!response.ok) throw new Error();
            items = await response.json();
            get("Error").textContent = "";
            draw();
        } catch {
            get("Error").textContent = "Không cập nhật được thông báo. Hãy làm mới hoặc đăng nhập lại.";
        }
    }
    bell.onclick = () => { center.showModal(); update(); };
    get("Close").onclick = () => center.close();
    get("Refresh").onclick = () => update();
    get("Mark").onclick = () => update("all");
    get("All").onclick = () => { unreadOnly = false; draw(); };
    get("Unread").onclick = () => { unreadOnly = true; draw(); };
    setInterval(() => { if (!document.hidden && !center.open) update(); },60000);
    update();
})();

