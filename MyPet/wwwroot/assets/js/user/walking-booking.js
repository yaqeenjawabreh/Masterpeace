/* Behaviour for user/walking-booking.html only */
/* available times that depend on the chosen date */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$, params = MP.params, toast = MP.toast;
  /* ---------- available times: depend on the chosen date ----------
     Demo only: some slots are shown as already booked (the back-end will return the real ones
     and mark a slot as booked as soon as one user reserves it). Closed days come from data-closed. */
  $$('[data-avail]').forEach(function (group) {
    var form = group.closest('form'), dateInp = $('input[name=date]', form);
    var hidden = $('input[type=hidden][name=time]', form), hint = $('.avail-hint', group.parentElement);
    var closed = (group.getAttribute('data-closed') || '').split(',').filter(Boolean).map(Number);
    var seed = location.pathname.split('/').pop();
    if (dateInp) { var t = new Date(); t.setMinutes(t.getMinutes() - t.getTimezoneOffset()); dateInp.min = t.toISOString().slice(0, 10); }
    function h(str) { var x = 0; for (var i = 0; i < str.length; i++) x = (x * 31 + str.charCodeAt(i)) >>> 0; return x; }
    function render() {
      var d = dateInp && dateInp.value, btns = $$('button', group), free = 0;
      btns.forEach(function (b) { b.classList.remove('active', 'taken'); b.disabled = true; b.removeAttribute('title'); });
      if (hidden) hidden.value = '';
      $$('[data-sum="time"]').forEach(function (s) { s.textContent = '-'; });
      if (!d) { if (hint) hint.textContent = 'Choose a date to see the available times.'; return; }
      var dow = new Date(d + 'T12:00:00').getDay();
      if (closed.indexOf(dow) > -1) { if (hint) hint.textContent = 'Closed on this day. Please choose another date.'; return; }
      btns.forEach(function (b, i) {
        var taken = h(seed + d + b.textContent.trim()) % 10 < 3;
        if (taken) { b.classList.add('taken'); b.title = 'Already booked'; } else { b.disabled = false; free++; }
      });
      if (!free) { btns.slice(0, 2).forEach(function (b) { b.classList.remove('taken'); b.disabled = false; b.removeAttribute('title'); }); free = 2; }
      if (hint) hint.textContent = free + ' time' + (free > 1 ? 's' : '') + ' available. Booked times are crossed out.';
    }
    if (dateInp) { dateInp.addEventListener('change', render); dateInp.addEventListener('input', render); }
    render();
  });
})();

/* dog walking: price x duration */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$, params = MP.params, toast = MP.toast;
  /* ---------- unit price x multiplier (dog walking duration) ---------- */
  var unitForm = $('[data-unit-fee]');
  if (unitForm) {
    var unit = parseFloat(params.get('fee')) || parseFloat(unitForm.getAttribute('data-unit-fee')) || 0;
    var multSel = $('select[data-mult-select]', unitForm);
    var calcUnit = function () {
      var m = multSel && multSel.selectedOptions[0] ? (parseFloat(multSel.selectedOptions[0].getAttribute('data-mult')) || 1) : 1;
      var tot = unit * m;
      $$('[data-sum="total"]').forEach(function (e) { e.textContent = tot; });
      var h = $('input[name=total]', unitForm); if (h) h.value = tot;
    };
    if (multSel) multSel.addEventListener('change', calcUnit);
    calcUnit();
  }
})();

/* feedback thank-you: show the rating as stars */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$, params = MP.params, toast = MP.toast;
  $$('strong[data-q=rating]').forEach(function (e) { var n = parseInt(params.get('rating') || '5', 10); e.textContent = new Array(n + 1).join('\u2605'); });
})();
