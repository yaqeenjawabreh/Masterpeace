/* Behaviour for admin/commissions.html only */
/* The provider is paid outside mypet (bank transfer or cash); "Mark paid" then records it: the row turns Paid with
   today's date, and its amount moves from the "Still due" card to the "Paid" card. admin.js changes the pill and
   shows the message. As everywhere in the admin, the back-end will save it (dbo.sp_MarkProviderPaid). */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$;
  function add(card, by) {
    card.setAttribute('data-invoice', MP.finance ? MP.finance.r3(parseFloat(card.getAttribute('data-invoice')) + by) : parseFloat(card.getAttribute('data-invoice')) + by);
    MP.fillInvoice(card);
  }
  $$('[data-set-status="Paid"]').forEach(function (b) {
    b.addEventListener('click', function () {
      var row = b.closest('tr'), total = parseFloat(row.getAttribute('data-invoice'));
      add($('#cardDue'), -total);
      add($('#cardPaid'), total);
      var when = document.createElement('div');
      when.className = 'sb mt-1';
      when.textContent = 'Paid ' + new Date().toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
      row.querySelector('.status-pill').parentElement.appendChild(when);
      b.remove();
    });
  });
})();
