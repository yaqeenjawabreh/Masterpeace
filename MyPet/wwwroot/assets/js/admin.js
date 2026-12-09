/* mypet admin shared behaviour: sidebar, delete confirm, status buttons, upload preview */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$, params = MP.params, toast = MP.toast;
  // admin sidebar toggle (mobile)
  var sideBtn = $('#adminSideToggle');
  if (sideBtn) sideBtn.addEventListener('click', function () { $('.admin-side').classList.toggle('open'); });

  // image preview (admin add pages)
  $$('input[type=file][data-preview]').forEach(function (inp) {
    var zone = $(inp.getAttribute('data-preview'));
    inp.addEventListener('change', function () {
      var f = inp.files && inp.files[0]; if (!f || !zone) return;
      var url = URL.createObjectURL(f);
      var old = zone.querySelector('img'); if (old) old.remove();
      var img = document.createElement('img'); img.src = url; img.alt = 'Preview'; zone.appendChild(img);
    });
  });

  /* ---------- Admin: delete confirm, dismiss rows ---------- */
  var delTarget = null;
  // one listener for the page, so rows added later (a pet just saved) can be deleted too
  document.addEventListener('click', function (e) {
    var b = e.target.closest && e.target.closest('.act-btn.del');
    if (!b) return;
    delTarget = b.closest('tr, .del-row');
    var lbl = $('#delName'); if (lbl) lbl.textContent = (delTarget.getAttribute('data-label') || 'this item');
    bootstrap.Modal.getOrCreateInstance($('#deleteModal')).show();
  });
  var delYes = $('#deleteYes');
  if (delYes) delYes.addEventListener('click', function () {
    if (delTarget) { delTarget.remove(); toast('Deleted', 'success'); }
    bootstrap.Modal.getInstance($('#deleteModal')).hide();
    var c = $('[data-count]'); if (c) c.textContent = $$('.filter-item').filter(function (r) { return !r.classList.contains('d-none'); }).length;
  });
  $$('[data-row-action]').forEach(function (b) {
    b.addEventListener('click', function () {
      var row = b.closest('.del-row, tr'); var a = b.getAttribute('data-row-action');
      toast(a === 'approve' ? 'Request approved' : 'Request declined', a === 'approve' ? 'success' : 'secondary');
      if (row) row.remove();
    });
  });
  $$('[data-toggle-status]').forEach(function (b) {
    b.addEventListener('click', function () {
      var row = b.closest('tr'); var pill = row.querySelector('.status-pill');
      var on = pill.classList.contains('pill-green');
      pill.className = 'pill dot status-pill ' + (on ? 'pill-red' : 'pill-green');
      var ic = b.querySelector('i'); if (ic) ic.className = on ? 'bi bi-check2' : 'bi bi-slash-circle';
      pill.textContent = on ? b.getAttribute('data-off') : b.getAttribute('data-on');
      row.setAttribute('data-status', pill.textContent);
      toast('Status updated');
    });
  });

  /* ---------- admin: change a status pill from a button or a select ---------- */
  var PILL = { Confirmed: 'pill-green', Approved: 'pill-green', Active: 'pill-green', Delivered: 'pill-green', Published: 'pill-green', Completed: 'pill-green',
               Pending: 'pill-amber', 'Checked in': 'pill-blue', Processing: 'pill-amber', Declined: 'pill-red', Cancelled: 'pill-red', Banned: 'pill-red', Shipped: 'pill-blue',
               Settled: 'pill-green', Paid: 'pill-green', Due: 'pill-amber', Invited: 'pill-blue', Suspended: 'pill-red', Available: 'pill-green', Adopted: 'pill-blue' };
  function setPill(scope, label) {
    var pill = scope.querySelector('.status-pill'); if (!pill) return;
    pill.className = 'pill status-pill sp ' + (PILL[label] || 'pill-gray');
    pill.textContent = label;
    if (scope.tagName === 'TR') scope.setAttribute('data-status', label);
  }
  MP.setPill = setPill;
  $$('[data-set-status]').forEach(function (b) {
    b.addEventListener('click', function (e) {
      e.preventDefault();
      var label = b.getAttribute('data-set-status');
      setPill(b.closest('tr') || document, label);
      toast(b.getAttribute('data-msg') || ('Status changed to ' + label), 'success');
    });
  });
  $$('select[data-status-select]').forEach(function (sel) {
    sel.addEventListener('change', function () { setPill(document, sel.value); });
  });

  /* ---------- Admin cancels a booking (admin/bookings.html and admin/booking-details.html) ----------
     For when the provider cannot cancel it themselves (unreachable, closed, emergency) or the customer asked
     support. A [data-admin-cancel] button works on its table row, or on the whole details page. The customer is
     refunded in full on their card, the booking leaves the provider's payout, and both are notified.
     As everywhere in the admin, the back-end will save it (dbo.sp_AdminCancelBooking in database/01_create_mypet_database.sql). */
  var cancelModal = $('#adminCancelModal'), cancelForm = $('#adminCancelForm'), cancelScope = null;
  function bookingOf(scope) {
    if (scope.tagName === 'TR') {
      var cells = scope.children;
      return { customer: ($('.ent .nm', scope) || {}).textContent || 'the customer', provider: scope.getAttribute('data-label') || 'the provider',
               service: cells[1] ? cells[1].textContent.trim() : '', when: cells[3] ? cells[3].textContent.trim() : '', amount: parseFloat(scope.getAttribute('data-invoice')) || 0 };
    }
    var q = function (k) { var e = $('[data-q="' + k + '"]'); return e ? e.textContent.trim() : ''; }, inv = $('[data-invoice]');
    return { customer: q('customer') || 'the customer', provider: q('provider') || 'the provider', service: q('service'), when: q('date'), amount: inv ? parseFloat(inv.getAttribute('data-invoice')) || 0 : 0 };
  }
  document.addEventListener('click', function (e) {
    var b = e.target.closest && e.target.closest('[data-admin-cancel]');
    if (!b || !cancelModal) return;
    cancelScope = b.closest('tr') || document.body;
    var bk = bookingOf(cancelScope);
    cancelForm.reset();
    cancelForm.classList.remove('was-validated');
    $('[data-cancel-who]', cancelModal).textContent = bk.service + ' with ' + bk.provider + ' · ' + bk.when + ' · ' + bk.customer;
    $('[data-cancel-refund]', cancelModal).textContent = bk.amount ? MP.jd(bk.amount) : 'Nothing was paid';
    bootstrap.Modal.getOrCreateInstance(cancelModal).show();
  });
  if (cancelForm) cancelForm.addEventListener('submit', function (e) {
    e.preventDefault();
    if (!cancelScope) return;
    cancelForm.classList.add('was-validated');
    if (!cancelForm.checkValidity()) { $(':invalid', cancelForm).focus(); return; }
    var bk = bookingOf(cancelScope), why = cancelForm.elements.why.value, refund = bk.amount ? MP.jd(bk.amount) : '';
    var today = new Date().toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
    var info = 'Cancelled by mypet on ' + today + '. Reason: ' + why + '.' + (refund ? ' ' + refund + ' refunded to the customer\'s card.' : '');
    if (cancelScope.tagName === 'TR') {
      var row = cancelScope, cell = $('[data-invoice-cell]', row), view = $('a.act-btn[href^="booking-details.html"]', row);
      setPill(row, 'Cancelled');
      row.removeAttribute('data-invoice');
      if (cell) cell.innerHTML = refund ? '<div class="nm">Refunded</div><div class="sb">' + refund + ' to the card</div>' : '-';
      if (view) {
        var qs = new URLSearchParams(view.getAttribute('href').split('?')[1] || '');
        qs.set('status', 'Cancelled'); qs.set('cancelledBy', 'mypet'); qs.set('why', why); qs.set('refund', bk.amount);
        view.setAttribute('href', 'booking-details.html?' + qs.toString());
      }
      $$('[data-admin-cancel]', row).forEach(function (x) { x.remove(); });
      // the stat cards above the table: one less confirmed, one more cancelled
      $$('.stat-card').forEach(function (card) {
        var label = ($('.small.text-muted', card) || {}).textContent, num = $('.stat-num', card);
        if (!num) return;
        var n = parseInt(num.textContent.replace(/\D/g, ''), 10) || 0;
        if (label === 'Confirmed') num.textContent = Math.max(0, n - 1);
        if (label === 'Cancelled') num.textContent = n + 1;
      });
      var filter = $('#svcSel'); if (filter) filter.dispatchEvent(new Event('change', { bubbles: true }));
    } else {
      setPill(document, 'Cancelled');
      showCancelled(info);
    }
    bootstrap.Modal.getInstance(cancelModal).hide();
    cancelScope = null;
    toast('Booking cancelled. ' + (refund ? refund + ' goes back to ' + bk.customer + '\'s card. ' : '') + bk.customer + ' and ' + bk.provider + ' have been notified.', 'success');
  });
  function showCancelled(info) {
    var box = $('[data-cancel-info]'), btn = $('[data-admin-cancel]'), help = $('[data-cancel-help]');
    if (btn) btn.remove();
    if (help) help.textContent = 'This booking is cancelled, so there is nothing more to do.';
    if (box) { box.textContent = info; box.classList.remove('d-none'); }
  }
  MP.showCancelled = showCancelled;

  // today's date (save confirmation) and radio-option highlight
  $$('[data-today]').forEach(function (e) { e.textContent = new Date().toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' }); });
  $$('.status-opt input').forEach(function (r) {
    r.addEventListener('change', function () { $$('.status-opt').forEach(function (o) { o.classList.toggle('on', o.querySelector('input').checked); }); });
  });
})();
