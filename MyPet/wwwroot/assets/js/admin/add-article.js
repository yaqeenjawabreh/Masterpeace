/* Behaviour for admin/add-article.html only */
/* Editing: start from the article's status (the blog list sends ?status=Published or Draft). */
(function () {
  'use strict';
  var status = MP.params.get('status');
  MP.$$('input[name=status]').forEach(function (r) {
    if (status && r.value === status) { r.checked = true; r.dispatchEvent(new Event('change', { bubbles: true })); }
  });
})();
