/* mypet AI client, shared by the customer assistant (assistant.js) and the admin AI reports (admin/reports.js).
   Loaded after base.js.

   The Claude API is never called from the browser: the API key would be visible to everyone who opens the page.
   ai-server/ (ASP.NET Core, see README.txt) serves this site, keeps the key on the server and exposes:
     GET  /api/status   -> { ai: true|false, model }
     POST /api/chat     -> { reply }    the customer assistant
     POST /api/report   -> { report }   the admin's monthly financial report (Markdown)
   When the pages are opened without the server (double-clicking the .html files) or the server has no API key,
   MP.ai.status() resolves to false and every AI feature uses its offline answers instead, so the demo always works.
   Nothing is stored in the browser: a conversation lives only while the page is open. */
(function () {
  'use strict';
  var served = /^https?:$/.test(location.protocol);
  var checked = null; // the one status request of this page

  function status() {
    if (!served || !window.fetch) return Promise.resolve({ ai: false });
    if (!checked) {
      checked = fetch('/api/status', { headers: { Accept: 'application/json' } })
        .then(function (r) { return r.ok ? r.json() : { ai: false }; })
        .catch(function () { return { ai: false }; });
    }
    return checked;
  }

  function post(path, body) {
    return fetch(path, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
      body: JSON.stringify(body)
    }).then(function (r) {
      return r.json().catch(function () { return {}; }).then(function (data) {
        if (!r.ok) throw new Error(data.error || ('The AI server answered ' + r.status));
        return data;
      });
    });
  }

  /* ---------- Markdown, the small part AI answers use ----------
     Everything is escaped first, so an answer can never add its own HTML. Links are kept only when they point
     to a page of this site (e.g. [Book a walk](walking.html)); any other link becomes plain text. */
  var SAFE_LINK = /^[a-z0-9-]+\.html(\?[^\s"<>#]*)?(#[a-z0-9-]*)?$/i;
  function esc(s) {
    return String(s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; });
  }
  function inline(s) {
    return esc(s)
      .replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>')
      .replace(/(^|[^*])\*([^*\s][^*]*)\*(?!\*)/g, '$1<em>$2</em>')
      .replace(/`([^`]+)`/g, '<code>$1</code>')
      .replace(/\[([^\]]+)\]\(([^)\s]+)\)/g, function (m, text, href) {
        var raw = href.replace(/&amp;/g, '&');
        return SAFE_LINK.test(raw) ? '<a href="' + esc(raw) + '">' + text + '</a>' : text;
      });
  }
  function md(text) {
    var lines = String(text || '').replace(/\r/g, '').split('\n'), out = [], i = 0;
    function cells(l) { return l.replace(/^\s*\|/, '').replace(/\|\s*$/, '').split('|').map(function (c) { return c.trim(); }); }
    while (i < lines.length) {
      var l = lines[i];
      if (!l.trim()) { i++; continue; }
      var h = /^(#{1,4})\s+(.*)$/.exec(l);
      if (h) { var lv = Math.min(h[1].length + 2, 6); out.push('<h' + lv + ' class="md-h">' + inline(h[2]) + '</h' + lv + '>'); i++; continue; }
      if (/^\s*(-{3,}|\*{3,})\s*$/.test(l)) { out.push('<hr>'); i++; continue; }
      if (/^\s*\|/.test(l)) {
        var rows = [];
        while (i < lines.length && /^\s*\|/.test(lines[i])) { rows.push(lines[i]); i++; }
        var head = cells(rows[0]), body = rows.slice(1).filter(function (r) { return !/^\s*\|?\s*:?-{2,}/.test(r); });
        out.push('<div class="md-table"><table class="table table-sm"><thead><tr>' + head.map(function (c) { return '<th>' + inline(c) + '</th>'; }).join('') +
          '</tr></thead><tbody>' + body.map(function (r) { return '<tr>' + cells(r).map(function (c) { return '<td>' + inline(c) + '</td>'; }).join('') + '</tr>'; }).join('') + '</tbody></table></div>');
        continue;
      }
      if (/^\s*([-*•]|\d+[.)])\s+/.test(l)) {
        var ordered = /^\s*\d+[.)]/.test(l), items = [];
        while (i < lines.length && /^\s*([-*•]|\d+[.)])\s+/.test(lines[i])) { items.push(lines[i].replace(/^\s*([-*•]|\d+[.)])\s+/, '')); i++; }
        var tag = ordered ? 'ol' : 'ul';
        out.push('<' + tag + '>' + items.map(function (it) { return '<li>' + inline(it) + '</li>'; }).join('') + '</' + tag + '>');
        continue;
      }
      var para = [];
      while (i < lines.length && lines[i].trim() && !/^(#{1,4})\s|^\s*\||^\s*([-*•]|\d+[.)])\s+/.test(lines[i])) { para.push(inline(lines[i])); i++; }
      out.push('<p>' + para.join('<br>') + '</p>');
    }
    return out.join('');
  }

  window.MP = window.MP || {};
  MP.ai = {
    served: served,
    status: status,
    // messages: [{ role: 'user'|'assistant', content: '...' }], the last one from the user
    chat: function (messages, context) { return post('/api/chat', { messages: messages, context: context || {} }).then(function (d) { return d.reply; }); },
    // payload: { type, month, data, previous }
    report: function (payload) { return post('/api/report', payload).then(function (d) { return d.report; }); },
    md: md,
    esc: esc
  };
})();
