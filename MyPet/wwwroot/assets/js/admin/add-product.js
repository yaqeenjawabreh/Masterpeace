/* Behaviour for admin/add-product.html only */
/* A new product needs at least 1 in stock. Editing one (?name=) may set 0: the shop then shows it as out of stock.
   The "Product page details" card fills the product's own page (user/product.html): colours, sizes with their
   prices, highlights and specifications. Each line is checked here and a preview shows the choices customers get.
   base.js then sends the fields on like the rest of the form. */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$;
  var stock = $('#f-stock');
  if (stock && MP.params.get('name')) {
    stock.min = 0;
    stock.parentElement.querySelector('.invalid-feedback').textContent = 'Enter a whole number (0 means out of stock).';
  }

  var sizes = $('#f-sizes'), specs = $('#f-specs'), colors = $('#f-colors'), price = $('#f-price');
  var preview = $('[data-opt-preview]'), body = $('[data-opt-preview-body]');
  if (!sizes || !preview) return;
  function lines(el) { return el.value.split('\n').map(function (l) { return l.trim(); }).filter(Boolean); }
  function esc(s) { return String(s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); }

  // "4 kg = 22" or just "4 kg" (costs the product price); a price must be above 0
  function parseSizes() {
    var out = [], bad = null;
    lines(sizes).forEach(function (l, i) {
      var m = /^(.+?)\s*(?:=\s*(\d+(?:\.\d{1,3})?))?$/.exec(l);
      var wrong = !m || (m[2] === undefined && l.indexOf('=') > -1) || (m[2] !== undefined && !(parseFloat(m[2]) > 0));
      if (wrong) { if (bad === null) bad = i + 1; return; }
      out.push({ label: m[1], price: m[2] !== undefined ? parseFloat(m[2]) : null });
    });
    return { list: out, bad: bad };
  }
  function check() {
    var s = parseSizes(), msg = $('[data-sizes-msg]');
    sizes.setCustomValidity(s.bad ? 'line ' + s.bad : '');
    if (msg) msg.textContent = s.bad ? 'Line ' + s.bad + ': write it as "size = price", e.g. 4 kg = 22.' : 'Write each line as "size = price", e.g. 4 kg = 22.';
    var badSpec = lines(specs).some(function (l) { return !/^[^:]{1,40}:\s*\S/.test(l); });
    specs.setCustomValidity(badSpec ? 'label: value' : '');

    var cols = colors.value.split(',').map(function (c) { return c.trim(); }).filter(Boolean);
    var base = parseFloat(price.value);
    var html = '';
    if (cols.length) html += '<div class="small text-muted mb-1">Colour</div><div class="d-flex flex-wrap gap-2 mb-3">' + cols.map(function (c) { return '<span class="pill pill-gray">' + esc(c) + '</span>'; }).join('') + '</div>';
    if (s.list.length) html += '<div class="small text-muted mb-1">Size</div><div class="d-flex flex-wrap gap-2">' + s.list.map(function (z) {
      var p = z.price !== null ? z.price : base;
      return '<span class="pill pill-gray">' + esc(z.label) + (p > 0 ? ' · ' + MP.jd(p) : '') + '</span>';
    }).join('') + '</div>';
    body.innerHTML = html;
    preview.hidden = !html;
  }
  [sizes, specs, colors, price].forEach(function (el) { el.addEventListener('input', check); });
  check();
})();
