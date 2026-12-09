/* mypet finance figures for admin/reports.html (AI reports on financial entitlements).
   October 2026 is the month being settled on admin/commissions.html: its providers, amounts and statuses are the
   same as the rows there. Totals are never typed in: they are worked out from the provider rows with the same 10%
   commission as base.js (MP.invoice). The back-end will produce the same figures from the Bookings table
   (vw_ProviderEntitlements and vw_MonthlyFinance in database/01_create_mypet_database.sql).

   Entitlements: a provider is entitled to 90% of the invoices of the bookings they completed (mypet keeps 10%).
   Cancelled bookings are refunded to the customer and are not owed to anyone. mypet pays providers outside the site
   (bank transfer or cash) and the admin then marks the payout as Paid on admin/commissions.html. A finished month
   that is not paid yet is "Due" (outstanding); the month still running is "Accruing" (not payable yet). */
(function () {
  'use strict';
  var PROVIDERS = [
    ['Gold Veterinary Clinic for Pet Medicine', 'Clinic'],
    ['Hope Veterinary Clinic', 'Clinic'],
    ['Green Cross Vet', 'Clinic'],
    ['Amman Animal Hospital', 'Clinic'],
    ['Cozy Paws Day Care', 'Day care'],
    ['Happy Tails Boarding', 'Day care'],
    ['Khalid Mansour', 'Trainer'],
    ['Dana Barakat', 'Trainer'],
    ['Omar Khaled', 'Walker'],
    ['Yousef Nasser', 'Walker'],
    ['Rana Fares', 'Walker'],
    ['Lina Odeh', 'Walker']
  ];

  /* Per month and provider, in the order above:
     [completed bookings, invoice total in JD, refunded bookings, refunded JD, the date the admin marked it Paid or null] */
  var MONTHS = {
    '2026-08': { label: 'August 2026', open: false,
      rows: [[70, 1560, 1, 15, '2026-09-02'], [45, 990, 1, 15, '2026-09-02'], [40, 690, 2, 20, '2026-09-03'], [27, 575, 0, 0, '2026-09-03'], [120, 950, 2, 16, '2026-09-04'], [76, 760, 1, 10, '2026-09-04'],
             [26, 420, 1, 15, '2026-09-06'], [10, 130, 0, 0, '2026-09-06'], [50, 350, 2, 10, '2026-09-07'], [35, 225, 0, 0, '2026-09-07'], [30, 200, 1, 5, '2026-09-08'], [12, 80, 0, 0, '2026-09-09']],
      refundsBy: { customer: [8, 76], provider: [3, 30], mypet: [0, 0] },
      shop: { orders: 172, sales: 3506, discounts: 96, shipping: 210, costOfGoods: 2390, cashOnDelivery: 0.41, cancelledOrders: 4 },
      cardFees: 214, adoption: { requests: 31, adopted: 12 }, newCustomers: 96 },
    '2026-09': { label: 'September 2026', open: false,
      rows: [[79, 1755, 2, 30, '2026-10-01'], [49, 1080, 1, 15, '2026-10-01'], [44, 748, 2, 32, '2026-10-02'], [30, 640, 1, 20, '2026-10-02'], [142, 1130, 3, 24, '2026-10-04'], [81, 815, 1, 10, '2026-10-04'],
             [30, 490, 1, 15, '2026-10-05'], [15, 196, 0, 0, '2026-10-06'], [55, 385, 2, 10, '2026-10-06'], [39, 250, 1, 5, '2026-10-07'], [36, 240, 0, 0, '2026-10-08'], [18, 115, 0, 0, '2026-10-20']],
      refundsBy: { customer: [11, 113], provider: [3, 48], mypet: [0, 0] },
      shop: { orders: 188, sales: 3813, discounts: 118, shipping: 228, costOfGoods: 2560, cashOnDelivery: 0.39, cancelledOrders: 5 },
      cardFees: 236, adoption: { requests: 38, adopted: 15 }, newCustomers: 112,
      notes: ['Lina Odeh was paid on Oct 20, later than the other providers.'] },
    '2026-10': { label: 'October 2026', open: false,
      rows: [[84, 1860, 2, 30, null], [52, 1140, 1, 15, '2026-11-03'], [41, 702, 4, 61, null], [33, 690, 1, 20, '2026-11-05'], [155, 1240, 3, 24, null], [78, 780, 2, 20, '2026-11-02'],
             [28, 460, 1, 15, '2026-11-04'], [19, 252, 0, 0, null], [60, 420, 3, 15, null], [41, 265, 1, 5, '2026-11-04'], [38, 260, 2, 15, '2026-11-03'], [22, 140, 0, 0, null]],
      refundsBy: { customer: [13, 128], provider: [6, 82], mypet: [1, 10] },
      shop: { orders: 214, sales: 4321, discounts: 141, shipping: 246, costOfGoods: 2890, cashOnDelivery: 0.38, cancelledOrders: 6 },
      cardFees: 252, adoption: { requests: 44, adopted: 19 }, newCustomers: 131,
      notes: ['Green Cross Vet was closed on Oct 21 and cancelled its bookings that day (refunded).', 'mypet cancelled one Happy Tails Boarding booking on Oct 9 for the provider (refunded).'] },
    '2026-11': { label: 'November 2026', open: true, partial: 'Nov 1 to Nov 7',
      rows: [[18, 400, 0, 0, null], [12, 260, 0, 0, null], [9, 150, 1, 15, null], [7, 145, 0, 0, null], [36, 290, 1, 8, null], [15, 150, 0, 0, null],
             [6, 100, 0, 0, null], [5, 66, 0, 0, null], [14, 95, 1, 5, null], [10, 65, 0, 0, null], [8, 55, 0, 0, null], [6, 40, 0, 0, null]],
      refundsBy: { customer: [3, 28], provider: [0, 0], mypet: [0, 0] },
      shop: { orders: 49, sales: 1002, discounts: 31, shipping: 57, costOfGoods: 668, cashOnDelivery: 0.36, cancelledOrders: 1 },
      cardFees: 58, adoption: { requests: 11, adopted: 4 }, newCustomers: 29 }
  };
  var ORDER = ['2026-11', '2026-10', '2026-09', '2026-08']; // newest first

  function r3(n) { return Math.round(n * 1000) / 1000; }
  function fmtDate(iso) { return new Date(iso + 'T12:00:00').toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' }); }
  function iso(d) { var x = new Date(d); x.setMinutes(x.getMinutes() - x.getTimezoneOffset()); return x.toISOString().slice(0, 10); }
  function monthEnd(key) { var p = key.split('-'); return iso(new Date(+p[0], +p[1], 0)); }
  function days(from, to) { return Math.round((new Date(to + 'T12:00:00') - new Date(from + 'T12:00:00')) / 864e5); }
  var today = iso(new Date());
  function sum(list, k) { return r3(list.reduce(function (a, l) { return a + (l[k] || 0); }, 0)); }

  // each provider's entitlement for one month
  function lines(key) {
    var m = MONTHS[key], end = monthEnd(key);
    return PROVIDERS.map(function (p, i) {
      var r = m.rows[i], inv = MP.invoice(r[1]);
      var status = m.open ? 'Accruing' : r[4] ? 'Paid' : 'Due';
      return { name: p[0], type: p[1], bookings: r[0], gross: r[1], commission: inv.commission, net: inv.net, refunds: r[2], refunded: r[3],
        status: status, paidOn: r[4] || null,
        daysToPay: r[4] ? days(end, r[4]) : null,                                  // after the month closed
        daysOutstanding: status === 'Due' ? Math.max(0, days(end, today)) : null };
    });
  }

  var SVC = { Clinic: 'Clinics', 'Day care': 'Day care', Trainer: 'Training', Walker: 'Walking' };
  // everything the reports (and the AI) need about one month
  function summary(key) {
    var m = MONTHS[key];
    if (!m) return null;
    var ls = lines(key), byService = {};
    ls.forEach(function (l) {
      var s = byService[SVC[l.type]] = byService[SVC[l.type]] || { providers: 0, bookings: 0, invoiceTotal: 0, commission: 0, entitlement: 0, outstanding: 0 };
      s.providers++; s.bookings += l.bookings; s.invoiceTotal = r3(s.invoiceTotal + l.gross); s.commission = r3(s.commission + l.commission);
      s.entitlement = r3(s.entitlement + l.net); if (l.status === 'Due') s.outstanding = r3(s.outstanding + l.net);
    });
    var paid = ls.filter(function (l) { return l.status === 'Paid'; }), due = ls.filter(function (l) { return l.status === 'Due'; }), acc = ls.filter(function (l) { return l.status === 'Accruing'; });
    var shopMargin = r3(m.shop.sales - m.shop.costOfGoods), commission = sum(ls, 'commission');
    return {
      month: m.label, key: key, status: m.open ? 'open (still running)' : 'closed', period: m.partial || 'Whole month', monthEnd: monthEnd(key), asOf: today,
      currency: 'JD', commissionRate: '10%', paymentMethod: 'Paid to providers outside mypet (bank transfer or cash); the admin then marks the payout as Paid',
      bookings: { completed: sum(ls, 'bookings'), invoiceTotal: sum(ls, 'gross'), commission: commission, providerEntitlements: sum(ls, 'net'), byService: byService },
      entitlements: {
        providers: ls.length,
        paid: { providers: paid.length, amount: sum(paid, 'net'), averageDaysToPay: paid.length ? Math.round(paid.reduce(function (a, l) { return a + l.daysToPay; }, 0) / paid.length) : null },
        outstanding: { providers: due.length, amount: sum(due, 'net'), daysSinceMonthEnd: due.length ? due[0].daysOutstanding : 0 },
        accruing: { providers: acc.length, amount: sum(acc, 'net') }
      },
      providers: ls.map(function (l) {
        return { name: l.name, type: l.type, completedBookings: l.bookings, invoiceTotal: l.gross, commission: l.commission, entitlement: l.net,
          refundedBookings: l.refunds, refundedAmount: l.refunded, status: l.status, paidOn: l.paidOn, daysToPay: l.daysToPay, daysOutstanding: l.daysOutstanding };
      }),
      refunds: { bookings: sum(ls, 'refunds'), amount: sum(ls, 'refunded'),
        cancelledByCustomer: { bookings: m.refundsBy.customer[0], amount: m.refundsBy.customer[1] },
        cancelledByProvider: { bookings: m.refundsBy.provider[0], amount: m.refundsBy.provider[1] },
        cancelledByMypet: { bookings: m.refundsBy.mypet[0], amount: m.refundsBy.mypet[1] } },
      shop: { orders: m.shop.orders, sales: m.shop.sales, promoDiscounts: m.shop.discounts, shippingCharged: m.shop.shipping, costOfGoods: m.shop.costOfGoods,
        grossMargin: shopMargin, cashOnDeliveryShare: Math.round(m.shop.cashOnDelivery * 100) + '%', cancelledOrders: m.shop.cancelledOrders },
      cardProcessingFees: m.cardFees,
      mypetEntitlement: { bookingCommission: commission, shopGrossMargin: shopMargin, shippingCharged: m.shop.shipping, minusCardFees: m.cardFees,
        net: r3(commission + shopMargin + m.shop.shipping - m.cardFees) },
      adoption: { requests: m.adoption.requests, adopted: m.adoption.adopted, note: 'Adoption is free: no revenue and no commission' },
      newCustomers: m.newCustomers,
      notes: m.notes || []
    };
  }

  /* The running ledger of every provider from the first month up to this one:
     what they earned, what was paid, what is still outstanding (and since which month), how fast they were paid. */
  function ledger(key) {
    var keys = ORDER.slice(ORDER.indexOf(key)).reverse(); // oldest first, up to this month
    return PROVIDERS.map(function (p, i) {
      var t = { name: p[0], type: p[1], months: keys.length, earned: 0, commission: 0, paid: 0, outstanding: 0, accruing: 0, unpaidMonths: [], payDelays: [] };
      keys.forEach(function (k) {
        var l = lines(k)[i];
        t.earned = r3(t.earned + l.net); t.commission = r3(t.commission + l.commission);
        if (l.status === 'Paid') { t.paid = r3(t.paid + l.net); t.payDelays.push(l.daysToPay); }
        if (l.status === 'Due') { t.outstanding = r3(t.outstanding + l.net); t.unpaidMonths.push(MONTHS[k].label); }
        if (l.status === 'Accruing') t.accruing = r3(t.accruing + l.net);
      });
      t.averageDaysToPay = t.payDelays.length ? Math.round(t.payDelays.reduce(function (a, b) { return a + b; }, 0) / t.payDelays.length) : null;
      t.slowestPayDays = t.payDelays.length ? Math.max.apply(null, t.payDelays) : null;
      delete t.payDelays;
      return t;
    });
  }

  // one provider, month by month (the "provider statement" report)
  function providerHistory(name, key) {
    var i = PROVIDERS.map(function (p) { return p[0]; }).indexOf(name);
    if (i < 0) return null;
    return ORDER.slice(ORDER.indexOf(key)).reverse().map(function (k) {
      var l = lines(k)[i];
      return { month: MONTHS[k].label, completedBookings: l.bookings, invoiceTotal: l.gross, commission: l.commission, entitlement: l.net,
        refundedBookings: l.refunds, refundedAmount: l.refunded, status: l.status, paidOn: l.paidOn, daysToPay: l.daysToPay, daysOutstanding: l.daysOutstanding };
    });
  }

  function previousOf(key) { var i = ORDER.indexOf(key); return i > -1 && ORDER[i + 1] ? ORDER[i + 1] : null; }

  window.MP = window.MP || {};
  MP.finance = { months: MONTHS, order: ORDER, providers: PROVIDERS.map(function (p) { return p[0]; }), lines: lines, summary: summary, ledger: ledger,
    providerHistory: providerHistory, previousOf: previousOf, fmtDate: fmtDate, r3: r3, today: today };
})();
