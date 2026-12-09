/* Behaviour for admin/booking-details.html only */
/* The bookings list sends the invoice total and the status in the URL. Only a Confirmed booking can be cancelled
   (admin.js does the cancelling); a booking the admin cancelled arrives with cancelledBy=mypet, why and refund. */
(function () {
  'use strict';
  var p = MP.params, box = MP.$('[data-invoice]'), total = p.get('total'), status = p.get('status');
  if (box && total) { box.setAttribute('data-invoice', total); MP.fillInvoice(box); }
  if (status) MP.setPill(document, status);
  if (status && status !== 'Confirmed') {
    var refund = parseFloat(p.get('refund'));
    MP.showCancelled(status === 'Cancelled'
      ? 'Cancelled' + (p.get('cancelledBy') === 'mypet' ? ' by mypet' : '') + (p.get('why') ? '. Reason: ' + p.get('why') + '.' : '.') + (refund ? ' ' + MP.jd(refund) + ' refunded to the customer\'s card.' : '')
      : 'This booking is ' + status.toLowerCase() + ', so it can no longer be cancelled.');
  }
})();
