/* Darana - small page behaviours that da-ui.js does not cover (load with `defer`, after da-ui.js).
   Opt-in through data attributes; no styling of its own. */
(function () {
  'use strict';
  var $ = function (s, r) { return (r || document).querySelector(s); };
  var $$ = function (s, r) { return Array.prototype.slice.call((r || document).querySelectorAll(s)); };

  /* weekday hint "الثلاثاء · …" (UC1-05): show the dot only when a date is chosen */
  $$('[data-da-date]').forEach(function (w) {
    var input = $('input[type=hidden]', w), f = w.closest('.fld'), dot = f && $('[data-da-date-dot]', f);
    if (!input || !dot) return;
    var sync = function () { dot.hidden = !input.value; };
    input.addEventListener('da:change', sync); sync();
  });

  /* preview card (UC1-02…09): [data-da-swap="key"] holds a placeholder child (.pht) and a filled child ([data-filled]);
     the source is the input with data-da-preview="key" (text / hidden date) or radios with data-preview-key="key". */
  function swap(key, filled) {
    $$('[data-da-swap="' + key + '"]').forEach(function (box) {
      var e = $(':scope > .pht', box), f = $(':scope > [data-filled]', box);
      if (e) e.hidden = filled; if (f) f.hidden = !filled;
    });
  }
  $$('[data-da-preview]').forEach(function (i) {
    var k = i.dataset.daPreview, sync = function () { swap(k, !!i.value); };
    ['input', 'change', 'da:change'].forEach(function (ev) { i.addEventListener(ev, sync); }); sync();
  });
  $$('input[type=radio][data-preview-key]').forEach(function (r) {
    var sync = function () {
      if (!r.checked) return;
      var k = r.dataset.previewKey;
      $$('[data-da-show="' + k + '-1"]').forEach(function (n) { n.textContent = r.dataset.line1 || ''; });
      $$('[data-da-show="' + k + '-2"]').forEach(function (n) { n.textContent = r.dataset.line2 || ''; });
      swap(k, true);
    };
    r.addEventListener('change', sync); sync();
  });

  /* saving state of the wizard review (UC1-11): progress note instead of the info note, back button disabled */
  $$('form[data-da-saving]').forEach(function (f) {
    f.addEventListener('submit', function () {
      if (!f.checkValidity()) return;
      $$('[data-da-idle]', f).forEach(function (n) { n.hidden = true; });
      $$('[data-da-busy-note]', f).forEach(function (n) { n.hidden = false; });
      $$('[data-da-back]', f).forEach(function (b) { b.className = 'btn dis'; b.setAttribute('aria-disabled', 'true'); });
    });
  });

  /* payment method cards: card fields hidden for Apple Pay (subscription pay page) */
  $$('[data-da-card-fields]').forEach(function (box) {
    var radios = $$('input[name=paymentMethod]'), sync = function () {
      var c = radios.filter(function (r) { return r.checked; })[0];
      var apple = c && c.value === 'Apple Pay';
      box.hidden = apple;
      $$('input', box).forEach(function (i) { i.disabled = apple; });
      $$('[data-da-apple]').forEach(function (n) { n.hidden = !apple; });
    };
    radios.forEach(function (r) { r.addEventListener('change', sync); }); sync();
  });

  /* card number "4111 1111 1111 1111", expiry "MM / YY" */
  $$('[data-da-card]').forEach(function (i) {
    i.addEventListener('input', function () { i.value = i.value.replace(/\D/g, '').slice(0, 16).replace(/(\d{4})(?=\d)/g, '$1 '); });
  });
  $$('[data-da-expiry]').forEach(function (i) {
    i.addEventListener('input', function () { var d = i.value.replace(/\D/g, '').slice(0, 4); i.value = d.length > 2 ? d.slice(0, 2) + ' / ' + d.slice(2) : d; });
  });

  /* filters that apply on change (provider search, admin lists) */
  $$('[data-da-autosubmit]').forEach(function (el) {
    el.addEventListener('change', function () { var f = el.form || el.closest('form'); if (f) f.submit(); });
  });

  /* landing: the header search icon appears with the pinned header only (LP-04) */
  var pinned = $$('[data-da-scrolled-only]');
  if (pinned.length) {
    var onScroll = function () { var s = window.scrollY > 120; pinned.forEach(function (n) { n.hidden = !s; }); };
    window.addEventListener('scroll', onScroll, { passive: true }); onScroll();
  }

  /* printable invoice / report */
  $$('[data-da-print]').forEach(function (b) { b.addEventListener('click', function () { window.print(); }); });

  /* rows that open a detail ([data-href]) */
  $$('[data-href]').forEach(function (r) {
    r.addEventListener('click', function (e) { if (!e.target.closest('a, button, form')) location.href = r.dataset.href; });
  });
})();
