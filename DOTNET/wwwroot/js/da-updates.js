/* Darana - behaviour added for the change requests in implementation/التعديلات. */
(function () {
  'use strict';
  var $ = function (s, r) { return (r || document).querySelector(s); };
  var $$ = function (s, r) { return Array.prototype.slice.call((r || document).querySelectorAll(s)); };

  /* account pages: the floating header pins to the top at full width once the page scrolls (as on the landing pages) */
  var appHdr = $('body:not(.da-landing) .hdr');
  if (appHdr) {
    var pin = function () { var on = window.scrollY > 24; appHdr.classList.toggle('scrolled', on); appHdr.classList.toggle('island', !on); };
    window.addEventListener('scroll', pin, { passive: true }); pin();
  }

  /* show / hide a block ([data-da-toggle="#id"]) - "المزيد من الفلاتر" */
  $$('[data-da-toggle]').forEach(function (b) {
    var box = $(b.dataset.daToggle);
    if (!box) return;
    b.addEventListener('click', function () {
      box.hidden = !box.hidden;
      b.setAttribute('aria-expanded', box.hidden ? 'false' : 'true');
      b.classList.toggle('open', !box.hidden);
    });
  });

  /* how-it-works video: big play button, sound only when the visitor starts it */
  $$('[data-da-video]').forEach(function (w) {
    var v = $('video', w), b = $('.vplay', w);
    if (!v || !b) return;
    b.addEventListener('click', function () { v.muted = false; v.play(); });
    v.addEventListener('play', function () { w.classList.add('playing'); });
    v.addEventListener('pause', function () { w.classList.remove('playing'); });
    v.addEventListener('ended', function () { w.classList.remove('playing'); });
  });

  /* visit booking calendar: days with free hours → hours of the chosen day ([data-da-slots] JSON) */
  $$('[data-da-slots]').forEach(function (box) {
    var data = {};
    try { data = JSON.parse(box.dataset.daSlots || '{}'); } catch (e) { data = {}; }
    var dateIn = $('input[name=appointmentDate]', box.closest('form') || document);
    var timeIn = $('input[name=appointmentTime]', box.closest('form') || document);
    var daysEl = $('.sl-days', box), timesEl = $('.sl-times', box), empty = $('.sl-empty', box);

    function pickTime(t, btn) {
      timeIn.value = t;
      $$('.sl-t', timesEl).forEach(function (x) { x.classList.toggle('on', x === btn); });
    }
    function showDay(d) {
      dateIn.value = d;
      $$('.sl-d', daysEl).forEach(function (x) { x.classList.toggle('on', x.dataset.d === d); });
      timesEl.innerHTML = '';
      (data[d] ? data[d].slots : []).forEach(function (s) {
        var b = document.createElement('button');
        b.type = 'button'; b.className = 'sl-t' + (s.free ? '' : ' off'); b.textContent = s.label;
        if (s.free) { b.addEventListener('click', function () { pickTime(s.t, b); }); } else { b.disabled = true; b.title = window.daT ? window.daT('محجوز') : 'محجوز'; }
        if (s.free && timeIn.value === s.t && dateIn.dataset.keep === d) b.classList.add('on');
        timesEl.appendChild(b);
      });
    }
    var first = null;
    Object.keys(data).forEach(function (d) {
      var info = data[d], b = document.createElement('button');
      b.type = 'button'; b.className = 'sl-d' + (info.free ? '' : ' off'); b.dataset.d = d;
      b.innerHTML = '<small>' + info.day + '</small><b>' + info.num + '</b><span>' + info.month + '</span>';
      if (info.free) { b.addEventListener('click', function () { timeIn.value = ''; showDay(d); }); if (!first) first = d; } else { b.disabled = true; }
      daysEl.appendChild(b);
    });
    if (empty) empty.hidden = !!first;
    var keep = dateIn.value && data[dateIn.value] ? dateIn.value : first;
    if (keep) { dateIn.dataset.keep = dateIn.value; showDay(keep); }
  });

  /* weekly hours editor: add / remove a row ([data-da-rows]) */
  $$('[data-da-rows]').forEach(function (box) {
    var tpl = $('template', box), list = $('.av-rows', box);
    function wire(row) {
      var rm = $('[data-da-remove]', row);
      if (rm) rm.addEventListener('click', function () { row.remove(); });
    }
    $$('.av-row', list).forEach(wire);
    $$('[data-da-add]', box).forEach(function (b) {
      b.addEventListener('click', function () {
        var n = Date.now();
        var html = tpl.innerHTML.replace(/__i__/g, String(n));
        var tmp = document.createElement('div'); tmp.innerHTML = html.trim();
        var row = tmp.firstElementChild;
        if (b.dataset.day) { var sel = $('select[name$="[day]"]', row); if (sel) sel.value = b.dataset.day; }
        list.appendChild(row); wire(row);
      });
    });
  });
  /* ---------- display settings: every change is previewed at once on <html data-*> (saved by the form) ---------- */
  var uf = document.querySelector('[data-ui-form]');
  if (uf) {
    var defs = JSON.parse(uf.dataset.uiDefaults || '{}');
    uf.addEventListener('change', function () {
      Object.keys(defs).forEach(function (k) {
        var el = uf.querySelector('[name="' + k + '"]:checked');
        var v = el ? el.value : defs[k];
        if (v === defs[k]) document.documentElement.removeAttribute('data-' + k);
        else document.documentElement.setAttribute('data-' + k, v);
      });
    });
  }
  /* ---------- dashboard charts: <canvas data-da-chart='{type, labels, series:[{label,data,color,axis}], money}'> (Chart.js, loaded by partials/chart) ---------- */
  function daCharts() {
    if (!window.Chart) return;
    var css = getComputedStyle(document.documentElement);
    var v = function (n, d) { return (css.getPropertyValue(n) || '').trim() || d; };
    var pal = { brown: v('--brown', '#724428'), green: v('--green', '#4F7A65'), amber: v('--amber', '#C58A3A') };
    if (document.documentElement.dataset.accent === 'green') pal.green = pal.amber;
    var ink2 = v('--ink-2', '#776E68'), line = v('--line', '#E4DDD8'), font = v('--f', 'sans-serif');
    var rtl = document.documentElement.dir === 'rtl';
    var nf = new Intl.NumberFormat('en-US');
    var hexA = function (c, a) {
      var m = /^#([0-9a-f]{6})$/i.exec(c);
      if (!m) return c;
      var n = parseInt(m[1], 16);
      return 'rgba(' + (n >> 16) + ',' + ((n >> 8) & 255) + ',' + (n & 255) + ',' + a + ')';
    };
    document.querySelectorAll('canvas[data-da-chart]').forEach(function (cv) {
      if (cv._daChart) cv._daChart.destroy();
      var cfg = JSON.parse(cv.dataset.daChart);
      var two = cfg.series.some(function (s) { return s.axis === 'y2'; });
      var ctx = cv.getContext('2d');
      var datasets = cfg.series.map(function (s, i) {
        var c = pal[s.color] || pal.brown;
        var g = ctx.createLinearGradient(0, 0, 0, cv.parentNode.clientHeight || 300);
        g.addColorStop(0, hexA(c, i === 0 ? 0.32 : 0.18));
        g.addColorStop(1, hexA(c, 0));
        return { label: s.label, data: s.data, yAxisID: s.axis || 'y', borderColor: c, backgroundColor: g, fill: true, tension: 0.35, cubicInterpolationMode: 'monotone',
          borderWidth: 2.5, pointRadius: 3.5, pointHoverRadius: 6, pointBackgroundColor: v('--white', '#fff'), pointBorderColor: c, pointBorderWidth: 2 };
      });
      var axis = function (pos, grid, money) {
        return { position: pos, beginAtZero: true, grid: { display: grid, color: line, drawTicks: false }, border: { display: false },
          ticks: { color: ink2, padding: 10, precision: 0, font: { family: font, size: 12 }, callback: function (x) { return nf.format(x); } } };
      };
      var scales = { x: { reverse: rtl, grid: { display: false }, border: { color: line }, ticks: { color: ink2, font: { family: font, size: 12.5 } } },
        y: axis(rtl ? 'right' : 'left', true, cfg.money) };
      if (two) scales.y2 = axis(rtl ? 'left' : 'right', false, false);
      cv._daChart = new window.Chart(cv, {
        type: 'line', data: { labels: cfg.labels, datasets: datasets },
        options: { responsive: true, maintainAspectRatio: false, interaction: { mode: 'index', intersect: false },
          animation: document.documentElement.dataset.motion === 'reduce' ? false : { duration: 700 },
          plugins: { legend: { display: false },
            tooltip: { rtl: rtl, padding: 12, cornerRadius: 10, titleFont: { family: font, size: 13 }, bodyFont: { family: font, size: 13 }, boxPadding: 6,
              callbacks: { label: function (it) { return ' ' + it.dataset.label + ': ' + nf.format(it.parsed.y); } } } },
          scales: scales }
      });
    });
  }
  window.addEventListener('load', daCharts);
  /* ---------- notifications: filter chips (all / new / needs attention) ---------- */
  document.querySelectorAll('[data-nt-filter]').forEach(function (chip) {
    chip.addEventListener('click', function () {
      var f = chip.dataset.ntFilter, shown = 0;
      document.querySelectorAll('[data-nt-filter]').forEach(function (c) { c.classList.toggle('on', c === chip); c.setAttribute('aria-selected', c === chip ? 'true' : 'false'); });
      document.querySelectorAll('.nt-group').forEach(function (g) {
        var any = false;
        g.querySelectorAll('.nt-item').forEach(function (it) {
          var ok = f === 'all' || (f === 'new' && it.dataset.new === '1') || (f === 'attention' && it.dataset.attention === '1');
          it.hidden = !ok;
          if (ok) { any = true; shown++; }
        });
        g.hidden = !any;
      });
      var none = document.querySelector('.nt-none');
      if (none) none.hidden = shown > 0;
    });
  });
  /* ---------- «المزيد» side panel with every page of the signed-in user ([data-mdr-open] / [data-mdr-close]) ---------- */
  var mdr = document.getElementById('da-more');
  if (mdr) {
    var openers = document.querySelectorAll('[data-mdr-open]');
    var lastFocus = null;
    var setOpen = function (open) {
      openers.forEach(function (b) { b.setAttribute('aria-expanded', open ? 'true' : 'false'); });
      if (open) {
        lastFocus = document.activeElement;
        mdr.hidden = false;
        document.body.classList.add('mdr-lock');
        requestAnimationFrame(function () { requestAnimationFrame(function () { mdr.classList.add('open'); var x = mdr.querySelector('.mdr-l.on') || mdr.querySelector('.mdr-x'); if (x) x.focus(); }); });
      } else {
        mdr.classList.remove('open');
        document.body.classList.remove('mdr-lock');
        setTimeout(function () { if (!mdr.classList.contains('open')) mdr.hidden = true; }, 320);
        if (lastFocus && lastFocus.focus) lastFocus.focus();
      }
    };
    openers.forEach(function (b) { b.addEventListener('click', function (e) { e.preventDefault(); setOpen(true); }); });
    mdr.addEventListener('click', function (e) { if (e.target.closest('[data-mdr-close]')) setOpen(false); });
    document.addEventListener('keydown', function (e) { if (e.key === 'Escape' && !mdr.hidden) setOpen(false); });
  }
})();
