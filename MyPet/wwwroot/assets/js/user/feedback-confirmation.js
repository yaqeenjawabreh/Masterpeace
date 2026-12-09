/* Behaviour for user/feedback-confirmation.html only */
/* feedback thank-you: show the rating as stars */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$, params = MP.params, toast = MP.toast;
  $$('strong[data-q=rating]').forEach(function (e) { var n = parseInt(params.get('rating') || '5', 10); e.textContent = new Array(n + 1).join('\u2605'); });
})();

/* a review about a provider: name them, and link to their list page with the review added to their rating
   (see "A review just sent" in base.js). Only the list pages that show ratings are linked. */
(function () {
  'use strict';
  var $ = MP.$, params = MP.params;
  var provider = params.get('provider'), page = params.get('page');
  if (!provider) return;
  $('[data-provider-row]').classList.remove('d-none');
  var see = $('[data-see-rating]');
  if (!see || !/^(clinics|daycare|training|walking)\.html$/.test(page || '')) return;
  see.href = page + '?' + new URLSearchParams({ member: 1, rated: provider, stars: params.get('rating') });
  see.textContent = 'See ' + provider + '\u2019s rating';
  see.classList.remove('d-none');
})();
