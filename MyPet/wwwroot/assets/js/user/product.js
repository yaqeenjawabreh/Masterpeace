/* Behaviour for user/product.html only: one page for every shop product, product.html?item=<key>
   (the keys and details are in catalog.js). Draws the gallery, the options (colour, size, ...) with their price,
   the stock, the specifications, the reviews (summary, filter, sort, "helpful", write a review) and related products.
   Add to cart works like the shop (badge + toast); "Buy now" opens the cart with this item in the URL
   (cart.html?add=<key>&opt=...&qty=...), as everything that travels between pages does on this site. */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$, params = MP.params, toast = MP.toast, esc = function (s) { return String(s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); };
  var cat = MP.catalog, key = params.get('item') || (params.get('name') && cat.slug(params.get('name'))) || '';
  var p = cat.items[key];
  var page = $('#productPage');
  if (!page) return;
  if (!p) {
    page.innerHTML = '<div class="text-center py-5"><i class="bi bi-search fs-1 text-muted"></i><h1 class="h4 mt-3">We could not find this product</h1><p class="text-muted">It may have been removed from the shop.</p><a class="btn btn-primary" href="shop.html">Back to the shop</a></div>';
    $$('a[href]', page).forEach(MP.fixLink);
    return;
  }
  document.title = p.name + ' | mypet';
  var IMG = '../assets/img/';
  var member = !MP.visitor;
  function set(name, html) { $$('[data-pd="' + name + '"]').forEach(function (e) { e.innerHTML = html; }); }
  function fmtDate(d) { return new Date(d + 'T12:00:00').toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' }); }
  function initials(n) { return n.split(/\s+/).map(function (w) { return w.charAt(0); }).join('').slice(0, 2).toUpperCase(); }

  /* ---------- Header: breadcrumb, gallery, name, rating ---------- */
  var catLink = $('[data-pd="catLink"]');
  catLink.textContent = p.cat;
  catLink.setAttribute('href', 'shop.html?pet=' + encodeURIComponent(p.pet));
  MP.fixLink(catLink);
  set('crumbName', esc(p.name));
  set('name', esc(p.name));
  set('meta', esc(p.brand) + ' · ' + esc(p.cat) + ' · For ' + esc(p.pet.toLowerCase()) + ' · <span class="text-xs">SKU ' + esc(p.sku) + '</span>');
  set('summary', esc(p.summary));

  var main = $('[data-pd="main"]'), thumbs = $('[data-pd="thumbs"]');
  main.className += ' ' + p.tone;
  main.innerHTML = '<i class="bi ' + p.icon + '"></i>';
  function showImage(src) {
    var old = $('img', main); if (old) old.remove();
    if (!src) return;
    var img = document.createElement('img');
    img.className = 'ph-img' + (p.contain ? ' ph-contain' : '');
    img.alt = p.name;
    img.src = IMG + src;
    img.onerror = function () { img.remove(); };
    main.appendChild(img);
  }
  showImage(p.images[0]);
  if (p.images.length > 1) {
    p.images.forEach(function (src, i) {
      var b = document.createElement('button');
      b.type = 'button';
      b.className = 'pd-thumb ' + p.tone + (i === 0 ? ' active' : '');
      b.setAttribute('aria-label', 'Photo ' + (i + 1) + ' of ' + p.images.length);
      b.innerHTML = '<i class="bi ' + p.icon + '"></i><img class="ph-img' + (p.contain ? ' ph-contain' : '') + '" src="' + IMG + src + '" alt="" onerror="this.remove()">';
      b.addEventListener('click', function () {
        $$('.pd-thumb', thumbs).forEach(function (t) { t.classList.remove('active'); });
        b.classList.add('active');
        showImage(src);
      });
      thumbs.appendChild(b);
    });
  }

  function drawRating() {
    var s = cat.stats(p);
    set('rating', '<span class="stars">' + cat.starsHtml(s.avg) + '</span><strong>' + s.avg.toFixed(1) + '</strong><span class="text-muted">(' + s.count + ' reviews)</span>');
    set('reviewCount', String(s.count));
    return s;
  }
  drawRating();

  /* ---------- Options, price and stock ---------- */
  var chosen = {};
  var optBox = $('[data-pd="options"]');
  p.options.forEach(function (o) {
    var g = document.createElement('div');
    g.className = 'pd-opt';
    var list = o.values.map(function (v, i) {
      if (o.kind === 'color') {
        return '<button type="button" class="pd-swatch' + (i === 0 ? ' active' : '') + '" role="radio" aria-checked="' + (i === 0) + '" aria-label="' + esc(v.label) + '" title="' + esc(v.label) + '" data-value="' + esc(v.label) + '" style="--sw: var(--swatch-' + v.swatch + ')"></button>';
      }
      var extra = v.price !== undefined ? '<small>' + MP.jd(v.price) + '</small>' : '';
      return '<button type="button" class="pd-choice' + (i === 0 ? ' active' : '') + '" role="radio" aria-checked="' + (i === 0) + '" data-value="' + esc(v.label) + '">' + esc(v.label) + extra + '</button>';
    }).join('');
    g.innerHTML = '<div class="form-label mb-2">' + esc(o.name) + ': <strong data-opt-val>' + esc(o.values[0].label) + '</strong></div><div class="pd-choices" role="radiogroup" aria-label="' + esc(o.name) + '">' + list + '</div>' +
      (o.kind === 'size' && p.sizeGuide ? '<div class="small text-muted mt-2"><i class="bi bi-rulers me-1"></i>' + esc(p.sizeGuide) + '</div>' : '');
    chosen[o.name] = o.values[0];
    $$('button', g).forEach(function (b, i) {
      b.addEventListener('click', function () {
        $$('button', g).forEach(function (x) { x.classList.remove('active'); x.setAttribute('aria-checked', 'false'); });
        b.classList.add('active');
        b.setAttribute('aria-checked', 'true');
        chosen[o.name] = o.values[i];
        $('[data-opt-val]', g).textContent = o.values[i].label;
        update();
      });
    });
    optBox.appendChild(g);
  });

  var qty = 1, qtyEl = $('[data-pd="qty"]');
  function unitPrice() {
    var price = p.price;
    p.options.forEach(function (o) { if (chosen[o.name].price !== undefined) price = chosen[o.name].price; });
    return price;
  }
  function optionText() { return p.options.map(function (o) { return chosen[o.name].label; }).join(' · '); }
  var addBtn = $('[data-pd="add"]'), buy = $('[data-pd="buy"]');
  function update() {
    var unit = unitPrice();
    set('price', MP.jd(unit));
    set('priceNote', qty > 1 ? qty + ' × ' + MP.jd(unit) + ' = <strong>' + MP.jd(Math.round(unit * qty * 1000) / 1000) + '</strong>' : '');
    set('reviewOption', esc(optionText() || p.name));
    var target = 'cart.html?' + new URLSearchParams({ add: key, opt: optionText(), qty: qty, price: unit }).toString();
    buy.setAttribute('href', target);
    MP.fixLink(buy);
  }
  if (p.stock <= 0) {
    set('stock', '<span class="pill pill-red"><i class="bi bi-x-circle me-1"></i>Out of stock</span><span class="small text-muted ms-2">We are restocking it soon.</span>');
    addBtn.disabled = true;
    addBtn.removeAttribute('data-add-cart');
    addBtn.innerHTML = 'Out of stock';
    addBtn.className = 'btn btn-secondary px-4';
    buy.classList.add('d-none');
    var notify = document.createElement('button');
    notify.type = 'button';
    notify.className = 'btn btn-outline-primary px-4';
    notify.innerHTML = '<i class="bi bi-bell me-1"></i>Notify me';
    notify.addEventListener('click', function () {
      if (MP.visitor) { location.href = MP.signInFor(MP.here); return; }
      notify.disabled = true;
      notify.innerHTML = '<i class="bi bi-check2 me-1"></i>We will email you';
      toast('We will email you when ' + p.name + ' is back in stock.', 'success');
    });
    buy.parentElement.insertBefore(notify, buy);
  } else if (p.stock < 10) {
    set('stock', '<span class="pill pill-amber"><i class="bi bi-hourglass-split me-1"></i>Only ' + p.stock + ' left</span><span class="small text-muted ms-2">Order soon.</span>');
  } else {
    set('stock', '<span class="pill pill-green"><i class="bi bi-check2-circle me-1"></i>In stock</span><span class="small text-muted ms-2">Ships in 1 to 2 days.</span>');
  }
  $('.qty-box', page).addEventListener('click', function (e) {
    var b = e.target.closest('button'); if (!b) return;
    var max = Math.max(1, Math.min(20, p.stock || 1));
    if (b.hasAttribute('data-plus')) { if (qty >= max) toast('You can order up to ' + max + ' of this item.'); qty = Math.min(qty + 1, max); }
    if (b.hasAttribute('data-minus')) qty = Math.max(qty - 1, 1);
    qtyEl.textContent = qty;
    update();
  });
  // base.js sends visitors to sign in first (its click handler runs before this one)
  addBtn.addEventListener('click', function () {
    if (!addBtn.hasAttribute('data-add-cart')) return;
    $$('.mp-badge[data-cart-badge]').forEach(function (bd) { bd.textContent = (parseInt(bd.textContent, 10) || 0) + qty; });
    toast('"' + p.name + (optionText() ? ' (' + optionText() + ')' : '') + '" × ' + qty + ' added to cart', 'success');
  });
  update();

  /* ---------- Description and specifications ---------- */
  set('description', p.description.map(function (t) { return '<p>' + esc(t) + '</p>'; }).join('') +
    '<ul class="pd-highlights">' + p.highlights.map(function (h) { return '<li><i class="bi bi-check-circle-fill"></i>' + esc(h) + '</li>'; }).join('') + '</ul>');
  set('specs', '<table class="table pd-specs mb-0"><tbody>' +
    [['Category', p.cat + ' for ' + p.pet.toLowerCase()]].concat(p.specs).concat(p.options.map(function (o) { return ['Available ' + o.name.toLowerCase(), o.values.map(function (v) { return v.label; }).join(', ')]; }))
      .map(function (r) { return '<tr><th scope="row">' + esc(r[0]) + '</th><td>' + esc(r[1]) + '</td></tr>'; }).join('') + '</tbody></table>');
  var askBtn = $('[data-pd="ask"]');
  if (askBtn) askBtn.setAttribute('data-ask-ai', 'Is the ' + p.name + ' a good choice for my ' + p.pet.toLowerCase().replace(/s$/, '') + '? Which option should I pick?');

  /* ---------- Reviews ---------- */
  var reviews = p.reviews.map(function (r, i) { return Object.assign({ id: i, verified: true }, r); });
  var listEl = $('[data-pd="reviews"]'), sortSel = $('#reviewSort'), filterStars = 0;
  function drawSummary() {
    var s = drawRating(), r = p.ratings;
    set('scoreBig', s.avg.toFixed(1));
    set('scoreStars', cat.starsHtml(s.avg));
    set('scoreCount', 'Based on ' + s.count + ' reviews');
    var bars = '';
    for (var n = 5; n >= 1; n--) {
      var c = r[5 - n], pct = s.count ? Math.round(c / s.count * 100) : 0;
      bars += '<button type="button" class="pd-bar' + (filterStars === n ? ' active' : '') + '" data-stars="' + n + '" aria-label="Show ' + n + '-star reviews (' + c + ')">' +
        '<span>' + n + ' <i class="bi bi-star-fill"></i></span><span class="pd-bar-track"><span style="width:' + pct + '%"></span></span><span class="text-muted">' + c + '</span></button>';
    }
    set('bars', bars);
    $$('.pd-bar').forEach(function (b) {
      b.addEventListener('click', function () {
        var n = parseInt(b.getAttribute('data-stars'), 10);
        filterStars = filterStars === n ? 0 : n;
        drawSummary();
        drawList();
      });
    });
  }
  function drawList() {
    var sort = sortSel ? sortSel.value : 'new';
    var shown = reviews.filter(function (r) { return !filterStars || r.stars === filterStars; }).sort(function (a, b) {
      if (sort === 'high') return b.stars - a.stars || b.date.localeCompare(a.date);
      if (sort === 'low') return a.stars - b.stars || b.date.localeCompare(a.date);
      if (sort === 'helpful') return b.helpful - a.helpful;
      return b.date.localeCompare(a.date);
    });
    var total = cat.stats(p).count;
    set('reviewInfo', filterStars
      ? 'Showing ' + shown.length + ' ' + filterStars + '-star review' + (shown.length === 1 ? '' : 's') + ' <button type="button" class="btn btn-link btn-sm p-0 ms-1" data-clear-filter>Show all</button>'
      : 'Showing the latest ' + shown.length + ' of ' + total + ' reviews');
    var clear = $('[data-clear-filter]');
    if (clear) clear.addEventListener('click', function () { filterStars = 0; drawSummary(); drawList(); });
    listEl.innerHTML = shown.length ? shown.map(function (r) {
      return '<article class="pd-review' + (r.mine ? ' is-new' : '') + '"><span class="pd-av">' + esc(initials(r.name)) + '</span><div class="flex-grow-1 min-w-0">' +
        '<div class="d-flex justify-content-between flex-wrap gap-1"><div><strong class="text-dark">' + esc(r.name) + '</strong>' + (r.verified ? ' <span class="pill pill-green ms-1"><i class="bi bi-patch-check me-1"></i>Verified purchase</span>' : '') + '</div>' +
        '<span class="small text-muted">' + fmtDate(r.date) + '</span></div>' +
        '<div class="stars small my-1" aria-label="' + r.stars + ' out of 5 stars">' + cat.starsHtml(r.stars) + '</div>' +
        '<div class="fw-semibold text-dark">' + esc(r.title) + '</div><p class="mb-2 small">' + esc(r.text) + '</p>' +
        '<div class="d-flex flex-wrap gap-3 align-items-center small text-muted"><span><i class="bi bi-bag me-1"></i>' + esc(r.option) + '</span>' +
        '<button type="button" class="btn btn-link btn-sm p-0 pd-helpful" data-helpful="' + r.id + '"' + (r.voted ? ' disabled' : '') + '><i class="bi bi-hand-thumbs-up me-1"></i>Helpful (' + r.helpful + ')</button></div></div></article>';
    }).join('') : '<div class="text-center text-muted py-4">No ' + filterStars + '-star reviews yet.</div>';
    $$('[data-helpful]', listEl).forEach(function (b) {
      b.addEventListener('click', function () {
        var r = reviews.filter(function (x) { return x.id === +b.getAttribute('data-helpful'); })[0];
        if (!r || r.voted) return;
        r.helpful++; r.voted = true;
        b.disabled = true;
        b.innerHTML = '<i class="bi bi-hand-thumbs-up-fill me-1"></i>Helpful (' + r.helpful + ')';
      });
    });
  }
  if (sortSel) sortSel.addEventListener('change', drawList);
  drawSummary();
  drawList();

  // write a review: members only (visitors log in first and come back to the reviews)
  var form = $('#reviewForm'), writeBtn = $('[data-pd="write"]'), starsVal = 0;
  if (writeBtn) {
    if (!member) {
      writeBtn.innerHTML = '<i class="bi bi-box-arrow-in-right me-1"></i>Log in to write a review';
      writeBtn.addEventListener('click', function () { location.href = MP.signInFor(MP.here.split('#')[0] + '#reviews'); });
    } else {
      writeBtn.addEventListener('click', function () { form.hidden = false; writeBtn.classList.add('d-none'); $('[data-star]', form).focus(); });
    }
  }
  if (form) {
    var starBtns = $$('[data-star]', form), starErr = $('[data-star-error]', form);
    function paintStars(n) { starBtns.forEach(function (b, i) { var on = i < n; b.classList.toggle('on', on); b.setAttribute('aria-checked', i + 1 === n ? 'true' : 'false'); $('i', b).className = on ? 'bi bi-star-fill' : 'bi bi-star'; }); }
    starBtns.forEach(function (b, i) {
      b.addEventListener('click', function () { starsVal = i + 1; paintStars(starsVal); starErr.classList.add('d-none'); $('[data-star-label]', form).textContent = ['', 'Poor', 'Fair', 'Good', 'Very good', 'Excellent'][starsVal]; });
      b.addEventListener('mouseenter', function () { paintStars(i + 1); });
      b.addEventListener('mouseleave', function () { paintStars(starsVal); });
    });
    $('[data-review-cancel]', form).addEventListener('click', function () { form.hidden = true; form.reset(); form.classList.remove('was-validated'); starsVal = 0; paintStars(0); writeBtn.classList.remove('d-none'); });
    form.addEventListener('submit', function (e) {
      e.preventDefault();
      var ok = form.checkValidity();
      if (!starsVal) { ok = false; starErr.classList.remove('d-none'); }
      form.classList.add('was-validated');
      if (!ok) { var bad = starsVal ? $(':invalid', form) : starBtns[0]; if (bad) bad.focus(); return; }
      var who = (($('.mp-navbar .dropdown-menu .fw-semibold') || {}).textContent || 'You').trim().split(' ');
      reviews.push({ id: reviews.length, name: who[0] + (who[1] ? ' ' + who[1].charAt(0) + '.' : ''), stars: starsVal, date: new Date().toISOString().slice(0, 10),
        option: optionText() || p.name, title: form.elements.title.value.trim(), text: form.elements.text.value.trim(), helpful: 0, verified: true, mine: true });
      p.ratings[5 - starsVal]++;
      filterStars = 0;
      if (sortSel) sortSel.value = 'new';
      drawSummary();
      drawList();
      form.hidden = true;
      form.reset();
      form.classList.remove('was-validated');
      toast('Thank you! Your ' + starsVal + '-star review is now on the page. The new average is ' + cat.stats(p).avg.toFixed(1) + '.', 'success');
      starsVal = 0; paintStars(0);
      writeBtn.classList.remove('d-none');
    });
  }
  if (location.hash === '#reviews') {
    var tab = $('#tab-reviews');
    if (tab && window.bootstrap) bootstrap.Tab.getOrCreateInstance(tab).show();
  }
  $$('a[href="#reviews"]').forEach(function (a) {
    a.addEventListener('click', function (e) {
      e.preventDefault();
      var tab = $('#tab-reviews');
      if (tab) bootstrap.Tab.getOrCreateInstance(tab).show();
      $('#pdTabs').scrollIntoView({ behavior: 'smooth', block: 'start' });
    });
  });

  /* ---------- Related products: same pet first, then same category ---------- */
  var others = Object.keys(cat.items).filter(function (k) { return k !== key; });
  var related = others.filter(function (k) { return cat.items[k].pet === p.pet; })
    .concat(others.filter(function (k) { return cat.items[k].pet !== p.pet && cat.items[k].cat === p.cat; })).slice(0, 4);
  set('related', related.map(function (k) {
    var r = cat.items[k], s = cat.stats(r);
    return '<div class="col-6 col-lg-3"><a class="mp-card d-flex flex-column h-100 text-decoration-none" href="product.html?item=' + k + '">' +
      '<div class="mp-card-img ' + r.tone + '"><i class="bi ' + r.icon + '"></i>' + (r.images[0] ? '<img class="ph-img' + (r.contain ? ' ph-contain' : '') + '" src="' + IMG + r.images[0] + '" alt="" loading="lazy" onerror="this.remove()">' : '') + '</div>' +
      '<div class="p-3"><div class="small text-muted">' + esc(r.cat) + ' · ' + esc(r.pet) + '</div><div class="fw-semibold text-dark mb-1">' + esc(r.name) + '</div>' +
      '<div class="text-xs mb-1"><span class="stars">' + cat.starsHtml(s.avg) + '</span> <strong>' + s.avg.toFixed(1) + '</strong> <span class="text-muted">(' + s.count + ')</span></div>' +
      '<div class="price">' + MP.jd(r.price) + '</div></div></a></div>';
  }).join(''));
  $$('[data-pd="related"] a[href]').forEach(MP.fixLink);
})();
