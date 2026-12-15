(() => {
    "use strict";
    const get = id => document.getElementById(id);
    const root = get("railTrip");
    const {from, to, start, end, duration} = root.dataset;
    // Approximate station coordinates for the illustrative routes.
    const stations = {
        SGN:["Sài Gòn",10.782,106.677], BHO:["Biên Hòa",10.91,106.82],
        BTH:["Bình Thuận",10.999,108.004], PHT:["Phan Thiết",10.94,108.08],
        TCH:["Tháp Chàm",11.6,108.95], NHA:["Nha Trang",12.25,109.18],
        THO:["Tuy Hòa",13.09,109.3], DTR:["Diêu Trì",13.8,109.17],
        QNG:["Quảng Ngãi",15.12,108.79], DAD:["Đà Nẵng",16.07,108.21],
        HUI:["Huế",16.46,107.58], DHO:["Đồng Hới",17.47,106.6],
        VII:["Vinh",18.68,105.66], THA:["Thanh Hóa",19.81,105.77],
        NBH:["Ninh Bình",20.24,105.97], HAN:["Hà Nội",21.025,105.841],
        HDU:["Hải Dương",20.95,106.32], HPH:["Hải Phòng",20.856,106.687],
        VTR:["Việt Trì",21.3,105.43], YBA:["Yên Bái",21.72,104.87], LCA:["Lào Cai",22.49,103.97]
    };
    const routes = [
        "SGN BHO BTH TCH NHA THO DTR QNG DAD HUI DHO VII THA NBH HAN",
        "HAN HDU HPH", "HAN VTR YBA LCA", "SGN BHO BTH PHT"
    ].map(line => line.split(" "));
    const route = routes.find(line => line.includes(from) && line.includes(to));
    const parts = duration.match(/(\d+)h\s*(\d+)p/i);
    const minutes = parts && (+parts[1]*60 + +parts[2]);
    if (!route || from === to || !minutes || !/^\d{2}:\d{2}$/.test(start)) {
        root.replaceChildren("Chưa đủ dữ liệu để mô phỏng hành trình này.");
        return;
    }
    if (route.indexOf(from) > route.indexOf(to)) route.reverse();
    const stops = route.slice(route.indexOf(from), route.indexOf(to)+1).map(code => {
        const [name, ...point] = stations[code];
        return {name, point};
    });
    let distance = 0;
    stops.forEach((stop,i) => {
        if (i) {
            const prev = stops[i-1].point;
            distance += Math.hypot(stop.point[0]-prev[0], stop.point[1]-prev[1]);
        }
        stop.distance = distance;
        const row = document.createElement("button");
        row.type = "button";
        row.className = "list-group-item list-group-item-action d-flex justify-content-between bg-transparent text-light border-secondary";
        row.textContent = (i+1) + ". " + stop.name;
        stop.time = document.createElement("span");
        row.append(stop.time);
        get("railStops").append(row);
        stop.row = row;
    });
    stops.forEach(s => s.fraction = s.distance / distance);

    const date = get("detailDepartureDate");
    const play = get("railPlay"), seek = get("railSeek");
    const clock = new Intl.DateTimeFormat("vi-VN", {timeZone:"Asia/Ho_Chi_Minh",hour:"2-digit",minute:"2-digit",hourCycle:"h23"});
    const day = new Intl.DateTimeFormat("vi-VN", {timeZone:"Asia/Ho_Chi_Minh",day:"2-digit",month:"2-digit"});
    let departure, mode, progress = 0, epoch, marker, trail;
    function render() {
        const next = stops.findIndex(s => s.fraction > progress);
        const remaining = Math.ceil(minutes*(1-progress));
        const label = mode === "clock" ? "Theo lịch" : mode === "run" ? "Đang chạy thử" : "Tạm dừng";
        const status = next < 0 ? "Đã đến " + stops.at(-1).name :
            (mode === "clock" && Date.now() < departure ? "Chưa khởi hành · " + day.format(departure) + " " + start + " · " : "") +
            "Ga kế tiếp " + stops[next].name + " · Còn " + Math.floor(remaining/60) + " giờ " + remaining%60 + " phút đi tàu";
        get("railStatus").textContent = label + " · " + status;
        seek.value = Math.round(progress*1000);
        get("railPercent").textContent = Math.floor(progress*100) + "%";
        play.textContent = mode === "run" ? "Tạm dừng" : progress > 0 && progress < 1 ? "Tiếp tục chạy thử" : "Chạy thử 60 giây";
        stops.forEach((s,i) => {
            s.row.classList.toggle("fw-bold",i === next);
            s.time.className = i === next ? "text-warning" : s.fraction <= progress ? "text-success" : "";
        });
        if (!marker) return;
        const index = next < 0 ? stops.length-1 : next;
        const a = stops[index-1], b = stops[index];
        const ratio = (progress-a.fraction)/(b.fraction-a.fraction);
        const point = a.point.map((x,i) => x+(b.point[i]-x)*ratio);
        marker.setLatLng(point);
        trail.setLatLngs([...stops.slice(0,index).map(s => s.point), point]);
    }
    function tick() {
        if (mode === "pause") return;
        progress = mode === "run" ? (performance.now()-epoch)/60000 : (Date.now()-departure)/(minutes*60000);
        progress = Math.min(1, Math.max(0,progress));
        if (progress === 1 && mode === "run") mode = "pause";
        render();
    }
    function sync() {
        departure = Date.parse((date.value || date.defaultValue)+"T"+start+":00+07:00");
        stops.forEach(s => {
            const time = departure + Math.round(minutes*s.fraction)*60000;
            s.time.textContent = clock.format(time)+" · "+day.format(time);
            if (s.pin) s.pin.setTooltipContent(s.name+" · "+s.time.textContent);
        });
        get("railNote").textContent = "Tuyến và giờ qua ga ước tính theo thời lượng "+duration+". "+
            (clock.format(departure+minutes*60000) !== end ? "Giờ đến trên vé ("+end+") khác giờ mô phỏng. " : "") +
            (marker ? "Chọn ga để xem trên bản đồ." : "Bản đồ chưa tải được.");
        mode = "clock";
        tick();
    }
    play.onclick = () => {
        if (mode === "run") mode = "pause";
        else {
            if (progress === 1) progress = 0;
            epoch = performance.now()-progress*60000;
            mode = "run";
        }
        render();
    };
    seek.oninput = () => { mode = "pause"; progress = seek.value/1000; render(); };
    get("railReset").onclick = () => { seek.value = 0; seek.oninput(); };
    get("railClock").onclick = sync;
    date.addEventListener("change",sync);
    if (window.L) {
        get("railMap").hidden = false;
        const map = L.map("railMap",{scrollWheelZoom:false});
        L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png",{
            attribution:'&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>'
        }).addTo(map);
        const line = L.polyline(stops.map(s => s.point),{color:"#234a80",weight:5,dashArray:"6 8"}).addTo(map);
        trail = L.polyline([],{color:"#00866b",weight:5}).addTo(map);
        const fit = () => map.fitBounds(line.getBounds(),{padding:[32,32]});
        fit();
        stops.forEach(s => {
            s.pin = L.circleMarker(s.point,{radius:6,color:"#173961",fillColor:"#fff",fillOpacity:1}).addTo(map).bindTooltip(s.name);
            s.row.onclick = () => { map.panTo(s.point); s.pin.openTooltip(); };
        });
        marker = L.marker(stops[0].point,{interactive:false,icon:L.divIcon({
            className:"",iconSize:[36,36],html:'<div style="background:#ffca28;border:3px solid white;border-radius:50%;text-align:center;font-size:20px;box-shadow:0 2px 9px #1238">🚆</div>'
        })}).addTo(map);
        get("railReset").addEventListener("click",fit);
    } else stops.forEach(s => s.row.disabled = true);
    sync();
    setInterval(() => { if (mode === "run") tick(); },100);
    setInterval(() => { if (mode === "clock") tick(); },10000);
})();
