/* Behaviour for user/my-adoptions.html only: the customer follows their adoption requests.
   Each request moves through: Request sent -> Shelter review -> Approved -> Visit (the shelter sets the time on
   provider/shelter-appointments.html) -> Adopted, or ends as Declined (with the shelter's reason) or Withdrawn.
   - Active / Closed tabs.
   - "Withdraw request" while it is still active: the shelter is told, the request moves to Closed.
   - "Add to calendar" downloads the visit as an .ics file.
   - Coming from the confirmation page (my-adoptions.html?pet=<name>&shelter=<name>&sent=1) the new request is
     shown at the top as "Under review" (or the existing active request for that pet is highlighted).
   As everywhere on the site, nothing is saved yet: the back-end will read the requests from the AdoptionRequests
   table (dbo.sp_GetMyAdoptionRequests) and save a withdrawal (dbo.sp_WithdrawAdoptionRequest). */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$, params = MP.params, toast = MP.toast;
  var list = $('[data-adopt-list]');
  if (!list) return;
  var current = 'active';
  function fmt(d) { return d.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' }); }
  function esc(s) { return String(s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); }

  /* ---------- Tabs ---------- */
  function show(state) {
    current = state;
    $$('[data-adopt-tab]').forEach(function (b) {
      var on = b.getAttribute('data-adopt-tab') === state;
      b.classList.toggle('btn-primary', on);
      b.classList.toggle('btn-outline-secondary', !on);
      b.setAttribute('aria-pressed', on ? 'true' : 'false');
    });
    var n = 0;
    $$('.adopt-item', list).forEach(function (it) { var on = it.getAttribute('data-state') === state; it.classList.toggle('d-none', !on); if (on) n++; });
    $('[data-adopt-empty]').classList.toggle('d-none', n > 0);
    ['active', 'closed'].forEach(function (s) { $('[data-adopt-count="' + s + '"]').textContent = $$('.adopt-item[data-state="' + s + '"]', list).length; });
  }
  $$('[data-adopt-tab]').forEach(function (b) { b.addEventListener('click', function () { show(b.getAttribute('data-adopt-tab')); }); });

  /* ---------- A request just sent from a pet's page (the confirmation page links here) ---------- */
  var PETS = {
    Lulu: { line: 'Cat · Domestic Shorthair · 1 year', tone: 'c-clinic', icon: 'bi-emoji-smile', shelter: 'Mercy Shelter', area: 'Abu Nseir, Amman' },
    Simba: { line: 'Cat · Tabby mix · 3 years', tone: 'c-training', icon: 'bi-emoji-laughing', shelter: 'Mercy Shelter', area: 'Abu Nseir, Amman' },
    Sky: { line: 'Dog · Jack Russell mix · 6 months', tone: 'c-daycare', icon: 'bi-emoji-laughing', shelter: 'Mercy Shelter', area: 'Abu Nseir, Amman' },
    Coco: { line: 'Cat · Ginger Tabby · 8 months', tone: 'c-walking', icon: 'bi-emoji-smile', shelter: 'Hope Association Shelter', area: 'Marka, Amman' },
    Rex: { line: 'Dog · Poodle mix · 2 years', tone: 'c-shop', icon: 'bi-emoji-sunglasses', shelter: 'Hope Association Shelter', area: 'Marka, Amman' }
  };
  var newPet = params.get('pet'), focus = null;
  if (newPet && PETS[newPet]) {
    focus = $$('.adopt-item[data-state="active"]', list).filter(function (it) { return it.getAttribute('data-pet') === newPet; })[0];
    if (focus) {
      if (params.get('sent')) toast('You already have an active request for ' + newPet + ': here it is.');
    } else {
      var p = PETS[newPet], key = newPet.toLowerCase(), today = new Date(), reason = (params.get('reason') || '').slice(0, 600);
      focus = document.createElement('article');
      focus.className = 'mp-card p-3 p-md-4 mb-3 adopt-item is-new';
      focus.setAttribute('data-state', 'active');
      focus.setAttribute('data-status', 'Under review');
      focus.setAttribute('data-pet', newPet);
      focus.id = 'req-' + key;
      focus.innerHTML =
        '<div class="d-flex gap-3 align-items-start"><span class="mp-thumb adopt-thumb ' + p.tone + '"><i class="bi ' + p.icon + '"></i><img class="ph-img" src="../assets/img/adopt-' + key + '.jpg" alt="" onerror="this.remove()"></span>' +
        '<div class="flex-grow-1 min-w-0"><div class="d-flex justify-content-between align-items-start flex-wrap gap-2"><div><div class="fw-semibold text-dark">' + newPet + ' <span class="text-muted fw-normal small">· ' + p.line + '</span></div>' +
        '<div class="small text-muted"><i class="bi bi-house-heart me-1"></i>' + p.shelter + ' · ' + p.area + '</div><div class="text-xs text-muted">Sent ' + fmt(today) + '</div></div><span class="pill pill-amber state-pill">Under review</span></div></div></div>' +
        '<ol class="adopt-steps" aria-label="Progress of this request"><li class="done"><b>Request sent</b><span>Today</span></li><li class="current"><b>Shelter review</b><span>Usually 2 to 3 days</span></li><li><b>Visit</b><span>Set by the shelter</span></li><li><b>Adopted</b><span>After the visit</span></li></ol>' +
        '<div class="adopt-info notice-success" data-adopt-info><i class="bi bi-hourglass-split me-2"></i>' + p.shelter + ' has your request. If they approve it, they choose a visit time between 9:00 AM and 4:30 PM and it appears here.</div>' +
        (reason ? '<details class="adopt-msg"><summary>Your message to the shelter</summary><p>' + esc(reason) + '</p></details>' : '') +
        '<div class="d-flex flex-wrap gap-2 mt-3"><a class="btn btn-sm btn-outline-primary" href="pet-' + key + '.html"><i class="bi bi-person-vcard me-1"></i>' + newPet + '\'s profile</a><a class="btn btn-sm btn-outline-primary" href="pet-' + key + '.html#health"><i class="bi bi-shield-check me-1"></i>Vaccination record</a><button class="btn btn-sm btn-outline-danger ms-sm-auto" type="button" data-withdraw>Withdraw request</button></div>';
      $$('a[href]', focus).forEach(MP.fixLink);
      list.insertBefore(focus, list.firstChild);
      if (params.get('sent')) toast('Your request for ' + newPet + ' is with the shelter. You can follow it here.', 'success');
    }
  }

  /* ---------- Withdraw ---------- */
  var modal = $('#withdrawModal'), form = $('#withdrawForm'), target = null;
  list.addEventListener('click', function (e) {
    var b = e.target.closest('[data-withdraw]');
    if (!b) return;
    target = b.closest('.adopt-item');
    var pet = target.getAttribute('data-pet');
    $('[data-withdraw-pet]', modal).textContent = pet;
    $('[data-withdraw-note]', modal).textContent = target.getAttribute('data-status') === 'Visit booked'
      ? 'Your visit is cancelled and the shelter is told straight away. You can send a new request later while ' + pet + ' is still looking for a home.'
      : 'The shelter is told straight away. You can send a new request later while ' + pet + ' is still looking for a home.';
    form.reset();
    bootstrap.Modal.getOrCreateInstance(modal).show();
  });
  form.addEventListener('submit', function (e) {
    e.preventDefault();
    if (!target) return;
    var it = target, pet = it.getAttribute('data-pet'), why = form.elements.why.value, today = new Date();
    it.setAttribute('data-state', 'closed');
    it.setAttribute('data-status', 'Withdrawn');
    var pill = $('.state-pill', it); pill.className = 'pill pill-gray state-pill'; pill.textContent = 'Withdrawn';
    var steps = $('.adopt-steps', it), cur = $('li.current', steps) || $$('li:not(.done)', steps)[0];
    steps.classList.add('is-stopped');
    if (cur) { cur.className = 'stopped'; cur.innerHTML = '<b>Withdrawn</b><span>' + today.toLocaleDateString('en-US', { month: 'short', day: 'numeric' }) + '</span>'; }
    var info = $('[data-adopt-info]', it);
    info.className = 'adopt-info adopt-note-gray';
    info.innerHTML = '<i class="bi bi-arrow-counterclockwise me-2"></i>You withdrew this request on ' + fmt(today) + ' (' + esc(why) + '). The shelter has been told' + (it.querySelector('[data-ics]') ? ' and your visit is cancelled' : '') + '.';
    $$('[data-withdraw]', it).forEach(function (b) { b.remove(); });
    bootstrap.Modal.getInstance(modal).hide();
    toast('Request for ' + pet + ' withdrawn. ' + (PETS[pet] ? PETS[pet].shelter : 'The shelter') + ' has been told.', 'success');
    target = null;
    show(current);
  });

  /* ---------- Add the visit to a calendar (.ics) ---------- */
  list.addEventListener('click', function (e) {
    var b = e.target.closest('[data-ics]');
    if (!b) return;
    var parts = b.getAttribute('data-ics').split('|'), start = parts[0];   // local time, e.g. 20261112T110000
    var h = parseInt(start.slice(9, 11), 10), m = parseInt(start.slice(11, 13), 10) + 30;
    var end = start.slice(0, 9) + ('0' + (h + Math.floor(m / 60))).slice(-2) + ('0' + (m % 60)).slice(-2) + '00';
    var ics = ['BEGIN:VCALENDAR', 'VERSION:2.0', 'PRODID:-//mypet//adoption visit//EN', 'BEGIN:VEVENT',
      'UID:' + start + '-' + parts[1].replace(/\W+/g, '-') + '@mypet', 'DTSTAMP:' + new Date().toISOString().replace(/[-:]/g, '').slice(0, 15) + 'Z',
      'DTSTART:' + start, 'DTEND:' + end, 'SUMMARY:' + parts[1], 'LOCATION:' + parts[2].replace(/,/g, '\\,'),
      'DESCRIPTION:Adoption visit booked on mypet. Bring your ID.', 'END:VEVENT', 'END:VCALENDAR'].join('\r\n');
    var a = document.createElement('a');
    a.href = URL.createObjectURL(new Blob([ics], { type: 'text/calendar;charset=utf-8' }));
    a.download = 'mypet-adoption-visit.ics';
    document.body.appendChild(a); a.click(); a.remove();
    setTimeout(function () { URL.revokeObjectURL(a.href); }, 1000);
  });

  show(focus ? focus.getAttribute('data-state') : 'active');
  if (focus) {
    focus.classList.add('is-focus');
    setTimeout(function () { focus.scrollIntoView({ block: 'center' }); }, 250);
  }
})();
