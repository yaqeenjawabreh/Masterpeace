/* mypet Assistant: the AI chat for customers, on every page of the customer site (loaded after base.js and ai.js).
   - With ai-server running and an API key set, the questions go to Claude through /api/chat (see ai.js): it knows
     the site, its services, prices and rules (ai-server/Prompts/assistant.md) and answers in the customer's language.
   - Without it, the answers below are used: the same topics, matched by keywords, so the demo works offline.
   The conversation is kept only while the page is open (no localStorage), and never contains card details. */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$;
  // not on the Messages page: it is already a chat, and the button would cover its Send button
  if (!document.querySelector('.mp-navbar') || document.querySelector('.ai-fab') || document.querySelector('[data-chat]')) return;

  var member = document.body.classList.contains('is-member') || !MP.visitor;
  var firstName = member ? ((($('.mp-navbar .dropdown-menu .fw-semibold') || {}).textContent || '').trim().split(' ')[0] || '') : '';
  var history = []; // [{ role, content }] for this page only
  var mode = 'checking';

  /* ---------- Offline answers ----------
     Each topic lists the words that point to it; the topic with the most matches answers. Links use page names
     only, MP.fixLink then gives them the member/visitor rules of base.js. */
  var EMERGENCY = /(poison|toxic|ate (chocolate|grapes|rat)|bleed|not breathing|can'?t breathe|seizure|collapsed|hit by a car|swallowed|choking|emergency|urgent|تسمم|نزيف|طوارئ)/i;
  var TOPICS = [
    { keys: ['hi', 'hello', 'hey', 'salam', 'marhaba', 'good morning', 'good evening', 'مرحبا', 'السلام', 'اهلا', 'أهلا'],
      answer: function (q) {
        if (/[؀-ۿ]/.test(q)) return 'أهلاً وسهلاً' + (firstName ? ' ' + firstName : '') + '! أنا مساعد mypet. أستطيع مساعدتك في المتجر، حجز العيادات، الرعاية النهارية، التدريب، تمشية الكلاب والتبني. بماذا أساعدك؟';
        return 'Hi' + (firstName ? ' ' + firstName : '') + '! I can help you find products in the [shop](shop.html), book a [vet](clinics.html), [day care](daycare.html), [training](training.html) or a [dog walk](walking.html), or meet pets waiting for a home on the [adoption page](adoption.html). What do you need?';
      } },
    { keys: ['thank', 'thanks', 'shukran', 'شكرا', 'great', 'perfect'],
      answer: 'You are welcome! Anything else I can help you or your pet with?' },
    { keys: ['promo', 'code', 'discount', 'coupon', 'offer', 'sale', 'pet10'],
      answer: 'Use the promo code **PET10** in your [cart](cart.html) for **10% off** your shop order. Shipping is **free over 50 JD** (3 JD below that).' },
    { keys: ['deliver', 'delivery', 'shipping', 'ship', 'track', 'order', 'arrive', 'parcel', 'cash on delivery', 'cod'],
      answer: 'Shop orders are paid **by card or cash on delivery**. Shipping is free over 50 JD, otherwise 3 JD. You can follow every order (Processing, Shipped, Delivered) on [My orders](my-orders.html).' },
    { keys: ['refund', 'cancel', 'cancelled', 'money back', 'reschedule', 'change my booking'],
      answer: 'Bookings are paid online by card and the price is final. You can cancel an upcoming booking on [My bookings](my-bookings.html): the full amount goes **back to your card**. If a provider or mypet cancels, you are refunded automatically and notified.' },
    { keys: ['pay', 'payment', 'card', 'visa', 'mastercard', 'cash', 'price', 'cost', 'fee', 'how much'],
      answer: 'Clinic, day care, training and walking bookings are **paid by card** when you book, and nothing more is paid at the visit. Typical prices: clinic visits **12-20 JD**, day care **1.75-3 JD per hour**, training sessions **10-18 JD**, walks **4-5 JD per 30 minutes**. In the shop you can pay by card or cash on delivery.' },
    { keys: ['vaccine', 'vaccination', 'vaccinate', 'rabies', 'booster', 'shot', 'injection', 'dhpp', 'fvrcp', 'parvo', 'distemper'],
      answer: 'General guide (your vet decides the exact plan):\n- **Puppies:** DHPP (distemper, hepatitis, parvovirus, parainfluenza) at about 6-8, 10-12 and 14-16 weeks, **rabies** from about 12-16 weeks, then boosters at one year.\n- **Kittens:** FVRCP at about 6-8, 10-12 and 14-16 weeks, **rabies** from about 12-16 weeks, then a booster at one year.\n- **Adults:** boosters every 1-3 years depending on the vaccine.\n\nRead the [dog vaccination schedule](article-dog-vaccination-schedule.html) or [book a vaccination at a clinic](clinics.html). Every pet on the [adoption page](adoption.html) also has its full vaccination record.' },
    { keys: ['vet', 'clinic', 'sick', 'ill', 'vomit', 'diarrhea', 'checkup', 'check-up', 'doctor', 'hospital', 'limp', 'not eating'],
      answer: 'You can book a vet on the [clinics page](clinics.html): choose your city, compare ratings and prices (12-20 JD), then pick a free time. If your pet is not eating for more than a day, keeps vomiting, or seems in pain, please see a vet soon. I can give general tips, but not a diagnosis.' },
    { keys: ['daycare', 'day care', 'boarding', 'sitter', 'sitting', 'while i work', 'hotel', 'overnight', 'night'],
      answer: '[Day care](daycare.html) is **daytime only** and booked **by the hour (1 to 10 hours)**. Pick a date, a drop-off time and the hours: pick-up must be by **6:00 PM**, so for long stays choose an earlier drop-off. Prices are **1.75-3 JD per hour** depending on the center. There are no overnight stays.' },
    { keys: ['chat with', 'message', 'messages', 'contact my walker', 'talk to the walker', 'text the walker'],
      answer: 'After you book a walk you can chat with your walker on [Messages](messages.html): share where to pick up your dog, ask for a photo, and get "walk started / finished" updates. You also find a **Message** button next to each walk on [My bookings](my-bookings.html).' },
    { keys: ['walk', 'walker', 'walking', 'stroll', 'exercise'],
      answer: 'On the [walking page](walking.html) choose your area and a walker (4-5 JD per 30 minutes, rated by other owners), then pick a date, time and **30 or 60 minutes**. Once booked, you can [message your walker](messages.html) about pick-up and get updates during the walk.' },
    { keys: ['train', 'trainer', 'training', 'obedience', 'bark', 'bite', 'pull', 'leash', 'agility', 'behavior', 'behaviour'],
      answer: 'Our [trainers](training.html) offer obedience, puppy training, behaviour training and agility (10-18 JD per session). For a start at home, read [basic obedience training](article-basic-obedience-training.html): short daily sessions of 5-10 minutes with rewards work best.' },
    { keys: ['my request', 'adoption request', 'track', 'withdraw', 'visit time', 'request status'],
      answer: 'Open [My adoption requests](my-adoptions.html) in your account menu. Each request shows where it is (under review, approved, visit booked, adopted or declined), the shelter\'s reason if it was declined, and the visit date and time with directions. You can also withdraw a request there.' },
    { keys: ['adopt', 'adoption', 'shelter', 'rescue', 'kitten for', 'puppy for'],
      answer: 'Adoption on mypet is **free**. On the [adoption page](adoption.html) open a pet\'s profile to see its personality, health and **vaccination record**, then send a request. The shelter reviews it, contacts you and sets a visit (9:00 AM to 4:30 PM). Follow every step on [My adoption requests](my-adoptions.html). You take your new friend home with its vaccination card.' },
    { keys: ['food', 'feed', 'feeding', 'diet', 'nutrition', 'eat', 'treat', 'hungry'],
      answer: 'Choose food for your pet\'s age and size, feed puppies and kittens 3-4 small meals a day and adults 2, and keep fresh water out. Read [best nutrition for puppies](article-best-nutrition-for-puppies.html) or browse [food in the shop](shop.html?pet=Dogs).' },
    { keys: ['shop', 'buy', 'product', 'toy', 'collar', 'cage', 'aquarium', 'shampoo', 'size', 'color', 'colour', 'stock', 'review'],
      answer: 'The [shop](shop.html) has food, toys, accessories and grooming for cats, dogs, birds and fish. Open any product to choose its **size or colour**, read **customer reviews** and see the full details, then add it to your cart.' },
    { keys: ['teeth', 'dental', 'tooth', 'breath'],
      answer: 'Brush your pet\'s teeth a few times a week with a pet toothpaste (never human toothpaste) and book a dental check once a year. More in [dental care basics](article-dental-care-basics.html).' },
    { keys: ['new cat', 'settle', 'hiding', 'scared cat', 'new kitten'],
      answer: 'Give a new cat one quiet room with food, water, a litter box and a hiding place, and let it explore the rest of the home at its own pace. Read [5 tips to settle your new cat at home](article-5-tips-to-settle-your-new-cat-at-home.html).' },
    { keys: ['plant', 'safe home', 'dangerous', 'chocolate', 'onion', 'grape'],
      answer: 'Chocolate, grapes and raisins, onions and garlic, and some house plants (like lilies for cats) are dangerous for pets. See [preparing a pet-safe home](article-preparing-a-pet-safe-home.html). If your pet has eaten something toxic, call a vet **now**.' },
    { keys: ['account', 'password', 'login', 'log in', 'sign up', 'register', 'profile', 'email', 'my pets'],
      answer: 'You can change your details and password on [My account](account.html) and add your pets on [My pets](my-pets.html). New here? [Create a free account](signup.html) to book services and order from the shop.' },
    { keys: ['rate', 'rating', 'feedback', 'complain', 'complaint', 'stars'],
      answer: 'Thank you for helping other owners! Completed bookings have a **Rate** button on [My bookings](my-bookings.html), or you can [share feedback](feedback.html) about any provider, the shop or the website.' },
    { keys: ['human', 'person', 'agent', 'support', 'contact', 'phone', 'call', 'help desk', 'customer service'],
      answer: 'Our team is happy to help: email **hello@mypet.com** or call **+962 6 500 0000** (Amman, Jordan).' }
  ];
  var FALLBACK = 'I can help with the shop, clinic, day care, training and walking bookings, adoption, payments and refunds, and general pet care tips. Could you tell me a little more? For anything else, write to **hello@mypet.com**.';

  function offlineReply(q) {
    if (EMERGENCY.test(q)) {
      return '**This sounds like an emergency.** Please call a vet or an animal hospital **right now**: do not wait for an online answer. You can find the nearest one on the [clinics page](clinics.html) (Amman Animal Hospital, Shmeisani, is a full hospital).';
    }
    var text = ' ' + q.toLowerCase().replace(/[^\w؀-ۿ\s'-]/g, ' ').replace(/\s+/g, ' ') + ' ', best = null, score = 0;
    // short keys must be whole words ("hi" is not "hide"), longer ones may be part of a word ("vaccine" in "vaccines")
    function has(k) { return k.length > 4 || /[؀-ۿ]/.test(k) ? text.indexOf(k) > -1 : text.indexOf(' ' + k + ' ') > -1 || text.indexOf(' ' + k + 's ') > -1; }
    TOPICS.forEach(function (t) {
      var s = 0;
      t.keys.forEach(function (k) { if (has(k)) s += k.length > 4 ? 2 : 1; });
      if (s > score) { score = s; best = t; }
    });
    if (!best) return FALLBACK;
    return typeof best.answer === 'function' ? best.answer(q) : best.answer;
  }

  /* ---------- The widget ---------- */
  var SUGGEST = ['Which vaccines does a puppy need?', 'How do I book a dog walker?', 'How does adoption work?', 'Is there a promo code?'];
  var fab = document.createElement('button');
  fab.type = 'button';
  fab.className = 'ai-fab';
  fab.setAttribute('aria-controls', 'aiPanel');
  fab.setAttribute('aria-expanded', 'false');
  fab.innerHTML = '<i class="bi bi-stars"></i><span>Ask mypet AI</span>';

  var panel = document.createElement('section');
  panel.className = 'ai-panel';
  panel.id = 'aiPanel';
  panel.setAttribute('role', 'dialog');
  panel.setAttribute('aria-label', 'mypet Assistant');
  panel.hidden = true;
  panel.innerHTML =
    '<header class="ai-head"><span class="ai-avatar"><i class="bi bi-stars"></i></span>' +
    '<div class="flex-grow-1 lh-sm"><div class="fw-semibold">mypet Assistant</div><div class="ai-mode" data-ai-mode><span class="ai-dot"></span>Checking…</div></div>' +
    '<button type="button" class="ai-icon" data-ai-reset aria-label="New conversation" title="New conversation"><i class="bi bi-arrow-counterclockwise"></i></button>' +
    '<button type="button" class="ai-icon" data-ai-close aria-label="Close"><i class="bi bi-x-lg"></i></button></header>' +
    '<div class="ai-log" data-ai-log aria-live="polite"></div>' +
    '<div class="ai-suggest" data-ai-suggest></div>' +
    '<form class="ai-form" data-ai-form><label class="visually-hidden" for="aiInput">Your question</label>' +
    '<textarea id="aiInput" rows="1" maxlength="1500" placeholder="Ask about services, bookings or pet care…" required></textarea>' +
    '<button type="submit" class="ai-send" aria-label="Send"><i class="bi bi-send-fill"></i></button></form>' +
    '<div class="ai-note">AI answers can be wrong and are not a vet diagnosis. In an emergency call a vet.</div>';
  document.body.appendChild(fab);
  document.body.appendChild(panel);
  document.body.classList.add('has-ai');

  var log = $('[data-ai-log]', panel), input = $('#aiInput', panel), form = $('[data-ai-form]', panel), suggest = $('[data-ai-suggest]', panel), modeEl = $('[data-ai-mode]', panel);

  function scroll() { log.scrollTop = log.scrollHeight; }
  function bubble(role, html) {
    var b = document.createElement('div');
    b.className = 'ai-msg ' + (role === 'user' ? 'is-user' : 'is-bot');
    b.innerHTML = html;
    $$('a[href]', b).forEach(function (a) { MP.fixLink(a); });
    log.appendChild(b);
    scroll();
    return b;
  }
  function showSuggestions(list) {
    suggest.innerHTML = '';
    list.forEach(function (s) {
      var c = document.createElement('button');
      c.type = 'button';
      c.className = 'ai-chip';
      c.textContent = s;
      c.addEventListener('click', function () { ask(s); });
      suggest.appendChild(c);
    });
  }
  function welcome() {
    log.innerHTML = '';
    history = [];
    bubble('assistant', MP.ai.md('Hi' + (firstName ? ' ' + firstName : '') + '! I am the **mypet Assistant**. Ask me about our services, your bookings and orders, adoption, or caring for your pet.'));
    showSuggestions(SUGGEST);
  }
  function setMode(m, model) {
    mode = m;
    modeEl.className = 'ai-mode is-' + m;
    modeEl.innerHTML = '<span class="ai-dot"></span>' + (m === 'online' ? 'AI online' + (model ? ' · ' + MP.ai.esc(model) : '') : 'Offline answers (start ai-server for full AI)');
  }

  var busy = false;
  function ask(text) {
    text = (text || '').trim();
    if (!text || busy) return;
    busy = true;
    suggest.innerHTML = '';
    bubble('user', MP.ai.esc(text).replace(/\n/g, '<br>'));
    history.push({ role: 'user', content: text });
    var typing = bubble('assistant', '<span class="ai-typing"><i></i><i></i><i></i></span>');
    typing.setAttribute('aria-label', 'The assistant is typing');
    var context = { page: location.pathname.split('/').pop() || 'index.html', title: document.title, member: member, firstName: firstName };
    var reply = mode === 'online'
      ? MP.ai.chat(history.slice(-20), context).catch(function () { setMode('offline'); return offlineReply(text); })
      : new Promise(function (res) { setTimeout(function () { res(offlineReply(text)); }, 450 + Math.random() * 400); });
    reply.then(function (answer) {
      typing.remove();
      answer = answer || FALLBACK;
      history.push({ role: 'assistant', content: answer });
      bubble('assistant', MP.ai.md(answer));
    }).then(function () { busy = false; input.focus(); });
  }

  function open(on) {
    panel.hidden = !on;
    fab.setAttribute('aria-expanded', on ? 'true' : 'false');
    fab.classList.toggle('is-open', on);
    if (on) { if (!log.children.length) welcome(); setTimeout(function () { input.focus(); }, 50); }
  }
  fab.addEventListener('click', function () { open(panel.hidden); });
  $('[data-ai-close]', panel).addEventListener('click', function () { open(false); fab.focus(); });
  $('[data-ai-reset]', panel).addEventListener('click', welcome);
  panel.addEventListener('keydown', function (e) { if (e.key === 'Escape') { open(false); fab.focus(); } });
  form.addEventListener('submit', function (e) { e.preventDefault(); var t = input.value; input.value = ''; input.style.height = ''; ask(t); });
  input.addEventListener('keydown', function (e) { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); form.requestSubmit ? form.requestSubmit() : form.dispatchEvent(new Event('submit')); } });
  input.addEventListener('input', function () { input.style.height = ''; input.style.height = Math.min(input.scrollHeight, 120) + 'px'; });

  // any link or button with data-ask-ai="question" opens the assistant with that question
  document.addEventListener('click', function (e) {
    var t = e.target.closest && e.target.closest('[data-ask-ai]');
    if (!t) return;
    e.preventDefault();
    open(true);
    ask(t.getAttribute('data-ask-ai'));
  });

  MP.ai.status().then(function (s) { setMode(s && s.ai ? 'online' : 'offline', s && s.model); });
  MP.assistant = { open: open, ask: ask, offlineReply: offlineReply };
})();
