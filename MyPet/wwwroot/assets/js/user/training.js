/* Behaviour for user/training.html only */
/* highlight the card the user clicked on a provider list */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$, params = MP.params, toast = MP.toast;
  // highlight the card the user clicked on a provider list
  $$('.provider-card').forEach(function (card) {
    card.addEventListener('click', function () {
      $$('.provider-card').forEach(function (c) { c.classList.remove('selected'); });
      card.classList.add('selected');
    });
  });
})();
