/* Behaviour for user/adoption-confirmation.html only */
/* "Track my request" opens My adoption requests with this request (my-adoptions.js shows it at the top).
   The pet, the shelter and the family's message come from the pet page's form in the URL. */
(function () {
  'use strict';
  var p = MP.params, link = MP.$('[data-track-link]');
  if (!link || !p.get('pet')) return;
  var q = new URLSearchParams({ pet: p.get('pet'), sent: '1' });
  if (p.get('shelter')) q.set('shelter', p.get('shelter'));
  if (p.get('reason')) q.set('reason', p.get('reason').slice(0, 600));
  link.setAttribute('href', 'my-adoptions.html?' + q.toString());
})();
