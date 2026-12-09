/* Behaviour for user/signin.html only */
/* First sign-in: an account the admin just created replaces its password before going on.
   base.js calls MP.firstSignIn(next) for those emails (see FIRST_SIGN_IN there). */
(function () {
  'use strict';
  var $ = MP.$, toast = MP.toast;
  var modal = $('#firstPwModal'), form = $('#firstPwForm');
  if (!modal || !form) return;
  var pw = form.elements.newpw, pw2 = form.elements.confirmpw, next = null;

  // set on every change, so fixing a field counts straight away
  function check() {
    pw.setCustomValidity(pw.value && pw.value === $('#password').value ? 'same as the admin password' : '');
    pw2.setCustomValidity(pw2.value !== pw.value ? 'mismatch' : '');
  }
  pw.addEventListener('input', check);
  pw2.addEventListener('input', check);

  MP.firstSignIn = function (to) {
    next = to;
    form.reset(); form.classList.remove('was-validated');
    bootstrap.Modal.getOrCreateInstance(modal).show();
  };
  modal.addEventListener('shown.bs.modal', function () { pw.focus(); });

  form.addEventListener('submit', function (ev) {
    ev.preventDefault();
    check();
    form.classList.add('was-validated');
    if (!form.checkValidity()) { $(':invalid', form).focus(); return; }
    toast('Password changed. Welcome to mypet!', 'success');
    setTimeout(function () { window.location.href = next; }, 700);
  });
})();
