/* Behaviour for admin/reports.html only: AI reports on financial entitlements, for the admin's accounting.
   Entitlement = what each party is owed: providers 90% of their completed bookings' invoices, mypet the 10%
   commission (plus its shop margin), customers the refunds of cancelled bookings. The figures of the chosen month
   (finance-data.js: October 2026 is the month settled on admin/commissions.html), the month before, the running
   ledger of every provider and, for a statement, one provider's history go to /api/report, where Claude writes an
   in-depth report (ai-server/Prompts/report.md: only these figures, every total reconciled, what to check and do).
   Without the AI server the same report is written here from templates; the badge says which one wrote it.
   Reports are kept only while the page is open (the back-end will store them in the AIReports table). */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$, toast = MP.toast, F = MP.finance, jd = MP.jd;
  var form = $('#reportForm');
  if (!form || !F) return;
  var monthSel = $('#rpMonth'), typeSel = $('#rpType'), provSel = $('#rpProvider'), compare = $('#rpCompare'), notes = $('#rpNotes');
  var out = $('[data-report-out]'), meta = $('[data-report-meta]'), tools = $('[data-report-tools]'), hist = $('[data-report-hist]');
  var TYPES = {
    entitlements: 'Financial entitlements: full report',
    outstanding: 'Outstanding dues and settlement plan',
    provider: 'Provider entitlement statement',
    mypet: 'mypet commission and revenue',
    summary: 'Monthly financial summary'
  };
  var mode = 'offline', model = '', shown = null;

  F.order.forEach(function (k) {
    var o = document.createElement('option');
    o.value = k;
    o.textContent = F.months[k].label + (F.months[k].open ? ' (in progress)' : '');
    monthSel.appendChild(o);
  });
  F.providers.forEach(function (p) { var o = document.createElement('option'); o.textContent = p; provSel.appendChild(o); });
  var q = MP.params;
  monthSel.value = F.months[q.get('month')] ? q.get('month') : '2026-10';
  if (TYPES[q.get('type')]) typeSel.value = q.get('type');
  if (q.get('provider') && F.providers.indexOf(q.get('provider')) > -1) { typeSel.value = 'provider'; provSel.value = q.get('provider'); }

  /* ---------- Helpers for the offline reports ---------- */
  function n(v) { return Number(v).toLocaleString('en-US', { maximumFractionDigits: 2 }); }
  function pct(now, before) {
    if (before === undefined || before === null || before === 0) return '-';
    var p = (now - before) / before * 100;
    return (p >= 0 ? '+' : '') + p.toFixed(1) + '%';
  }
  function share(part, whole) { return whole ? (part / whole * 100).toFixed(1) + '%' : '-'; }
  function table(head, rows) {
    return ['| ' + head.join(' | ') + ' |', '|' + head.map(function () { return '---'; }).join('|') + '|']
      .concat(rows.map(function (r) { return '| ' + r.join(' | ') + ' |'; })).join('\n');
  }
  function d(isoDate) { return isoDate ? F.fmtDate(isoDate) : '-'; }
  function payCell(p) {
    return p.status === 'Paid' ? 'Paid ' + d(p.paidOn) + ' (' + p.daysToPay + ' days after month end)'
      : p.status === 'Due' ? '**Outstanding, ' + p.daysOutstanding + ' days**' : 'Accruing (month still running)';
  }
  function byEntitlement(a, b) { return b.entitlement - a.entitlement; }
  function refundRate(p) { var all = p.completedBookings + p.refundedBookings; return all ? p.refundedBookings / all * 100 : 0; }

  // checks and actions shared by several reports
  function findings(p) {
    var s = p.data, b = p.previous, L = [], due = s.providers.filter(function (x) { return x.status === 'Due'; }).sort(byEntitlement);
    if (s.status !== 'closed') L.push('The month is still running (' + s.period + '): its entitlements are **accruing** and are not payable until the month ends.');
    if (due.length) L.push('**Settle ' + jd(s.entitlements.outstanding.amount) + ' to ' + due.length + ' providers**, outstanding for ' + s.entitlements.outstanding.daysSinceMonthEnd + ' days since ' + d(s.monthEnd) + '. Largest first: ' + due.slice(0, 3).map(function (x) { return x.name + ' (' + jd(x.entitlement) + ')'; }).join(', ') + '. Pay them outside mypet, then click Mark paid on Commissions.');
    p.ledger.forEach(function (t) { if (t.unpaidMonths.length > 1) L.push('**' + t.name + '** has ' + t.unpaidMonths.length + ' unpaid months (' + t.unpaidMonths.join(', ') + '): ' + jd(t.outstanding) + ' in total.'); });
    p.ledger.forEach(function (t) { if (t.slowestPayDays !== null && t.slowestPayDays > 15) L.push(t.name + ' was once paid ' + t.slowestPayDays + ' days after the month ended (average ' + t.averageDaysToPay + ' days). Agree a payment date with providers so it does not happen again.'); });
    s.providers.forEach(function (x) { var r = refundRate(x); if (r >= 5) L.push('**' + x.name + '** had ' + x.refundedBookings + ' of ' + (x.completedBookings + x.refundedBookings) + ' bookings cancelled and refunded (' + r.toFixed(1) + '%): those ' + jd(x.refundedAmount) + ' are not part of its entitlement. Check why with the provider.'); });
    if (s.refunds.cancelledByMypet.bookings) L.push('mypet cancelled ' + s.refunds.cancelledByMypet.bookings + ' booking(s) for providers (' + jd(s.refunds.cancelledByMypet.amount) + ' refunded): make sure no provider is paid for them.');
    var rate = s.refunds.amount / (s.bookings.invoiceTotal + s.refunds.amount) * 100;
    if (rate > 2.5) L.push('Refunds were ' + rate.toFixed(1) + '% of all booking payments (' + jd(s.refunds.amount) + '), above the 2.5% we would expect.');
    if (parseInt(s.shop.cashOnDeliveryShare, 10) >= 35) L.push(s.shop.cashOnDeliveryShare + ' of shop orders were cash on delivery: reconcile the cash collected by the courier with the delivered orders.');
    if (b && s.cardProcessingFees > b.cardProcessingFees * 1.05) L.push('Card processing fees rose ' + pct(s.cardProcessingFees, b.cardProcessingFees) + ' compared with ' + b.month + '.');
    return L;
  }

  /* ---------- Offline reports ---------- */
  function header(p, title) {
    var s = p.data;
    return '# ' + title + ': ' + s.month + '\n\n**Period:** ' + s.period + ' · **Month status:** ' + s.status + ' · **Figures as of:** ' + d(s.asOf) + ' · **Currency:** JD · **Commission:** 10% of each completed booking · **Payouts:** made outside mypet, then marked as Paid by the admin';
  }
  function reconciliation(s) {
    var e = s.entitlements, total = F.r3(e.paid.amount + e.outstanding.amount + e.accruing.amount), ok = Math.abs(total - s.bookings.providerEntitlements) < 0.01;
    return table(['Check', 'Amount'], [
      ['Invoice total of completed bookings', jd(s.bookings.invoiceTotal)],
      ['minus mypet commission (10%)', '- ' + jd(s.bookings.commission)],
      ['**= Provider entitlements**', '**' + jd(s.bookings.providerEntitlements) + '**'],
      ['Paid', jd(e.paid.amount)], ['Outstanding', jd(e.outstanding.amount)], ['Accruing', jd(e.accruing.amount)],
      ['**Paid + outstanding + accruing**', '**' + jd(total) + '** ' + (ok ? '✓ balanced' : '✗ difference ' + jd(F.r3(total - s.bookings.providerEntitlements)))]
    ]);
  }
  function providerTable(s) {
    var rows = s.providers.slice().sort(function (a, b) { return (a.status === 'Due' ? 0 : 1) - (b.status === 'Due' ? 0 : 1) || b.entitlement - a.entitlement; })
      .map(function (x) { return [x.name, x.type, x.completedBookings, jd(x.invoiceTotal), jd(x.commission), '**' + jd(x.entitlement) + '**', payCell(x)]; });
    rows.push(['**Total**', '', '**' + n(s.bookings.completed) + '**', '**' + jd(s.bookings.invoiceTotal) + '**', '**' + jd(s.bookings.commission) + '**', '**' + jd(s.bookings.providerEntitlements) + '**', '']);
    return table(['Provider', 'Service', 'Bookings', 'Invoiced', 'Commission', 'Entitlement', 'Payment'], rows);
  }
  function serviceTable(s) {
    var svc = s.bookings.byService;
    return table(['Service', 'Providers', 'Bookings', 'Invoiced', 'Commission', 'Entitlement', 'Share', 'Outstanding'],
      Object.keys(svc).map(function (k) { var v = svc[k]; return [k, v.providers, n(v.bookings), jd(v.invoiceTotal), jd(v.commission), jd(v.entitlement), share(v.invoiceTotal, s.bookings.invoiceTotal), jd(v.outstanding)]; }));
  }
  function ledgerTable(p) {
    var t = { earned: 0, paid: 0, outstanding: 0, accruing: 0 };
    var rows = p.ledger.slice().sort(function (a, b) { return b.outstanding - a.outstanding || b.earned - a.earned; }).map(function (x) {
      t.earned += x.earned; t.paid += x.paid; t.outstanding += x.outstanding; t.accruing += x.accruing;
      return [x.name, jd(x.earned), jd(x.paid), x.outstanding ? '**' + jd(x.outstanding) + '**' : jd(0), x.accruing ? jd(x.accruing) : '-', x.averageDaysToPay === null ? '-' : x.averageDaysToPay + ' days', x.slowestPayDays === null ? '-' : x.slowestPayDays + ' days'];
    });
    rows.push(['**Total**', '**' + jd(F.r3(t.earned)) + '**', '**' + jd(F.r3(t.paid)) + '**', '**' + jd(F.r3(t.outstanding)) + '**', jd(F.r3(t.accruing)), '', '']);
    return table(['Provider', 'Earned', 'Paid', 'Outstanding', 'Accruing', 'Avg. days to pay', 'Slowest'], rows);
  }
  function ageing(p) {
    var buckets = [['0 to 15 days', 0, 15], ['16 to 30 days', 16, 30], ['31 to 60 days', 31, 60], ['Over 60 days', 61, 1e6]].map(function (bk) { return { label: bk[0], from: bk[1], to: bk[2], providers: 0, amount: 0 }; });
    F.order.slice(F.order.indexOf(p.data.key)).forEach(function (k) {
      F.lines(k).forEach(function (l) {
        if (l.status !== 'Due') return;
        buckets.forEach(function (bk) { if (l.daysOutstanding >= bk.from && l.daysOutstanding <= bk.to) { bk.providers++; bk.amount = F.r3(bk.amount + l.net); } });
      });
    });
    return table(['Outstanding for', 'Payouts', 'Amount'], buckets.map(function (bk) { return [bk.label, bk.providers, jd(bk.amount)]; }));
  }
  function moversTable(p) {
    var b = p.previous;
    if (!b) return '';
    var rows = p.data.providers.map(function (x) { var y = b.providers.filter(function (z) { return z.name === x.name; })[0] || { entitlement: 0 }; return { name: x.name, before: y.entitlement, now: x.entitlement, diff: F.r3(x.entitlement - y.entitlement) }; })
      .sort(function (a, c) { return Math.abs(c.diff) - Math.abs(a.diff); }).slice(0, 6);
    return table(['Provider', b.month, p.data.month, 'Change'], rows.map(function (r) { return [r.name, jd(r.before), jd(r.now), (r.diff >= 0 ? '+' : '') + jd(r.diff) + ' (' + pct(r.now, r.before) + ')']; }));
  }
  function mypetTable(p) {
    var s = p.data, b = p.previous, me = s.mypetEntitlement, pe = b && b.mypetEntitlement;
    var row = function (label, now, before) { return [label, jd(now)].concat(b ? [jd(before), pct(now, before)] : []); };
    return table(['', s.month].concat(b ? [b.month, 'Change'] : []), [
      row('Booking commission (10%)', me.bookingCommission, pe && pe.bookingCommission),
      row('Shop gross margin (sales ' + jd(s.shop.sales) + ' - cost ' + jd(s.shop.costOfGoods) + ')', me.shopGrossMargin, pe && pe.shopGrossMargin),
      row('Shipping charged', me.shippingCharged, pe && pe.shippingCharged),
      row('minus card processing fees', -me.minusCardFees, pe && -pe.minusCardFees),
      row('**mypet net entitlement**', me.net, pe && pe.net)
    ]);
  }
  function refundsTable(s) {
    var r = s.refunds;
    return table(['Cancelled by', 'Bookings', 'Refunded to customers'], [
      ['Customers', r.cancelledByCustomer.bookings, jd(r.cancelledByCustomer.amount)], ['Providers', r.cancelledByProvider.bookings, jd(r.cancelledByProvider.amount)],
      ['mypet (for the provider)', r.cancelledByMypet.bookings, jd(r.cancelledByMypet.amount)], ['**Total**', '**' + r.bookings + '**', '**' + jd(r.amount) + '**']]);
  }
  function tail(p) {
    var L = [];
    if (p.data.notes.length) L.push('## Notes from the month\n\n' + p.data.notes.map(function (x) { return '- ' + x; }).join('\n'));
    if (p.notes) L.push('## Your request\n\nYou asked: "' + p.notes.replace(/\n/g, ' ') + '". The offline template cannot answer free-text requests: start the AI server for a report that takes them into account.');
    L.push('---\n\n*Written from mypet\'s figures for ' + p.data.month + ' (as of ' + d(p.data.asOf) + '). Check the amounts against the bank statement before filing.*');
    return L;
  }

  function offlineReport(p) {
    var s = p.data, b = p.previous, e = s.entitlements, L = [], f = findings(p);
    var firstKey = F.order[F.order.length - 1], ytd = F.months[firstKey].label.split(' ')[0] + ' to ' + s.month;
    if (p.type === 'entitlements') {
      L.push(header(p, TYPES.entitlements));
      L.push('## 1. Summary\n\n' + [
        'Providers are entitled to **' + jd(s.bookings.providerEntitlements) + '**: 90% of ' + jd(s.bookings.invoiceTotal) + ' invoiced for ' + n(s.bookings.completed) + ' completed bookings' + (b ? ' (' + pct(s.bookings.providerEntitlements, b.bookings.providerEntitlements) + ' on ' + b.month + ')' : '') + '. mypet\'s commission is **' + jd(s.bookings.commission) + '**.',
        '**Paid:** ' + e.paid.providers + ' providers · ' + jd(e.paid.amount) + (e.paid.averageDaysToPay !== null ? ', on average ' + e.paid.averageDaysToPay + ' days after the month ended' : '') + '.',
        '**Outstanding:** ' + e.outstanding.providers + ' providers · **' + jd(e.outstanding.amount) + '**' + (e.outstanding.providers ? ' (' + share(e.outstanding.amount, s.bookings.providerEntitlements) + ' of the month\'s entitlements, ' + e.outstanding.daysSinceMonthEnd + ' days since the month ended)' : '') + '.',
        e.accruing.providers ? '**Accruing:** ' + jd(e.accruing.amount) + ' for the days so far; payable when the month ends.' : '',
        'Customers were refunded **' + jd(s.refunds.amount) + '** for ' + s.refunds.bookings + ' cancelled bookings: this money is not owed to providers.',
        'mypet\'s own net entitlement for the month is **' + jd(s.mypetEntitlement.net) + '** (commission, shop margin and shipping, minus card fees).'
      ].filter(Boolean).map(function (x) { return '- ' + x; }).join('\n'));
      L.push('## 2. Reconciliation\n\n' + reconciliation(s));
      L.push('## 3. Entitlements by provider\n\n' + providerTable(s));
      L.push('## 4. By service\n\n' + serviceTable(s));
      L.push('## 5. Outstanding dues and their age\n\n' + ageing(p) + '\n\nAll months up to ' + s.month + ' are counted. A payout becomes due when its month ends.');
      L.push('## 6. Ledger, ' + ytd + '\n\n' + ledgerTable(p));
      if (b) L.push('## 7. Biggest changes from ' + b.month + '\n\n' + moversTable(p));
      L.push('## ' + (b ? 8 : 7) + '. mypet\'s entitlement\n\n' + mypetTable(p));
      L.push('## ' + (b ? 9 : 8) + '. Customer refunds\n\n' + refundsTable(s));
      L.push('## ' + (b ? 10 : 9) + '. Points to check and actions\n\n' + (f.length ? f.map(function (x, i) { return (i + 1) + '. ' + x; }).join('\n') : 'Nothing to act on this month.'));
    } else if (p.type === 'outstanding') {
      var due = [];
      F.order.slice(F.order.indexOf(s.key)).reverse().forEach(function (k) { F.lines(k).forEach(function (l) { if (l.status === 'Due') due.push({ month: F.months[k].label, l: l }); }); });
      due.sort(function (a, c) { return c.l.daysOutstanding - a.l.daysOutstanding || c.l.net - a.l.net; });
      var total = F.r3(due.reduce(function (a, x) { return a + x.l.net; }, 0));
      L.push(header(p, TYPES.outstanding));
      L.push('## Summary\n\n- **' + jd(total) + '** is owed to **' + due.length + '** provider payouts' + (due.length ? ', the oldest outstanding for ' + due[0].l.daysOutstanding + ' days' : '') + '.\n- ' + (e.accruing.providers ? jd(e.accruing.amount) + ' more is accruing in ' + s.month + '.' : 'Nothing is accruing: the month is closed.') + '\n- Payments are made outside mypet; mark each one as Paid on Commissions right after paying.');
      L.push('## Settlement plan (oldest first, then largest)\n\n' + (due.length ? table(['#', 'Provider', 'Service', 'Month', 'Bookings', 'Amount to pay', 'Outstanding for'], due.map(function (x, i) { return [i + 1, x.l.name, x.l.type, x.month, x.l.bookings, '**' + jd(x.l.net) + '**', x.l.daysOutstanding + ' days']; }).concat([['', '**Total to pay**', '', '', '', '**' + jd(total) + '**', '']])) : 'Nothing is outstanding.'));
      L.push('## Age of the outstanding dues\n\n' + ageing(p));
      L.push('## How quickly providers have been paid\n\n' + ledgerTable(p));
      L.push('## Points to check\n\n' + (f.length ? f.map(function (x) { return '- ' + x; }).join('\n') : '- Nothing unusual.'));
    } else if (p.type === 'provider') {
      var h = p.providerHistory, cur = s.providers.filter(function (x) { return x.name === p.provider; })[0], lt = p.ledger.filter(function (x) { return x.name === p.provider; })[0];
      var svcName = { Clinic: 'Clinics', 'Day care': 'Day care', Trainer: 'Training', Walker: 'Walking' }[cur.type], svc = s.bookings.byService[svcName];
      L.push('# ' + TYPES.provider + ': ' + p.provider + '\n\n**Service:** ' + cur.type + ' · **Up to:** ' + s.month + ' · **Figures as of:** ' + d(s.asOf) + ' · **Currency:** JD · **Commission:** 10%');
      L.push('## Summary\n\n' + [
        'In ' + s.month + ', ' + p.provider + ' completed **' + cur.completedBookings + ' bookings** invoiced at ' + jd(cur.invoiceTotal) + ': mypet keeps ' + jd(cur.commission) + ' and the provider is entitled to **' + jd(cur.entitlement) + '** (' + payCell(cur) + ').',
        'That is ' + share(cur.invoiceTotal, svc.invoiceTotal) + ' of all ' + svcName.toLowerCase() + ' invoices this month' + (p.previous ? ', and ' + pct(cur.entitlement, (p.previous.providers.filter(function (x) { return x.name === p.provider; })[0] || {}).entitlement) + ' on ' + p.previous.month : '') + '.',
        'Since ' + h[0].month + ': earned **' + jd(lt.earned) + '**, paid **' + jd(lt.paid) + '**, outstanding **' + jd(lt.outstanding) + '**' + (lt.accruing ? ', accruing ' + jd(lt.accruing) : '') + '.',
        lt.averageDaysToPay !== null ? 'Paid on average ' + lt.averageDaysToPay + ' days after each month ended (slowest ' + lt.slowestPayDays + ' days).' : ''
      ].filter(Boolean).map(function (x) { return '- ' + x; }).join('\n'));
      L.push('## Month by month\n\n' + table(['Month', 'Bookings', 'Invoiced', 'Commission', 'Entitlement', 'Refunded', 'Payment'], h.map(function (m) {
        return [m.month, m.completedBookings, jd(m.invoiceTotal), jd(m.commission), '**' + jd(m.entitlement) + '**', m.refundedBookings + ' · ' + jd(m.refundedAmount), payCell(m)];
      }).concat([['**Total**', '**' + h.reduce(function (a, m) { return a + m.completedBookings; }, 0) + '**', '**' + jd(F.r3(h.reduce(function (a, m) { return a + m.invoiceTotal; }, 0))) + '**', '**' + jd(lt.commission) + '**', '**' + jd(lt.earned) + '**', '', '']])));
      var pf = [];
      if (cur.status === 'Due') pf.push('Pay **' + jd(cur.entitlement) + '** for ' + s.month + ' outside mypet, then click Mark paid on Commissions.');
      if (lt.unpaidMonths.length > 1) pf.push('Unpaid months: ' + lt.unpaidMonths.join(', ') + '.');
      if (refundRate(cur) >= 5) pf.push(cur.refundedBookings + ' bookings were cancelled and refunded (' + refundRate(cur).toFixed(1) + '%): ask the provider why.');
      if (lt.slowestPayDays > 15) pf.push('One payout was made ' + lt.slowestPayDays + ' days after the month ended.');
      L.push('## Points to check\n\n' + (pf.length ? pf.map(function (x) { return '- ' + x; }).join('\n') : '- Nothing to act on: all entitlements are paid and in order.'));
    } else if (p.type === 'mypet') {
      L.push(header(p, TYPES.mypet));
      L.push('## mypet\'s entitlement\n\n' + mypetTable(p));
      L.push('## Commission by service\n\n' + table(['Service', 'Invoiced', 'Commission', 'Share of commission'], Object.keys(s.bookings.byService).map(function (k) { var v = s.bookings.byService[k]; return [k, jd(v.invoiceTotal), jd(v.commission), share(v.commission, s.bookings.commission)]; })));
      L.push('## Shop\n\n- ' + s.shop.orders + ' orders, sales **' + jd(s.shop.sales) + '** after ' + jd(s.shop.promoDiscounts) + ' of promo discounts; cost of goods ' + jd(s.shop.costOfGoods) + ', gross margin **' + jd(s.shop.grossMargin) + '** (' + share(s.shop.grossMargin, s.shop.sales) + ').\n- ' + s.shop.cashOnDeliveryShare + ' paid cash on delivery; ' + s.shop.cancelledOrders + ' orders cancelled.');
      L.push('## What mypet holds for others\n\n- Owed to providers for ' + s.month + ': ' + jd(s.bookings.providerEntitlements) + ' (' + jd(e.outstanding.amount) + ' still outstanding).\n- Refunded to customers: ' + jd(s.refunds.amount) + '. Neither is mypet revenue.');
      L.push('## Points to check\n\n' + (f.length ? f.map(function (x) { return '- ' + x; }).join('\n') : '- Nothing unusual.'));
    } else {
      L.push(header(p, TYPES.summary));
      L.push('## Key figures\n\n' + table(['', s.month].concat(b ? [b.month, 'Change'] : []), [
        ['Completed bookings', n(s.bookings.completed)].concat(b ? [n(b.bookings.completed), pct(s.bookings.completed, b.bookings.completed)] : []),
        ['Booking invoice total', jd(s.bookings.invoiceTotal)].concat(b ? [jd(b.bookings.invoiceTotal), pct(s.bookings.invoiceTotal, b.bookings.invoiceTotal)] : []),
        ['Provider entitlements', jd(s.bookings.providerEntitlements)].concat(b ? [jd(b.bookings.providerEntitlements), pct(s.bookings.providerEntitlements, b.bookings.providerEntitlements)] : []),
        ['Outstanding to providers', jd(e.outstanding.amount)].concat(b ? [jd(b.entitlements.outstanding.amount), '-'] : []),
        ['Refunded to customers', jd(s.refunds.amount)].concat(b ? [jd(b.refunds.amount), pct(s.refunds.amount, b.refunds.amount)] : []),
        ['Shop sales', jd(s.shop.sales)].concat(b ? [jd(b.shop.sales), pct(s.shop.sales, b.shop.sales)] : []),
        ['**mypet net entitlement**', '**' + jd(s.mypetEntitlement.net) + '**'].concat(b ? [jd(b.mypetEntitlement.net), pct(s.mypetEntitlement.net, b.mypetEntitlement.net)] : [])
      ]));
      L.push('## By service\n\n' + serviceTable(s));
      L.push('## Points to check\n\n' + (f.length ? f.map(function (x) { return '- ' + x; }).join('\n') : '- Nothing unusual.'));
    }
    return L.concat(tail(p)).join('\n\n');
  }

  /* ---------- The figures the AI receives ---------- */
  function payload() {
    var key = monthSel.value, prev = compare.checked ? F.previousOf(key) : null, type = typeSel.value;
    var data = F.summary(key);
    return {
      type: type, typeLabel: TYPES[type], month: F.months[key].label, provider: type === 'provider' ? provSel.value : null,
      data: data, previous: prev ? F.summary(prev) : null, ledger: F.ledger(key),
      providerHistory: type === 'provider' ? F.providerHistory(provSel.value, key) : null,
      notes: notes.value.trim().slice(0, 500)
    };
  }
  function drawFigures() {
    var s = F.summary(monthSel.value), e = s.entitlements;
    $('[data-provider-field]').classList.toggle('d-none', typeSel.value !== 'provider');
    $('[data-fig-cards]').innerHTML = [
      ['t-green', 'bi-people', jd(s.bookings.providerEntitlements), 'Owed to providers', '90% of ' + jd(s.bookings.invoiceTotal) + ' invoiced'],
      ['t-blue', 'bi-check2-all', jd(e.paid.amount), 'Paid (outside mypet)', e.paid.providers + ' providers'],
      ['t-red', 'bi-hourglass-split', jd(e.outstanding.amount + e.accruing.amount), e.accruing.providers ? 'Accruing (month running)' : 'Outstanding', (e.outstanding.providers || e.accruing.providers) + ' providers'],
      ['t-purple', 'bi-percent', jd(s.bookings.commission), 'mypet commission (10%)', 'Net with shop: ' + jd(s.mypetEntitlement.net)]
    ].map(function (c) {
      return '<div class="col-sm-6"><div class="stat-card"><div class="d-flex justify-content-between align-items-start mb-3"><span class="tile ' + c[0] + '"><i class="bi ' + c[1] + '"></i></span></div><div class="stat-num">' + c[2] + '</div><div class="small text-muted">' + c[3] + '</div><div class="text-xs text-muted mt-1">' + c[4] + '</div></div></div>';
    }).join('');
    var svc = s.bookings.byService, names = Object.keys(svc), max = Math.max.apply(null, names.map(function (k) { return svc[k].entitlement; }));
    $('[data-fig-bars]').innerHTML = names.map(function (k) {
      return '<div class="bar-row" tabindex="0" data-tip="' + svc[k].providers + ' providers · ' + jd(svc[k].outstanding) + ' outstanding"><div class="d-flex justify-content-between"><span>' + k + '</span><span>' + jd(svc[k].entitlement) + '</span></div><div class="bar"><span style="width:' + Math.round(svc[k].entitlement / max * 100) + '%"></span></div></div>';
    }).join('');
    $('[data-fig-json]').textContent = JSON.stringify(payload(), null, 2);
    $('[data-fig-period]').textContent = s.month + (s.status === 'closed' ? ' · figures as of ' + d(s.asOf) : ' · so far (' + s.period + ')');
  }

  /* ---------- Generating and showing ---------- */
  function show(r) {
    shown = r;
    out.innerHTML = '<div class="ai-report">' + MP.ai.md(r.markdown) + '</div>';
    meta.innerHTML = '<span class="ai-mode-badge ' + (r.by === 'ai' ? 'is-online' : 'is-offline') + '">' + (r.by === 'ai' ? 'Written by Claude' + (r.model ? ' (' + MP.ai.esc(r.model) + ')' : '') : 'Offline template') + '</span><span class="small text-muted ms-2">' + MP.ai.esc(r.title) + ' · ' + r.at.toLocaleTimeString('en-US', { hour: 'numeric', minute: '2-digit' }) + '</span>';
    tools.classList.remove('d-none');
    $$('button', hist).forEach(function (x) { x.classList.toggle('active', x._report === r); });
  }
  function addToHistory(r) {
    var b = document.createElement('button');
    b.type = 'button';
    b._report = r;
    b.innerHTML = '<div class="fw-semibold text-dark">' + MP.ai.esc(r.title) + '</div><div class="text-xs text-muted">' + (r.by === 'ai' ? 'Claude' : 'Offline') + ' · ' + r.at.toLocaleTimeString('en-US', { hour: 'numeric', minute: '2-digit' }) + '</div>';
    b.addEventListener('click', function () { show(r); });
    hist.insertBefore(b, hist.firstChild);
    $('[data-hist-empty]').classList.add('d-none');
  }
  var busy = false;
  form.addEventListener('submit', function (e) {
    e.preventDefault();
    if (busy) return;
    busy = true;
    var p = payload(), btn = $('[type=submit]', form);
    btn.disabled = true;
    out.innerHTML = '<div class="ai-writing"><div class="spinner-border spinner-border-sm" role="status"></div><span>' + (mode === 'online' ? 'Claude is checking every entitlement and writing the report. An in-depth report can take a minute…' : 'Writing the report…') + '</span></div>';
    var title = (p.type === 'provider' ? p.provider + ' · ' : '') + p.typeLabel + ' · ' + p.month;
    var job = mode === 'online'
      ? MP.ai.report(p).then(function (md) { return { markdown: md, by: 'ai', model: model }; }).catch(function (err) {
          toast('The AI server could not write the report (' + err.message + '). Here is the offline version.', 'danger');
          return { markdown: offlineReport(p), by: 'offline' };
        })
      : new Promise(function (res) { setTimeout(function () { res({ markdown: offlineReport(p), by: 'offline' }); }, 600); });
    job.then(function (r) {
      r.title = title; r.at = new Date(); r.month = monthSel.value; r.type = p.type;
      addToHistory(r);
      show(r);
    }).then(function () { busy = false; btn.disabled = false; });
  });

  $('[data-copy]').addEventListener('click', function () {
    if (!shown) return;
    (navigator.clipboard ? navigator.clipboard.writeText(shown.markdown) : Promise.reject()).then(function () { toast('Report copied', 'success'); }, function () { toast('Copy is not available here: use Download instead.'); });
  });
  $('[data-download]').addEventListener('click', function () {
    if (!shown) return;
    var a = document.createElement('a');
    a.href = URL.createObjectURL(new Blob([shown.markdown], { type: 'text/markdown;charset=utf-8' }));
    a.download = 'mypet-' + shown.type + '-report-' + shown.month + '.md';
    document.body.appendChild(a); a.click(); a.remove();
    setTimeout(function () { URL.revokeObjectURL(a.href); }, 1000);
  });
  $('[data-print]').addEventListener('click', function () { window.print(); });

  [monthSel, typeSel, provSel, compare].forEach(function (el) { el.addEventListener('change', drawFigures); });
  notes.addEventListener('input', function () { $('[data-fig-json]').textContent = JSON.stringify(payload(), null, 2); });
  drawFigures();
  MP.ai.status().then(function (s) {
    mode = s && s.ai ? 'online' : 'offline';
    model = (s && s.model) || '';
    var badge = $('[data-ai-status]');
    badge.className = 'ai-mode-badge ' + (mode === 'online' ? 'is-online' : 'is-offline');
    badge.textContent = mode === 'online' ? 'AI online' + (model ? ' · ' + model : '') : 'AI offline: reports use the built-in templates';
  });
})();
