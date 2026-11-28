/* Darana - shared behaviour for every page (load with `defer`). Opt-in through data attributes.
   Texts below are the Arabic wording; English comes from window.daT. */
(function () {
  'use strict';
  var $ = function (s, r) { return (r || document).querySelector(s); };
  var $$ = function (s, r) { return Array.prototype.slice.call((r || document).querySelectorAll(s)); };
  var I = (function (o) {   // texts translated through window.daT (head.blade.php) when the site is in English
    var t = window.daT || function (x) { return x; };
    Object.keys(o).forEach(function (k) { o[k] = Array.isArray(o[k]) ? o[k].map(t) : t(o[k]); });
    return o;
  })({
    weak: 'ضعيفة', fair: 'متوسطة', good: 'جيدة', strong: 'قوية',
    days: ['أحد', 'إثنين', 'ثلاثاء', 'أربعاء', 'خميس', 'جمعة', 'سبت'],
    daysLong: ['الأحد', 'الإثنين', 'الثلاثاء', 'الأربعاء', 'الخميس', 'الجمعة', 'السبت'],
    months: ['يناير', 'فبراير', 'مارس', 'أبريل', 'مايو', 'يونيو', 'يوليو', 'أغسطس', 'سبتمبر', 'أكتوبر', 'نوفمبر', 'ديسمبر'],
    pastDisabled: 'الأيام السابقة لليوم غير متاحة', today: 'تاريخ اليوم:',
    searchIn: 'ابحث في الخدمات', mb: 'ميغابايت', uploaded: 'جاهز للرفع',
    badType: 'نوع الملف غير مدعوم. المسموح: PDF أو JPG أو PNG',
    tooBig: 'حجم الملف {s} ميغابايت يتجاوز الحد المسموح {m} ميغابايت',
    tooMany: 'يمكنك رفع {n} ملفات كحد أقصى'
  });
  function esc(s) { return String(s).replace(/[&<>"]/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]; }); }
  function closeAll(except) {
    $$('[data-da-select].open, [data-da-date].open').forEach(function (w) { if (w !== except) close(w); });
  }
  function close(w) { w.classList.remove('open'); var p = $('.opts, .dd, .cal', w); if (p) p.remove(); var c = $('.inp .trail.bi-chevron-up', w); if (c) { c.classList.remove('bi-chevron-up'); c.classList.add('bi-chevron-down'); } }
  document.addEventListener('click', function (e) { if (!e.target.closest('[data-da-select], [data-da-date]')) closeAll(); });
  document.addEventListener('keydown', function (e) {
    if (e.key === 'Escape') { closeAll(); document.body.classList.remove('da-nav-open'); $$('[data-da-dialog]').forEach(function (d) { d.hidden = true; }); $$('.umenu').forEach(function (m) { m.hidden = true; }); }
  });

  /* ---------- burger drawer ---------- */
  $$('[data-da-nav-toggle]').forEach(function (b) {
    b.addEventListener('click', function () { var o = document.body.classList.toggle('da-nav-open'); b.setAttribute('aria-expanded', o); });
  });
  $$('[data-da-nav-close], .nav a').forEach(function (n) { n.addEventListener('click', function () { document.body.classList.remove('da-nav-open'); }); });

  /* ---------- custom select: [data-da-select] wrapping .inp (or landing .sf) + a hidden <select> ---------- */
  $$('[data-da-select]').forEach(function (w) {
    var sel = $('select', w), val = $('.inp .v, .sf b, b', w), big = w.classList.contains('sf');
    function label() {
      var o = sel.options[sel.selectedIndex];
      val.textContent = o && o.value !== '' ? o.text : '';
    }
    function open() {
      closeAll(w); w.classList.add('open');
      var c = $('.inp .trail.bi-chevron-down, .caret', w); if (c) { c.classList.remove('bi-chevron-down'); c.classList.add('bi-chevron-up'); }
      var list = document.createElement('div');
      list.setAttribute('role', 'listbox');
      if (big || sel.hasAttribute('data-searchable')) {
        list.className = 'dd';
        var html = '<div class="dd-s"><i class="bi bi-search"></i><input class="da-in" style="height:auto" placeholder="' + esc(sel.dataset.searchPlaceholder || I.searchIn) + '"></div><div class="dd-body" style="overflow-y:auto;height:calc(100% - 70px)">';
        var groups = sel.querySelectorAll('optgroup');
        var renderOpt = function (o) {
          if (o.value === '') return '';
          var on = o.selected ? ' on' : '';
          return '<div class="dd-i' + on + '" data-v="' + esc(o.value) + '"><span class="ti"><i class="bi ' + esc(o.dataset.icon || 'bi-geo-alt') + '"></i></span><span>' + esc(o.text) + '</span><span class="n">' +
            (o.selected ? '<i class="bi bi-check-lg"></i>' : esc(o.dataset.count || '')) + '</span></div>';
        };
        if (groups.length) Array.prototype.forEach.call(groups, function (g) { html += '<div class="dd-g"><h5>' + esc(g.label) + '</h5>' + Array.prototype.map.call(g.children, renderOpt).join('') + '</div>'; });
        else html += '<div class="dd-g">' + Array.prototype.map.call(sel.options, renderOpt).join('') + '</div>';
        list.innerHTML = html + '</div>';
        var q = $('.dd-s input', list);
        q.addEventListener('input', function () {
          var t = q.value.trim().toLowerCase();
          $$('.dd-i', list).forEach(function (i) { i.hidden = t && i.textContent.toLowerCase().indexOf(t) < 0; });
          $$('.dd-g', list).forEach(function (g) { g.hidden = !$$('.dd-i', g).some(function (i) { return !i.hidden; }); });
        });
        setTimeout(function () { q.focus(); }, 0);
      } else {
        list.className = 'opts';
        list.innerHTML = Array.prototype.map.call(sel.options, function (o) {
          if (o.value === '') return '';
          return '<div class="' + (o.selected ? 'on' : '') + '" data-v="' + esc(o.value) + '"><span>' + esc(o.text) +
            (o.dataset.sub ? '<small>' + esc(o.dataset.sub) + '</small>' : '') + '</span>' + (o.selected ? '<i class="bi bi-check-lg"></i>' : '') + '</div>';
        }).join('');
      }
      w.appendChild(list);
      list.addEventListener('click', function (e) {
        var it = e.target.closest('[data-v]'); if (!it) return;
        sel.value = it.dataset.v; label(); close(w);
        sel.dispatchEvent(new Event('change', { bubbles: true }));
        var f = w.closest('.fld'); if (f) { var i = $('.inp', f); if (i) i.classList.remove('err'); var m = $('.fmsg', f); if (m) m.remove(); }
        w.classList.remove('err');
      });
    }
    var trigger = $('.inp', w) || w;
    trigger.setAttribute('tabindex', '0');
    trigger.addEventListener('click', function (e) { if (e.target.closest('.opts, .dd')) return; w.classList.contains('open') ? close(w) : open(); });
    trigger.addEventListener('keydown', function (e) { if (e.key === 'Enter' || e.key === ' ' || e.key === 'ArrowDown') { e.preventDefault(); open(); } });
    sel.addEventListener('change', label);
    label();
  });

  /* dependent selects: <select data-da-filter-by="#region"> options carry data-parent="المنطقة الشرقية" */
  $$('select[data-da-filter-by]').forEach(function (child) {
    var parent = $(child.dataset.daFilterBy); if (!parent) return;
    function sync() {
      Array.prototype.forEach.call(child.options, function (o) { if (o.value !== '') o.hidden = o.disabled = parent.value && o.dataset.parent !== parent.value; });
      if (child.selectedOptions[0] && child.selectedOptions[0].disabled) { child.value = ''; child.dispatchEvent(new Event('change')); }
    }
    parent.addEventListener('change', sync); sync();
  });

  /* ---------- date picker: [data-da-date data-min="YYYY-MM-DD" data-max=…] + hidden input name=… ---------- */
  function iso(d) { return d.getFullYear() + '-' + ('0' + (d.getMonth() + 1)).slice(-2) + '-' + ('0' + d.getDate()).slice(-2); }
  function parse(s) { if (!s) return null; var p = s.split('-'); return new Date(+p[0], +p[1] - 1, +p[2]); }
  function human(d) { return d.getDate() + ' ' + I.months[d.getMonth()] + ' ' + d.getFullYear(); }
  $$('[data-da-date]').forEach(function (w) {
    var input = $('input[type=hidden], input.da-date-value', w), val = $('.inp .v', w);
    var min = parse(w.dataset.min), max = parse(w.dataset.max), today = parse(w.dataset.today) || new Date();
    var view;
    function show() {
      var d = parse(input.value); val.textContent = d ? human(d) : '';
      var hint = $('[data-da-date-day]', w.closest('.fld') || w); if (hint) hint.textContent = d ? I.daysLong[d.getDay()] : '';
      input.dispatchEvent(new Event('da:change', { bubbles: true }));
    }
    function draw(cal) {
      var first = new Date(view.getFullYear(), view.getMonth(), 1), start = new Date(first); start.setDate(1 - first.getDay());
      var cur = parse(input.value), cells = '';
      for (var i = 0; i < 42; i++) {
        var d = new Date(start); d.setDate(start.getDate() + i);
        if (i >= 35 && d.getMonth() !== view.getMonth()) break;
        var cls = [];
        if (d.getMonth() !== view.getMonth()) cls.push('mu');
        if (d.getDay() === 5 || d.getDay() === 6) cls.push('we');
        if ((min && d < min) || (max && d > max)) cls.push('dis');
        if (cur && iso(d) === iso(cur)) cls.push('sel');
        if (iso(d) === iso(today)) cls.push('today');
        cells += '<span class="' + cls.join(' ') + '" data-d="' + iso(d) + '">' + d.getDate() + '</span>';
      }
      cal.innerHTML = '<div class="cal-h"><span class="nv" data-m="-1"><i class="bi bi-chevron-right"></i></span><b>' + I.months[view.getMonth()] + ' ' + view.getFullYear() +
        '</b><span class="nv" data-m="1"><i class="bi bi-chevron-left"></i></span></div><div class="cal-w">' +
        I.days.map(function (x) { return '<span>' + x + '</span>'; }).join('') + '</div><div class="cal-g">' + cells + '</div><div class="cal-f"><span>' +
        (min ? I.pastDisabled : '') + '</span><span>' + I.today + ' <b>' + today.getDate() + ' ' + I.months[today.getMonth()] + '</b></span></div>';
    }
    function open() {
      closeAll(w); w.classList.add('open');
      var c = $('.inp .trail', w); if (c) { c.classList.remove('bi-chevron-down'); c.classList.add('bi-chevron-up'); }
      view = parse(input.value) || (min && min > today ? min : today); view = new Date(view.getFullYear(), view.getMonth(), 1);
      var cal = document.createElement('div'); cal.className = 'cal'; cal.setAttribute('role', 'dialog');
      draw(cal); w.appendChild(cal);
      cal.addEventListener('click', function (e) {
        e.stopPropagation();
        var nv = e.target.closest('[data-m]');
        if (nv) { view.setMonth(view.getMonth() + (+nv.dataset.m)); return draw(cal); }
        var day = e.target.closest('[data-d]');
        if (day && !day.classList.contains('dis')) {
          input.value = day.dataset.d; show(); close(w);
          var f = w.closest('.fld'); if (f) { var i = $('.inp', f); if (i) i.classList.remove('err'); var m = $('.fmsg', f); if (m) m.remove(); }
        }
      });
    }
    var trigger = $('.inp', w); trigger.setAttribute('tabindex', '0');
    trigger.addEventListener('click', function () { w.classList.contains('open') ? close(w) : open(); });
    trigger.addEventListener('keydown', function (e) { if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); open(); } });
    show();
  });

  /* ---------- Saudi mobile: 9 digits after the fixed +966 → shown "5X XXX XXXX" ---------- */
  $$('[data-da-phone]').forEach(function (i) {
    function fmt() {
      var d = i.value.replace(/\D/g, '');
      if (d.indexOf('966') === 0) d = d.slice(3);
      if (d.indexOf('0') === 0) d = d.slice(1);
      d = d.slice(0, 9);
      i.value = [d.slice(0, 2), d.slice(2, 5), d.slice(5, 9)].filter(Boolean).join(' ');
    }
    i.addEventListener('input', fmt); fmt();
  });

  /* ---------- password: show / hide + 4-bar strength meter (AU-07) ---------- */
  $$('[data-da-eye]').forEach(function (b) {
    b.addEventListener('click', function () {
      var i = $('input', b.closest('.inp')); var t = i.type === 'password';
      i.type = t ? 'text' : 'password';
      var ic = $('i', b); ic.classList.toggle('bi-eye-slash', !t); ic.classList.toggle('bi-eye', t);
    });
  });
  $$('[data-da-meter-for]').forEach(function (m) {
    var i = document.getElementById(m.dataset.daMeterFor); if (!i) return;
    var bars = $('.bars', m), txt = $('span', m);
    function score(v) {
      var s = 0; if (v.length >= 8) s++; if (/[A-Za-z؀-ۿ]/.test(v) && /\d/.test(v)) s++;
      if (v.length >= 12) s++; if (/[^A-Za-z0-9؀-ۿ]/.test(v) || (/[a-z]/.test(v) && /[A-Z]/.test(v))) s++;
      return v ? Math.max(1, s) : 0;
    }
    function draw() {
      var s = score(i.value);
      $$('i', bars).forEach(function (b, k) { b.classList.toggle('f', k < s); });
      bars.classList.toggle('w', s > 0 && s < 2);
      txt.textContent = [' ', I.weak, I.fair, I.good, I.strong][s] || '';
      m.hidden = !i.value;
    }
    i.addEventListener('input', draw); draw();
  });

  /* ---------- live "valid" tick like the prototype (green check after a valid value) ---------- */
  $$('.inp .da-in[required]').forEach(function (i) {
    i.addEventListener('blur', function () {
      var box = i.closest('.inp'), tick = $('.trail.ok-i', box);
      if (i.value && i.checkValidity() && !box.classList.contains('err')) {
        if (!tick && !$('.trail', box)) box.insertAdjacentHTML('beforeend', '<i class="bi bi-check-circle-fill trail ok-i"></i>');
      } else if (tick) tick.remove();
    });
    i.addEventListener('input', function () {
      var box = i.closest('.inp'); box.classList.remove('err');
      var e = $('.trail.err-i', box); if (e) e.remove();
      var f = i.closest('.fld'), m = f && $('.fmsg', f); if (m) m.remove();
    });
  });

  /* ---------- wizard preview card: inputs with data-da-preview="key" fill [data-da-show="key"] ---------- */
  $$('[data-da-preview]').forEach(function (i) {
    function sync() {
      var k = i.dataset.daPreview, txt = i.value;
      if (i.type === 'hidden' && /^\d{4}-\d{2}-\d{2}$/.test(i.value)) txt = human(parse(i.value));
      if (i.tagName === 'SELECT') txt = i.selectedOptions[0] ? i.selectedOptions[0].text : '';
      $$('[data-da-show="' + k + '"]').forEach(function (n) {
        n.textContent = txt || n.dataset.empty || ''; n.classList.toggle('pht', !txt);
      });
    }
    ['input', 'change', 'da:change'].forEach(function (ev) { i.addEventListener(ev, sync); }); sync();
  });

  /* ---------- portfolio drop zone: <label class="dz" data-da-drop data-max-mb="10" data-max-files="5"> ---------- */
  $$('[data-da-drop]').forEach(function (z) {
    var input = $('input[type=file]', z), list = $(z.dataset.daList || '[data-da-files]'), maxMb = +(z.dataset.maxMb || 10), maxN = +(z.dataset.maxFiles || 5);
    var kept = new DataTransfer();
    function icon(n) { return /\.pdf$/i.test(n) ? 'bi-file-earmark-pdf' : /\.(jpe?g|png)$/i.test(n) ? 'bi-file-earmark-image' : 'bi-file-earmark-zip'; }
    function render(rejected) {
      var html = '';
      Array.prototype.forEach.call(kept.files, function (f, k) {
        html += '<div class="fl"><span class="fi"><i class="bi ' + icon(f.name) + '"></i></span><div class="bd"><b>' + esc(f.name) + '</b><small><bdi>' +
          (f.size / 1048576).toFixed(1) + '</bdi> ' + I.mb + ' · ' + f.name.split('.').pop().toUpperCase() + ' · ' + I.uploaded + '</small></div>' +
          '<button type="button" class="x" data-k="' + k + '"><i class="bi bi-x-lg"></i></button></div>';
      });
      (rejected || []).forEach(function (r) {
        html += '<div class="fl err"><span class="fi"><i class="bi ' + icon(r.f.name) + '"></i></span><div class="bd"><b>' + esc(r.f.name) + '</b><small class="fmsg" style="margin:4px 0 0">' + esc(r.m) + '</small></div></div>';
      });
      list.innerHTML = html;
      input.files = kept.files;
      z.classList.toggle('err', !!(rejected && rejected.length));
    }
    function add(files) {
      var rejected = [];
      Array.prototype.forEach.call(files, function (f) {
        if (!/\.(pdf|jpe?g|png)$/i.test(f.name)) rejected.push({ f: f, m: I.badType });
        else if (f.size > maxMb * 1048576) rejected.push({ f: f, m: I.tooBig.replace('{s}', (f.size / 1048576).toFixed(1)).replace('{m}', maxMb) });
        else if (kept.files.length >= maxN) rejected.push({ f: f, m: I.tooMany.replace('{n}', maxN) });
        else kept.items.add(f);
      });
      render(rejected);
    }
    input.addEventListener('change', function () { var f = Array.prototype.slice.call(input.files); kept = new DataTransfer(); add(f); });
    ['dragenter', 'dragover'].forEach(function (t) { z.addEventListener(t, function (e) { e.preventDefault(); z.classList.add('drag'); }); });
    ['dragleave', 'drop'].forEach(function (t) { z.addEventListener(t, function (e) { e.preventDefault(); z.classList.remove('drag'); }); });
    z.addEventListener('drop', function (e) { add(e.dataTransfer.files); });
    if (list) list.addEventListener('click', function (e) {
      var x = e.target.closest('.x[data-k]'); if (!x) return;
      var n = new DataTransfer(); Array.prototype.forEach.call(kept.files, function (f, k) { if (k !== +x.dataset.k) n.items.add(f); });
      kept = n; render();
    });
  });

  /* ---------- dialogs: [data-da-open="#id"] shows <div id="id" data-da-dialog hidden> (scrim + .dlg) ---------- */
  $$('[data-da-open]').forEach(function (b) {
    b.addEventListener('click', function (e) { e.preventDefault(); var d = $(b.dataset.daOpen); if (d) { d.hidden = false; var f = $('button, a, input', $('.dlg', d)); if (f) f.focus(); } });
  });
  $$('[data-da-dialog]').forEach(function (d) {
    d.addEventListener('click', function (e) { if (e.target.classList.contains('scrim') || e.target.closest('[data-da-close]')) { e.preventDefault(); d.hidden = true; } });
  });
  /* busy state on submit (UC1-11, UC2-07, AU-04): <button data-da-busy="جارٍ إنشاء المشروع…"> */
  $$('form').forEach(function (f) {
    f.addEventListener('submit', function () {
      var b = $('button[type=submit][data-da-busy]', f) || (document.activeElement && document.activeElement.dataset && document.activeElement.dataset.daBusy ? document.activeElement : null);
      if (!b || !f.checkValidity()) return;
      b.disabled = true; b.innerHTML = '<i class="bi bi-arrow-repeat spn"></i> ' + esc(b.dataset.daBusy);
      $$('[data-da-dim]', f).forEach(function (n) { n.style.opacity = '.55'; });
    });
  });
  /* unsaved wizard → confirm leave (UC1-10): links with data-da-leave open the dialog when the form is dirty */
  $$('form[data-da-guard]').forEach(function (f) {
    var dirty = false; f.addEventListener('input', function () { dirty = true; }); f.addEventListener('submit', function () { dirty = false; });
    $$('[data-da-leave]').forEach(function (a) {
      a.addEventListener('click', function (e) {
        if (!dirty) return; e.preventDefault();
        var d = $(f.dataset.daGuard); if (d) { d.hidden = false; var go = $('[data-da-leave-go]', d); if (go) go.href = a.href; }
      });
    });
  });

  /* ---------- toasts fade out: .tst[data-da-toast] ---------- */
  $$('[data-da-toast]').forEach(function (t) {
    var x = $('.x', t); if (x) x.addEventListener('click', function () { t.remove(); });
    setTimeout(function () { t.classList.add('hide'); }, 5000); setTimeout(function () { t.remove(); }, 5500);
  });

  /* ---------- user menu (AU-16) and provider sort menu (UC2-03) ---------- */
  $$('[data-da-menu]').forEach(function (b) {
    var m = $(b.dataset.daMenu);
    b.addEventListener('click', function (e) { e.stopPropagation(); m.hidden = !m.hidden; b.classList.toggle('open', !m.hidden); });
    document.addEventListener('click', function (e) { if (!m.hidden && !e.target.closest(b.dataset.daMenu)) { m.hidden = true; b.classList.remove('open'); } });
  });

  /* ---------- landing: pinned header + progress line + back-to-top (LP-04) ---------- */
  var hdr = $('.da-landing .hdr');
  if (hdr) {
    var prog = $('.hdr-prog', hdr), top = $('.totop');
    var onScroll = function () {
      var y = window.scrollY, h = document.documentElement.scrollHeight - window.innerHeight;
      hdr.classList.toggle('scrolled', y > 120); hdr.classList.toggle('island', y <= 120);
      if (prog) { prog.hidden = y <= 120; prog.style.width = (h > 0 ? y / h * 100 : 0) + '%'; }
      if (top) top.hidden = y < 600;
      $$('.nav a[href^="#"]').forEach(function (a) {
        var s = $(a.getAttribute('href')); if (!s) return;
        var r = s.getBoundingClientRect(); a.classList.toggle('on', r.top <= 140 && r.bottom > 140);
      });
    };
    window.addEventListener('scroll', onScroll, { passive: true }); onScroll();
    if (top) top.addEventListener('click', function () { window.scrollTo({ top: 0, behavior: 'smooth' }); });
  }

  /* ---------- landing search: needs a service (LP-03) ---------- */
  $$('form[data-da-search]').forEach(function (f) {
    f.addEventListener('submit', function (e) {
      var s = $('select[name=service]', f), box = s.closest('.sf'), err = $('.s-err', f);
      if (!s.value) { e.preventDefault(); box.classList.add('err'); if (err) err.hidden = false; }
    });
    f.addEventListener('change', function () { var err = $('.s-err', f); if (err) err.hidden = true; $$('.sf.err', f).forEach(function (b) { b.classList.remove('err'); }); });
  });

  /* ---------- confirm: <form|a|button data-da-confirm="question? details"> opens a styled confirm dialog.
     data-da-confirm-tone = err | warn | ok (DELETE forms default to err), data-da-confirm-ok = label of the confirm button ---------- */
  var cdlg = null, cdone = null;
  function confirmDialog() {
    if (cdlg) return cdlg;
    cdlg = document.createElement('div');
    cdlg.setAttribute('data-da-dialog', '');
    cdlg.className = 'da-confirm';
    cdlg.hidden = true;
    cdlg.innerHTML = '<div class="scrim"></div><div class="dlg" role="alertdialog" aria-modal="true"><div class="dh"><span class="dic"><i class="bi"></i></span><div><h3></h3><p></p></div></div>' +
      '<div class="df"><button type="button" class="btn btn-g" data-da-close></button><button type="button" class="btn" data-da-ok></button></div></div>';
    document.body.appendChild(cdlg);
    cdlg.addEventListener('click', function (e) {
      if (e.target.classList.contains('scrim') || e.target.closest('[data-da-close]')) { cdlg.hidden = true; cdone = null; }
      if (e.target.closest('[data-da-ok]')) { cdlg.hidden = true; var fn = cdone; cdone = null; if (fn) fn(); }
    });
    return cdlg;
  }
  function askConfirm(el, onOk) {
    var t = window.daT || function (x) { return x; };
    var text = el.dataset.daConfirm || '';
    var isDelete = el.tagName === 'FORM' && !!el.querySelector('input[name="_method"][value="DELETE"]');
    var tone = el.dataset.daConfirmTone || (isDelete ? 'err' : 'warn');
    var cut = text.search(/[؟?]/);
    var title = cut > -1 && cut < text.length - 1 ? text.slice(0, cut + 1) : text;
    var body = cut > -1 && cut < text.length - 1 ? text.slice(cut + 1).trim() : (isDelete ? t('لا يمكن التراجع عن هذه الخطوة.') : '');
    var d = confirmDialog();
    $('.dic', d).className = 'dic ' + tone;
    $('.dic i', d).className = 'bi ' + (isDelete ? 'bi-trash3' : tone === 'ok' ? 'bi-check2-circle' : tone === 'err' ? 'bi-exclamation-octagon-fill' : 'bi-exclamation-triangle-fill');
    $('h3', d).textContent = title;
    $('p', d).textContent = body;
    $('p', d).hidden = !body;
    $('[data-da-close]', d).textContent = t('رجوع');
    var ok = $('[data-da-ok]', d);
    ok.className = 'btn ' + (tone === 'err' ? 'rj' : tone === 'ok' ? 'ac' : 'btn-p');
    ok.innerHTML = '<i class="bi ' + (isDelete ? 'bi-trash3' : 'bi-check2-circle') + '"></i> ';
    ok.appendChild(document.createTextNode(el.dataset.daConfirmOk || (isDelete ? t('حذف') : t('تأكيد'))));
    cdone = onOk;
    d.hidden = false;
    ok.focus();
  }
  document.addEventListener('submit', function (e) {
    var f = e.target;
    if (!f.matches || !f.matches('form[data-da-confirm]')) return;
    if (f.dataset.daConfirmed === '1') { f.dataset.daConfirmed = ''; return; }
    e.preventDefault();
    e.stopImmediatePropagation();
    var by = e.submitter || null;
    askConfirm(f, function () { f.dataset.daConfirmed = '1'; if (f.requestSubmit) { f.requestSubmit(by && by.form === f ? by : undefined); } else { f.submit(); } });
  }, true);
  document.addEventListener('click', function (e) {
    var el = e.target.closest && e.target.closest('a[data-da-confirm], button[data-da-confirm]');
    if (!el) return;
    if (el.dataset.daConfirmed === '1') { el.dataset.daConfirmed = ''; return; }
    e.preventDefault();
    e.stopImmediatePropagation();
    askConfirm(el, function () { el.dataset.daConfirmed = '1'; el.click(); });
  }, true);
})();
