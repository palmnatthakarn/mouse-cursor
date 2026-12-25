/* cat-cursor.js - สัตว์ตัวจิ๋ววิ่งตามเมาส์ (แมว หมา กระต่าย นก) ไม่ต้องใช้ไลบรารีหรือไฟล์ภาพ
   <script src="cat-cursor.js" data-coat="samsi" data-scale="1" data-sound="off"></script>
   แต่งเอง: data-custom='{"kind":"dog","fur":"#ffe0b0","pattern":"spot","mark":"#c98a5a","hat":"bow"}'
   ใส่ data-manual ถ้าต้องการเรียก CatCursor.start({...}) เอง */
(() => {
  'use strict';
  // แต่ละตัวคือค่าแต่งตัวชุดเดียวกับที่ผู้ใช้ปรับเองได้ (set({ custom: {...} }))
  const PRESETS = {
    samsi: { name: 'สามสี', kind: 'cat', fur: '#fffaf1', pattern: 'patch', mark: '#f7ab62', mark2: '#5b4d58', eye: '#8fcf6d', collar: '#ef5b62' },
    som: { name: 'ส้ม', kind: 'cat', fur: '#ffcf94', pattern: 'stripe', mark: '#f0a055', ear: '#f9b56b', paw: '#fff4e2', eye: '#e9a13b', collar: '#4fa8a0' },
    manee: { name: 'ขาวมณี', kind: 'cat', fur: '#fffdfb', eye: '#69bdf0', eye2: '#f3b843', collar: '#8d7be0' },
    dam: { name: 'แมวดำ', kind: 'cat', fur: '#3b3644', paw: '#4a4455', eye: '#ffcb45', collar: '#ff7d9c' },
    siam: { name: 'วิเชียรมาศ', kind: 'cat', fur: '#fbeed9', pattern: 'mask', mark: '#76564b', eye: '#6ec4f5', collar: '#ef5b62' },
    korat: { name: 'โคราช', kind: 'cat', fur: '#a9b7c6', ear: '#93a3b5', paw: '#c3ceda', eye: '#b4e36a', collar: '#ffc24d' },
    suphalak: { name: 'ศุภลักษณ์', kind: 'cat', fur: '#bb7850', ear: '#9a5c3b', paw: '#d0946b', eye: '#ffd257', collar: '#3fb09f' },
    shiba: { name: 'ชิบะ', kind: 'dog', ears: 'pointy', fur: '#f2ac66', pattern: 'cheek', mark: '#fff6e8', ear: '#e79a50', paw: '#fff6e8', eye: '#a8642c', collar: '#3d9c8f' },
    golden: { name: 'โกลเด้น', kind: 'dog', fur: '#fbdca4', ear: '#eebb72', paw: '#fff1d6', eye: '#a8642c', collar: '#e8555c' },
    beagle: { name: 'บีเกิล', kind: 'dog', fur: '#fffaf1', pattern: 'saddle', mark: '#d08a52', mark2: '#54464c', ear: '#b87443', eye: '#a8642c', collar: '#4b8fd6' },
    snow: { name: 'กระต่ายขาว', kind: 'rabbit', fur: '#fffcfa', eye: '#f27f92', collar: '#7fb8ea' },
    latte: { name: 'หูตก', kind: 'rabbit', ears: 'lop', fur: '#e6c7a8', ear: '#cfa580', paw: '#fff4e6', eye: '#8f5f3c', collar: '#f08fa5' },
    panda: { name: 'แต้มดำ', kind: 'rabbit', fur: '#fffaf4', pattern: 'patch', mark: '#6d6270', mark2: '#6d6270', eye: '#7fb6e8', collar: '#f3b843' },
    chick: { name: 'ลูกเจี๊ยบ', kind: 'bird', fur: '#ffe27a', ear: '#ffd04f', paw: '#ff9d4a', eye: '#a86a2c', collar: '#ef5b62' },
    bluebird: { name: 'นกฟ้า', kind: 'bird', fur: '#8fcdf0', pattern: 'cheek', mark: '#fffaf1', ear: '#5fa9dc', paw: '#ffb04a', eye: '#4a83b8', collar: '#ffc24d' },
    parrot: { name: 'นกแก้ว', kind: 'bird', fur: '#8fd48a', ear: '#4fb27a', pattern: 'mask', mark: '#ff9a7a', paw: '#f2745f', eye: '#e2a13b', collar: '#8d7be0' }
  };
  const KINDS = {
    cat: { ears: 'pointy', say: 'เหมียว!' }, dog: { ears: 'floppy', say: 'โฮ่ง!' }, rabbit: { ears: 'long', say: 'ฟุดฟิด!' },
    bird: { ears: 'tuft', say: 'จิ๊บๆ!' }
  };
  const EARS = ['pointy', 'floppy', 'round', 'long', 'lop', 'tuft', 'none'];
  const PATTERNS = ['plain', 'patch', 'stripe', 'spot', 'mask', 'cheek', 'saddle'];
  const HATS = ['none', 'bow', 'flower', 'crown'];

  const rgb = h => [1, 3, 5].map(i => parseInt(h.slice(i, i + 2), 16));
  const mix = (a, b, t) => { const A = rgb(a), B = rgb(b); return '#' + A.map((v, i) => Math.round(v + (B[i] - v) * t).toString(16).padStart(2, '0')).join(''); };
  const light = h => { const [r, g, b] = rgb(h); return (r * .3 + g * .59 + b * .11) / 255; };

  // ค่าแต่งตัว -> ชุดสีและลายที่ใช้วาด ค่าที่ผิดรูปแบบจะถูกแทนด้วยค่าเริ่มต้น
  function make(o = {}) {
    const hex = (v, d) => /^#[0-9a-f]{6}$/i.test(v) ? v : d, one = (v, list, d) => list.includes(v) ? v : d;
    const kind = one(o.kind, Object.keys(KINDS), 'cat'), fur = hex(o.fur, '#fffaf1'), pattern = one(o.pattern, PATTERNS, 'plain');
    const m = hex(o.mark, '#f7ab62'), m2 = hex(o.mark2, ['patch', 'saddle'].includes(pattern) ? (light(m) < .4 ? '#f7ab62' : '#5b4d58') : m), dark = light(fur) < .35, eye = hex(o.eye, '#8fcf6d');
    const ear = o.ear ? hex(o.ear, fur) : null, paw = hex(o.paw, pattern === 'mask' && kind !== 'bird' ? m : kind === 'bird' ? '#ff9d4a' : fur);
    const mask = light(m) < .5, C = {
      kind, fur, paw, pattern, ears: one(o.ears, EARS, KINDS[kind].ears), hat: one(o.hat, HATS, 'none'), say: KINDS[kind].say,
      ear: ear ? [ear, ear] : pattern === 'patch' ? [m, m2] : pattern === 'mask' && kind !== 'bird' ? [m, m] : [fur, fur],
      eye: o.eye2 ? [eye, hex(o.eye2, eye)] : eye, glow: dark, collar: hex(o.collar, '#ef5b62'),
      line: dark ? 'rgba(150,138,176,.55)' : `rgba(${rgb(mix(fur, '#5a2540', .62))},.36)`,
      ink: dark ? '#1d1924' : '#3a2a35', lid: dark ? '#ffe3a1' : null, blush: hex(o.blush, dark ? '#ff8297' : '#ff9fa8'),
      nose: dark ? '#f2939f' : mix(mix(fur, '#f07f8c', .8), '#e8707c', .3),
      lip: dark || (pattern === 'mask' && mask) ? '#fbeee0' : null, whisker: dark ? 'rgba(235,225,245,.5)' : 'rgba(90,60,70,.4)', marks: [], spots: []
    };
    const both = f => [-1, 1].flatMap(f), PI = Math.PI;
    if (paw !== fur && !['mask', 'cheek'].includes(pattern) && kind !== 'bird') C.muzzle = paw;
    C.wrap = pattern === 'patch' || pattern === 'saddle'; // แต้มใหญ่ต้องโอบผิวโค้งจนสุดขอบตัว
    if (pattern === 'patch' && kind === 'dog') { // แต้มรอบตาต่อกับหู เว้นแถบกลางหน้า แล้วมีสีต่อเนื่องที่ไหล่ สะโพก ขา หาง
      C.marks = [[-1.02, .36, 15, 17, m], [1.04, .4, 14.5, 16.5, m2], [-2.5, .3, 15, 15, m], [2.6, .05, 9, 10, m2]];
      C.spots = [['r', Math.PI, 1.15, 13, 12, m2], ['r', -1.75, .3, 12, 12, m2], ['c', 1.55, .35, 11, 11, m], ['r', 1.9, .1, 6, 6, m]];
      C.legs = { bl: m2, fr: m };
      C.eyes = [m, m2].map(c => light(c) < .42 ? mix(c, fur, .7) : null); // ขอบตาอ่อนบนแต้มสีเข้ม
    } else if (pattern === 'patch') {
      C.marks = [[-.95, .85, 13, 12, m], [1, .9, 12, 12, m2], [2.7, .3, 13, 14, m]];
      C.spots = [['c', -1.5, .5, 8, 7, m], ['r', 1.5, .5, 9, 8, m2], ['r', -2, .8, 8, 7, m2], ['c', 1.4, .7, 5, 5, m]];
    } else if (pattern === 'stripe') {
      C.marks = [[0, .95, 1.7, 5, m], [PI, .6, 2, 7, m], ...both(s => [[s * .34, .92, 1.5, 4, m], [s * 1.5, .1, 5, 1.6, m], [s * 1.5, -.2, 4, 1.5, m], [s * 2.7, .6, 1.7, 5, m]])];
      C.spots = both(s => [['c', s * 1.5, .5, 1.7, 7, m], ['r', s * 1.5, .5, 1.7, 8, m], ['r', s * 2.17, .5, 1.6, 7, m]]);
    } else if (pattern === 'spot') {
      C.marks = [[.25, .95, 2.6, 2.6, m], [-.5, .8, 1.9, 1.9, m], [PI, .3, 3, 3, m], ...both(s => [[s * 1.5, .5, 2.8, 2.8, m], [s * 2.2, 0, 2.6, 2.6, m]])];
      C.spots = both(s => [['c', s * 1.3, .5, 2.4, 2.4, m], ['r', s * 1.6, .7, 3, 3, m], ['r', s * 2.2, .1, 2.4, 2.4, m]]);
    } else if (pattern === 'mask') C.marks = [[0, -.3, 15, 10.5, mix(m, fur, .45)], [0, -.36, 11, 8, mix(m, fur, .15)]];
    else if (pattern === 'cheek') {
      C.marks = [[0, -.55, 13, 8, m], ...both(s => [[s * .62, -.5, 10, 8, m], [s * .4, .42, 2.8, 1.8, m]])];
      C.spots = [['c', 0, -.1, 9, 10, m]];
    } else if (pattern === 'saddle') {
      C.marks = [...both(s => [[s * .95, .42, 12, 15, m]]), [PI, .3, 18, 17, m]];
      C.spots = [['r', PI, 1.2, 12, 13, m2], ['c', PI, 1.3, 9, 11, m2]];
    }
    C.tail = pattern === 'patch' && kind === 'dog' ? [m2, m2, m2, m2, fur, fur] : pattern === 'patch' ? [m2, m2, m2, m, m, m, fur, fur] : pattern === 'stripe' ? [fur, m] : pattern === 'mask' && kind !== 'bird' ? [m]
      : pattern === 'saddle' ? [m2, m2, m2, m2, fur, fur, fur, fur] : pattern === 'cheek' && kind === 'dog' ? [fur, fur, fur, fur, m, m] : [kind === 'rabbit' ? mix(fur, '#ffffff', .55) : C.ear[0]];
    C.top = C.ears === 'long' ? 17 : C.hat === 'crown' ? 9 : 0;
    return C;
  }
  let C = null;
  const configOf = o => o.custom && typeof o.custom === 'object' ? o.custom : PRESETS[o.coat] || PRESETS.samsi;
  const TAU = Math.PI * 2, SIN = 0.42, COS = 0.907, SIZE = 280, AX = 140, AY = 190, HEAD = 21;
  const DUR = { left: .4, right: .4, both: .6, meow: 1.3, purr: 2.2, dizzy: 3.4, copy: 1.1, cut: 1.1, paste: .9, catch: 1 };
  const WORDS = { copy: 'ก๊อปแล้ว!', cut: 'ตัดแล้ว!', paste: 'วางแล้ว!', catch: 'งับ!' };
  const HOLD = new Set(['meow', 'purr', 'dizzy', 'sleep']); // ท่าที่แมวหยุดอยู่กับที่

  const STAND = {
    cx: 5, cz: 15, rx: -8, rz: 15, hx: 8, hy: 0, hz: 37, hp: 0, hr: 0, hw: 0,
    flx: 8, fly: -6, flz: 5, frx: 8, fry: 6, frz: 5,
    blx: -10, bly: -6.5, blz: 5, brx: -10, bry: 6.5, brz: 5,
    ta: 1.05, tc: .2, ts: .25, eye: 1, mouth: 0
  };
  const KEYS = Object.keys(STAND);
  const pose = o => ({ ...STAND, ...o });
  const SIT = pose({ cx: 3, cz: 16, rx: -4, rz: 13, hx: 6, hz: 38, flx: 11, fly: -5, frx: 11, fry: 5,
    blx: 5, bly: -12, brx: 5, bry: 12, ta: .1, tc: .16, ts: .35 });
  const SLEEP = pose({ cx: 2, cz: 11, rx: -9, rz: 12, hx: 9, hy: 3, hz: 22, hr: .16, hp: .15,
    flx: 12, fly: -12, flz: 4, frx: 14, fry: 12, frz: 4, blx: -7, bly: -11, blz: 4, brx: -7, bry: 11, brz: 4,
    ta: -.12, tc: 0, ts: .9, eye: 0 });
  const CROUCH = pose({ cx: 4, cz: 11, rx: -11, rz: 18, hx: 11, hz: 25, flx: 27, fly: -9, frx: 27, fry: 9, ta: 1.3, ts: .6 });
  const BALL = pose({ cx: 1, cz: 17, rx: -4, rz: 16, hx: 3, hz: 20, hp: .6, flx: 14, fly: -8, flz: 6, frx: 14, fry: 8, frz: 6,
    blx: 2, bly: -9, blz: 4, brx: 2, bry: 9, brz: 4, ta: -.9, tc: -.35, ts: 0 });
  const FLOP = pose({ hx: 12, hz: 32, flx: 16, flz: 8, frx: 16, frz: 8, blx: -17, blz: 7, brx: -17, brz: 7, ta: .2, ts: .3 });

  const clamp = (v, a, b) => Math.max(a, Math.min(b, v));
  const ease = (k, dt) => 1 - Math.exp(-k * dt);
  const turn = (a, b) => Math.atan2(Math.sin(b - a), Math.cos(b - a));

  let opt, S = null, audio = null;

  const fresh = (x, y) => ({ perch: null, zoom: 1, dpr: 0, x, y: y + 24, mx: x + 60, my: y, vx: 0, vy: 0, dir: .5, dirV: 0, aim: .5, front: .95, walk: 0, speed: 0, gait: 0, run: 0, sit: true, settle: true, lag: 0, lift: 0, fly: 0, carry: 0, dnd: false, hold: 0, twin: 0, squash: 0, pl: 0, pr: 0, up: 0,
      b: { ...SIT }, p: { ...SIT }, act: null, t: 0, idle: 0, flip: 0, flipV: 0, flipTo: 0, roll: 0, wheel: 0, wdir: 1, down: null, drag: false,
      load: false, blink: 3, rev: [], lx: null, sx: 0, extX: x, extT: 0, nap: null, last: performance.now(), raf: 0 });

  function init(o) {
    opt = { coat: 'samsi', scale: 1, sound: false, volume: .6, gap: 54, hideNative: true, sitAfter: 2.5, sleepAfter: 8, ...o };
    C = make(configOf(opt));
    const layer = 'position:fixed;left:0;top:0;pointer-events:none;z-index:2147483646;will-change:transform;';
    const cv = document.createElement('canvas');
    cv.setAttribute('aria-hidden', 'true');
    cv.style.cssText = layer + `width:${SIZE}px;height:${SIZE}px`;
    const dot = document.createElement('div');
    dot.setAttribute('aria-hidden', 'true');
    dot.style.cssText = layer + 'width:10px;height:10px;margin:-7px 0 0 -7px;border:2px solid #fff;border-radius:50%;box-shadow:0 1px 4px #0006;opacity:0';
    const css = document.createElement('style');
    css.textContent = '@media (pointer:fine){html.cat-cursor-on,html.cat-cursor-on *{cursor:none!important}' +
      'html.cat-cursor-on :is(input:not([type=range],[type=color],[type=checkbox],[type=radio],[type=button],[type=submit]),textarea,[contenteditable]){cursor:text!important}}';
    document.head.append(css);
    document.body.append(cv, dot);
    if (opt.hideNative) document.documentElement.classList.add('cat-cursor-on');
    const x = innerWidth / 2, y = innerHeight / 2;
    S = { ...fresh(x, y), cv, dot, css, g: cv.getContext('2d') };
    // ค่าสปริงของท่าเก็บเป็น non-enumerable เพื่อให้วนเฉพาะค่าท่า
    for (const n of KEYS) Object.defineProperty(S.b, n + '_v', { value: 0, writable: true });
    listen(true);
    S.raf = requestAnimationFrame(frame);
  }

  /* ---------- input ---------- */
  function move(e) {
    S.mx = e.clientX; S.my = e.clientY;
    S.dot.style.opacity = +!S.perch;
    S.dot.style.transform = `translate(${S.mx}px,${S.my}px)`;
    if (S.nap) { // ขยับนิดเดียวยังไม่ตื่น
      if (Math.hypot(S.mx - S.nap.x, S.my - S.nap.y) < 40) return;
      S.nap = null; S.act = null;
    }
    S.idle = Math.min(S.idle, S.sit ? opt.sitAfter : 0);
    if (S.down && Math.hypot(S.mx - S.down.x, S.my - S.down.y) > 8) S.drag = true;
    if (S.perch) { S.lx = null; S.rev = []; } else shake(e.clientX);
  }
  // เขย่า = กลับทิศซ้ายขวา 5 ครั้งใน 1 วินาที ใช้ความเร็วเฉลี่ยแยกเบากับแรง
  function shake(x) {
    const now = performance.now();
    if (S.lx === null) { S.lx = S.extX = x; S.extT = now; return; }
    const d = Math.sign(x - S.lx);
    if (d && S.sx && d !== S.sx) {
      const amp = Math.abs(S.lx - S.extX);
      if (amp > 18) S.rev.push({ t: now, v: amp / Math.max(8, now - S.extT) });
      S.extX = S.lx; S.extT = now;
    }
    if (d) S.sx = d;
    S.lx = x;
    S.rev = S.rev.filter(r => now - r.t < 1000);
    if (S.rev.length >= 5 && !S.drag && !(S.act && HOLD.has(S.act.name))) {
      const v = S.rev.reduce((a, r) => a + r.v, 0) / S.rev.length;
      S.rev = [];
      play(v > 1.7 ? 'dizzy' : 'purr');
    }
  }
  function press(e) {
    move(e);
    S.down = { x: e.clientX, y: e.clientY };
    if (!S.perch && !(S.act && HOLD.has(S.act.name))) play(['left', 'both', 'right'][e.button] || 'left');
  }
  function release() { if (S) { S.down = null; S.drag = false; } }
  // ระหว่างลากไฟล์หรือรูปแบบเนทีฟ เบราว์เซอร์ส่งแค่ dragover ไม่ส่ง pointermove
  function dragOver(e) {
    if (!S.dnd) { S.dnd = true; S.act = null; S.nap = null; }
    S.lx = null; S.rev = []; move(e); S.dot.style.opacity = 0;
  }
  function dragStop(e) {
    if (!S.dnd || (e.type === 'dragleave' && e.relatedTarget)) return;
    S.dnd = false; release();
    if (e.type === 'drop') play('catch');
  }
  const clipboard = e => { if (!(S.act && S.act.t < .1)) play(e.type); }; // หน้าเว็บสั่งท่าเองไปแล้วก็ไม่ซ้ำ
  function wheel(e) {
    if (!e.deltaY || S.perch) return;
    S.nap = null; S.idle = 0; S.wheel = .3; S.wdir = Math.sign(e.deltaY);
    if (S.act && S.act.name === 'sleep') S.act = null;
  }
  function leave() { S.dot.style.opacity = 0; }
  const EVENTS = [['pointermove', move], ['pointerdown', press], ['pointerup', release], ['pointercancel', release], ['dragover', dragOver], ['dragleave', dragStop], ['drop', dragStop], ['dragend', dragStop], ['copy', clipboard], ['cut', clipboard], ['paste', clipboard], ['blur', release], ['wheel', wheel]];
  function listen(on) {
    const f = on ? 'addEventListener' : 'removeEventListener';
    EVENTS.forEach(([n, h]) => window[f](n, h, { passive: true, capture: true }));
    document.documentElement[f]('pointerleave', leave);
  }

  function play(name) {
    if (S && name === 'roll') { S.act = S.nap = null; S.idle = 0; S.wheel = 1; S.wdir = 1; return; }
    if (!S || !(name in DUR || name === 'sleep')) return;
    S.act = { name, t: 0 };
    S.idle = Math.min(S.idle, S.sit ? opt.sitAfter : 0);
    S.nap = name === 'sleep' ? { x: S.mx, y: S.my } : null;
    if (name === 'meow') meow();
    if (name === 'purr') purr();
  }

  /* ---------- sound (สังเคราะห์สด) ---------- */
  function ac() {
    if (!opt.sound || opt.volume <= 0) return null;
    audio = audio || new (window.AudioContext || window.webkitAudioContext)();
    if (audio.state === 'suspended') audio.resume();
    return audio;
  }
  function meow() {
    const a = ac(); if (!a) return;
    if (C.kind !== 'cat') return voice(a);
    const t = a.currentTime + .02, o = a.createOscillator(), f = a.createBiquadFilter(), g = a.createGain();
    o.type = 'sawtooth';
    o.frequency.setValueAtTime(480, t);
    o.frequency.linearRampToValueAtTime(760, t + .18);
    o.frequency.linearRampToValueAtTime(430, t + .7);
    f.type = 'bandpass'; f.Q.value = 3;
    f.frequency.setValueAtTime(700, t);
    f.frequency.linearRampToValueAtTime(2100, t + .25);
    f.frequency.linearRampToValueAtTime(800, t + .7);
    g.gain.setValueAtTime(0, t);
    g.gain.linearRampToValueAtTime(opt.volume * .5, t + .1);
    g.gain.linearRampToValueAtTime(0, t + .72);
    o.connect(f).connect(g).connect(a.destination);
    o.start(t); o.stop(t + .75);
  }
  function voice(a) { // [คลื่น, เริ่ม, ยาว, ความถี่ต้น, ความถี่ปลาย, ความดัง]
    const t0 = a.currentTime + .02;
    const notes = { dog: [['sawtooth', 0, .13, 520, 210, .35], ['sawtooth', .24, .16, 560, 200, .4]], rabbit: [['triangle', 0, .07, 900, 1300, .3], ['triangle', .12, .07, 1000, 1400, .3], ['triangle', .24, .09, 950, 1500, .3]],
      bird: [['sine', 0, .09, 2300, 3500, .3], ['sine', .14, .09, 2500, 3700, .3], ['sine', .3, .13, 3500, 2500, .3]] }[C.kind];
    const env = (t, len, v) => { const g = a.createGain(); g.gain.setValueAtTime(0, t); g.gain.linearRampToValueAtTime(v * opt.volume, t + Math.min(.02, len / 3)); g.gain.linearRampToValueAtTime(0, t + len); g.connect(a.destination); return g; };
    notes.forEach(([type, at, len, f0, f1, v]) => {
      const o = a.createOscillator(), f = a.createBiquadFilter(); o.type = type; f.type = 'lowpass'; f.frequency.value = type === 'sawtooth' ? 1400 : 8000;
      o.frequency.setValueAtTime(f0, t0 + at); o.frequency.exponentialRampToValueAtTime(f1, t0 + at + len);
      o.connect(f).connect(env(t0 + at, len, v)); o.start(t0 + at); o.stop(t0 + at + len + .02);
    });
  }
  function purr() {
    const a = ac(); if (!a) return;
    const t = a.currentTime, o = a.createOscillator(), f = a.createBiquadFilter(), g = a.createGain();
    o.type = 'sawtooth'; o.frequency.value = 27;
    f.type = 'lowpass'; f.frequency.value = 320;
    g.gain.setValueAtTime(0, t);
    g.gain.linearRampToValueAtTime(opt.volume * .6, t + .3);
    g.gain.linearRampToValueAtTime(0, t + 2.1);
    o.connect(f).connect(g).connect(a.destination);
    o.start(t); o.stop(t + 2.2);
  }

  /* ---------- update ---------- */
  // สปริงหน่วงพอดี (critically damped) สูตรตรง ไม่แกว่งแม้เฟรมตก
  function spring(o, key, vkey, target, w, dt) {
    const c = o[key] - target, e = Math.exp(-w * dt), t = ((o[vkey] || 0) + w * c) * dt;
    o[vkey] = ((o[vkey] || 0) - w * t) * e;
    o[key] = target + (c + t) * e;
  }
  const smooth = (a, b, v) => { const t = clamp((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };

  function frame(now) {
    const dt = Math.min(.1, Math.max(0, (now - S.last) / 1000)), n = Math.ceil(dt * 120);
    S.last = now;
    for (let i = 0; i < n; i++) update(dt / n); // ก้าวย่อยเท่าๆ กัน ภาพจึงเหมือนเดิมทุกความเร็วจอ
    draw();
    S.raf = requestAnimationFrame(frame);
  }
  function update(dt) {
    S.t += dt; S.idle += dt; S.wheel = Math.max(0, S.wheel - dt);
    if (S.act) {
      S.act.t += dt;
      if (S.act.name !== 'sleep' && S.act.t > DUR[S.act.name]) S.act = null;
    }
    spring(S, 'zoom', 'zoomV', S.perch ? S.perch.zoom : 1, 9, dt);
    if (Math.abs(S.zoom - (S.perch ? S.perch.zoom : 1)) < .004) S.zoom = S.perch ? S.perch.zoom : 1;
    const k = opt.scale * S.zoom, gap = opt.gap * k;
    const dx = S.mx - S.x, dy = S.my - (S.y - 24 * k), dist = Math.hypot(dx, dy) || 1, err = dist - gap;
    const home = S.perch && { x: S.perch.x - S.x, y: S.perch.y - S.y }, far = home ? Math.hypot(home.x, home.y) : 0; // ที่ยืนประจำ
    if (!S.act && !S.load && !home && S.idle > opt.sleepAfter) play('sleep');
    const act = S.act && S.act.name, held = HOLD.has(act), two = act === 'both' || act === 'paste' || act === 'catch', paw = act === 'left' || act === 'right' || two;

    // นั่งแล้วไม่ลุกเพราะเมาส์ขยับนิดเดียว แค่หันหัวมอง
    if (home) S.sit = far < (S.sit ? 14 : 4) && S.speed < 40;
    else if (S.sit ? err > 34 * k || S.drag : (S.load || S.idle > opt.sitAfter) && err < 12 * k && S.speed < 30) S.sit = !S.sit;

    // ตำแหน่ง: เร่งและเบรกแบบมีแรงเฉื่อย
    const W = 9.5, reach = 2400 * 2 / W;
    let pull = 0;
    if (!held && !S.sit) pull = err > 0 ? Math.min(err, reach) : dist < gap * .45 ? dist - gap * .45 : 0;
    const near = home ? Math.min(1, reach / (far || 1)) : 0;
    spring(S, 'x', 'vx', S.x + (home ? home.x * near : dx / dist * pull), W, dt);
    spring(S, 'y', 'vy', S.y + (home ? home.y * near : dy / dist * pull), W, dt);
    S.speed = Math.hypot(S.vx, S.vy);
    const v = S.speed / k;
    spring(S, 'gait', 'gaitV', smooth(10, 90, v), 16, dt);
    spring(S, 'run', 'runV', smooth(260, 900, v), 10, dt);
    if (v > 30) S.idle = Math.min(S.idle, .3);
    // จำกัดจังหวะขา ไม่ให้เร็วเกินที่จอแสดงทัน
    const ahead = S.vx * Math.cos(S.dir) + S.vy * Math.sin(S.dir) < -.3 * S.speed ? -1 : 1;
    S.walk += ahead * 23 * (1 - Math.exp(-v / 230)) * dt;

    // ทิศลำตัว: ตอนยืนนิ่งปล่อยให้หัวหันก่อน ตัวค่อยหันเมื่อมุมต่างมาก
    const look = far > 20 ? Math.atan2(home.y, home.x) : Math.atan2(dy, dx), settle = held || (S.sit && !paw);
    if (settle && !S.settle) S.front = Math.cos(S.dir) >= 0 ? .95 : 2.2;
    S.settle = settle;
    if (settle) S.aim = S.front;
    else if (dist > 24 * k && (S.gait > .25 || Math.abs(turn(S.aim, look)) > .8)) S.aim = look;
    let aim = S.aim;
    if (paw && Math.sin(aim) < .65) aim = Math.cos(aim) >= 0 ? .7 : Math.PI - .7; // หันเฉียงหาคนดู จะได้เห็นอุ้งเท้า
    if (act === 'dizzy' && S.act.t < .9) { S.dirV += (15 - S.dirV) * ease(9, dt); S.dir += S.dirV * dt; }
    else spring(S, 'dir', 'dirV', S.dir + turn(S.dir, aim), paw ? 22 : settle ? 8 : 13, dt);

    // ม้วนตัว: หมุนต่อจนครบรอบในทิศเดิม ไม่ดีดกลับ
    if (S.wheel > 0 && !held) {
      S.flipV += (S.wdir * 11 - S.flipV) * ease(10, dt); S.flip += S.flipV * dt;
      S.flipTo = (S.wdir > 0 ? Math.ceil(S.flip / TAU) : Math.floor(S.flip / TAU)) * TAU;
    } else {
      spring(S, 'flip', 'flipV', S.flipTo, 9, dt);
      if (Math.abs(S.flip - S.flipTo) < .002 && Math.abs(S.flipV) < .02) S.flip = S.flipTo = S.flipV = 0;
    }
    const ball = !held && (S.wheel > 0 || Math.abs(S.flip - S.flipTo) > .9);
    spring(S, 'roll', 'rollV', act === 'dizzy' && S.act.t > .9 && S.act.t < 2.9 ? 1.35 : 0, 11, dt);

    // ท่าหลัก
    let T;
    if (ball) T = { ...BALL };
    else if (act === 'sleep') T = { ...SLEEP };
    else if (act === 'dizzy') T = S.act.t < .9 ? { ...STAND, ts: .6 } : S.act.t < 2.9 ? { ...FLOP } : { ...STAND };
    else if (act === 'meow') { const on = S.act.t < .9; T = { ...SIT, mouth: +on, hp: -.25, eye: +!on }; }
    else if (act === 'purr') T = { ...SIT, eye: 0, hr: Math.sin(S.t * 4) * .18 };
    else if (S.carry || S.dnd) T = { ...STAND, hp: -.12 };
    else if (act === 'copy' || act === 'cut') T = { ...(S.sit ? SIT : STAND), eye: 0 };
    else if (S.drag) T = { ...CROUCH };
    else T = { ...(S.sit ? SIT : STAND) };
    if (!held && !ball && dist > 24 * k) {
      // หันแก้มมาหาคนดูเสมอ จะได้เห็นหน้า ยกเว้นตอนเดินขึ้นไปตรงๆ
      const up = Math.sin(look), low = -1 + 1.62 * smooth(-.97, -.55, up);
      const a = up < low ? (Math.cos(look) >= 0 ? Math.asin(low) : Math.PI - Math.asin(low)) : look;
      const h = turn(S.dir, a);
      T.hw = Math.abs(h) > 2.6 ? 0 : clamp(h, -1.05, 1.05);
    }
    S.blink -= dt;
    if (S.blink < .13) T.eye = 0;
    if (S.blink < 0) S.blink = 2 + Math.random() * 3;
    for (const n in S.b) spring(S.b, n, n + '_v', T[n], n === 'eye' || n === 'mouth' ? 45 : ball ? 22 : 14, dt);

    // น้ำหนักอุ้งเท้าเป็นสปริง คลิกรัวก็ต่อเนื่อง
    const hit = paw && S.act.t < DUR[act] * .5;
    spring(S, 'pl', 'plV', +(hit && act !== 'right'), 26, dt);
    spring(S, 'pr', 'prV', +(hit && act !== 'left'), 26, dt);
    spring(S, 'up', 'upV', +(hit && two), 20, dt);
    const paper = act === 'copy' || act === 'cut';
    spring(S, 'hold', 'holdV', +(S.carry > 0 || S.dnd || (paper && S.act.t < .85)), 20, dt);
    spring(S, 'twin', 'twinV', +(S.carry > 1 || (act === 'copy' && S.act.t > .2 && S.act.t < .85)), 16, dt);
    spring(S, 'lag', 'lagV', clamp(S.dirV * .13, -1.1, 1.1), 9, dt);
  }

  // ซ้อนการก้าว หายใจ และตบ ลงบนท่าหลัก
  function layer() {
    const p = S.p, m = S.gait * (1 - smooth(0, .9, Math.abs(S.flip - S.flipTo))), r = S.run, w = S.walk;
    for (const n of KEYS) p[n] = S.b[n];
    const A = (7 + r * 6) * m, Z = (5 + r * 4) * m, K = C.kind, hop = K === 'rabbit';
    const off = hop ? .25 : Math.PI + (.5 - Math.PI) * r;
    S.fly = K === 'bird' ? smooth(.15, .7, r) * m : 0; // นกเดินช้าๆ แล้วบินเมื่อเร็ว
    S.lift = hop ? Math.max(0, Math.sin(w + .6)) * (7 + r * 6) * m : S.fly * (15 + Math.sin(S.t * 9) * 2.5);
    const foot = (n, ph) => { p[n + 'x'] += Math.cos(ph) * A; p[n + 'z'] += smooth(-.15, 1, -Math.sin(ph)) * Z; };
    foot('fl', w); foot('fr', w + off); foot('bl', w + Math.PI); foot('br', w + Math.PI + off);
    const bob = (Math.sin(w * 2) * (1 - r) + Math.sin(w) * 2 * r) * m;
    p.cz += bob; p.rz -= bob * .6; p.hz += bob * .6;
    p.hx += r * 5 * m; p.hz -= r * 6 * m; p.ta -= r * .6 * m;
    S.squash = hop ? Math.sin(w + .6) * 2 * m : bob;
    if (K === 'bird') { p.blx -= S.fly * 9; p.brx -= S.fly * 9; }
    const breath = Math.sin(S.t * 2.2) * .55 * (1 - m);
    p.cz += breath; p.rz += breath * .5; p.hz += breath * .8;
    for (const [n, q] of [['fl', S.pl], ['fr', S.pr]]) { p[n + 'x'] += (30 - p[n + 'x']) * q; p[n + 'y'] *= 1 + 1.3 * q; p[n + 'z'] += (25 - p[n + 'z']) * q; }
    const q = Math.max(S.pl, S.pr), u = S.up;
    p.cz += 5 * q + 7 * u; p.hz += 3 * q + 9 * u; p.hx -= 6 * u; p.cx -= 5 * u;
  }

  /* ---------- 3D เล็กๆ: x = หน้า, y = ขวา, z = บน ---------- */
  function spin(v) {
    let [x, y, z] = v;
    let c = Math.cos(S.flip), s = Math.sin(S.flip);
    [x, z] = [x * c + z * s, z * c - x * s];
    c = Math.cos(S.roll); s = Math.sin(S.roll);
    [y, z] = [y * c - z * s, y * s + z * c];
    c = Math.cos(S.dir); s = Math.sin(S.dir);
    return [x * c - y * s, x * s + y * c, z];
  }
  const flat = ([x, y, z]) => ({ x, y: y * SIN - z * COS, d: y * COS + z * SIN });
  function proj(x, y, z) {
    const v = spin([x, y, z - 17]);
    v[2] += 17 - S.roll * 3 + S.lift;
    return flat(v);
  }
  function headVec(x, y, z) {
    const p = S.p;
    let c = Math.cos(p.hr), s = Math.sin(p.hr);
    [y, z] = [y * c - z * s, y * s + z * c];
    c = Math.cos(p.hp); s = Math.sin(p.hp);
    [x, z] = [x * c + z * s, z * c - x * s];
    c = Math.cos(p.hw); s = Math.sin(p.hw);
    return [x * c - y * s, x * s + y * c, z];
  }
  const onHead = (x, y, z) => { const v = headVec(x, y, z), p = S.p; return proj(p.hx + v[0], p.hy + v[1], p.hz + v[2]); };

  function limb(g, a, ra, b, rb, grow) { // แคปซูลปลายสองขนาด
    ra += grow; rb += grow;
    const d = Math.hypot(b.x - a.x, b.y - a.y);
    g.beginPath();
    if (d <= Math.abs(ra - rb) + .01) { const m = ra > rb ? a : b; g.arc(m.x, m.y, Math.max(ra, rb), 0, TAU); }
    else {
      const t = Math.atan2(b.y - a.y, b.x - a.x), f = Math.acos((ra - rb) / d);
      g.arc(a.x, a.y, ra, t + f, t + TAU - f);
      g.arc(b.x, b.y, rb, t - f, t + f);
      g.closePath();
    }
    g.fill();
  }

  function draw() {
    const { g, p, cv } = S, K = C.kind, k = opt.scale * S.zoom, dpr = Math.min(2.5, devicePixelRatio || 1) * k;
    layer();
    const jx = S.act && S.act.name === 'purr' ? Math.sin(S.t * 38) * .5 : 0;
    cv.style.transform = `translate3d(${S.x - AX * k + jx}px,${S.y - AY * k}px,0)`;
    S.dot.style.background = C.collar;
    if (S.dpr !== dpr) { S.dpr = dpr; cv.width = cv.height = Math.round(SIZE * dpr); cv.style.width = cv.style.height = SIZE * k + 'px'; }
    g.setTransform(1, 0, 0, 1, 0, 0);
    g.clearRect(0, 0, cv.width, cv.height);
    g.setTransform(dpr, 0, 0, dpr, AX * dpr, AY * dpr);

    g.save();
    const far = 1 - clamp(S.lift / 45, 0, .5);
    g.translate(5, 1); g.scale(far, SIN * far); g.rotate(S.dir); g.scale(1, .75);
    const sh = g.createRadialGradient(0, 0, 4, 0, 0, 34);
    sh.addColorStop(0, `rgba(45,30,55,${.32 * far})`); sh.addColorStop(1, 'rgba(45,30,55,0)');
    g.fillStyle = sh; g.beginPath(); g.arc(0, 0, 34, 0, TAU); g.fill();
    g.restore();

    // ยืดหดนุ่มๆ แบบเยลลี่
    const jelly = S.squash * .03 + Math.sin(S.t * 2.2) * .012 * (1 - S.gait);
    g.scale(1 - jelly, 1 + jelly);

    const parts = [], add = (a, ra, b, rb, color, bias = 0, line = 0) => {
      const m = { a, ra, b, rb, color, line, d: (a.d + b.d) / 2 + bias };
      parts.push(m); return m;
    };
    const chest = proj(p.cx, 0, p.cz), rump = proj(p.rx, 0, p.rz), head = proj(p.hx, p.hy, p.hz);
    const front = flat(spin(headVec(1, 0, 0))).d;
    const body = add(chest, 11, rump, 12.5, C.fur, 0, 1);
    body.body = true;
    if (K === 'bird') birdLimbs(add); else legs(add);
    tail(add);
    ears(add, front);
    // หัว = ทรงกลม + แก้มสองข้าง ใช้ร่วมกันทุกสัตว์
    const [cy, cr] = { cat: [9.5, 14], dog: [8.5, 14], rabbit: [9, 14.5], bird: [6.5, 14.5] }[K];
    const blob = [[head, HEAD], [onHead(2.5, -cy, -5.5), cr], [onHead(2.5, cy, -5.5), cr]];
    if (K === 'dog') blob.push([onHead(...SNOUT), 7.8]); // ปากยื่นเป็นเนื้อเดียวกับหัว
    const top = head.d + 1;
    parts.push({ d: top, head: true });
    const nose = (x, z) => { const q = onHead(x, 0, z); return q.d - head.d > -5 ? top + .5 : head.d - 3; }; // หน้าหรือหลังหัว
    if (K === 'bird') {
      const open = S.p.mouth * 4, d = nose(20, -5);
      if (open > .5) add(onHead(17, 0, -8), 3.2, onHead(23.5, 0, -9 - open), 1.4, mix(C.paw, '#8e2f3c', .35), 0, .8).d = d - .01;
      add(onHead(17.5, 0, -5), 4.6, onHead(26, 0, -6.5 + open * .3), 1.3, C.paw, 0, .8).d = d;
    }
    if (C.hat !== 'none') { const at = C.hat === 'crown' ? onHead(0, 0, 20) : onHead(6, 9, 18.5); parts.push({ d: top + 60, fn: () => hat(g, at) }); }
    if (S.hold > .03) { // กระดาษที่คาบไว้
      const at = onHead(20, 0, -13), d = front > -.15 ? top + 50 : head.d - 4;
      parts.push({ d, fn: () => {
        if (S.twin > .03) paper(g, at.x + 9 * S.twin, at.y + 3 - 3 * S.twin, .28 * S.twin, S.hold);
        paper(g, at.x - 3 * S.twin, at.y + 3, -.1 + S.lag * .3 - .1 * S.twin, S.hold);
      } });
    }
    parts.push({ collar: true, d: Math.max(body.d, top) - .01 });
    parts.sort((m, n) => m.d - n.d);

    const headPath = grow => { g.beginPath(); for (const [c, r] of blob) { g.moveTo(c.x + r + grow, c.y); g.arc(c.x, c.y, r + grow, 0, TAU); } };
    const solid = m => !m.collar && !m.fn && !m.inner;
    // เงาขอบจาง ให้เห็นตัวสีขาวบนพื้นขาว แล้วตามด้วยขอบสติกเกอร์
    g.save(); g.shadowColor = 'rgba(70,45,70,.35)'; g.shadowBlur = 2 * dpr; g.fillStyle = '#fffdf9'; headPath(3); g.fill(); limb(g, chest, 11, rump, 12.5, 3); g.restore();
    g.fillStyle = '#fffdf9';
    for (const m of parts) if (m.head) { headPath(3); g.fill(); } else if (solid(m)) limb(g, m.a, m.ra, m.b, m.rb, 3);

    for (const m of parts) {
      if (m.fn) { m.fn(); continue; }
      if (m.collar) { collar(g); continue; }
      if (m.head) {
        g.fillStyle = C.line; headPath(.9); g.fill();
        g.fillStyle = C.fur; headPath(0); g.fill();
        g.save(); headPath(0); g.clip(); face(g, front); g.restore();
        if (K === 'dog') snout(g, front);
        continue;
      }
      if (m.line) { g.fillStyle = C.line; limb(g, m.a, m.ra, m.b, m.rb, .9 * m.line); }
      g.fillStyle = m.color; limb(g, m.a, m.ra, m.b, m.rb, 0);
      if (m.body && C.spots.length) { // ลายบนตัว
        g.save(); g.clip();
        for (const [on, az, el, w, h, c] of C.spots) {
          const [x, z, r] = on === 'c' ? [p.cx, p.cz, 11] : [p.rx, p.rz, 12.5];
          if (C.wrap) cap(g, v => v, proj(x, 0, z), r, az, el, w, h, c);
          else sticker(g, v => v, v => proj(x + v[0], v[1], z + v[2]), r, az, el, () => oval(g, 0, 0, w, h, c));
        }
        g.restore();
      }
      if (m.pad > .3) sticker(g, v => v, v => { const f = flat(spin(v)); return { x: m.b.x + f.x, y: m.b.y + f.y }; }, 5, 0, .15, () => {
        g.globalAlpha = smooth(.3, .7, m.pad);
        oval(g, 0, 1.6, 2.6, 2, '#f58f9c');
        for (const i of [-1, 0, 1]) oval(g, i * 2.7, -1.6 - (i ? 0 : 1), 1.1, 1.3, '#f58f9c');
        g.globalAlpha = 1;
      });
    }
    effects(g, head);
  }
  function oval(g, x, y, a, b, c) { g.fillStyle = c; g.beginPath(); g.ellipse(x, y, Math.max(0, a), Math.max(0, b), 0, 0, TAU); g.fill(); }

  /* ---------- โครงของแต่ละสัตว์ ---------- */
  function legs(add) {
    const p = S.p;
    for (const [n, bx, bz, side, q] of [['fl', p.cx, p.cz, -1, S.pl], ['fr', p.cx, p.cz, 1, S.pr], ['bl', p.rx, p.rz, -1, 0], ['br', p.rx, p.rz, 1, 0]]) {
      const foot = proj(p[n + 'x'], p[n + 'y'], p[n + 'z']);
      add(proj(bx, side * 6, bz - 4), 5.6, foot, 5, C.legs && C.legs[n] || C.fur, 0, 1);
      add(foot, 5.1, proj(p[n + 'x'] + 1.2, p[n + 'y'], p[n + 'z']), 5.3 + q * 1.4, C.paw, .1).pad = q;
    }
  }
  function birdLimbs(add) {
    const p = S.p;
    for (const s of [-1, 1]) {
      const n = s < 0 ? 'bl' : 'br', q = s < 0 ? S.pl : S.pr, x = p[n + 'x'] + 8, y = p[n + 'y'] * .75, z = p[n + 'z'] - 2.5;
      const ankle = proj(x, y, z);
      add(proj(p.rx + 5, s * 5, p.rz - 8), 1.9, ankle, 1.9, C.paw, -.5);
      for (const j of [-1, 0, 1]) add(ankle, 1.9, proj(x + 5, y + j * 3.4, z), 1.7, C.paw, .1);
      // ปีก: แนบตัว -> กระพือตอนบิน -> ยื่นไปข้างหน้าตอนตบ
      const f = S.fly * (.55 + .45 * Math.sin(S.t * 24)), at = (a, b, c) => a + (b - a) * f + (c - a - (b - a) * f) * q;
      const root = proj(p.cx - 2, s * 9.5, p.cz + 4), tip = proj(at(p.cx - 13, p.cx - 9, p.cx + 17), s * at(14, 30, 22), at(p.cz - 4, p.cz + 13, p.cz + 12));
      add(root, 6.2, tip, 3.6, C.ear[s < 0 ? 0 : 1], 1, 1);
    }
  }
  function tail(add) {
    const p = S.p, K = C.kind;
    if (K === 'rabbit') { const a = proj(p.rx - 11, S.lag, p.rz + 1); add(a, 6.2, a, 6.2, C.tail[0], 0, 1); return; }
    if (K === 'bird') { for (const j of [-1, 0, 1]) add(proj(p.rx - 8, j * 2, p.rz + 1), 3.6, proj(p.rx - 21, j * 6 + S.lag * 3, p.rz + 6 + (j ? 0 : 1.5) + S.squash), 3.2, C.ear[0], j ? 0 : .3, .8); return; }
    const dog = K === 'dog', happy = S.act && (S.act.name === 'purr' || S.act.name === 'meow');
    let q = [p.rx - 9, 0, p.rz + 4], a = p.ta + (dog && p.ta > 0 ? .35 : 0), prev = proj(...q);
    for (let i = 0; i < (dog ? 6 : 8); i++) {
      const sway = dog ? Math.sin(S.t * (happy ? 20 : 9) - i * .3) * (p.eye < .5 && !happy ? .05 : .55) : Math.sin(S.t * 2.6 - i * .5) * p.ts + (p.ta < .3 && p.eye < .5 ? .25 : 0);
      q = [q[0] - Math.cos(a) * 4.3, q[1] + sway * 3 + S.lag * i * .65, Math.max(4 - 40 * Math.abs(Math.sin(S.flip)), q[2] + Math.sin(a) * 4.3)];
      const nx = proj(...q), r = dog ? 5 - Math.abs(i - 2.5) * .3 : 4 + i * .13;
      add(prev, r, nx, r, C.tail[i % C.tail.length]);
      prev = nx; a += dog ? .3 : p.tc;
    }
  }
  function ears(add, front) {
    const type = C.ears, tw = Math.sin(S.t * 1.1) > .985 ? Math.sin(S.t * 45) * 1.6 : 0, o = smooth(0, .35, front), pink = '#f7a8ad';
    const inner = (a, ra, b, rb, bias) => { if (front > 0) add(a, ra * o, b, rb * o, pink, bias).inner = true; };
    if (type === 'none') return;
    if (type === 'tuft') { for (const [y, z, r] of [[-4.5, 26, 2.2], [4.5, 26.5, 2.2], [0, 29, 2.6]]) add(onHead(0, y * .4, 18), 3.4, onHead(-3 - S.run * 4, y + S.lag, z), r, C.ear[0], -1, .7); return; }
    for (const s of [-1, 1]) {
      const c = C.ear[s < 0 ? 0 : 1], w = s > 0 ? tw : 0, lag = S.lag * 2.5, back = S.run * 9;
      if (type === 'pointy') {
        add(onHead(0, s * 11, 14), 8.2, onHead(-1, s * 15.5 + w, 26), 3, c, -1, .5);
        inner(onHead(4.5, s * 11.8, 15.5), 4.5, onHead(2.4, s * 14.8 + w, 22.5), 1.8, -.6);
      } else if (type === 'round') {
        const a = onHead(-1, s * 14.5, 17 + w * .5); add(a, 8, a, 8, c, -1, .5);
        const b = onHead(4, s * 14.5, 17); inner(b, 4.6, b, 4.6, -.6);
      } else if (type === 'long') {
        const a = onHead(-1, s * 8, 16), b = onHead(-3 - back * .4, s * 10.5 + w + lag * .4, 31), e = onHead(-5 - back, s * 12.5 + w * 2 + lag, 44 - back * .5);
        add(a, 5.4, b, 6.3, c, -1, .5); add(b, 6.3, e, 4.2, c, -.9);
        const f = onHead(2.6 - back * .4, s * 10.5 + w + lag * .4, 30);
        inner(onHead(3.5, s * 8.4, 18), 2.4, f, 3.6, -.5); inner(f, 3.6, onHead(-.5 - back, s * 12.3 + w * 2 + lag, 41 - back * .5), 2, -.5);
      } else { // floppy (หมา), lop (กระต่ายหูตก)
        const lop = type === 'lop', a = onHead(-2, s * 14, lop ? 15 : 14), b = onHead(-back * .4, s * (lop ? 23 : 22.5) + lag * .6, (lop ? -10 : -3) - S.squash * 1.5 + S.run * 7);
        add(a, 6, b, lop ? 7.4 : 7, c, 3, .9);
      }
    }
  }
  function paper(g, x, y, tilt, s) {
    g.save(); g.translate(x, y); g.rotate(tilt + Math.sin(S.walk) * .1 * S.gait); g.scale(s, s);
    g.beginPath(); g.moveTo(-8.5, -4); g.lineTo(4, -4); g.lineTo(8.5, .5); g.lineTo(8.5, 17); g.lineTo(-8.5, 17); g.closePath();
    g.lineJoin = 'round'; g.lineWidth = 4.6; g.strokeStyle = '#fffdf9'; g.stroke(); g.lineWidth = 1.6; g.strokeStyle = '#8d8494'; g.stroke();
    g.fillStyle = '#ffffff'; g.fill();
    g.beginPath(); g.moveTo(4, -4); g.lineTo(4, .5); g.lineTo(8.5, .5); g.closePath(); g.fillStyle = '#d9d3e0'; g.fill();
    g.beginPath(); for (const [i, w] of [[4.5, 5], [8.5, 5], [12.5, 1]]) { g.moveTo(-5, i); g.lineTo(w, i); }
    g.lineWidth = 1.5; g.lineCap = 'round'; g.strokeStyle = C.collar; g.stroke();
    g.restore();
  }
  function hat(g, at) {
    const c = C.collar, shape = (fn, fill) => { g.beginPath(); fn(); g.lineJoin = 'round'; g.lineWidth = 4.5; g.strokeStyle = '#fffdf9'; g.stroke(); g.fillStyle = fill; g.fill(); };
    g.save(); g.translate(at.x, at.y);
    if (C.hat === 'bow') {
      g.rotate(.25);
      shape(() => { for (const s of [-1, 1]) { g.moveTo(0, 0); g.quadraticCurveTo(s * 5, -8, s * 11, -6); g.quadraticCurveTo(s * 13, 0, s * 11, 6); g.quadraticCurveTo(s * 5, 7, 0, 0); } }, c);
      oval(g, 0, 0, 3.2, 3.4, mix(c, '#3a2a35', .22)); oval(g, -7, -2, 2, 1.2, 'rgba(255,255,255,.55)');
    } else if (C.hat === 'flower') {
      shape(() => { for (let i = 0; i < 5; i++) { const a = i / 5 * TAU - Math.PI / 2, x = Math.cos(a) * 4.6, y = Math.sin(a) * 4.6; g.moveTo(x + 4, y); g.arc(x, y, 4, 0, TAU); } }, c);
      oval(g, 0, 0, 3, 3, '#ffd65c');
    } else {
      shape(() => { g.moveTo(-10, 3); g.lineTo(-11, -9); g.lineTo(-5, -4); g.lineTo(0, -12); g.lineTo(5, -4); g.lineTo(11, -9); g.lineTo(10, 3); g.quadraticCurveTo(0, 6.5, -10, 3); }, '#ffcf4d');
      for (const [x, y] of [[-5.5, .6], [0, 1.6], [5.5, .6]]) oval(g, x, y, 1.6, 1.6, c);
    }
    g.restore();
  }

  function collar(g) {
    const p = S.p, x = p.cx + (p.hx - p.cx) * .3, z = p.cz + 6, r = 10.5;
    g.beginPath();
    for (let i = 0; i < 20; i++) { const t = i / 20 * TAU, v = proj(x + Math.cos(t) * r, Math.sin(t) * r, z - Math.cos(t) * 3); g.lineTo(v.x, v.y); }
    g.closePath(); g.fillStyle = g.strokeStyle = C.collar; g.lineWidth = 3.6; g.lineJoin = 'round'; g.stroke(); g.fill();
    const f = spin([1, 0, 0]);
    if (f[1] > -.5) {
      const b = proj(x + r + 2, 0, z - 6), q = 3.9 * smooth(-.5, -.1, f[1]);
      g.fillStyle = '#ffd65c'; g.strokeStyle = '#b27a1c'; g.lineWidth = .9;
      g.beginPath(); g.arc(b.x, b.y, q, 0, TAU); g.fill(); g.stroke();
      oval(g, b.x, b.y + q * .35, q * .28, q * .28, '#7d5210'); oval(g, b.x - q * .35, b.y - q * .4, q * .28, q * .2, '#fff');
    }
  }

  // แปะลายบนผิวทรงกลม ให้หดตามมุมมองเอง
  function sticker(g, local, place, R, az, el, fn) {
    const ca = Math.cos(az), sa = Math.sin(az), ce = Math.cos(el), se = Math.sin(el);
    if (flat(spin(local([ca * ce, sa * ce, se]))).d < .04) return;
    const u = flat(spin(local([sa, -ca, 0]))), v = flat(spin(local([ca * se, sa * se, -ce])));
    const o = place([ca * ce * R, sa * ce * R, se * R]);
    g.save(); g.transform(u.x, u.y, v.x, v.y, o.x, o.y); fn(); g.restore();
  }
  // แต้มใหญ่: ไล่ขอบบนผิวทรงกลมจริง ส่วนที่อ้อมไปด้านหลังจะถูกดันออกไปสุดขอบ (ผู้เรียก clip ไว้แล้ว)
  function cap(g, local, o, R, az, el, w, h, color) {
    const ca = Math.cos(az), sa = Math.sin(az), ce = Math.cos(el), se = Math.sin(el), pts = [];
    let seen = false;
    for (let i = 0; i < 40; i++) {
      const a = i / 40 * TAU, c = Math.cos(a), s = Math.sin(a), q = 1 / Math.hypot(c * R / w, s * R / h), k = Math.cos(q), t = Math.sin(q);
      const v = flat(spin(local([ca * ce * k + (sa * c - ca * se * s) * t, sa * ce * k + (-ca * c - sa * se * s) * t, se * k + ce * s * t])));
      const m = v.d > 0 ? R : R * 1.5 / (Math.hypot(v.x, v.y) || 1);
      seen = seen || v.d > 0;
      pts.push([o.x + v.x * m, o.y + v.y * m]);
    }
    if (!seen) return;
    g.beginPath(); for (const [x, y] of pts) g.lineTo(x, y);
    g.closePath(); g.fillStyle = color; g.fill();
  }
  function smile(g, y, w) {
    g.strokeStyle = C.lip || C.ink; g.lineWidth = 1.25; g.lineCap = 'round';
    g.beginPath(); g.arc(-w, y, w, .1, Math.PI - .2); g.moveTo(w * 1.98, y + .2 * w); g.arc(w, y, w, .2, Math.PI - .1); g.stroke();
  }
  const SNOUT = [13, 0, -8.5];
  function snout(g, front) { // จมูกและปากของหมา
    const show = smooth(-.05, .2, front); // จางหายเมื่อหันหลัง ไม่เด้ง
    if (!show) return;
    const open = S.p.mouth, happy = S.act && S.act.name === 'purr' || S.run > .4;
    const put = (el, fn) => sticker(g, v => headVec(...v), v => onHead(SNOUT[0] + v[0], v[1], SNOUT[2] + v[2]), 7.6, 0, el, () => { g.globalAlpha = show; fn(); g.globalAlpha = 1; });
    put(-.25, () => {
      if (open > .1) { oval(g, 0, 1, 3.7, 3.5 * open, '#8e2f3c'); oval(g, 0, 2.4, 2.4, 1.7 * open, '#ff9aa2'); }
      else { if (happy) oval(g, 0, 2.8, 2.2, 2.8, '#ff8f9b'); smile(g, -.2, 2.1); }
    });
    put(.42, () => { oval(g, 0, 0, 3.1, 2.2, '#3a2a35'); oval(g, -.9, -.8, .95, .5, 'rgba(255,255,255,.7)'); });
  }
  function face(g, front) {
    const p = S.p, K = C.kind, act = S.act && S.act.name, ink = C.ink;
    const put = (az, el, fn) => sticker(g, v => headVec(...v), v => onHead(...v), HEAD, az, el, fn);
    for (const [az, el, w, h, c] of C.marks) if (C.wrap) cap(g, v => headVec(...v), onHead(0, 0, 0), HEAD, az, el, w, h, c); else put(az, el, () => oval(g, 0, 0, w, h, c));
    if (K === 'dog') { // สีรอบปาก วาดก่อนตา ตาจึงไม่ถูกบัง
      const c = C.pattern === 'mask' ? C.marks[1][4] : C.pattern === 'cheek' ? C.marks[0][4] : C.muzzle || mix(C.fur, '#ffffff', C.glow ? .16 : .5), m = onHead(...SNOUT), w = smooth(-.1, .35, front);
      put(0, -.42, () => oval(g, 0, 0, 9.5 * w, 7.5 * w, c)); oval(g, m.x, m.y, 7.9 * w, 7.9 * w, c);
    } else if (C.muzzle) put(0, -.42, () => oval(g, 0, 0, 9.5, 7.5, C.muzzle));
    for (const s of [-1, 1]) put(s * .86, -.36, () => { g.globalAlpha = act === 'purr' ? .95 : .62; oval(g, 0, 0, 4.2, 2.6, C.blush); g.globalAlpha = 1; });
    for (const s of [-1, 1]) put(s * (K === 'dog' ? .56 : .5), K === 'dog' ? .06 : -.07, () => {
      const rim = C.eyes && C.eyes[s < 0 ? 0 : 1];
      g.lineCap = 'round'; g.strokeStyle = C.lid || rim || ink; g.lineWidth = 2;
      if (act === 'dizzy') {
        g.beginPath();
        for (let i = 0; i < 22; i++) { const r = i * .23, t = i * .62 + S.t * 6 * s; g.lineTo(Math.cos(t) * r, Math.sin(t) * r); }
        g.lineWidth = 1.5; g.stroke();
      } else if (p.eye < .35) {
        g.beginPath();
        if (act === 'sleep') g.arc(0, -1.5, 4.4, .3, Math.PI - .3); else g.arc(0, 2.4, 4.4, Math.PI + .3, TAU - .3);
        g.stroke();
      } else {
        const e = p.eye, tint = Array.isArray(C.eye) ? C.eye[s < 0 ? 0 : 1] : C.eye;
        if (rim && !C.glow) oval(g, 0, 0, 6.7, 7.7 * e, rim);
        if (C.glow) { oval(g, 0, 0, 5.9, 6.9 * e, tint); oval(g, 0, 0, 4.1, 5.7 * e, ink); }
        else {
          oval(g, 0, 0, 5.7, 6.7 * e, ink);
          g.save(); g.clip(); oval(g, 0, 4.4 * e, 5.2, 5 * e, tint); oval(g, 0, .6 * e, 3.1, 4.2 * e, ink); g.restore();
        }
        oval(g, 1.6, -2.7 * e, 2.1, 2.2 * e, '#fff'); oval(g, -1.9, 2.4 * e, 1.1, 1.1 * e, '#fff');
      }
    });
    if (K === 'cat' || K === 'rabbit') {
      put(0, -.36, () => {
        if (p.mouth > .1) { oval(g, 0, 4, 3.6, 4 * p.mouth, '#8e2f3c'); oval(g, 0, 5.6, 2.4, 1.9 * p.mouth, '#ff9aa2'); }
        else smile(g, 1.2, 2);
        if (K === 'rabbit') { g.fillStyle = '#fff'; g.strokeStyle = C.line; g.lineWidth = .7; g.beginPath(); g.rect(-1.5, 2.2, 3, 2.7); g.fill(); g.stroke(); }
        oval(g, 0, -.6 + (K === 'rabbit' ? Math.sin(S.t * 11) * .25 : 0), 2, 1.4, C.nose);
      });
      for (const s of [-1, 1]) put(s * 1.12, -.3, () => {
        g.strokeStyle = C.whisker; g.lineWidth = .9; g.beginPath();
        for (const i of [-1, 1]) { g.moveTo(-s * 1, i * 1.9); g.lineTo(-s * 7, i * 3); }
        g.stroke();
      });
    }
  }

  function effects(g, h) {
    const act = S.act && S.act.name, t = S.act ? S.act.t : 0;
    const say = (s, x, y, size, color) => {
      g.font = `800 ${size}px "Leelawadee UI","Noto Sans Thai",system-ui,sans-serif`; g.textAlign = 'center'; g.textBaseline = 'middle';
      g.lineJoin = 'round'; g.lineWidth = 4; g.strokeStyle = '#fffdf8'; g.strokeText(s, x, y); g.fillStyle = color; g.fillText(s, x, y);
    };
    if (act === 'sleep' && t > .6) for (let i = 0; i < 3; i++) {
      const u = (t * .4 + i / 3) % 1;
      g.globalAlpha = Math.sin(u * Math.PI); say('z', h.x + 17 + u * 16 + Math.sin(u * 7) * 2, h.y - 22 - u * 34, 9 + u * 8, '#4a4560');
    }
    if (act === 'purr') for (let i = 0; i < 3; i++) {
      const u = (t * .7 + i / 3) % 1;
      g.globalAlpha = Math.sin(u * Math.PI); heart(g, h.x + (i - 1) * 17, h.y - 30 - u * 24, 4 + u * 3);
    }
    g.globalAlpha = 1;
    if (act === 'dizzy' && t > .9) for (let i = 0; i < 4; i++) {
      const u = t * 4 + i * TAU / 4;
      star(g, h.x + Math.cos(u) * 25, h.y - 24 + Math.sin(u) * 6, 4.5);
    }
    const words = act === 'meow' ? C.say : WORDS[act];
    if (words) {
      g.save(); g.translate(h.x, h.y - 56 - C.top);
      const s = Math.min(1, t * 9) * Math.min(1, Math.max(0, (DUR[act] - t) * 9)); g.scale(s, s);
      g.fillStyle = '#fffdf8'; g.strokeStyle = '#2b2733'; g.lineWidth = 2;
      g.beginPath(); g.moveTo(-5, 11); g.lineTo(1, 21); g.lineTo(7, 11); g.closePath(); g.fill(); g.stroke();
      g.beginPath(); g.ellipse(0, 0, 36, 14, 0, 0, TAU); g.fill(); g.stroke();
      g.fillRect(-4, 9, 10, 4);
      say(words, 0, 1, words.length > 7 ? 12.5 : 14, '#2b2733'); g.restore();
    } else if (S.load) for (let i = 0; i < 8; i++) {
      const u = i / 8 * TAU, on = ((S.t * 1.2 - i / 8) % 1 + 1) % 1;
      g.fillStyle = '#fffdf8'; g.beginPath(); g.arc(h.x + Math.cos(u) * 9, h.y - 47 - C.top + Math.sin(u) * 9, 3.4, 0, TAU); g.fill();
      g.globalAlpha = 1 - on * .8; g.fillStyle = C.collar;
      g.beginPath(); g.arc(h.x + Math.cos(u) * 9, h.y - 47 - C.top + Math.sin(u) * 9, 2.3, 0, TAU); g.fill(); g.globalAlpha = 1;
    }
  }
  function heart(g, x, y, r) {
    g.beginPath(); g.moveTo(x, y + r); g.bezierCurveTo(x - r * 2, y - r * .3, x - r, y - r * 1.5, x, y - r * .4);
    g.bezierCurveTo(x + r, y - r * 1.5, x + r * 2, y - r * .3, x, y + r);
    g.lineWidth = 2.5; g.strokeStyle = '#fffdf8'; g.stroke(); g.fillStyle = '#e4576b'; g.fill();
  }
  function star(g, x, y, r) {
    g.beginPath();
    for (let i = 0; i < 10; i++) { const a = i * Math.PI / 5 - Math.PI / 2, q = i % 2 ? r * .45 : r; g.lineTo(x + Math.cos(a) * q, y + Math.sin(a) * q); }
    g.closePath(); g.lineWidth = 2.5; g.strokeStyle = '#fffdf8'; g.stroke(); g.fillStyle = '#f2b632'; g.fill();
  }

  // ภาพนิ่งของตัวละครลง canvas ที่ส่งมา ใช้ทำปุ่มเลือก สัดส่วนควรเป็น 84:110
  let still = null;
  function portrait(el, custom) {
    const keep = [S, C, opt], [x, y, w, h] = [-42, -96, 84, 110];
    const need = el.width / w / Math.min(2.5, devicePixelRatio || 1);
    still = still || document.createElement('canvas');
    try {
      C = make(custom); opt = { scale: need };
      S = { ...fresh(0, 0), cv: still, g: still.getContext('2d'), dot: { style: {} }, dir: .95 };
      draw();
      const q = S.dpr, g = el.getContext('2d');
      g.clearRect(0, 0, el.width, el.height);
      g.drawImage(still, (AX + x) * q, (AY + y) * q, w * q, h * q, 0, 0, el.width, el.width * h / w);
    } finally { [S, C, opt] = keep; }
    return el;
  }

  /* ---------- API ---------- */
  const api = {
    coats: Object.keys(PRESETS), kinds: Object.keys(KINDS), ears: EARS, patterns: PATTERNS, hats: HATS,
    get presets() { return JSON.parse(JSON.stringify(PRESETS)); },
    start(o = {}) {
      if (S) return api;
      if (!o.force && matchMedia('(prefers-reduced-motion: reduce)').matches) return api;
      init(o); return api;
    },
    stop() {
      if (!S) return;
      cancelAnimationFrame(S.raf); listen(false);
      S.cv.remove(); S.dot.remove(); S.css.remove();
      document.documentElement.classList.remove('cat-cursor-on');
      S = null;
    },
    portrait,
    perch(x, y, zoom = 1) { if (S) { S.perch = x == null ? null : { x, y, zoom }; S.idle = 0; if (S.perch) S.dot.style.opacity = 0; if (S.perch && !S.t) { S.x = x; S.y = y; S.zoom = zoom; S.dir = .95; } } }, // ไปยืนประจำจุดบนจอ, perch(null) = กลับไปตามเมาส์
    play, // roll left right both meow purr dizzy sleep copy cut paste catch
    carry(n = 1) { if (S) { S.carry = +n || 0; if (n) { S.act = null; S.nap = null; } } }, // คาบไฟล์ n ใบ, 0 = ปล่อย
    loading(on) { if (S) { S.load = !!on; S.idle = Math.min(S.idle, opt.sitAfter); if (on) { S.act = null; S.nap = null; } } },
    // set({ coat: 'shiba' }) หรือ set({ custom: { kind, fur, pattern, mark, mark2, ear, paw, eye, eye2, collar, blush, ears, hat } })
    set(o) { if (!opt) return; if (o.coat && !o.custom) opt.custom = null; Object.assign(opt, o); C = make(configOf(opt)); },
    get running() { return !!S; }
  };
  window.CatCursor = api;

  const tag = document.currentScript;
  if (tag && !('manual' in tag.dataset)) {
    let custom = null;
    try { custom = JSON.parse(tag.dataset.custom || 'null'); } catch { console.warn('cat-cursor: data-custom ไม่ใช่ JSON ที่ถูกต้อง'); }
    const go = () => api.start({ custom, coat: tag.dataset.coat || 'samsi', scale: +tag.dataset.scale || 1, sound: tag.dataset.sound === 'on' });
    document.body ? go() : addEventListener('DOMContentLoaded', go);
  }
})();
