/* Behaviour for user/my-bookings.html only */
/* my bookings: tabs and cancel */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$, params = MP.params, toast = MP.toast;
  /* ---------- Account: bookings tabs, cancel, pets ---------- */
  var tabBtns = $$('[data-state-tab]');
  if (tabBtns.length) {
    function showState(s) {
      tabBtns.forEach(function (b) { b.classList.toggle('btn-primary', b.getAttribute('data-state-tab') === s); b.classList.toggle('btn-outline-secondary', b.getAttribute('data-state-tab') !== s); });
      var n = 0;
      $$('.booking-item').forEach(function (it) { var m = it.getAttribute('data-state') === s; it.classList.toggle('d-none', !m); if (m) n++; });
      var e = $('.no-results'); if (e) e.classList.toggle('d-none', n !== 0);
    }
    tabBtns.forEach(function (b) { b.addEventListener('click', function () { showState(b.getAttribute('data-state-tab')); }); });
    var toCancel = null;
    // every booking is paid online by card (data-amount), so cancelling sends that money back to the card
    function refund(item) { return MP.jd(parseFloat(item.getAttribute('data-amount'))); }
    $$('[data-cancel-booking]').forEach(function (b) {
      b.addEventListener('click', function () {
        toCancel = b.closest('.booking-item');
        $('[data-cancel-note]').textContent = 'The ' + refund(toCancel) + ' you paid goes back to your card. ';
        bootstrap.Modal.getOrCreateInstance($('#cancelModal')).show();
      });
    });
    var yes = $('#cancelYes');
    if (yes) yes.addEventListener('click', function () {
      if (toCancel) {
        var back = refund(toCancel), line = $('[data-pay-line]', toCancel);
        toCancel.setAttribute('data-state', 'cancelled');
        var p = toCancel.querySelector('.state-pill'); if (p) { p.className = 'pill pill-red state-pill'; p.textContent = 'Cancelled'; }
        var c = toCancel.querySelector('[data-cancel-booking]'); if (c) c.remove();
        if (line) line.innerHTML = '<i class="bi bi-arrow-counterclockwise me-1"></i>' + back + ' refunded to your card';
        toast('Booking cancelled. ' + back + ' goes back to your card.', 'success');
        toCancel = null;
      }
      bootstrap.Modal.getInstance($('#cancelModal')).hide();
      showState('upcoming');
    });
    showState('upcoming');
  }
})();
