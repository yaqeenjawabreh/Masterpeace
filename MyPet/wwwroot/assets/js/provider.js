/* mypet provider dashboards: appointment actions (check in, complete, reschedule, cancel), the
   availability form and the profile page. Loaded after base.js and admin.js. As in the admin, nothing is saved
   yet: the back-end will store these changes and use the availability on the customer booking pages. */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$, toast = MP.toast;

  function shortDate(v) { return new Date(v + 'T12:00:00').toLocaleDateString('en-US', { month: 'short', day: 'numeric' }); }
  function shortTime(v) { var p = v.split(':'), h = parseInt(p[0], 10); return (h % 12 || 12) + ':' + p[1] + (h < 12 ? ' AM' : ' PM'); }

  /* ---------- Appointment rows: each status allows different actions ---------- */
  var row = null; // the row the open modal is working on
  var opening = null; // the modal still animating in: Bootstrap ignores hide() until it has opened
  document.addEventListener('show.bs.modal', function (e) { opening = e.target; });
  document.addEventListener('shown.bs.modal', function () { opening = null; });

  function showActions(r) {
    var status = r.getAttribute('data-status');
    var allowed = {
      review: status === 'Pending',
      setvisit: status === 'Approved',
      checkin: status === 'Confirmed',
      complete: status === 'Checked in' || (status === 'Confirmed' && !$('[data-appt=checkin]', r)),
      reschedule: status === 'Confirmed',
      cancel: status === 'Approved' || status === 'Confirmed'
    };
    $$('[data-appt]', r).forEach(function (b) { b.classList.toggle('d-none', !allowed[b.getAttribute('data-appt')]); });
  }
  function setStatus(r, label) {
    MP.setPill(r, label);
    showActions(r);
    var filter = $('#statusSel');
    if (filter) filter.dispatchEvent(new Event('change', { bubbles: true }));
  }
  function closeModal(form) {
    var el = form.closest('.modal'), modal = bootstrap.Modal.getInstance(el);
    row = null; // a double click on the save button must not apply the action twice
    if (opening === el) el.addEventListener('shown.bs.modal', function () { modal.hide(); }, { once: true });
    else modal.hide();
  }

  $$('tr[data-status]').forEach(showActions);

  var MODALS = { review: '#reviewModal', complete: '#invoiceModal', setvisit: '#rescheduleModal', reschedule: '#rescheduleModal', cancel: '#cancelModal' };
  $$('[data-appt]').forEach(function (b) {
    b.addEventListener('click', function () {
      var action = b.getAttribute('data-appt');
      row = b.closest('tr');
      if (action === 'checkin') {
        setStatus(row, 'Checked in');
        toast(row.getAttribute('data-pet') + ' is checked in', 'success');
        return;
      }
      if (action === 'complete' && !invForm) { // shelters: adoption is free, so there is nothing to invoice
        setStatus(row, 'Completed');
        toast('Visit completed', 'success');
        return;
      }
      var modal = $(MODALS[action]), form = $('form', modal);
      form.reset();
      form.classList.remove('was-validated');
      $$('[data-who]', modal).forEach(function (e) { e.textContent = row.getAttribute('data-customer') + ' · ' + row.getAttribute('data-pet'); });
      $$('[data-field]', modal).forEach(function (e) { e.textContent = row.getAttribute('data-' + e.getAttribute('data-field')) || '-'; });
      if (action === 'complete') { invForm.setAttribute('data-invoice', row.getAttribute('data-invoice') || 0); MP.fillInvoice(invForm); }
      bootstrap.Modal.getOrCreateInstance(modal).show();
    });
  });

  /* ---------- Complete: the customer paid the fixed price online when booking, so there is nothing
     to collect or add. mypet keeps the commission and pays the provider the rest. ---------- */
  var invForm = $('#invoiceForm');
  if (invForm) {
    invForm.addEventListener('submit', function (e) {
      e.preventDefault();
      if (!row) return;
      var inv = MP.invoice(parseFloat(row.getAttribute('data-invoice')) || 0);
      setStatus(row, 'Completed');
      closeModal(invForm);
      toast('Completed. mypet pays you ' + MP.jd(inv.net) + ' (' + MP.jd(inv.total) + ' minus the 10% commission).', 'success');
    });
  }

  /* ---------- Reschedule: a new date and time. Day care rows have data-hours: the stay keeps its hours
     (and price), so pick-up moves with drop-off and must still be by closing (data-close on the form).
     data-days-off="YYYY-MM-DD,..." on the form refuses those dates (the shelter's days off). ---------- */
  var moveForm = $('#rescheduleForm');
  if (moveForm) {
    var f = moveForm.elements;
    var dateMsg = $('.invalid-feedback', f.date.parentElement), dateText = dateMsg && dateMsg.textContent;
    moveForm.addEventListener('submit', function (e) {
      e.preventDefault();
      if (!row) return;
      var hrs = parseFloat(row.getAttribute('data-hours')), close = parseFloat(moveForm.getAttribute('data-close')), end = '';
      var dayOff = !!f.date.value && (moveForm.getAttribute('data-days-off') || '').split(',').indexOf(f.date.value) > -1;
      f.date.setCustomValidity(dayOff ? 'day-off' : '');
      if (dateMsg) dateMsg.textContent = dayOff ? 'You are closed on this day. Choose another date.' : dateText;
      f.time.setCustomValidity('');
      if (hrs && f.time.value) {
        var p = f.time.value.split(':'), endMin = +p[0] * 60 + +p[1] + hrs * 60;
        end = Math.floor(endMin / 60) + ':' + ('0' + endMin % 60).slice(-2);
        if (close && endMin > close * 60) f.time.setCustomValidity('after-closing');
      }
      if (!moveForm.checkValidity()) { moveForm.classList.add('was-validated'); return; }
      var when = shortDate(f.date.value) + ' · ' + shortTime(f.time.value);
      $('[data-when]', row).textContent = when;
      if (end) $('[data-pickup]', row).textContent = shortTime(end);
      var firstVisit = row.getAttribute('data-status') === 'Approved'; // a shelter setting the visit for an approved request
      if (firstVisit) setStatus(row, 'Confirmed');
      closeModal(moveForm);
      toast(firstVisit ? 'Visit set for ' + when + '. The family has been notified.' : 'Moved to ' + when + '. The customer has been notified.', 'success');
    });
  }

  /* ---------- Review: the shelter decides each adoption request ---------- */
  var reviewForm = $('#reviewForm');
  if (reviewForm) {
    $$('[data-review]', reviewForm).forEach(function (b) {
      b.addEventListener('click', function () {
        if (!row) return;
        var approved = b.getAttribute('data-review') === 'approve';
        setStatus(row, approved ? 'Approved' : 'Declined');
        closeModal(reviewForm);
        var why = reviewForm.elements.why ? reviewForm.elements.why.value : '';
        // the family sees the decision and this reason on user/my-adoptions.html
        toast(approved ? 'Request approved. Now set a visit time: the family sees it on My adoption requests.' : 'Request declined. The family sees your reason: "' + why + '".', 'success');
      });
    });
  }

  /* ---------- Cancel ---------- */
  var cancelForm = $('#cancelForm');
  if (cancelForm) {
    cancelForm.addEventListener('submit', function (e) {
      e.preventDefault();
      if (!row) return;
      var cell = $('[data-invoice-cell]', row), paid = parseFloat(row.getAttribute('data-invoice'));
      if (cell) { row.removeAttribute('data-invoice'); cell.textContent = '-'; }
      setStatus(row, 'Cancelled');
      closeModal(cancelForm);
      toast('Booking cancelled. The customer has been notified' + (paid ? ' and gets the ' + MP.jd(paid) + ' they paid back on their card.' : '.'), 'success');
    });
  }

  /* ---------- Availability: weekly hours ---------- */
  function syncDay(day) {
    var on = $('[data-day-on]', day).checked, open = $('[data-open]', day), close = $('[data-close]', day);
    open.disabled = close.disabled = !on;
    close.setCustomValidity(on && close.value <= open.value ? 'after-open' : '');
  }
  var days = $$('[data-day]');
  days.forEach(function (day) {
    day.addEventListener('change', function () { syncDay(day); });
    syncDay(day);
  });
  var copy = $('[data-copy-hours]');
  if (copy) {
    copy.addEventListener('click', function () {
      var open = days.filter(function (d) { return $('[data-day-on]', d).checked; });
      open.forEach(function (d) {
        $('[data-open]', d).value = $('[data-open]', open[0]).value;
        $('[data-close]', d).value = $('[data-close]', open[0]).value;
        syncDay(d);
      });
      if (open.length) toast('Hours copied to every open day');
    });
  }

  /* ---------- Availability: days off ---------- */
  var offList = $('[data-off-list]');
  if (offList) {
    var offDate = $('[data-off-date]'), offNote = $('[data-off-note]');
    offList.addEventListener('click', function (e) {
      var b = e.target.closest('button');
      if (b) b.closest('li').remove();
    });
    $('[data-off-add]').addEventListener('click', function () {
      if (!offDate.value || !offDate.checkValidity()) { toast('Choose a date from today onwards', 'danger'); offDate.focus(); return; }
      var note = offNote.value.trim(), li = document.createElement('li');
      li.innerHTML = '<span></span><button type="button" aria-label="Remove day off"><i class="bi bi-x-lg"></i></button>';
      li.firstChild.textContent = shortDate(offDate.value) + (note ? ' · ' + note : '');
      offList.appendChild(li);
      offDate.value = offNote.value = '';
    });
  }

  /* ---------- Shelter add/edit pet: health and vaccination record ----------
     The vaccine list follows the pet type (dogs and cats need different vaccines); the hidden type's rows are
     switched off so they are not sent. A vaccine marked as given needs the date it was given (not in the future),
     and its next due date must come after it. The summary counts the core vaccines, which a pet must have before
     it goes home (the families see the same record on the pet's profile page). */
  var vaccTable = $('.vacc-table');
  if (vaccTable) {
    var typeSel = $('#f-type'), summary = $('[data-vacc-summary]');
    var today = new Date(); today.setMinutes(today.getMinutes() - today.getTimezoneOffset());
    $$('input[type=date][data-max-today]').forEach(function (i) { i.max = today.toISOString().slice(0, 10); });
    var vaccRows = $$('tr[data-vacc-for]', vaccTable);
    function syncVacc() {
      var type = typeSel.value, core = 0, coreGiven = 0;
      vaccRows.forEach(function (r) {
        var on = r.getAttribute('data-vacc-for') === type, given = $('[data-vacc-given]', r), date = $('[data-vacc-date]', r), next = $('[data-vacc-next]', r);
        r.classList.toggle('d-none', !on);
        given.disabled = !on;
        date.disabled = next.disabled = !on || !given.checked;
        date.required = on && given.checked;
        next.setCustomValidity(on && given.checked && date.value && next.value && next.value <= date.value ? 'after-given' : '');
        if (on && r.hasAttribute('data-core')) { core++; if (given.checked) coreGiven++; }
      });
      summary.className = 'small pill ' + (coreGiven === core ? 'pill-green' : 'pill-amber');
      summary.textContent = coreGiven + ' of ' + core + ' core vaccines given' + (coreGiven === core ? '' : ': give the rest before adoption');
    }
    typeSel.addEventListener('change', syncVacc);
    vaccTable.addEventListener('change', syncVacc);
    vaccTable.addEventListener('input', syncVacc);
    syncVacc();
  }

  /* ---------- Shelter pets: only the shelter lists its pets (the admin does not) ---------- */
  var q = MP.params;
  // editing: start from the pet's current status
  $$('[data-pet-form] input[name=status]').forEach(function (r) {
    if (q.get('status') && r.value === q.get('status')) { r.checked = true; r.dispatchEvent(new Event('change', { bubbles: true })); }
  });
  // back on the list after saving: show the pet as saved (shelter-add-pet.html sends its fields and saved=1)
  var petList = $('[data-pet-list]');
  if (petList && q.get('saved') && q.get('name')) {
    var name = q.get('name'), was = q.get('was') || name;
    var pet = $$('tr', petList).filter(function (r) { return r.getAttribute('data-label') === was; })[0];
    if (!pet) { // a new pet: copy a row's layout, without that pet's photo
      pet = $('tr', petList).cloneNode(true);
      var photo = $('.ph-img', pet); if (photo) photo.remove();
      petList.appendChild(pet);
    }
    pet.setAttribute('data-label', name);
    $('.nm', pet).textContent = name;
    $('.sb', pet).textContent = q.get('gender') + (q.get('breed') ? ' · ' + q.get('breed') : '');
    $('[data-pet-type]', pet).textContent = q.get('type');
    $('[data-pet-age]', pet).textContent = q.get('age');
    MP.setPill(pet, q.get('status'));
    $('a.act-btn', pet).href = 'shelter-add-pet.html?' + new URLSearchParams({ name: name, type: q.get('type'), age: q.get('age'), gender: q.get('gender'), breed: q.get('breed') || '', status: q.get('status') });
    toast(name + ' is saved. Families can see it on the adoption page.', 'success');
  }

  /* ---------- Profile: passwords never stay on screen after saving (base.js has already checked the form) ---------- */
  $$('form[data-clear-on-save]').forEach(function (form) {
    form.addEventListener('submit', function () { if (form.checkValidity()) form.reset(); });
  });
})();
