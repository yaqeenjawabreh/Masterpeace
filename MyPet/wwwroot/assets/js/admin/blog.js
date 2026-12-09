/* Behaviour for admin/blog.html only */
/* Publish a draft from the list: admin.js turns its pill to Published, and here it gets today's date,
   the Published / Draft counts change and the button goes. */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$;
  function count(status, by) { var n = $('[data-stat="' + status + '"]'); if (n) n.textContent = parseInt(n.textContent, 10) + by; }
  $$('[data-set-status="Published"]').forEach(function (b) {
    b.addEventListener('click', function () {
      var row = b.closest('tr'), date = $('[data-pub-date]', row), edit = $('a.act-btn', row);
      if (date) date.textContent = new Date().toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
      if (edit) edit.href = edit.href.replace('status=Draft', 'status=Published');
      count('Published', 1);
      count('Draft', -1);
      b.remove();
    });
  });
})();
