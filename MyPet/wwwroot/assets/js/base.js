/* mypet shared behaviour, loaded on every page (vanilla JS + Bootstrap 5)
   - No localStorage / sessionStorage / JSON files.
   - Data lives in the HTML. State that must travel between pages (e.g. the chosen
     clinic or the booking summary) is passed through the URL query string.
   Contains: toast, query-string fill, governorate/area selects, list filtering,
   pick groups, pills, form validation and the common small helpers. */
(function () {
  'use strict';

  var $ = function (s, r) { return (r || document).querySelector(s); };
  var $$ = function (s, r) { return Array.prototype.slice.call((r || document).querySelectorAll(s)); };
  var params = new URLSearchParams(window.location.search);

  /* ---------- Toast ---------- */
  function toast(msg, type) {
    var box = $('#mp-toasts');
    if (!box) {
      box = document.createElement('div');
      box.id = 'mp-toasts';
      box.className = 'toast-container position-fixed top-0 end-0 p-3';
      box.style.zIndex = 2000;
      document.body.appendChild(box);
    }
    var el = document.createElement('div');
    el.className = 'toast align-items-center text-bg-' + (type || 'dark') + ' border-0';
    el.setAttribute('role', 'status');
    el.innerHTML = '<div class="d-flex"><div class="toast-body"></div><button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button></div>';
    el.querySelector('.toast-body').textContent = msg;
    box.appendChild(el);
    var t = new bootstrap.Toast(el, { delay: 2400 });
    t.show();
    el.addEventListener('hidden.bs.toast', function () { el.remove(); });
  }
  window.mpToast = toast;
  window.MP = { $: $, $$: $$, params: params, toast: toast };

  /* ---------- Misc small things ---------- */
  $$('[data-year]').forEach(function (e) { e.textContent = new Date().getFullYear(); });

  $$('input[type=date][data-min-today]').forEach(function (i) {
    i.min = new Date().toISOString().slice(0, 10);
  });

  // password show/hide
  $$('.pw-toggle').forEach(function (b) {
    b.addEventListener('click', function () {
      var inp = b.parentElement.querySelector('input');
      var show = inp.type === 'password';
      inp.type = show ? 'text' : 'password';
      b.innerHTML = show ? '<i class="bi bi-eye-slash"></i>' : '<i class="bi bi-eye"></i>';
    });
  });

  /* ---------- Fill content from query string (data-q="key") ---------- */
  $$('[data-q]').forEach(function (el) {
    var v = params.get(el.getAttribute('data-q'));
    if (v === null || v === '') return;
    if (/^(INPUT|SELECT|TEXTAREA)$/.test(el.tagName)) el.value = v; else el.textContent = v;
  });
  $$('[data-q-href]').forEach(function (el) {
    var v = params.get(el.getAttribute('data-q-href'));
    if (v && /^[a-z0-9-]+\.html$/.test(v)) el.setAttribute('href', v);
  });
  if (params.get('name')) $$('[data-edit-title]').forEach(function (e) { e.textContent = e.getAttribute('data-edit-title'); });
  // editing (not adding): drop what only matters for a new account, like the first password
  if (params.get('name')) $$('[data-add-only]').forEach(function (e) { e.remove(); });
  // pre-select pet chip from ?pet=
  var qPet = params.get('pet');
  window.MP.qPet = qPet;

  /* ---------- Visitors and members on the customer site ----------
     There is no real login in the front-end, so the URL carries it. Pages anyone may browse are marked
     <body data-public> (the services, pet profiles and blog); a signed-in member reaches them with ?member=1.
     user/index.html is the visitor home and every other customer page is for members only.
     - Members: links to public pages get ?member=1, so the account menu stays.
     - Visitors: links to member pages (booking, cart, account...) go to sign in first, and sign in then
       continues to the page they wanted. Add to cart and member-only forms ask them to log in too. */
  var PUBLIC_PAGE = /^(blog|article-[a-z0-9-]+|shop|product|clinics|daycare|training|walking|adoption|pet-[a-z0-9-]+)\.html/;
  var OPEN_PAGE = /^(index|signin|signup)\.html/;
  var SAFE_NEXT = /^[a-z0-9-]+\.html(\?[^#]*)?(#[a-z0-9-]*)?$/;
  function withMember(href) {
    var m = href.match(/^([^?#]*)(\?[^#]*)?(#.*)?$/), q = m[2] || '';
    if (/[?&]member=1(&|$)/.test(q)) return href;
    return m[1] + (q ? q + '&' : '?') + 'member=1' + (m[3] || '');
  }
  function signInFor(target) { return 'signin.html?next=' + encodeURIComponent(target); }
  var page = location.pathname.split('/').pop() || 'index.html';
  var here = page + location.search;
  var isPublic = document.body.hasAttribute('data-public');
  var visitor = isPublic ? params.get('member') !== '1' : page === 'index.html';
  window.MP.signInFor = signInFor;
  window.MP.visitor = visitor;
  window.MP.here = here;

  // one link, same rule for links written in the HTML and links added later (e.g. in an AI answer)
  function fixLink(a) {
    var href = a.getAttribute('href');
    if (!href || !/^[a-z0-9-]+\.html/.test(href)) return;
    if (!visitor) {
      if (PUBLIC_PAGE.test(href)) a.setAttribute('href', withMember(href));
    } else if (/^home\.html/.test(href)) {
      a.setAttribute('href', 'index.html');
    } else if (href === 'signin.html') {
      if (isPublic) a.setAttribute('href', signInFor(here)); // log in, then come back to this page
    } else if (!PUBLIC_PAGE.test(href) && !OPEN_PAGE.test(href)) {
      a.setAttribute('href', signInFor(href));
    }
  }
  window.MP.fixLink = function (a) { if ($('.mp-navbar')) fixLink(a); };

  if ($('.mp-navbar')) {
    document.body.classList.toggle('is-member', !visitor);
    $$('a[href]').forEach(fixLink);
    if (visitor) {
      $$('form[data-next]').forEach(function (form) {
        var to = form.getAttribute('data-next');
        if (PUBLIC_PAGE.test(to) || OPEN_PAGE.test(to)) return;
        form.setAttribute('data-login-first', '');
        // the demo fills in the member's details: a visitor must not see someone else's name
        $$('input:not([type=hidden]), textarea', form).forEach(function (f) { f.value = ''; });
        var btn = $('[type=submit]', form);
        if (btn) btn.textContent = 'Log in to continue';
      });
      // runs before the page's own click handlers, so nothing is added for a visitor
      document.addEventListener('click', function (e) {
        if (!e.target.closest || !e.target.closest('[data-add-cart]')) return;
        e.preventDefault();
        e.stopPropagation();
        window.location.href = signInFor(here);
      }, true);
    }
  }

  // sign in and sign up keep the page the visitor was heading to
  var wanted = params.get('next');
  if (wanted && SAFE_NEXT.test(wanted)) {
    $$('a[href="signup.html"], a[href="signin.html"]').forEach(function (a) { a.setAttribute('href', a.getAttribute('href') + '?next=' + encodeURIComponent(wanted)); });
    $$('form[data-auth="signup"]').forEach(function (f) { f.setAttribute('data-next', 'signin.html?next=' + encodeURIComponent(wanted)); });
  }

  /* ---------- Locations: governorate -> area ----------
     Jordan's 12 governorates and their main areas, the one list for the whole site.
     Every <select data-gov> gets its governorates from here (the options written in the HTML are
     only a fallback, an option with value="" like "Choose..." or "All cities" is kept).
     A <select data-area="k"> then lists the areas of the governorate chosen in <select data-gov="k">. */
  var AREAS = {
    'Ajloun': ['Ajloun City', 'Ain Janna', 'Anjara', 'Kufranjah', 'Orjan', 'Sakhra'],
    'Amman': ['Abdali', 'Abdoun', 'Abu Nseir', 'Al-Jubeiha', 'Al-Rabiah', 'Dabouq', 'Jabal Al-Hussein', 'Jabal Al-Weibdeh', 'Jabal Amman', 'Khalda', 'Marj Al-Hamam', 'Marka', 'Naour', 'Sahab', 'Shafa Badran', 'Shmeisani', 'Sweifieh', 'Sweileh', 'Tla\' Al-Ali', 'Umm Al-Summaq', 'Umm Uthaina', 'Wadi Al-Seer'],
    'Aqaba': ['Aqaba City', 'Al-Quwayra', 'Tala Bay', 'Wadi Rum'],
    'Balqa': ['Salt', 'Ain Al-Basha', 'Deir Alla', 'Fuheis', 'Mahis', 'South Shouneh'],
    'Irbid': ['Irbid City', 'Al-Husn', 'Al-Mazar Al-Shamali', 'Al-Taybeh', 'Aydoun', 'Bushra', 'Deir Abu Said', 'Huwwarah', 'North Shouneh', 'Ramtha'],
    'Jerash': ['Jerash City', 'Al-Mastaba', 'Burma', 'Sakib', 'Souf'],
    'Karak': ['Karak City', 'Al-Mazar Al-Janoubi', 'Al-Qasr', 'Al-Qatraneh', 'Ghor Al-Safi', 'Mu\'tah'],
    'Ma\'an': ['Ma\'an City', 'Al-Husseiniya', 'Al-Jafr', 'Al-Shoubak', 'Wadi Musa (Petra)'],
    'Madaba': ['Madaba City', 'Dhiban', 'Ma\'in'],
    'Mafraq': ['Mafraq City', 'Al-Khalidiya', 'Rihab', 'Ruwaished', 'Sabha', 'Umm Al-Jimal'],
    'Tafilah': ['Tafilah City', 'Al-Hasa', 'Busayra'],
    'Zarqa': ['Zarqa City', 'Al-Azraq', 'Al-Dhulail', 'Al-Hashimiyya', 'Birein', 'Russeifa']
  };
  function options(list) { return list.map(function (x) { return '<option>' + x + '</option>'; }).join(''); }
  // the value to start from: what the HTML selected, else what the URL gave (edit forms use data-q)
  function startValue(sel) { var k = sel.getAttribute('data-q'); return sel.value || (k && params.get(k)) || ''; }
  $$('select[data-gov]').forEach(function (gov) {
    var keep = startValue(gov);
    var blank = $$('option', gov).filter(function (o) { return o.value === ''; }).map(function (o) { return o.outerHTML; }).join('');
    gov.innerHTML = blank + options(Object.keys(AREAS));
    gov.value = keep;
    var area = gov.getAttribute('data-gov') && $('select[data-area="' + gov.getAttribute('data-gov') + '"]');
    if (!area) return;
    function fill(keep) {
      var list = AREAS[gov.value] || [];
      // a filter can show every area; a form field must name one
      area.innerHTML = '<option value="">' + (area.required ? 'Choose...' : 'All areas') + '</option>' + options(list);
      if (list.indexOf(keep) > -1) area.value = keep;
    }
    gov.addEventListener('change', function () { fill(area.value); area.dispatchEvent(new Event('change', { bubbles: true })); });
    fill(startValue(area));
  });

  /* ---------- A review just sent ----------
     The feedback thank-you page links to the provider's list page with ?rated=<name>&stars=<1-5>. Their card
     takes the review in: new average, one more review, the stars redrawn (5 from 4.6 up), and the sorting
     below uses the new rating. The back-end will store reviews and work out every rating this way. */
  (function () {
    var stars = parseInt(params.get('stars'), 10);
    var card = $$('.filter-item[data-name]').filter(function (it) { return it.getAttribute('data-name') === params.get('rated'); })[0];
    if (!card || !(stars >= 1 && stars <= 5)) return;
    var avgEl = $('.stars + strong', card), countEl = avgEl && avgEl.nextElementSibling;
    if (!avgEl || !countEl) return;
    var count = parseInt(countEl.textContent.replace(/\D/g, ''), 10) || 0;
    var avg = Math.round((parseFloat(card.getAttribute('data-rating')) * count + stars) / (count + 1) * 10) / 10;
    card.setAttribute('data-rating', avg);
    avgEl.textContent = avg.toFixed(1);
    countEl.textContent = '(' + (count + 1) + ' reviews)';
    $$('.stars i', card).forEach(function (s, i) { s.className = i < Math.floor(avg + 0.49) ? 'bi bi-star-fill' : 'bi bi-star'; });
    card.classList.add('just-rated');
    setTimeout(function () { card.scrollIntoView({ block: 'center' }); }, 300);
    toast('Thank you! Your ' + stars + '-star review is now part of ' + card.getAttribute('data-name') + '’s rating: ' + avg.toFixed(1) + ' from ' + (count + 1) + ' reviews.', 'success');
  })();

  /* ---------- Generic list filtering / sorting ----------
     container:  [data-filter-list]
     items:      .filter-item  with data-<key> attributes
     controls:   [data-filter-key="gov"]   (select | checkbox group | range with data-op="max")
                 [data-filter-search]      (text search over item text)
                 [data-sort]               (select: key-asc / key-desc, numeric when data-num)
     optional:   [data-count], .no-results                                            */
  $$('[data-filter-list]').forEach(function (list) {
    var scope = document;
    var items = $$('.filter-item', list);
    var controls = $$('[data-filter-key]', scope);
    // prefill filters from the URL, e.g. shop.html?pet=Cats
    $$('[data-from-q]', scope).forEach(function (c) {
      var v = params.get(c.getAttribute('data-from-q'));
      if (!v) return;
      if (c.type === 'checkbox') c.checked = (c.value === v); else c.value = v;
    });
    var search = $('[data-filter-search]', scope);
    var sorter = $('[data-sort]', scope);
    var count = $('[data-count]', scope);
    var none = $('.no-results', scope);

    function apply() {
      var groups = {};
      controls.forEach(function (c) {
        var k = c.getAttribute('data-filter-key');
        groups[k] = groups[k] || { op: c.getAttribute('data-op') || 'eq', vals: [], checkbox: c.type === 'checkbox' };
        if (c.type === 'checkbox') { if (c.checked) groups[k].vals.push(c.value); }
        else if (c.value !== '' && c.value !== 'all') groups[k].vals.push(c.value);
      });
      var q = search ? search.value.trim().toLowerCase() : '';
      var shown = 0;
      items.forEach(function (it) {
        var ok = true;
        Object.keys(groups).forEach(function (k) {
          var g = groups[k];
          if (!g.vals.length) return;
          var v = it.getAttribute('data-' + k) || '';
          if (g.op === 'max') { if (parseFloat(v) > parseFloat(g.vals[0])) ok = false; }
          else if (g.vals.indexOf(v) === -1) ok = false;
        });
        if (ok && q && it.textContent.toLowerCase().indexOf(q) === -1) ok = false;
        it.classList.toggle('d-none', !ok);
        if (ok) shown++;
      });
      if (sorter && sorter.value) {
        var parts = sorter.value.split(':'), key = parts[0], dir = parts[1] === 'desc' ? -1 : 1;
        var parent = items[0] && items[0].parentElement;
        if (parent) {
          items.slice().sort(function (a, b) {
            var x = a.getAttribute('data-' + key) || '', y = b.getAttribute('data-' + key) || '';
            var nx = parseFloat(x), ny = parseFloat(y);
            if (!isNaN(nx) && !isNaN(ny)) return (nx - ny) * dir;
            return x.localeCompare(y) * dir;
          }).forEach(function (it) { parent.appendChild(it); });
        }
      }
      if (count) count.textContent = shown;
      if (none) none.classList.toggle('d-none', shown !== 0);
    }
    controls.forEach(function (c) { c.addEventListener('input', apply); c.addEventListener('change', apply); });
    if (search) search.addEventListener('input', apply);
    if (sorter) sorter.addEventListener('change', apply);
    $$('[data-filter-reset]').forEach(function (b) {
      b.addEventListener('click', function () {
        controls.forEach(function (c) { if (c.type === 'checkbox') c.checked = false; else if (c.type === 'range') c.value = c.max; else c.value = ''; });
        if (search) search.value = '';
        $$('select[data-gov]').forEach(function (g) { g.dispatchEvent(new Event('change')); });
        apply();
      });
    });
    var rv = $('[data-range-out]'); // live label for the price slider
    controls.forEach(function (c) { if (c.type === 'range' && rv) c.addEventListener('input', function () { rv.textContent = c.value; }); });
    apply();
  });

  /* ---------- Pick groups (pet chips, time slots) ----------
     <div data-pick="time"> <button class="slot-btn" data-value="10:00"> ... </div>
     <input type="hidden" name="time">   and optional summary  <span data-sum="time"> */
  $$('[data-pick]').forEach(function (group) {
    var key = group.getAttribute('data-pick');
    var hidden = $('input[type=hidden][name="' + key + '"]');
    function select(btn) {
      $$('button', group).forEach(function (b) { b.classList.remove('active'); });
      btn.classList.add('active');
      var v = btn.getAttribute('data-value') || btn.textContent.trim();
      if (hidden) hidden.value = v;
      $$('[data-sum="' + key + '"]').forEach(function (s) { s.textContent = v; });
      var err = group.parentElement.querySelector('.pick-error');
      if (err) err.classList.add('d-none');
    }
    $$('button', group).forEach(function (b) {
      b.type = 'button';
      b.addEventListener('click', function () { select(b); });
      if (key === 'pet' && qPet && (b.getAttribute('data-value') || '') === qPet) select(b);
    });
  });

  // mirror normal inputs into the summary box: <input data-sum="date">
  $$('input[data-sum], select[data-sum]').forEach(function (inp) {
    function upd() { $$('[data-sum="' + inp.getAttribute('data-sum') + '"]').forEach(function (s) { if (s !== inp) s.textContent = inp.value || '-'; }); }
    inp.addEventListener('input', upd); inp.addEventListener('change', upd);
  });

  /* ---------- Payment: by card now, or cash on delivery (shop only: bookings are always paid by card) ----------
     <label class="pay-opt"><input type="radio" name="payment" value="card|cash"></label>. Elements with
     data-pay-show="card" only show for that choice, and their fields are switched off while hidden, so the
     card fields are only required when paying by card. Confirmation pages read ?payment= instead. */
  function showPay(v) {
    $$('[data-pay-show]').forEach(function (e) {
      var on = e.getAttribute('data-pay-show') === v;
      e.classList.toggle('d-none', !on);
      $$('input, select', e).forEach(function (i) { i.disabled = !on; });
    });
  }
  var payRadios = $$('input[type=radio][name=payment]');
  payRadios.forEach(function (r) {
    r.addEventListener('change', function () {
      showPay(r.value);
      $$('.pay-opt').forEach(function (o) {
        var on = $('input', o).checked, ic = $('i', o);
        o.classList.toggle('border-primary', on);
        if (ic) { ic.classList.toggle('text-primary', on); ic.classList.toggle('text-muted', !on); }
      });
    });
    if (r.checked) r.dispatchEvent(new Event('change'));
  });
  if (!payRadios.length && params.get('payment')) showPay(params.get('payment'));

  /* ---------- pill buttons that drive a hidden select filter ---------- */
  $$('[data-pill]').forEach(function (b) {
    b.addEventListener('click', function () {
      $$('[data-pill]', b.parentElement).forEach(function (x) { x.classList.remove('active'); });
      b.classList.add('active');
      var sel = $(b.getAttribute('data-pill'));
      sel.value = b.getAttribute('data-value');
      sel.dispatchEvent(new Event('change', { bubbles: true }));
    });
  });

  /* ---------- Platform commission ----------
     mypet keeps 10% of the total invoice value. The customer's price does not change: the commission
     comes out of what the provider receives. Give an element data-invoice="<total in JD>" and the
     [data-money="total|commission|net"] elements inside it are filled from this one rate.
     Customers pay every booking online by card, so the money comes to mypet: mypet keeps the commission
     and pays the provider the rest (net) as a payout. */
  var COMMISSION_RATE = 0.1;
  function jd(n) {
    return n.toLocaleString('en-US', { minimumFractionDigits: n % 1 ? 2 : 0, maximumFractionDigits: 3 }) + ' JD';
  }
  function invoice(total) {
    var cut = Math.round(total * COMMISSION_RATE * 1000) / 1000; // 1 JD = 1000 fils
    return { total: total, commission: cut, net: Math.round((total - cut) * 1000) / 1000 };
  }
  function fillInvoice(scope) {
    var inv = invoice(parseFloat(scope.getAttribute('data-invoice')) || 0);
    $$('[data-money]', scope).forEach(function (e) { e.textContent = jd(inv[e.getAttribute('data-money')]); });
  }
  $$('[data-invoice]').forEach(fillInvoice);
  window.MP.jd = jd;
  window.MP.invoice = invoice;
  window.MP.fillInvoice = fillInvoice;

  /* ---------- Forms ---------- */
  // Demo accounts. Everyone logs in on user/signin.html and the email decides where they land:
  // these open the admin or provider dashboard, any other email is a pet owner (e.g. sara@example.com).
  var ACCOUNTS = {
    'admin@mypet.com': '../admin/dashboard.html',
    'clinic@mypet.com': '../provider/clinic-dashboard.html',
    'daycare@mypet.com': '../provider/daycare-dashboard.html',
    'trainer@mypet.com': '../provider/trainer-dashboard.html',
    'walker@mypet.com': '../provider/walker-dashboard.html',
    'shelter@mypet.com': '../provider/shelter-dashboard.html',
    'dana.trainer@example.com': '../provider/trainer-dashboard.html',
    'hope.shelter@example.com': '../provider/shelter-dashboard.html'
  };
  // added by the admin and never signed in ("Invited" on admin/providers.html): they choose a
  // new password before going on (the box is in user/signin.html, its behaviour in user/signin.js)
  var FIRST_SIGN_IN = ['dana.trainer@example.com', 'hope.shelter@example.com'];

  $$('form.needs-validation').forEach(function (form) {
    form.addEventListener('submit', function (ev) {
      ev.preventDefault();
      if (form.hasAttribute('data-login-first')) { // visitors log in first, then come back to this form
        var spot = form.closest('[id]');
        window.location.href = signInFor(here + (spot ? '#' + spot.id : ''));
        return;
      }

      // password confirmation: set before checking, so correcting a mismatch counts straight away
      var pw = $('input[name=password]', form), pw2 = $('input[name=confirm]', form);
      if (pw && pw2) pw2.setCustomValidity(pw.value !== pw2.value ? 'mismatch' : '');
      // a card works until the end of its expiry month (MM/YY)
      var exp = $('input[autocomplete="cc-exp"]', form);
      if (exp && !exp.disabled) {
        var mm = /^(0[1-9]|1[0-2])\/(\d{2})$/.exec(exp.value), now = new Date();
        exp.setCustomValidity(mm && (2000 + +mm[2]) * 12 + +mm[1] < now.getFullYear() * 12 + now.getMonth() + 1 ? 'expired' : '');
      }
      var ok = form.checkValidity();

      // custom "must pick one" groups
      $$('[data-required-pick]', form).forEach(function (g) {
        var h = $('input[type=hidden][name="' + g.getAttribute('data-required-pick') + '"]', form);
        var err = g.querySelector('.pick-error');
        if (h && !h.value) { ok = false; if (err) err.classList.remove('d-none'); }
      });
      form.classList.add('was-validated');
      if (!ok) {
        var bad = $(':invalid', form);
        if (bad) bad.focus();
        return;
      }

      var next = form.getAttribute('data-next');
      if (form.getAttribute('data-auth') === 'signin') {
        var email = ($('input[name=email]', form).value || '').toLowerCase();
        next = 'home.html';
        if (wanted && SAFE_NEXT.test(wanted)) next = PUBLIC_PAGE.test(wanted) ? withMember(wanted) : wanted;
        if (ACCOUNTS[email]) next = ACCOUNTS[email];
        if (FIRST_SIGN_IN.indexOf(email) > -1 && MP.firstSignIn) { MP.firstSignIn(next); return; }
      }
      if (form.getAttribute('data-auth') === 'signup') {
        toast('Account created. Please sign in.', 'success');
      }
      if (next) {
        var qs = new URLSearchParams();
        $$('input, select, textarea', form).forEach(function (f) {
          if (!f.name || f.type === 'password' || f.type === 'file' || f.disabled) return;
          if ((f.type === 'checkbox' || f.type === 'radio') && !f.checked) return;
          if (form.getAttribute('data-auth')) return; // never put credentials in the URL
          var ac = f.getAttribute('autocomplete') || '';
          if (ac === 'cc-number') { qs.append('card', f.value.replace(/\D/g, '').slice(-4)); return; } // the receipt shows the last 4 digits
          if (ac.indexOf('cc-') === 0) return; // nor card details
          qs.append(f.name, f.value);
        });
        var extra = form.getAttribute('data-extra'); // e.g. "type=Clinic"
        if (extra) extra.split('&').forEach(function (p) { var kv = p.split('='); qs.set(kv[0], decodeURIComponent(kv[1] || '')); });
        var q = qs.toString();
        setTimeout(function () { window.location.href = next + (q ? '?' + q : ''); }, form.getAttribute('data-auth') === 'signup' ? 700 : 0);
      } else {
        toast(form.getAttribute('data-ok') || 'Saved', 'success');
        form.classList.remove('was-validated');
      }
    });
  });

  // message shown when the page opens (e.g. booking confirmation)
  $$('[data-toast-load]').forEach(function (e) { try { toast(e.getAttribute('data-toast-load'), 'success'); } catch (x) {} });

  // generic "coming from the form" buttons
  $$('[data-toast]').forEach(function (b) { b.addEventListener('click', function (e) { if (b.tagName === 'A' && b.getAttribute('href') === '#') e.preventDefault(); toast(b.getAttribute('data-toast')); }); });
  $$('a[href="#"]').forEach(function (a) { a.addEventListener('click', function (e) { e.preventDefault(); }); });
})();
