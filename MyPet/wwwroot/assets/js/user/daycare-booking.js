/* Behaviour for user/daycare-booking.html only */
/* drop-off times that depend on the chosen date, and the stay by the hour (day care is daytime only) */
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

/* day care by the hour: the owner chooses how many hours the pet stays. The price is hours x the center's
   hourly rate (?fee=, else data-hourly), and pick-up = drop-off + hours, which must be by closing time
   (data-close, an hour of the day: 18 = 6:00 PM). Lengths that would end later are switched off. */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$, params = MP.params;
  var form = $('form[data-hourly]');
  if (!form) return;
  var f = form.elements;
  var rate = parseFloat(params.get('fee')) || parseFloat(form.getAttribute('data-hourly')) || 0;
  var close = parseFloat(form.getAttribute('data-close')) || 18;
  function hourOf(t) { var m = /^(\d+):(\d+) (AM|PM)$/.exec(t || ''); return m ? (+m[1] % 12) + (m[3] === 'PM' ? 12 : 0) + m[2] / 60 : 0; }
  function clock(h) { var hh = Math.floor(h), mm = Math.round((h - hh) * 60); return (hh % 12 || 12) + ':' + (mm < 10 ? '0' : '') + mm + (hh < 12 ? ' AM' : ' PM'); }
  $$('[data-rate-out]').forEach(function (e) { e.textContent = rate; });
  function calc() {
    var start = hourOf(f.time.value);
    [].forEach.call(f.hours.options, function (o) { if (o.value) o.disabled = !!start && start + parseInt(o.value, 10) > close; });
    if (f.hours.selectedIndex > 0 && f.hours.options[f.hours.selectedIndex].disabled) f.hours.value = '';
    var n = parseInt(f.hours.value, 10) || 0, price = Math.round(n * rate * 1000) / 1000;
    f.pickup.value = start && n ? clock(start + n) : '';
    f.total.value = price;
    $$('[data-sum="hours"]').forEach(function (e) { e.textContent = f.hours.value || '-'; });
    $$('[data-sum="pickup"]').forEach(function (e) { e.textContent = f.pickup.value || '-'; });
    $$('[data-sum="total"]').forEach(function (e) { e.textContent = price; });
  }
  f.hours.addEventListener('change', calc);
  $('[data-pick="time"]', form).addEventListener('click', calc); // runs after base.js has stored the chosen time
  f.date.addEventListener('change', calc); // a new date clears the chosen time (available times above)
  calc();
})();

/* feedback thank-you: show the rating as stars */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$, params = MP.params, toast = MP.toast;
  $$('strong[data-q=rating]').forEach(function (e) { var n = parseInt(params.get('rating') || '5', 10); e.textContent = new Array(n + 1).join('\u2605'); });
})();
