// Trang giới thiệu: vẽ hoa văn guilloché, ghim tờ polymer khi cuộn, đổi cảnh theo tiến độ cuộn.
// Mọi chuyển động bắt đầu từ hàm update(): đọc tiến độ cuộn p (0 → 1) rồi suy ra vị trí, độ nghiêng và cảnh hiện tại.
(() => {
  const reduce = matchMedia('(prefers-reduced-motion: reduce)').matches;
  const N = document.querySelectorAll('.lp-scene').length; // số cảnh, đếm từ trang

  /* ---- Hoa văn guilloché: mỗi dải là m đường r = R + A·sin(nθ + φ), lệch pha đều nhau ---- */
  function ring(R, A, n, phase, steps) {
    let s = '';
    for (let i = 0; i < steps; i++) {
      const t = (Math.PI * 2 * i) / steps, r = R + A * Math.sin(n * t + phase);
      s += (i ? 'L' : 'M') + (r * Math.cos(t)).toFixed(1) + ' ' + (r * Math.sin(t)).toFixed(1);
    }
    return s + 'Z';
  }
  function band(R, A, n, m, steps) {
    return Array.from({ length: m }, (_, j) => ring(R, A, n, (Math.PI * 2 * j) / m, steps));
  }
  const BIG = [[392, 46, 30, 9, 900], [268, 42, 20, 8, 640], [150, 34, 12, 7, 420], [58, 20, 6, 5, 200]];
  const MINI = [[33, 11, 8, 4, 160], [12, 6, 5, 3, 90]];
  document.querySelectorAll('[data-rosette]').forEach(svg => {
    const big = svg.dataset.rosette === 'big';
    svg.innerHTML = (big ? BIG : MINI).map((b, k) =>
      `<g data-band="${k}">${band(...b).map(d => `<path d="${d}"/>`).join('')}</g>`).join('');
    if (!big) svg.querySelectorAll('path').forEach(p => { p.style.opacity = 1; p.style.strokeWidth = 1; });
  });
  const heroRosette = document.querySelector('.lp-stage .lp-rosette');
  if (!reduce) {
    heroRosette.querySelectorAll('path').forEach(p => {
      const len = p.getTotalLength(), band = +p.parentNode.dataset.band;
      p.style.strokeDasharray = len; p.style.strokeDashoffset = len;
      p.animate([{ strokeDashoffset: len }, { strokeDashoffset: 0 }],
        { duration: 2400, delay: 120 + (3 - band) * 260, easing: 'cubic-bezier(.22,1,.36,1)', fill: 'forwards' });
    });
  }

  /* ---- Nền sóng cho tờ polymer ---- */
  const waves = `<svg xmlns='http://www.w3.org/2000/svg' width='120' height='24'><g fill='none' stroke='white' stroke-opacity='.11' stroke-width='1'><path d='M0 6 Q15 0 30 6 T60 6 T90 6 T120 6'/><path d='M0 18 Q15 12 30 18 T60 18 T90 18 T120 18'/><path d='M0 12 Q15 18 30 12 T60 12 T90 12 T120 12' stroke-opacity='.06'/></g></svg>`;
  document.documentElement.style.setProperty('--waves', `url("data:image/svg+xml,${encodeURIComponent(waves)}")`);

  /* ---- Cuộn kể chuyện ---- */
  const story = document.querySelector('.lp-story');
  const stage = story.querySelector('.lp-stage');
  const note = story.querySelector('.lp-note');
  const hero = story.querySelector('.lp-hero');
  const copy = story.querySelector('.lp-copy');
  const scenes = [...story.querySelectorAll('.lp-scene')];
  const shots = [...note.querySelectorAll('.note-window img')];
  const flips = [...note.querySelectorAll('.note-flip span')];
  const dots = [...story.querySelectorAll('.lp-dots button')];
  const topbar = document.querySelector('.lp-top');

  const clamp = (v, a, b) => Math.min(b, Math.max(a, v));
  const smooth = (a, b, v) => { const t = clamp((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
  const easeInOut = t => (t < .5 ? 4 * t * t * t : 1 - Math.pow(-2 * t + 2, 3) / 2);

  let geo = null, current = -1, z = 10, ticking = false;

  function measure() {
    note.style.transform = 'none';
    const r = note.getBoundingClientRect(), st = stage.getBoundingClientRect();
    const vw = innerWidth, vh = innerHeight, narrow = vw < 900;
    const heroW = narrow ? vw * .92 : Math.min(1100, vw * .8);
    const heroTop = vh - (narrow ? 130 : 175);
    const top = r.top - st.top;
    geo = {
      s: heroW / r.width,
      dx: vw / 2 - (r.left + r.width / 2),
      dy: heroTop - top,
      cx: r.left + r.width / 2 - vw / 2,
      cy: top + r.height / 2 - (parseFloat(getComputedStyle(heroRosette).top) || 0)
    };
    update();
  }

  function setScene(i, animate) {
    if (i === current) return;
    const dir = i > current ? 1 : -1;
    document.body.dataset.scene = i;
    scenes.forEach((s, k) => {
      s.classList.toggle('is-on', k === i);
      s.classList.toggle('is-past', k < i);
      s.setAttribute('aria-hidden', k === i ? 'false' : 'true');
    });
    flips.forEach((f, k) => {
      f.setAttribute('aria-hidden', k === i ? 'false' : 'true');
      f.classList.toggle('is-past', k < i);
      if (k === i) f.removeAttribute('aria-hidden');
    });
    dots.forEach((d, k) => d.setAttribute('aria-current', k === i ? 'true' : 'false'));

    const img = shots[i];
    img.style.zIndex = ++z;
    if (animate && !reduce) {
      img.animate([{ clipPath: dir > 0 ? 'inset(100% 0 0 0)' : 'inset(0 0 100% 0)' }, { clipPath: 'inset(0 0 0 0)' }],
        { duration: 760, easing: 'cubic-bezier(.22,1,.36,1)' });
      note.classList.remove('is-sheen'); void note.offsetWidth; note.classList.add('is-sheen');
    }
    current = i;
  }

  function update() {
    ticking = false;
    if (!geo) return;
    const dist = story.offsetHeight - innerHeight;
    const p = clamp(-story.getBoundingClientRect().top / dist, 0, 1);
    const u = p * (N + 1);
    const t = clamp(u, 0, 1), e = easeInOut(t), k = 1 - e;

    const tilt = reduce ? 0 : 14 * k;
    note.style.transform =
      `translate(${geo.dx * k}px, ${geo.dy * k}px) scale(${1 + (geo.s - 1) * k}) perspective(1800px) rotateX(${tilt}deg)`;
    hero.style.opacity = 1 - smooth(0, .45, t);
    hero.style.transform = `translateY(${-90 * t}px)`;
    hero.style.visibility = t > .5 ? 'hidden' : 'visible';
    copy.style.opacity = smooth(.55, 1, t);
    copy.style.transform = `translateY(${28 * k}px)`;
    copy.style.pointerEvents = t > .8 ? 'auto' : 'none';
    topbar.classList.toggle('is-solid', p >= 1);

    const rot = reduce ? 0 : p * 150;
    heroRosette.style.transform = `translate(${geo.cx * e}px, ${geo.cy * e}px) rotate(${rot}deg) scale(${1 - .2 * e})`;
    heroRosette.style.opacity = 1 - .55 * e;

    const i = clamp(Math.floor(u - 1), 0, N - 1);
    setScene(i, true);
    const q = t < 1 ? 0 : clamp(u - 1 - i, 0, 1);
    const img = shots[i], room = 1 - note.querySelector('.note-window').clientHeight / (img.clientHeight || 1);
    img.style.transform = `translateY(${-q * Math.max(0, room) * 92}%)`;
  }

  dots.forEach((d, k) => d.addEventListener('click', () => go(k)));
  document.querySelectorAll('[data-goto]').forEach(a => a.addEventListener('click', ev => { ev.preventDefault(); go(+a.dataset.goto); }));
  function go(k) {
    const dist = story.offsetHeight - innerHeight;
    const top = story.offsetTop + ((k + 1.3) / (N + 1)) * dist;
    scrollTo({ top, behavior: reduce ? 'auto' : 'smooth' });
  }

  setScene(0, false);
  addEventListener('scroll', () => { if (!ticking) { ticking = true; requestAnimationFrame(update); } }, { passive: true });
  addEventListener('resize', measure);
  (document.fonts ? document.fonts.ready : Promise.resolve()).then(measure);
  measure();
})();
