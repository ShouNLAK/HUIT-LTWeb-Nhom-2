(() => {
    "use strict";
    const get = id => document.getElementById(id);
    const host = get("coachScene"), select = get("coachType"), spin = get("coachSpin"), zoom = get("coachZoom");
    const T = window.THREE;
    let renderer;
    try {
        renderer = new T.WebGLRenderer({antialias:true});
    } catch {
        host.style.height = "auto";
        host.textContent = "Trình duyệt chưa hỗ trợ WebGL. Hãy bật tăng tốc đồ họa để xem toa 360°.";
        select.disabled = spin.disabled = zoom.disabled = get("coachHome").disabled = true;
        return;
    }
    renderer.setPixelRatio(Math.min(devicePixelRatio,2));
    host.append(renderer.domElement);
    const scene = new T.Scene(), camera = new T.PerspectiveCamera(78,1,0.025,60);
    scene.background = new T.Color(0xb6e4ff);
    scene.add(new T.HemisphereLight(0xfff9ec,0xb1c4d3,1.85));
    const sun = new T.DirectionalLight(0xffedd5,1.65);
    sun.position.set(4,7,-2);
    scene.add(sun);
    const cube = new T.BoxGeometry(), paint = new T.MeshStandardMaterial({roughness:0.78});
    const unit = new T.Object3D();
    let coach, yaw, pitch, dragging, auto = false;
    function build() {
        if (coach) { scene.remove(coach); coach.dispose(); }
        const boxes = [];
        function box(x,y,z,w,h,d,color,angle=0) {
            unit.position.set(x,y,z);
            unit.scale.set(w,h,d);
            unit.rotation.set(angle,0,0);
            unit.updateMatrix();
            boxes.push([unit.matrix.clone(),new T.Color(color)]);
        }
        const beds = Number(select.value), vip = select.value === "vip";
        const wood = beds === 2 ? 0x8d4e30 : 0xb87748;
        const fabric = vip ? 0x8e3941 : 0x175278;
        const length = beds ? 1.35 : 5.6;
        const steel = 0x526676, ivory = 0xf5ead6, gold = 0xdba350;
        // Coordinates in metres, with the aisle along the Z axis.
        box(0,0,0,3,.08,length*2,0x354658);
        box(0,.046,0,.64,.01,length*2,0x214558);
        box(0,2.51,0,3,.06,length*2,ivory);
        for (const s of [-1,1]) {
            box(.29*s,.055,0,.014,.005,length*2,gold);
            box(.62*s,2.46,0,.14,.04,length*2,0xfffbd6);
            box(0,1.25,length*s,3,2.5,.06,wood);
            box(0,1.1,(length-.05)*s,.91,2.2,.04,steel);
            box(0,1.1,(length-.08)*s,.83,2.14,.04,ivory);
            box(0,1.54,(length-.11)*s,.58,.78,.03,0x37627a);
            box(.32,1,(length-.12)*s,.12,.04,.05,gold);
            box(0,2.32,(length-.05)*s,.52,.12,.035,0x184655);
            box(1.46*s,.45,0,.08,.9,length*2,wood);
            box(1.46*s,2.18,0,.08,.68,length*2,ivory);
            box(1.41*s,.91,0,.16,.06,length*2,steel);
            box(1.41*s,1.85,0,.12,.06,length*2,steel);
            // Sky, distant hills and fields seen through the window openings.
            box(6*s,.35,0,.1,1.5,42,0x76ae71);
            for(let j=-14;j<=14;j++) {
                box(10*s,.4,j*1.5,.2,2.5,2.5,0x679698,Math.sin(j)*.8);
                box(7*s,.4,j*1.5,.2,1.8,2.5,0x487b70,.65);
            }
            const bays = beds ? 1 : 7;
            for(let i=0;i<=bays;i++) {
                const z = length*(2*i/bays-1);
                box(1.46*s,1.37,z,.1,1,.16,ivory);
                for(let k=0;k<4;k++)
                    box(1.36*s,1.39,z+k*.043,.07,1.02,.045,k%2 ? 0x376175 : 0x52869a);
            }
            if (beds) {
                const levels = beds/2;
                for(let i=0;i<levels;i++) {
                    const y = .39+i*(levels===3?.75:1.02);
                    box(.92*s,y,0,1.04,.12,2.48,wood);
                    box(.92*s,y+.105,0,1,.1,2.4,ivory);
                    box(.92*s,y+.18,-.37,1,.075,1.55,0x286e79);
                    box(.92*s,y+.223,.32,1,.016,.09,gold);
                    box(.92*s,y+.225,.86,.78,.15,.43,0xfff9eb);
                    if (i) {
                        box(.41*s,y+.33,.64,.035,.04,1.09,steel);
                        for(const z of [.12,1.16]) box(.41*s,y+.17,z,.035,.34,.035,steel);
                    }
                }
                if(levels>1) {
                    for(const z of [-1.1,-.72]) box(.38*s,1,z,.035,1.96,.035,steel);
                    for(let j=1;j<7;j++) box(.38*s,j*.29,-.91,.045,.032,.38,steel);
                }
            } else {
                box(1.16*s,2.01,0,.59,.06,length*2,steel);
                box(.88*s,2.06,0,.04,.1,length*2,gold);
                const seats = vip && s===1 ? [1.04] : [.59,1.105];
                for (let j=-4;j<=4;j++) for(const x of seats) {
                    const z = j*1.14;
                    box(x*s,.24,z,.3,.39,.35,steel);
                    box(x*s,.49,z,.47,.14,.54,fabric);
                    box(x*s,.93,z+.29,.47,.96,.14,fabric,.12);
                    box(x*s,1.31,z+.33,.34,.25,.16,ivory,.12);
                    box(x*s,.98,z+.38,.35,.24,.035,0x8194a0,.12);
                    for(const side of [-1,1]) box(x*s+side*.234,.68,z,.047,.065,.56,steel);
                }
            }
        }
        coach = new T.InstancedMesh(cube,paint,boxes.length);
        boxes.forEach(([matrix,color],i) => { coach.setMatrixAt(i,matrix); coach.setColorAt(i,color); });
        scene.add(coach);
        camera.position.set(0,beds?1.31:1.47,beds?.82:2.1);
        reset();
    }
    function draw() {
        camera.rotation.set(pitch,yaw,0,"YXZ");
        camera.fov = +zoom.value;
        camera.updateProjectionMatrix();
        renderer.render(scene,camera);
    }
    function stop() { auto = false; spin.textContent = "Tự xoay"; }
    function reset() {
        stop();
        yaw = 0;
        pitch = -.13;
        zoom.value = 78;
        draw();
    }
    function rotate(dx,dy) {
        yaw += dx;
        pitch = Math.max(-1.45,Math.min(1.45,pitch+dy));
        draw();
    }
    host.onpointerdown = e => {
        stop();
        host.setPointerCapture(e.pointerId);
        dragging = [e.clientX,e.clientY];
    };
    host.onlostpointercapture = () => { dragging = null; };
    host.onpointermove = e => {
        if(!dragging || !host.hasPointerCapture(e.pointerId)) return;
        rotate((e.clientX-dragging[0])*.006,(e.clientY-dragging[1])*.006);
        dragging = [e.clientX,e.clientY];
    };
    host.onkeydown = e => {
        const step = {ArrowLeft:[.13,0],ArrowRight:[-.13,0],ArrowUp:[0,.1],ArrowDown:[0,-.1]}[e.key];
        if(step) { e.preventDefault(); stop(); rotate(...step); }
    };
    spin.onclick = () => {
        if(auto) return stop();
        spin.textContent = "Dừng xoay";
        auto = true;
        let last = performance.now();
        function frame(now) {
            if(!auto) return;
            rotate(Math.min(60,now-last)*.00032,0);
            last = now;
            requestAnimationFrame(frame);
        }
        requestAnimationFrame(frame);
    };
    new IntersectionObserver(entries => { if(!entries[0].isIntersecting) stop(); }).observe(host);
    new ResizeObserver(() => {
        camera.aspect = host.clientWidth / host.clientHeight;
        renderer.setSize(host.clientWidth,host.clientHeight);
        draw();
    }).observe(host);
    select.onchange = build;
    get("coachHome").onclick = reset;
    zoom.oninput = draw;
    build();
})();
