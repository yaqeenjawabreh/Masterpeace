/* mypet visual behaviour only (navbar state, mobile menu, reveal on scroll, counters, hero slider,
   cart badge pop, confetti, chart drawing, admin sidebar backdrop, back-to-top button).
   Never touches business state or the hooks used by base.js, admin.js or the page scripts. */
(function () {
  'use strict';

  var root = document.documentElement;
  var reduceMotion = !!(window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches);
  var hasIO = 'IntersectionObserver' in window;
  var $ = function (s, r) { return (r || document).querySelector(s); };
  var $$ = function (s, r) { return Array.prototype.slice.call((r || document).querySelectorAll(s)); };

  if (!reduceMotion && hasIO) root.classList.add('js-motion');

  // run fn once when el scrolls into view (or straight away when that can't be observed)
  function whenVisible(els, fn, opts) {
    if (!els.length) return;
    if (!hasIO) { els.forEach(fn); return; }
    var io = new IntersectionObserver(function (entries) {
      var batch = 0;
      entries.forEach(function (en) {
        if (!en.isIntersecting) return;
        io.unobserve(en.target);
        fn(en.target, batch++);
      });
    }, opts || { rootMargin: '0px 0px -8% 0px', threshold: 0.12 });
    els.forEach(function (el) { io.observe(el); });
  }

  /* ---------- Navbar: glass + shadow once the page scrolls ---------- */
  var nav = $('.mp-navbar');
  if (nav) {
    var onScroll = function () { nav.classList.toggle('is-scrolled', window.scrollY > 10); };
    onScroll();
    window.addEventListener('scroll', onScroll, { passive: true });
    var menu = $('#mainNav');
    if (menu) {
      menu.addEventListener('show.bs.collapse', function () { nav.classList.add('is-open'); });
      menu.addEventListener('hidden.bs.collapse', function () { nav.classList.remove('is-open'); });
    }
  }

  /* ---------- Scroll reveal ----------
     Cards and section blocks below the fold fade up as they enter the viewport. Things already on screen
     at load are left alone (no flash). Elements added later by page scripts never get data-reveal. */
  var AUTO_REVEAL = [
    '.section-head', '.svc-card', '.step', '.review-card', '.blog-card', '.pet-tile', '.stat-tile',
    '.stat-card', '.admin-card', '.welcome-card', '.acct-card', '.summary-box', '.cta-card', '.feature-card',
    'main .mp-card', '.admin-content .mp-card'
  ].join(',');

  if (!reduceMotion && hasIO) {
    var fold = window.innerHeight || 800;
    $$(AUTO_REVEAL).forEach(function (el) {
      if (el.hasAttribute('data-reveal') || el.closest('.modal, .dropdown-menu, [data-no-reveal], .hero-slider, .marquee')) return;
      if (el.parentElement && el.parentElement.closest('[data-reveal]')) return;
      if (el.getBoundingClientRect().top < fold * 0.92) return;
      el.setAttribute('data-reveal', '');
    });
    // explicit data-reveal blocks that start on screen still animate in, so mark them before observing
    whenVisible($$('[data-reveal]'), function (el, i) {
      var d = Math.min(i * 90, 450);
      el.style.setProperty('--reveal-delay', d + 'ms');
      el.classList.add('is-in');
      // hand the element back to its own transitions (hover lifts etc.) once it has arrived
      setTimeout(function () {
        el.removeAttribute('data-reveal');
        el.classList.remove('is-in');
        el.style.removeProperty('--reveal-delay');
      }, d + 1000);
    });
  }

  // highlighter underline on headline words
  whenVisible($$('.marker'), function (el) { el.classList.add('is-in'); }, { threshold: 0.6 });

  /* ---------- Count-up numbers: [data-countup] and admin stat cards ---------- */
  function countUp(el) {
    if (el.children.length) return;
    var original = el.textContent;
    var m = (el.getAttribute('data-countup') || original).trim().match(/^([^0-9]*)([0-9][0-9,]*(?:\.[0-9]+)?)(.*)$/);
    if (!m) return;
    var prefix = m[1], num = m[2], suffix = m[3];
    var target = parseFloat(num.replace(/,/g, ''));
    var decimals = (num.split('.')[1] || '').length;
    var grouped = num.indexOf(',') > -1;
    var fmt = function (v) {
      var s = v.toFixed(decimals);
      if (grouped) { var p = s.split('.'); p[0] = p[0].replace(/\B(?=(\d{3})+(?!\d))/g, ','); s = p.join('.'); }
      return prefix + s + suffix;
    };
    var start = null, dur = 1500, done = false;
    var finish = function () {
      if (done) return;
      done = true;
      el.textContent = el.hasAttribute('data-countup') ? fmt(target) : original;
    };
    var step = function (ts) {
      if (done) return;
      if (start === null) start = ts;
      var t = Math.min(1, (ts - start) / dur);
      if (t >= 1) { finish(); return; }
      el.textContent = fmt(target * (1 - Math.pow(1 - t, 3)));
      requestAnimationFrame(step);
    };
    el.textContent = fmt(0);
    requestAnimationFrame(step);
    // animation frames pause in background tabs, so never leave a number stuck part-way
    setTimeout(finish, dur + 300);
  }
  if (!reduceMotion) whenVisible($$('[data-countup], .stat-card .stat-num'), countUp, { threshold: 0.5 });

  /* ---------- Charts and progress bars draw in when visible ---------- */
  whenVisible($$('.chart-anim'), function (el) { el.classList.add('is-drawn'); }, { threshold: 0.3 });

  /* ---------- Line chart: crosshair + tooltip that snaps to the nearest point ---------- */
  $$('.lc').forEach(function (lc) {
    var vals = (lc.getAttribute('data-values') || '').split(',').map(Number);
    var labels = (lc.getAttribute('data-labels') || '').split(',');
    var unit = lc.getAttribute('data-unit') || '';
    var max = parseFloat(lc.getAttribute('data-max')) || Math.max.apply(null, vals);
    var plot = $('.lc-plot', lc), cross = $('.lc-cross', lc), dot = $('.lc-hover', lc), tip = $('.lc-tip', lc);
    if (!plot || !cross || !dot || !tip || vals.length < 2) return;
    var n = vals.length;
    var xs = vals.map(function (v, i) { return 5 + 90 * i / (n - 1); }); // points sit from 5% to 95% of the plot
    var ys = vals.map(function (v) { return 100 - v / max * 100; });
    var current = -1;
    function show(i) {
      current = i;
      cross.hidden = dot.hidden = tip.hidden = false;
      cross.style.left = dot.style.left = tip.style.left = xs[i] + '%';
      dot.style.top = tip.style.top = ys[i] + '%';
      tip.querySelector('b').textContent = vals[i].toLocaleString('en-US') + unit;
      tip.querySelector('span').textContent = labels[i] || '';
    }
    function hide() { current = -1; cross.hidden = dot.hidden = tip.hidden = true; }
    plot.addEventListener('pointermove', function (e) {
      var r = plot.getBoundingClientRect();
      var pct = (e.clientX - r.left) / r.width * 100;
      var best = 0;
      xs.forEach(function (x, i) { if (Math.abs(x - pct) < Math.abs(xs[best] - pct)) best = i; });
      show(best);
    });
    plot.addEventListener('pointerleave', hide);
    lc.addEventListener('focus', function () { show(n - 1); });
    lc.addEventListener('blur', hide);
    lc.addEventListener('keydown', function (e) {
      if (e.key !== 'ArrowLeft' && e.key !== 'ArrowRight') return;
      e.preventDefault();
      var from = current < 0 ? n - 1 : current;
      show(Math.max(0, Math.min(n - 1, from + (e.key === 'ArrowRight' ? 1 : -1))));
    });
  });

  /* ---------- Small tooltips for chart marks: [data-tip] on hover and keyboard focus ---------- */
  var tipEl = null;
  function showTip(el) {
    if (!tipEl) {
      tipEl = document.createElement('div');
      tipEl.className = 'viz-tip';
      tipEl.setAttribute('role', 'tooltip');
      document.body.appendChild(tipEl);
    }
    tipEl.textContent = el.getAttribute('data-tip');
    var r = el.getBoundingClientRect();
    tipEl.style.left = (r.left + r.width / 2 + window.scrollX) + 'px';
    tipEl.style.top = (r.top + window.scrollY) + 'px';
    tipEl.classList.add('show');
  }
  function hideTip() { if (tipEl) tipEl.classList.remove('show'); }
  $$('[data-tip]').forEach(function (el) {
    el.addEventListener('mouseenter', function () { showTip(el); });
    el.addEventListener('mouseleave', hideTip);
    el.addEventListener('focus', function () { showTip(el); });
    el.addEventListener('blur', hideTip);
  });

  /* ---------- Tables: name each cell for the phone layout (see admin.css and user.css) ---------- */
  $$('.admin-table, main .table').forEach(function (table) {
    var heads = $$('thead th', table).map(function (th) { return th.textContent.trim(); });
    $$('tbody tr', table).forEach(function (tr) {
      Array.prototype.forEach.call(tr.children, function (td, i) { if (heads[i]) td.setAttribute('data-th', heads[i]); });
    });
  });

  /* ---------- Hero slider: crossfade + background colour change ---------- */
  $$('.hero-slider').forEach(function (hero) {
    var slides = $$('.hero-slide', hero);
    var msgs = $$('.hero-msg', hero);
    var dots = $$('.hero-dot', hero);
    if (slides.length < 2) return;
    var index = 0, timer = null, paused = false;
    function show(n) {
      index = (n + slides.length) % slides.length;
      slides.forEach(function (s, k) {
        s.classList.toggle('is-active', k === index);
        s.setAttribute('aria-hidden', k === index ? 'false' : 'true');
      });
      msgs.forEach(function (m, k) {
        m.classList.toggle('is-active', k === index);
        m.setAttribute('aria-hidden', k === index ? 'false' : 'true');
      });
      dots.forEach(function (d, k) {
        d.classList.toggle('is-active', k === index);
        d.setAttribute('aria-pressed', k === index ? 'true' : 'false');
      });
      hero.setAttribute('data-theme', slides[index].getAttribute('data-theme'));
    }
    function play() {
      if (reduceMotion) return;
      clearInterval(timer);
      timer = setInterval(function () { if (!paused && !document.hidden) show(index + 1); }, 5500);
    }
    dots.forEach(function (d, k) { d.addEventListener('click', function () { show(k); play(); }); });
    hero.addEventListener('mouseenter', function () { paused = true; });
    hero.addEventListener('mouseleave', function () { paused = false; });
    hero.addEventListener('focusin', function () { paused = true; });
    hero.addEventListener('focusout', function () { paused = false; });
    show(0);
    play();
  });

  /* ---------- Marquee: duplicate the items once for a seamless loop ---------- */
  $$('.marquee-track').forEach(function (track) {
    Array.prototype.slice.call(track.children).forEach(function (item) {
      var copy = item.cloneNode(true);
      copy.removeAttribute('data-reveal'); // the copies must always be visible
      copy.classList.remove('is-in');
      copy.setAttribute('aria-hidden', 'true');
      $$('a, button', copy).forEach(function (a) { a.setAttribute('tabindex', '-1'); });
      track.appendChild(copy);
    });
  });

  /* ---------- Cart badge pops whenever its number changes ---------- */
  if ('MutationObserver' in window) {
    $$('.mp-badge').forEach(function (badge) {
      new MutationObserver(function () {
        badge.classList.remove('is-pop');
        void badge.offsetWidth;
        badge.classList.add('is-pop');
      }).observe(badge, { childList: true, characterData: true, subtree: true });
    });
  }

  // little squash on "Add to cart" (shop.js still does the real work)
  document.addEventListener('click', function (e) {
    var b = e.target.closest && e.target.closest('[data-add-cart]');
    if (!b) return;
    b.classList.remove('is-bounce');
    void b.offsetWidth;
    b.classList.add('is-bounce');
  });

  // wishlist hearts on the shop cards
  document.addEventListener('click', function (e) {
    var fav = e.target.closest && e.target.closest('.fav-btn');
    if (!fav) return;
    var on = !fav.classList.contains('is-on');
    fav.classList.toggle('is-on', on);
    fav.setAttribute('aria-pressed', on ? 'true' : 'false');
    var icon = fav.querySelector('i');
    if (icon) icon.className = on ? 'bi bi-heart-fill' : 'bi bi-heart';
  });

  /* ---------- Confetti on confirmation pages ---------- */
  var success = $$('.confirm-circle:not(.is-danger)').filter(function (c) { return !c.closest('.modal'); })[0];
  if (success && !reduceMotion) {
    var box = document.createElement('div');
    box.className = 'confetti';
    box.setAttribute('aria-hidden', 'true');
    for (var k = 0; k < 90; k++) {
      var p = document.createElement('i');
      p.className = 'confetti-piece c' + (k % 7 + 1) + (k % 3 === 0 ? ' round' : '');
      p.style.left = (Math.random() * 100) + '%';
      p.style.setProperty('--dx', ((Math.random() - 0.5) * 30).toFixed(1) + 'vw');
      p.style.setProperty('--rot', (Math.random() * 900 - 450).toFixed(0) + 'deg');
      p.style.animationDelay = (Math.random() * 0.9).toFixed(2) + 's';
      p.style.animationDuration = (2.6 + Math.random() * 1.8).toFixed(2) + 's';
      box.appendChild(p);
    }
    document.body.appendChild(box);
    setTimeout(function () { box.remove(); }, 6500);
  }

  /* ---------- Admin: backdrop behind the mobile sidebar (admin.js toggles .open) ---------- */
  var side = $('.admin-side');
  if (side && 'MutationObserver' in window) {
    var backdrop = document.createElement('div');
    backdrop.className = 'admin-backdrop';
    document.body.appendChild(backdrop);
    new MutationObserver(function () {
      backdrop.classList.toggle('show', side.classList.contains('open'));
    }).observe(side, { attributes: true, attributeFilter: ['class'] });
    backdrop.addEventListener('click', function () { side.classList.remove('open'); });
    document.addEventListener('keydown', function (e) { if (e.key === 'Escape') side.classList.remove('open'); });
  }

  /* ---------- Back-to-top button on the customer site ---------- */
  if (nav) {
    var top = document.createElement('button');
    top.type = 'button';
    top.className = 'to-top';
    top.setAttribute('aria-label', 'Back to top');
    top.innerHTML = '<i class="bi bi-arrow-up"></i>';
    top.addEventListener('click', function () { window.scrollTo({ top: 0, behavior: reduceMotion ? 'auto' : 'smooth' }); });
    document.body.appendChild(top);
    var toggleTop = function () { top.classList.toggle('show', window.scrollY > 700); };
    toggleTop();
    window.addEventListener('scroll', toggleTop, { passive: true });
  }
})();
