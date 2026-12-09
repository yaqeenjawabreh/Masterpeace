/* Behaviour for user/cart.html only */
/* cart: quantities, totals and promo code */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$, params = MP.params, toast = MP.toast;

  /* ---------- "Buy now" on a product page: cart.html?add=<key>&opt=<options>&qty=<n>&price=<unit> ----------
     The price is only accepted if the product really has it (a value of one of its options), otherwise the
     product's own price is used: the URL can be edited by anyone. The back-end will price the cart itself. */
  var added = MP.catalog && MP.catalog.items[params.get('add')];
  var firstRow = $('[data-cart-row]');
  if (added && firstRow) {
    var key = params.get('add'), qty = Math.min(Math.max(parseInt(params.get('qty'), 10) || 1, 1), 20);
    var prices = [added.price];
    added.options.forEach(function (o) { o.values.forEach(function (v) { if (v.price !== undefined) prices.push(v.price); }); });
    var unit = parseFloat(params.get('price'));
    if (prices.indexOf(unit) === -1) unit = added.price;
    var opt = (params.get('opt') || '').slice(0, 120);
    var row = document.createElement('div');
    row.className = 'd-flex align-items-center gap-3 py-3 border-bottom';
    row.setAttribute('data-cart-row', '');
    row.setAttribute('data-price', unit);
    row.innerHTML = '<span class="mp-thumb ' + added.tone + '" style="width:60px;height:60px"><i class="bi ' + added.icon + '"></i>' +
      (added.images[0] ? '<img class="ph-img' + (added.contain ? ' ph-contain' : '') + '" src="../assets/img/' + added.images[0] + '" alt="" onerror="this.remove()">' : '') + '</span>' +
      '<div class="flex-grow-1"><a class="fw-semibold small product-link d-block" href="product.html?item=' + key + '"></a><div class="text-muted text-xs"></div></div>' +
      '<div class="qty-box"><button type="button" data-minus aria-label="Decrease">&minus;</button><span class="qty-val">' + qty + '</span><button type="button" data-plus aria-label="Increase">+</button></div>' +
      '<div class="price text-end line-total" style="min-width:64px"></div>' +
      '<button class="act-btn del" type="button" data-remove aria-label="Remove"><i class="bi bi-trash"></i></button>';
    $('a', row).textContent = added.name;
    $('.text-xs', row).textContent = (opt ? opt + ' · ' : '') + MP.jd(unit) + ' each';
    MP.fixLink($('a', row));
    firstRow.parentElement.insertBefore(row, firstRow);
    $$('.mp-badge[data-cart-badge]').forEach(function (bd) { bd.textContent = (parseInt(bd.textContent, 10) || 0) + qty; });
    toast('"' + added.name + '" × ' + qty + ' added to your cart', 'success');
  }

  /* ---------- Cart ---------- */
  var cartRows = $$('[data-cart-row]');
  if (cartRows.length || $('#cartTotals')) {
    var discount = 0;
    var money = function (n) { return n.toFixed(1) + ' JD'; };
    function recalc() {
      var rows = $$('[data-cart-row]');
      var sub = 0, items = 0;
      rows.forEach(function (r) {
        var qty = parseInt(r.querySelector('.qty-val').textContent, 10);
        var price = parseFloat(r.getAttribute('data-price'));
        r.querySelector('.line-total').textContent = money(qty * price);
        sub += qty * price; items += qty;
      });
      var ship = sub === 0 ? 0 : (sub >= 50 ? 0 : 3);
      var disc = sub * discount;
      $('#subTotal').textContent = money(sub);
      $('#shipTotal').textContent = ship === 0 && sub > 0 ? 'Free' : money(ship);
      $('#discTotal').textContent = '-' + money(disc);
      $('#grandTotal').textContent = money(sub + ship - disc);
      $$('[data-cart-count]').forEach(function (e) { e.textContent = items; });
      var empty = $('#cartEmpty'), full = $('#cartFull');
      if (empty && full) { empty.classList.toggle('d-none', rows.length !== 0); full.classList.toggle('d-none', rows.length === 0); }
      var co = $('#checkoutBtn'); if (co) co.classList.toggle('disabled', rows.length === 0);
    }
    $$('[data-cart-row]').forEach(function (row) {
      row.addEventListener('click', function (e) {
        var b = e.target.closest('button'); if (!b) return;
        var q = row.querySelector('.qty-val'), n = parseInt(q.textContent, 10);
        if (b.hasAttribute('data-plus')) q.textContent = Math.min(n + 1, 20);
        if (b.hasAttribute('data-minus')) q.textContent = Math.max(n - 1, 1);
        if (b.hasAttribute('data-remove')) { row.remove(); toast('Item removed'); }
        recalc();
      });
    });
    var promoBtn = $('#applyPromo');
    if (promoBtn) promoBtn.addEventListener('click', function () {
      var code = ($('#promoInput').value || '').trim().toUpperCase();
      var msg = $('#promoMsg');
      if (code === 'PET10') { discount = 0.1; msg.textContent = '10% discount applied'; msg.className = 'small text-success mt-1'; }
      else { discount = 0; msg.textContent = code ? 'Invalid code. Try PET10' : 'Enter a code'; msg.className = 'small text-danger mt-1'; }
      recalc();
    });
    recalc();
  }
})();
