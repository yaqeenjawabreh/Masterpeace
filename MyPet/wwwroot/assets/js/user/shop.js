/* Behaviour for user/shop.html only */
/* shop: each card's "View details" opens the product page (product.html?item=<key>), where the customer chooses
   the size or colour and adds it to the cart. The card's rating and options come from catalog.js, the same
   numbers as the product page. */
(function () {
  'use strict';
  var $$ = MP.$$;

  var cat = MP.catalog;
  if (!cat) return;
  $$('[data-rating-for]').forEach(function (el) {
    var p = cat.items[el.getAttribute('data-rating-for')];
    if (!p) return;
    var s = cat.stats(p);
    el.innerHTML = '<span class="stars">' + cat.starsHtml(s.avg) + '</span> <strong>' + s.avg.toFixed(1) + '</strong> <span class="text-muted">(' + s.count + ')</span>';
    el.setAttribute('aria-label', s.avg.toFixed(1) + ' out of 5 stars from ' + s.count + ' reviews');
  });
  // "3 colours · 2 sizes": tells the customer there is more to choose on the product page
  $$('[data-opts-for]').forEach(function (el) {
    var p = cat.items[el.getAttribute('data-opts-for')];
    if (!p) return;
    var parts = p.options.filter(function (o) { return o.values.length > 1; }).map(function (o) {
      var word = o.kind === 'color' ? 'colour' : o.name.toLowerCase();
      return o.values.length + ' ' + (/(x|s|sh|ch)$/.test(word) ? word + 'es' : word + 's');
    });
    var prices = p.options.reduce(function (all, o) { return all.concat(o.values.filter(function (v) { return v.price !== undefined; }).map(function (v) { return v.price; })); }, []);
    if (prices.length && Math.max.apply(null, prices) > Math.min.apply(null, prices)) parts.push('from ' + MP.jd(Math.min.apply(null, prices)));
    el.textContent = parts.join(' · ');
  });
})();
