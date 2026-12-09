/* Behaviour for user/my-pets.html only */
/* my pets: add a pet, edit a pet */
(function () {
  'use strict';
  var $ = MP.$, $$ = MP.$$, params = MP.params, toast = MP.toast;
  var petForm = $('#petForm'), petModal = $('#petModal');
  var photoInput = $('#pp'), photoZone = $('#petPhotoZone'), photoUrl = null;
  var editing = null; // the .pet-col being edited, or null when adding a pet

  // show a photo inside the upload zone; no src clears it
  function preview(src) {
    var old = photoZone.querySelector('.ph-img'); if (old) old.remove();
    if (!src) return;
    var img = document.createElement('img'); img.className = 'ph-img'; img.src = src; img.alt = 'Pet photo preview';
    photoZone.insertBefore(img, photoZone.firstChild);
  }

  // the photo a pet card shows now, if any
  function cardPhoto(col) {
    var img = col && col.querySelector('.pet-photo .ph-img');
    return img ? img.src : null;
  }

  // keep a newly chosen file as an object URL; no file drops it
  function setPhoto(file) {
    if (photoUrl) URL.revokeObjectURL(photoUrl);
    photoUrl = file ? URL.createObjectURL(file) : null;
  }

  if (photoInput) {
    photoInput.addEventListener('change', function () {
      var f = photoInput.files && photoInput.files[0];
      if (f && (!/^image\//.test(f.type) || f.size > 5 * 1024 * 1024)) {
        toast('Please choose an image up to 5 MB', 'danger');
        photoInput.value = ''; f = null;
      }
      setPhoto(f);
      preview(photoUrl || cardPhoto(editing));
    });
  }

  // one modal for both: an Edit button opens it filled in, the add tile opens it empty
  if (petModal) {
    petModal.addEventListener('show.bs.modal', function (ev) {
      var btn = ev.relatedTarget;
      editing = btn && btn.hasAttribute('data-edit-pet') ? btn.closest('.pet-col') : null;
      petForm.reset(); petForm.classList.remove('was-validated'); setPhoto(null);
      $('#petModalTitle').textContent = editing ? 'Edit pet' : 'Add a pet';
      $('#petSave').textContent = editing ? 'Save changes' : 'Save pet';
      preview(cardPhoto(editing));
      if (!editing) return;
      var meta = editing.querySelector('.text-muted').textContent, cut = meta.indexOf(' · ');
      petForm.elements.petname.value = editing.querySelector('.fw-semibold').textContent;
      petForm.elements.pettype.value = meta.slice(0, cut);
      petForm.elements.petage.value = meta.slice(cut + 3);
    });
  }

  if (petForm) {
    petForm.addEventListener('submit', function (ev) {
      ev.preventDefault();
      petForm.classList.add('was-validated');
      if (!petForm.checkValidity()) return;
      var name = petForm.elements.petname.value.trim(), type = petForm.elements.pettype.value, age = petForm.elements.petage.value.trim();
      var ico = { Cat: 'bi-emoji-smile', Dog: 'bi-emoji-sunglasses', Bird: 'bi-feather', Fish: 'bi-water', Other: 'bi-heart' }[type] || 'bi-heart';
      var col_ = editing;
      if (!col_) {
        var col = $$('#petGrid .pet-col').length % 2 ? 'c-clinic' : 'c-daycare';
        col_ = document.createElement('div'); col_.className = 'col-6 col-md-4 pet-col';
        // same markup as the pets already on the page
        col_.innerHTML = '<div class="mp-card"><div class="pet-photo ' + col + '" style="position:relative;overflow:hidden"><i></i></div><div class="p-3"><div class="fw-semibold"></div><div class="small text-muted"></div><div class="d-flex gap-2 mt-2"><button type="button" class="btn btn-sm btn-outline-secondary flex-fill" data-edit-pet data-bs-toggle="modal" data-bs-target="#petModal">Edit</button><a class="btn btn-sm btn-primary flex-fill" href="#">Book</a></div></div></div>';
        $('#petGrid').insertBefore(col_, $('#addPetTile'));
      }
      col_.querySelector('.pet-photo > i').className = 'bi ' + ico;
      col_.querySelector('.fw-semibold').textContent = name;
      col_.querySelector('.text-muted').textContent = type + ' · ' + age;
      col_.querySelector('a.btn').href = 'clinics.html?pet=' + encodeURIComponent(name);
      if (photoUrl) { // the card keeps this photo, so it must not be revoked when the modal opens again
        var img = col_.querySelector('.pet-photo .ph-img');
        if (!img) { img = document.createElement('img'); img.className = 'ph-img'; img.alt = ''; col_.querySelector('.pet-photo').appendChild(img); }
        img.src = photoUrl;
        photoUrl = null;
      }
      bootstrap.Modal.getInstance(petModal).hide();
      toast(name + (editing ? ' updated' : ' added to your pets'), 'success');
    });
  }
})();
