/* Behaviour for user/feedback.html only */
/* star rating on the feedback form */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$, params = MP.params, toast = MP.toast;
  /* ---------- star rating: fill every star up to the chosen one ---------- */
  $$('.star-row').forEach(function (row) {
    var btns = $$('.star-btn', row);
    function paint(n) { btns.forEach(function (b, i) { b.classList.toggle('on', i < n); }); }
    btns.forEach(function (b, i) {
      b.addEventListener('click', function () { paint(i + 1); });
      b.addEventListener('mouseenter', function () { paint(i + 1); });
    });
    row.addEventListener('mouseleave', function () {
      var h = $('input[type=hidden][name=rating]'); paint(h && h.value ? parseInt(h.value, 10) : 0);
    });
  });
})();

/* who the feedback is about: a service asks which provider, so the stars count toward that provider's
   rating on its list page (feedback-confirmation.html links there with the page sent here).
   The names are the ones on the list pages; the back-end will send them. My bookings can open this
   page with ?service=&provider= already chosen. */
(function () {
  'use strict';
  var $ = MP.$, params = MP.params;
  var PROVIDERS = {
    'Clinics': { ask: 'Which clinic?', page: 'clinics.html', list: ['Gold Veterinary Clinic for Pet Medicine', 'Hope Veterinary Clinic', 'Pure Eyes Pet Clinic', 'Amman Animal Hospital', 'Green Cross Vet', 'Northern Pets Clinic', 'Red Sea Vet Center'] },
    'Day care': { ask: 'Which day care center?', page: 'daycare.html', list: ['Cozy Paws Day Care', 'Happy Tails Boarding', 'Amman Pet Resort', 'Furry Friends Care Center', 'Irbid Pet Hotel'] },
    'Training': { ask: 'Which trainer?', page: 'training.html', list: ['Khalid Mansour', 'Dana Barakat', 'Rami Awad', 'Noor Khalil', 'Maha Qasem'] },
    'Walking': { ask: 'Which walker?', page: 'walking.html', list: ['Omar Khaled', 'Yousef Nasser', 'Lina Odeh', 'Rana Fares', 'Ahmad Taha'] },
    'Adoption': { ask: 'Which shelter?', page: '', list: ['Mercy Shelter', 'Hope Association'] } // shelters have no rating on a list
  };
  var svc = $('#svc'), field = $('[data-provider-field]'), prov = $('#prov'), page = $('input[name=page]');
  if (!svc || !field) return;
  function show(keep) {
    var p = PROVIDERS[svc.value];
    field.classList.toggle('d-none', !p);
    prov.disabled = !p; // off: not required and not sent (Shop, The website)
    page.disabled = !(p && p.page);
    page.value = p ? p.page : '';
    if (!p) return;
    $('[data-provider-ask]').textContent = p.ask;
    $('[data-provider-note]').classList.toggle('d-none', !p.page);
    prov.innerHTML = '<option value="">Choose...</option>' + p.list.map(function (n) { return '<option>' + n + '</option>'; }).join('');
    if (p.list.indexOf(keep) > -1) prov.value = keep;
  }
  svc.addEventListener('change', function () { show(''); });
  if (PROVIDERS[params.get('service')]) svc.value = params.get('service');
  show(params.get('provider'));
})();
