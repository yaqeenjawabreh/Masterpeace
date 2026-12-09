/* Behaviour for admin/save-confirmation.html only */
/* Provider forms send a login email: show it. A new provider account starts as "Invited"
   until its first sign-in, when it chooses its own password. An article saved as a draft is not live yet. */
(function () {
  'use strict';
  var invite = MP.$('[data-invite]'), status = MP.params.get('status');
  var pill = MP.$('[data-status-pill]'), note = MP.$('[data-saved-note]');
  if (invite && MP.params.get('email')) invite.classList.remove('d-none');
  if (status === 'Invited') {
    pill.classList.replace('pill-green', 'pill-blue');
    note.textContent = 'The account is ready. Give them the login email and password: they choose a new password the first time they sign in.';
  }
  if (status === 'Draft') {
    pill.classList.replace('pill-green', 'pill-gray');
    note.textContent = 'Saved as a draft. Only admins can see it until you publish it from the blog list.';
  }
})();
