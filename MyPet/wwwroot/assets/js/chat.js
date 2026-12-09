/* mypet chat between a pet owner and their dog walker (loaded after base.js).
   Used by user/messages.html (<div data-chat="owner">) and provider/walker-messages.html (<div data-chat="walker">).
   Every conversation belongs to a walking booking, so both sides see what the chat is about.

   Front-end only for now: the conversations below are demo data, sending a message adds it to the page, and the
   other person's answer is simulated a moment later. The back-end will store the messages (the Conversations and
   Messages tables in database/01_create_mypet_database.sql) and deliver them to the other side. Nothing is kept in the
   browser. A new booking opens its chat from the URL:
     messages.html?with=<walker>&pet=<pet>&date=<YYYY-MM-DD>&time=<h:mm AM>&duration=<30 minutes>        */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$, params = MP.params, toast = MP.toast;
  var app = $('[data-chat]');
  if (!app) return;
  var role = app.getAttribute('data-chat'); // 'owner' or 'walker': whose screen this is
  var IMG = '../assets/img/';
  var me = role, them = role === 'owner' ? 'walker' : 'owner';

  // a date n days ago at h:mm, so the demo always looks recent
  function ago(days, h, m) { var d = new Date(); d.setDate(d.getDate() - days); d.setHours(h, m || 0, 0, 0); return d; }
  function esc(s) { return String(s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); }
  function initials(n) { return n.split(/\s+/).map(function (w) { return w.charAt(0); }).join('').slice(0, 2).toUpperCase(); }
  function time(d) { return d.toLocaleTimeString('en-US', { hour: 'numeric', minute: '2-digit' }); }
  function dayLabel(d) {
    var t = new Date(); t.setHours(0, 0, 0, 0);
    var x = new Date(d); x.setHours(0, 0, 0, 0);
    var diff = Math.round((t - x) / 864e5);
    return diff === 0 ? 'Today' : diff === 1 ? 'Yesterday' : x.toLocaleDateString('en-US', { weekday: 'short', month: 'short', day: 'numeric' });
  }
  function shortWhen(d) { return dayLabel(d) === 'Today' ? time(d) : dayLabel(d) === 'Yesterday' ? 'Yesterday' : d.toLocaleDateString('en-US', { month: 'short', day: 'numeric' }); }

  /* ---------- Demo conversations ----------
     m: [who, text, date, extra]  who: 'owner' | 'walker' | 'event'; extra: { photo } for a photo message */
  var DATA = {
    owner: [
      { id: 'omar', name: 'Omar Khaled', sub: 'Dog walker · Sweifieh, Amman', rating: 4.9, online: true, tone: 'c-walking',
        booking: { pet: 'Rocky', when: 'Oct 16 · 5:00 PM', length: '30 minutes', status: 'Upcoming', href: 'my-bookings.html' },
        m: [['event', 'Walk booked: Rocky, Oct 16 at 5:00 PM (30 minutes) · Paid by card', ago(2, 18, 5)],
            ['walker', 'Hi Sara! I\'m Omar, I\'ll be walking Rocky on the 16th. Is there anything I should know about him?', ago(2, 18, 12)],
            ['owner', 'Hi Omar! He pulls a bit at the start but calms down after 5 minutes. He\'s friendly with other dogs.', ago(2, 18, 30)],
            ['walker', 'Great, thanks. Where should I pick him up: your door or the building gate?', ago(2, 18, 34)],
            ['owner', 'The building gate please. Ring flat 4, my mother will be home.', ago(1, 9, 3)],
            ['walker', 'Perfect. I\'ll bring water and poop bags. See you then! 🐾', ago(1, 9, 20)]] },
      { id: 'yousef', name: 'Yousef Nasser', sub: 'Dog walker · Jabal Amman, Amman', rating: 4.8, online: false, tone: 'c-blog',
        booking: { pet: 'Rocky', when: 'Oct 2 · 4:00 PM', length: '60 minutes', status: 'Completed', href: 'my-bookings.html' },
        m: [['event', 'Walk booked: Rocky, Oct 2 at 4:00 PM (60 minutes) · Paid by card', ago(9, 11, 0)],
            ['walker', 'Hello! I\'m at the gate now.', ago(8, 15, 58)],
            ['event', 'Walk started at 4:01 PM', ago(8, 16, 1)],
            ['walker', 'Rocky is having a great time at the park!', ago(8, 16, 25), { photo: 'my-pet-rocky.jpg' }],
            ['event', 'Walk finished at 5:03 PM · 62 minutes · about 3.8 km', ago(8, 17, 3)],
            ['walker', 'All done, he drank some water and is back home. He was a very good boy 😊', ago(8, 17, 5)],
            ['owner', 'Thank you so much Yousef! He\'s sleeping like a baby now.', ago(8, 17, 40)]] }
    ],
    walker: [
      { id: 'sara', name: 'Sara Jawabreh', sub: 'Rocky (Dog) · Sweifieh', online: true, tone: 'c-shop', unread: 1,
        booking: { pet: 'Rocky', when: 'Today · 3:30 PM', length: '30 minutes', status: 'Confirmed', href: 'walker-appointments.html' },
        m: [['event', 'Walk booked: Rocky, today at 3:30 PM (30 minutes)', ago(2, 18, 5)],
            ['walker', 'Hi Sara! I\'m Omar, I\'ll be walking Rocky. Is there anything I should know about him?', ago(2, 18, 12)],
            ['owner', 'Hi Omar! He pulls a bit at the start but calms down after 5 minutes. He\'s friendly with other dogs.', ago(2, 18, 30)],
            ['walker', 'Great, thanks. Where should I pick him up: your door or the building gate?', ago(2, 18, 34)],
            ['owner', 'The building gate please. Ring flat 4, my mother will be home.', ago(0, 9, 3)]] },
      { id: 'hala', name: 'Hala Masri', sub: 'Daisy (Dog) · Khalda', online: false, tone: 'c-clinic',
        booking: { pet: 'Daisy', when: 'Today · 5:00 PM', length: '60 minutes', status: 'Confirmed', href: 'walker-appointments.html' },
        m: [['event', 'Walk booked: Daisy, today at 5:00 PM (60 minutes)', ago(3, 10, 0)],
            ['owner', 'Hi! Daisy is scared of motorbikes, please keep her away from the main road if you can.', ago(3, 10, 4)],
            ['walker', 'Of course, we\'ll take the quiet streets around the park. Thanks for telling me!', ago(3, 10, 20)]] },
      { id: 'lina', name: 'Lina Odeh', sub: 'Luna (Dog) · Sweifieh', online: false, tone: 'c-blog',
        booking: { pet: 'Luna', when: 'Today · 6:30 PM', length: '30 minutes', status: 'Confirmed', href: 'walker-appointments.html' },
        m: [['event', 'Walk booked: Luna, today at 6:30 PM (30 minutes)', ago(1, 20, 0)]] },
      { id: 'rana', name: 'Rana Fares', sub: 'Buddy (Dog) · Abdoun', online: false, tone: 'c-training',
        booking: { pet: 'Buddy', when: 'Oct 28 · 4:00 PM', length: '60 minutes', status: 'Confirmed', href: 'walker-appointments.html' },
        m: [['event', 'Walk booked: Buddy, Oct 28 at 4:00 PM (60 minutes)', ago(4, 13, 0)],
            ['owner', 'Can you send me a photo during the walk? It\'s his first time with a walker.', ago(4, 13, 10)],
            ['walker', 'Sure, I always send one or two. He\'ll be fine!', ago(4, 13, 32)]] }
    ]
  };
  var convs = DATA[role].map(function (c) {
    c.m = c.m.map(function (x) { return { who: x[0], text: x[1], at: x[2], photo: x[3] && x[3].photo, read: true }; });
    return c;
  });

  // a booking just made: open (or start) its chat from the URL
  var withName = params.get('with');
  if (withName && role === 'owner') {
    var found = convs.filter(function (c) { return c.name === withName; })[0];
    if (!found) {
      var pet = params.get('pet') || 'your dog', when = params.get('date') ? new Date(params.get('date') + 'T12:00:00').toLocaleDateString('en-US', { month: 'short', day: 'numeric' }) + (params.get('time') ? ' · ' + params.get('time') : '') : 'Upcoming';
      found = { id: 'new', name: withName.slice(0, 60), sub: 'Dog walker', online: true, tone: 'c-walking', fresh: true,
        booking: { pet: pet, when: when, length: params.get('duration') || '30 minutes', status: 'Upcoming', href: 'my-bookings.html' },
        m: [{ who: 'event', text: 'Walk booked: ' + pet + ', ' + when.replace(' · ', ' at ') + ' (' + (params.get('duration') || '30 minutes') + ') · Paid by card', at: new Date(), read: true }] };
      convs.unshift(found);
    }
  }

  /* ---------- Layout ---------- */
  var quick = role === 'owner'
    ? ['Please use the building gate', 'Can you send a photo?', 'He is friendly with other dogs', 'Running 5 minutes late, sorry!']
    : ['On my way! 🚶', 'I\'m at the gate', 'All good, back home now', 'Here is a photo of the walk'];
  app.innerHTML =
    '<aside class="chat-list"><div class="chat-list-head"><div class="fw-semibold text-dark">Messages</div><div class="text-xs text-muted">' + (role === 'owner' ? 'Chats with your dog walkers' : 'Chats with your customers') + '</div>' +
    '<label class="chat-search"><i class="bi bi-search"></i><input type="search" placeholder="Search" aria-label="Search conversations" data-chat-search></label></div><div class="chat-items" data-chat-items role="list"></div></aside>' +
    '<section class="chat-thread" data-chat-thread aria-live="polite"><div class="chat-empty"><i class="bi bi-chat-dots"></i><div>Choose a conversation</div></div></section>';
  var itemsEl = $('[data-chat-items]', app), threadEl = $('[data-chat-thread]', app), current = null;

  function lastOf(c) { return c.m[c.m.length - 1]; }
  function preview(m) {
    if (!m) return '';
    if (m.who === 'event') return '<i class="bi bi-info-circle me-1"></i>' + esc(m.text);
    return (m.who === me ? 'You: ' : '') + (m.photo ? '<i class="bi bi-image me-1"></i>Photo' : esc(m.text));
  }
  function drawList() {
    var q = ($('[data-chat-search]', app).value || '').trim().toLowerCase();
    var list = convs.slice().sort(function (a, b) { return lastOf(b).at - lastOf(a).at; }).filter(function (c) { return !q || (c.name + ' ' + c.booking.pet).toLowerCase().indexOf(q) > -1; });
    itemsEl.innerHTML = list.length ? '' : '<div class="text-muted small p-3">No conversations found.</div>';
    list.forEach(function (c) {
      var b = document.createElement('button');
      b.type = 'button';
      b.className = 'chat-item' + (current === c ? ' active' : '');
      b.setAttribute('role', 'listitem');
      b.innerHTML = '<span class="chat-av ' + c.tone + '">' + esc(initials(c.name)) + (c.online ? '<span class="chat-online" aria-label="Online"></span>' : '') + '</span>' +
        '<span class="flex-grow-1 min-w-0"><span class="d-flex justify-content-between gap-2"><strong>' + esc(c.name) + '</strong><span class="text-xs text-muted flex-shrink-0">' + shortWhen(lastOf(c).at) + '</span></span>' +
        '<span class="d-flex justify-content-between gap-2"><span class="chat-prev">' + preview(lastOf(c)) + '</span>' + (c.unread ? '<span class="chat-unread">' + c.unread + '</span>' : '') + '</span>' +
        '<span class="chat-pet"><i class="bi bi-person-walking me-1"></i>' + esc(c.booking.pet) + ' · ' + esc(c.booking.when) + '</span></span>';
      b.addEventListener('click', function () { open(c); });
      itemsEl.appendChild(b);
    });
    var total = convs.reduce(function (n, c) { return n + (c.unread || 0); }, 0);
    $$('[data-chat-badge]').forEach(function (e) { e.textContent = total; e.classList.toggle('d-none', !total); });
  }

  function statusPill(s) { return '<span class="pill ' + ({ Upcoming: 'pill-green', Confirmed: 'pill-green', 'In progress': 'pill-blue', Completed: 'pill-gray' }[s] || 'pill-gray') + '">' + esc(s) + '</span>'; }
  function msgHtml(m) {
    if (m.who === 'event') return '<div class="chat-event"><span>' + esc(m.text) + '</span></div>';
    var mine = m.who === me;
    return '<div class="chat-row ' + (mine ? 'is-me' : 'is-them') + '"><div class="chat-bubble">' +
      (m.photo ? '<img class="chat-photo" src="' + (m.photoUrl || IMG + m.photo) + '" alt="Photo from the walk">' : '') +
      (m.text ? '<div>' + esc(m.text).replace(/\n/g, '<br>') + '</div>' : '') +
      '<span class="chat-meta">' + time(m.at) + (mine ? ' <i class="bi ' + (m.read ? 'bi-check2-all is-read' : 'bi-check2') + '" aria-label="' + (m.read ? 'Read' : 'Sent') + '"></i>' : '') + '</span></div></div>';
  }
  function drawMessages() {
    var log = $('[data-chat-log]', threadEl), out = '', lastDay = '';
    current.m.forEach(function (m) {
      var d = dayLabel(m.at);
      if (d !== lastDay) { out += '<div class="chat-day"><span>' + d + '</span></div>'; lastDay = d; }
      out += msgHtml(m);
    });
    log.innerHTML = out;
    log.scrollTop = log.scrollHeight;
  }

  function open(c) {
    current = c;
    c.unread = 0;
    app.classList.add('has-thread');
    var b = c.booking;
    var walkBtns = role === 'walker'
      ? '<div class="d-flex gap-2 flex-wrap"><button type="button" class="btn btn-sm btn-primary" data-walk="start"' + (b.status !== 'Confirmed' ? ' hidden' : '') + '><i class="bi bi-play-fill me-1"></i>Start walk</button><button type="button" class="btn btn-sm btn-primary" data-walk="finish"' + (b.status !== 'In progress' ? ' hidden' : '') + '><i class="bi bi-flag-fill me-1"></i>Finish walk</button></div>'
      : '';
    threadEl.innerHTML =
      '<header class="chat-head"><button type="button" class="chat-back" data-chat-back aria-label="Back to conversations"><i class="bi bi-arrow-left"></i></button>' +
      '<span class="chat-av ' + c.tone + '">' + esc(initials(c.name)) + (c.online ? '<span class="chat-online"></span>' : '') + '</span>' +
      '<div class="flex-grow-1 min-w-0"><div class="fw-semibold text-dark text-truncate">' + esc(c.name) + (c.rating ? ' <span class="text-xs text-muted fw-normal"><i class="bi bi-star-fill text-warning"></i> ' + c.rating + '</span>' : '') + '</div>' +
      '<div class="text-xs text-muted text-truncate">' + (c.online ? '<span class="text-success">Online</span> · ' : 'Usually replies within an hour · ') + esc(c.sub) + '</div></div>' +
      '<a class="btn btn-sm btn-outline-primary d-none d-sm-inline-flex" href="' + b.href + '">' + (role === 'owner' ? 'My bookings' : 'Appointments') + '</a></header>' +
      '<div class="chat-booking"><span class="mp-thumb c-walking"><i class="bi bi-person-walking"></i></span><div class="flex-grow-1 min-w-0"><div class="small fw-semibold text-dark">Walk · ' + esc(b.pet) + ' · ' + esc(b.length) + '</div><div class="text-xs text-muted">' + esc(b.when) + '</div></div>' + statusPill(b.status) + walkBtns + '</div>' +
      '<div class="chat-log" data-chat-log></div>' +
      '<div class="chat-quick" data-chat-quick></div>' +
      '<form class="chat-form" data-chat-form><label class="chat-attach" title="Send a photo"><input type="file" accept="image/*" hidden data-chat-file><i class="bi bi-image"></i><span class="visually-hidden">Send a photo</span></label>' +
      '<label class="visually-hidden" for="chatInput">Message</label><textarea id="chatInput" rows="1" maxlength="1000" placeholder="Write a message…"></textarea>' +
      '<button type="submit" class="chat-send" aria-label="Send"><i class="bi bi-send-fill"></i></button></form>' +
      '<div class="chat-safe"><i class="bi bi-shield-lock me-1"></i>' + (role === 'owner' ? 'Keep chats and payments on mypet. mypet will never ask for your card details in a chat.' : 'Keep chats on mypet. Customers pay online, so never ask for cash.') + '</div>';
    if (b.href) MP.fixLink($('.chat-head a', threadEl));
    var qBox = $('[data-chat-quick]', threadEl);
    quick.forEach(function (t) {
      var q = document.createElement('button');
      q.type = 'button';
      q.className = 'chat-chip';
      q.textContent = t;
      q.addEventListener('click', function () { send(t); });
      qBox.appendChild(q);
    });
    var input = $('#chatInput', threadEl), form = $('[data-chat-form]', threadEl);
    form.addEventListener('submit', function (e) { e.preventDefault(); var t = input.value.trim(); if (!t) return; input.value = ''; input.style.height = ''; send(t); });
    input.addEventListener('keydown', function (e) { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); form.dispatchEvent(new Event('submit', { cancelable: true })); } });
    input.addEventListener('input', function () { input.style.height = ''; input.style.height = Math.min(input.scrollHeight, 110) + 'px'; });
    $('[data-chat-file]', threadEl).addEventListener('change', function (e) {
      var f = e.target.files && e.target.files[0];
      e.target.value = '';
      if (!f) return;
      if (!/^image\//.test(f.type)) { toast('Please choose a photo (JPG or PNG).', 'danger'); return; }
      if (f.size > 5 * 1024 * 1024) { toast('The photo is larger than 5 MB.', 'danger'); return; }
      send('', URL.createObjectURL(f));
    });
    $('[data-chat-back]', threadEl).addEventListener('click', function () { app.classList.remove('has-thread'); current = null; drawList(); });
    $$('[data-walk]', threadEl).forEach(function (btn) {
      btn.addEventListener('click', function () {
        var now = new Date(), start = btn.getAttribute('data-walk') === 'start';
        if (start) { b.status = 'In progress'; b.startedAt = now; addEvent('Walk started at ' + time(now)); toast(c.name.split(' ')[0] + ' has been told the walk started.', 'success'); }
        else {
          var mins = Math.max(1, Math.round((now - (b.startedAt || now)) / 60000));
          b.status = 'Completed';
          addEvent('Walk finished at ' + time(now) + ' · ' + mins + ' minute' + (mins > 1 ? 's' : ''));
          toast('Walk finished. Mark it as completed on Appointments to get paid.', 'success');
        }
        open(c);
      });
    });
    drawMessages();
    drawList();
    if (c.fresh) { c.fresh = false; reply(c, 'Hi! I\'m ' + c.name.split(' ')[0] + ', thanks for booking. Where should I pick up ' + b.pet + '?'); }
    if (window.matchMedia('(min-width: 768px)').matches) input.focus();
  }

  function addEvent(text) { current.m.push({ who: 'event', text: text, at: new Date(), read: true }); drawMessages(); drawList(); }

  // what the other person says back (demo only: the back-end will deliver their real answer)
  function autoReply(text, photo, c) {
    var t = (text || '').toLowerCase();
    if (role === 'owner') {
      if (photo) return 'Thanks for the photo!';
      if (/photo|picture|pic/.test(t)) return { text: 'Here you go, ' + c.booking.pet + ' says hi! 🐾', photo: c.booking.pet === 'Rocky' ? 'my-pet-rocky.jpg' : 'svc-walking.jpg' };
      if (/gate|door|address|flat|pick ?up|building/.test(t)) return 'Got it, I\'ll be there on time.';
      if (/late|delay|minutes/.test(t)) return 'No problem at all, I\'ll wait.';
      if (/friendly|dog|pull|scared|afraid/.test(t)) return 'Thanks for letting me know, I\'ll take good care of ' + c.booking.pet + '.';
      return 'Thanks, noted! 👍';
    }
    if (photo || /photo/.test(t)) return 'So cute, thank you!! ❤️';
    if (/way|gate|here/.test(t)) return 'Great, coming down now.';
    if (/back home|all good|done|finished/.test(t)) return 'Thank you so much!';
    return 'Thanks!';
  }
  function reply(c, answer) {
    var typing = document.createElement('div');
    typing.className = 'chat-row is-them';
    typing.innerHTML = '<div class="chat-bubble"><span class="chat-typing"><i></i><i></i><i></i></span></div>';
    setTimeout(function () {
      if (current === c) { $('[data-chat-log]', threadEl).appendChild(typing); $('[data-chat-log]', threadEl).scrollTop = 1e6; }
    }, 700);
    setTimeout(function () {
      typing.remove();
      c.m.forEach(function (m) { if (m.who === me) m.read = true; });
      var a = typeof answer === 'string' ? { text: answer } : answer;
      c.m.push({ who: them, text: a.text, photo: a.photo, at: new Date(), read: true });
      if (current === c) drawMessages(); else c.unread = (c.unread || 0) + 1;
      drawList();
    }, 2000 + Math.random() * 1200);
  }
  function send(text, photoUrl) {
    if (!current) return;
    var c = current;
    c.m.push({ who: me, text: text, photo: photoUrl ? 'upload' : null, photoUrl: photoUrl, at: new Date(), read: false });
    drawMessages();
    drawList();
    reply(c, autoReply(text, !!photoUrl, c));
  }

  $('[data-chat-search]', app).addEventListener('input', drawList);
  var startWith = (withName && convs.filter(function (c) { return c.name === withName; })[0]) || (window.matchMedia('(min-width: 768px)').matches ? convs[0] : null);
  drawList();
  if (startWith) open(startWith);
})();
