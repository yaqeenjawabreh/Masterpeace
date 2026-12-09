/* Behaviour for user/walking-confirmation.html only */
/* "Message your walker" opens the chat for this walk: the booking details travel in the URL (see chat.js). */
(function () {
  'use strict';
  var p = MP.params, link = MP.$('[data-chat-link]');
  if (!link || !p.get('provider')) return;
  var q = new URLSearchParams({ with: p.get('provider') });
  ['pet', 'date', 'time', 'duration'].forEach(function (k) { if (p.get(k)) q.set(k, p.get(k)); });
  link.setAttribute('href', 'messages.html?' + q.toString());
})();
