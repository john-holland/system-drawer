import { initPump, onMessage, apiRequest, ring, getDeviceContext, scheduleRequest, hrEmployeeRequest, serviceRosterRequest } from './telecom-message-pump.js';
import { registerApp, openWindow } from './desktop-shell.js';

initPump();

onMessage('deviceContext', (ctx) => {
  const el = document.getElementById('device-status');
  if (el) el.textContent = [ctx.phone, ctx.ipv6Full].filter(Boolean).join(' · ') || 'ready';
});

onMessage('societySnapshot', (payload) => {
  const el = document.getElementById('society-snapshot-status');
  if (el && payload?.cityId) el.textContent = `City ${payload.cityId} snapshot updated`;
});

registerApp({
  id: 'TelecomDialer',
  title: 'Dialer',
  mount(container) {
    container.innerHTML = `
      <div class="dialer">
        <label>Number <input id="dial-num" placeholder="1-1-555-555-5555"></label>
        <button type="button" id="dial-call">Call</button>
        <button type="button" id="dial-discover">Discover</button>
        <pre id="dial-out"></pre>
      </div>`;
    container.querySelector('#dial-call').onclick = () => {
      const phone = container.querySelector('#dial-num').value.trim();
      ring({ direction: 'outgoing', phone });
      container.querySelector('#dial-out').textContent = 'Ringing ' + phone;
    };
    container.querySelector('#dial-discover').onclick = async () => {
      const phone = container.querySelector('#dial-num').value.trim();
      try {
        const r = await apiRequest('POST', '/discover', { phone });
        container.querySelector('#dial-out').textContent = JSON.stringify(r, null, 2);
      } catch (e) {
        container.querySelector('#dial-out').textContent = e.message;
      }
    };
  },
});

registerApp({
  id: 'TelecomTerminal',
  title: 'Terminal',
  mount(container) {
    const ctx = getDeviceContext();
    container.innerHTML = `<pre>${JSON.stringify(ctx, null, 2) || 'Waiting for device context…'}</pre>`;
    onMessage('deviceContext', (c) => {
      container.innerHTML = `<pre>${JSON.stringify(c, null, 2)}</pre>`;
    });
  },
});

registerApp({
  id: 'TelecomNetwork',
  title: 'Network',
  async mount(container) {
    container.textContent = 'Loading…';
    try {
      const nets = await apiRequest('GET', '/networks');
      const devs = await apiRequest('GET', '/devices');
      container.innerHTML = `<h3>Networks</h3><pre>${JSON.stringify(nets, null, 2)}</pre>
        <h3>Devices</h3><pre>${JSON.stringify(devs, null, 2)}</pre>`;
    } catch (e) {
      container.textContent = e.message;
    }
  },
});

registerApp({
  id: 'SocietyBrowser',
  title: 'Society',
  async mount(container) {
    container.innerHTML = '<p>Loading society conditions…</p><pre id="society-conditions"></pre>';
    try {
      const base = location.origin.replace(':5175', ':5050');
      const planets = await fetch(`${base}/api/society/planets`).then((r) => r.json());
      const earth = (planets.items || []).find((p) => p.planetId === 'earth');
      if (!earth) {
        container.querySelector('#society-conditions').textContent = 'No earth planet';
        return;
      }
      const cities = await fetch(`${base}/api/society/planets/earth/cities`).then((r) => r.json());
      const city = (cities.items || [])[0];
      if (!city) {
        container.querySelector('#society-conditions').textContent = 'No cities on earth';
        return;
      }
      const prompt = await fetch(
        `${base}/api/society/cities/${encodeURIComponent(city.cityId)}/conditions/prompt`,
      ).then((r) => r.json());
      container.querySelector('#society-conditions').textContent = prompt.prompt || JSON.stringify(prompt, null, 2);
    } catch (e) {
      container.querySelector('#society-conditions').textContent = e.message;
    }
  },
});

registerApp({
  id: 'TelecomBrowser',
  title: 'Intranet',
  mount(container) {
    const siteId = 'corp-intranet';
    container.innerHTML = `<iframe src="/api/telecom/sites/${siteId}/index.html" style="width:100%;height:280px;border:0;background:#fff"></iframe>`;
  },
});

registerApp({
  id: 'Schedule',
  title: 'Schedule',
  async mount(container) {
    container.innerHTML = `
      <div class="schedule" tabindex="0">
        <div class="sched-toolbar">
          <button type="button" data-tab="week">Week</button>
          <button type="button" data-tab="month">Month</button>
          <button type="button" data-tab="robin">Round robin auto fill</button>
          <label>Shift type
            <select id="sched-kind">
              <option value="all">All</option>
              <option value="shift">Shift</option>
              <option value="travel">Travel</option>
              <option value="meeting">Meeting</option>
            </select>
          </label>
          <button type="button" id="sched-undo">Undo</button>
          <button type="button" id="sched-redo">Redo</button>
        </div>
        <div style="display:flex;gap:12px">
          <div id="sched-main" style="flex:1"></div>
          <aside id="sched-props" style="width:220px"></aside>
        </div>
      </div>`;
    let book = await scheduleRequest({ op: 'load' });
    book.shifts = book.shifts || [];
    (book.conversationItems || []).forEach((item) => {
      if (item && !book.shifts.some((s) => s.shiftId === item.shiftId)) book.shifts.push(item);
    });
    let tab = 'week';
    let selected = null;
    let kindFilter = 'all';
    const undoStack = [];
    const redoStack = [];
    const cloneBook = () => JSON.parse(JSON.stringify(book));
    const pushUndo = () => {
      undoStack.push(cloneBook());
      redoStack.length = 0;
    };
    const startOfWeek = (date) => {
      const d = new Date(date.getFullYear(), date.getMonth(), date.getDate());
      d.setDate(d.getDate() - d.getDay());
      return d;
    };
    let weekStart = startOfWeek(new Date(2026, 11, 28));
    const addDays = (date, days) => {
      const d = new Date(date.getFullYear(), date.getMonth(), date.getDate());
      d.setDate(d.getDate() + days);
      return d;
    };
    const formatRange = (start) => {
      const end = addDays(start, 6);
      const opts = { month: 'short', day: 'numeric' };
      const left = start.toLocaleDateString('en-US', start.getFullYear() === end.getFullYear() ? opts : { ...opts, year: 'numeric' });
      const right = end.toLocaleDateString('en-US', { ...opts, year: 'numeric' });
      return `${left} – ${right}`;
    };
    const sameDay = (shift, date) => shift && shift.year === date.getFullYear() && shift.month === date.getMonth() + 1 && shift.day === date.getDate();
    const kindOf = (shift) => (shift && shift.kind) || 'shift';
    const visibleShift = (shift) => kindFilter === 'all' || kindOf(shift) === kindFilter;
    const esc = (value) => String(value || '').replace(/[&<>"']/g, (ch) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[ch]));
    const main = container.querySelector('#sched-main');
    const props = container.querySelector('#sched-props');
    const snap = (m) => Math.max(0, Math.min(24 * 60, Math.round(m / 5) * 5));
    let drag = null;
    const persist = async () => {
      sortShifts();
      book = await scheduleRequest({ op: 'save', book });
      book.shifts = book.shifts || [];
      sortShifts();
    };
    const restore = async (next) => {
      book = next;
      book.shifts = book.shifts || [];
      await persist();
      render();
    };
    const undo = async () => {
      if (!undoStack.length) return;
      redoStack.push(cloneBook());
      await restore(undoStack.pop());
    };
    const redo = async () => {
      if (!redoStack.length) return;
      undoStack.push(cloneBook());
      await restore(redoStack.pop());
    };
    const durationOf = (shift) => (shift && shift.durationMinutes > 0) ? shift.durationMinutes : Math.max(5, ((shift && shift.endMinute) || 0) - ((shift && shift.startMinute) || 0));
    const endOf = (shift) => (shift.startMinute || 0) + durationOf(shift);
    const ensureTiming = (shift) => {
      if (!shift) return;
      shift.startMinute = snap(shift.startMinute || 0);
      shift.durationMinutes = snap(Math.max(5, durationOf(shift)));
      if (shift.startMinute + shift.durationMinutes > 24 * 60) shift.durationMinutes = Math.max(5, 24 * 60 - shift.startMinute);
      shift.endMinute = shift.startMinute + shift.durationMinutes;
    };
    const compareShiftTime = (a, b) => (a.year - b.year) || (a.month - b.month) || (a.day - b.day) || (a.startMinute - b.startMinute) || (durationOf(a) - durationOf(b));
    const sortShifts = () => {
      (book.shifts || []).forEach(ensureTiming);
      book.shifts = (book.shifts || []).slice().sort(compareShiftTime);
    };
    const overlaps = (a, b) => a && b && a.shiftId !== b.shiftId && a.year === b.year && a.month === b.month && a.day === b.day && a.startMinute < endOf(b) && b.startMinute < endOf(a);
    const overlapLane = (shift) => {
      const day = (book.shifts || []).filter((s) => s && s.year === shift.year && s.month === shift.month && s.day === shift.day).sort(compareShiftTime);
      const lanes = {};
      day.forEach((s, i) => {
        let lane = 0;
        for (let j = 0; j < i; j++) {
          if (!overlaps(s, day[j])) continue;
          lane = Math.max(lane, (lanes[day[j].shiftId] || 0) + 1);
        }
        lanes[s.shiftId] = lane;
      });
      return lanes[shift.shiftId] || 0;
    };
    const findAllAt = (date, minute) => (book.shifts || []).filter((s) => sameDay(s, date) && minute >= s.startMinute && minute < endOf(s) && visibleShift(s)).sort(compareShiftTime);
    const hourOccupied = (date, hour) => {
      const start = hour * 60;
      const end = start + 60;
      return (book.shifts || []).some((s) => sameDay(s, date) && visibleShift(s) && s.startMinute < end && endOf(s) > start);
    };
    const composeDayLayer = (date) => {
      const shifts = (book.shifts || []).filter((s) => sameDay(s, date) && visibleShift(s)).sort(compareShiftTime);
      shifts.forEach(ensureTiming);
      const cuts = [0, 24 * 60];
      shifts.forEach((shift) => {
        cuts.push(shift.startMinute);
        cuts.push(endOf(shift));
      });
      cuts.sort((a, b) => a - b);
      const fragments = [];
      for (let c = 0; c < cuts.length - 1; c++) {
        const y0 = cuts[c];
        const y1 = cuts[c + 1];
        if (y1 - y0 < 0.01) continue;
        const mid = (y0 + y1) / 2;
        const covering = shifts.filter((shift) => shift.startMinute < mid && endOf(shift) > mid)
          .sort((a, b) => (overlapLane(a) - overlapLane(b)) || compareShiftTime(a, b));
        if (!covering.length) continue;
        if (covering.length === 1) {
          fragments.push({ shiftId: covering[0].shiftId, left: 0, width: 100, start: y0, end: y1 });
          continue;
        }
        let used = 0;
        for (let i = 0; i < covering.length - 1; i++) {
          fragments.push({ shiftId: covering[i].shiftId, left: used, width: 10, start: y0, end: y1 });
          used += 10;
        }
        fragments.push({ shiftId: covering[covering.length - 1].shiftId, left: used, width: Math.max(10, 100 - used), start: y0, end: y1 });
      }
      fragments.sort((a, b) => a.shiftId.localeCompare(b.shiftId) || a.start - b.start || a.left - b.left);
      for (let i = fragments.length - 1; i > 0; i--) {
        const current = fragments[i];
        const prev = fragments[i - 1];
        if (current.shiftId !== prev.shiftId || current.left !== prev.left || current.width !== prev.width || Math.abs(current.start - prev.end) > 0.01) continue;
        prev.end = current.end;
        fragments.splice(i, 1);
      }
      return fragments;
    };
    const fragmentBox = (fragment) => ({
      left: `${fragment.left}%`,
      width: `${fragment.width}%`,
      top: (fragment.start / 60) * 36,
      height: Math.max(8, ((fragment.end - fragment.start) / 60) * 36),
    });
    sortShifts();
    const endDrag = async () => {
      if (!drag) return;
      drag = null;
      await persist();
      render();
    };
    const applyDrag = (clientY) => {
      if (!drag) return;
      const shift = (book.shifts || []).find((s) => s.shiftId === drag.shiftId);
      if (!shift) return;
      const steps = Math.round((clientY - drag.startY) / 3);
      const delta = steps * 5;
      if (drag.top) shift.startMinute = snap(drag.startMinute + delta);
      else shift.durationMinutes = snap(Math.max(5, drag.durationMinutes + delta));
      ensureTiming(shift);
      sortShifts();
      render();
    };
    window.addEventListener('mousemove', (ev) => { if (drag) applyDrag(ev.clientY); });
    window.addEventListener('mouseup', () => { endDrag(); });
    window.addEventListener('blur', () => { endDrag(); });
    document.addEventListener('visibilitychange', () => { if (document.hidden) endDrag(); });
    container.addEventListener('mouseleave', () => { endDrag(); });
    container.querySelector('#sched-undo').onclick = () => { undo(); };
    container.querySelector('#sched-redo').onclick = () => { redo(); };
    container.querySelector('#sched-kind').onchange = (e) => { kindFilter = e.target.value; render(); };
    container.addEventListener('keydown', (e) => {
      const cmd = e.metaKey || e.ctrlKey;
      if (!cmd) return;
      if (e.key === 'z' && !e.shiftKey) { e.preventDefault(); undo(); }
      else if (e.key === 'y' || (e.key === 'z' && e.shiftKey)) { e.preventDefault(); redo(); }
    });
    const renderProps = () => {
      const shift = (book.shifts || []).find((s) => s.shiftId === selected);
      if (!shift) {
        props.textContent = 'Select an hour component.';
        return;
      }
      props.innerHTML = `<div>Shift hours</div>
        <label>Name <input id="nm" value="${esc(shift.name)}"></label>
        <label>Start <input id="st" type="number" value="${shift.startMinute}"></label>
        <label>Duration <input id="du" type="number" value="${durationOf(shift)}"></label>
        <label>Shift type
          <select id="kd">
            <option value="shift"${kindOf(shift) === 'shift' ? ' selected' : ''}>Shift</option>
            <option value="travel"${kindOf(shift) === 'travel' ? ' selected' : ''}>Travel</option>
            <option value="meeting"${kindOf(shift) === 'meeting' ? ' selected' : ''}>Meeting</option>
          </select>
        </label>
        <div>Staff</div><pre>${esc((shift.staff || []).join('\n'))}</pre>`;
      props.querySelector('#nm').onchange = async (e) => {
        pushUndo();
        shift.name = e.target.value;
        await persist();
        render();
      };
      props.querySelector('#st').onchange = async (e) => {
        pushUndo();
        shift.startMinute = snap(+e.target.value);
        ensureTiming(shift);
        await persist();
        render();
      };
      props.querySelector('#du').onchange = async (e) => {
        pushUndo();
        shift.durationMinutes = snap(Math.max(5, +e.target.value));
        ensureTiming(shift);
        await persist();
        render();
      };
      props.querySelector('#kd').onchange = async (e) => {
        pushUndo();
        shift.kind = e.target.value;
        await persist();
        render();
      };
    };
    const render = () => {
      if (tab === 'week') {
        const dayNames = ['Sun','Mon','Tue','Wed','Thu','Fri','Sat'];
        let html = `<div class="sched-week-nav">
          <div class="sched-week-range">${formatRange(weekStart)}</div>
          <div class="sched-week-arrows">
            <button type="button" id="week-prev" aria-label="Previous week">◀</button>
            <button type="button" id="week-next" aria-label="Next week">▶</button>
          </div>
        </div>
        <div class="sched-week">
          <div class="sched-week-head"><div class="sched-hour-gutter"></div>`;
        for (let d = 0; d < 7; d++) {
          const date = addDays(weekStart, d);
          html += `<div class="sched-day-head">${dayNames[date.getDay()]} ${date.getDate()}</div>`;
        }
        html += '</div><div class="sched-week-body"><div class="sched-hour-gutter">';
        for (let h = 0; h < 24; h++) html += `<div class="sched-hour-label">${String(h).padStart(2,'0')}:00</div>`;
        html += '</div>';
        for (let d = 0; d < 7; d++) {
          const date = addDays(weekStart, d);
          html += `<div class="sched-day-col" data-day="${date.getDate()}" data-month="${date.getMonth() + 1}" data-year="${date.getFullYear()}">`;
          for (let h = 0; h < 24; h++) {
            const minute = h * 60;
            html += `<div class="sched-hour-slot" data-minute="${minute}">${hourOccupied(date, h) ? '' : '<button type="button" class="sched-plus">+</button>'}</div>`;
          }
          const fragments = composeDayLayer(date);
          const labeled = {};
          fragments.forEach((fragment) => {
            const area = fragment.width * (fragment.end - fragment.start);
            if (!labeled[fragment.shiftId] || area > labeled[fragment.shiftId].area) labeled[fragment.shiftId] = { area, fragment };
          });
          fragments.forEach((fragment) => {
            const shift = (book.shifts || []).find((s) => s.shiftId === fragment.shiftId);
            if (!shift) return;
            const box = fragmentBox(fragment);
            html += `<div class="sched-shift sched-${kindOf(shift)}" data-shift="${shift.shiftId}" style="left:${box.left};width:${box.width};top:${box.top}px;height:${box.height}px">
              ${labeled[shift.shiftId].fragment === fragment ? `${String(Math.floor(shift.startMinute/60)).padStart(2,'0')}:${String(shift.startMinute%60).padStart(2,'0')} ${esc(shift.name)}` : ''}
            </div>`;
          });
          (book.shifts || []).filter((s) => sameDay(s, date) && visibleShift(s)).forEach((shift) => {
            const owned = fragments.filter((fragment) => fragment.shiftId === shift.shiftId);
            if (!owned.length) return;
            const topFrag = owned.reduce((best, fragment) => fragment.start < best.start ? fragment : best, owned[0]);
            const botFrag = owned.reduce((best, fragment) => fragment.end > best.end ? fragment : best, owned[0]);
            const topBox = fragmentBox(topFrag);
            const botBox = fragmentBox(botFrag);
            html += `<span class="grab" data-shift="${shift.shiftId}" data-edge="top" style="left:calc(${topFrag.left + topFrag.width}% - 10px);top:${topBox.top}px"></span>`;
            html += `<span class="grab" data-shift="${shift.shiftId}" data-edge="bot" style="left:calc(${botFrag.left + botFrag.width}% - 10px);top:${botBox.top + botBox.height - 8}px"></span>`;
          });
          html += `<div class="sched-sg2d-overlay" data-day="${date.getDate()}"></div>`;
          html += '</div>';
        }
        html += '</div></div>';
        main.innerHTML = html;
        main.querySelector('#week-prev').onclick = () => { weekStart = addDays(weekStart, -7); render(); };
        main.querySelector('#week-next').onclick = () => { weekStart = addDays(weekStart, 7); render(); };
        main.querySelectorAll('.sched-sg2d-overlay').forEach((overlay) => {
          overlay.onmousedown = (ev) => {
            const col = overlay.closest('.sched-day-col');
            const rect = col.getBoundingClientRect();
            const x = ((ev.clientX - rect.left) / rect.width) * 100;
            const minute = ((ev.clientY - rect.top) / 36) * 60;
            const date = { getFullYear: () => +col.getAttribute('data-year'), getMonth: () => +col.getAttribute('data-month') - 1, getDate: () => +col.getAttribute('data-day') };
            const grab = [...col.querySelectorAll('.grab')].find((g) => {
              const gRect = g.getBoundingClientRect();
              return ev.clientX >= gRect.left && ev.clientX <= gRect.right && ev.clientY >= gRect.top && ev.clientY <= gRect.bottom;
            });
            if (grab) {
              ev.preventDefault();
              ev.stopPropagation();
              const shift = (book.shifts || []).find((s) => s.shiftId === grab.getAttribute('data-shift'));
              if (!shift) return;
              pushUndo();
              selected = shift.shiftId;
              drag = {
                shiftId: shift.shiftId,
                top: grab.getAttribute('data-edge') === 'top',
                startY: ev.clientY,
                startMinute: shift.startMinute,
                durationMinutes: durationOf(shift),
              };
              return;
            }
            const fragments = composeDayLayer(date);
            const hit = [...fragments].reverse().find((fragment) => minute >= fragment.start && minute < fragment.end && x >= fragment.left && x < fragment.left + fragment.width);
            if (!hit) {
              const plus = [...col.querySelectorAll('.sched-plus')].find((btn) => {
                const pRect = btn.getBoundingClientRect();
                return ev.clientX >= pRect.left && ev.clientX <= pRect.right && ev.clientY >= pRect.top && ev.clientY <= pRect.bottom;
              });
              if (plus) plus.click();
              return;
            }
            selected = hit.shiftId;
            renderProps();
          };
        });
        main.querySelectorAll('.sched-plus').forEach((btn) => {
          btn.onclick = async (ev) => {
            ev.stopPropagation();
            const slot = btn.closest('.sched-hour-slot');
            const col = btn.closest('.sched-day-col');
            pushUndo();
            book.shifts.push({
              shiftId: String(Date.now()),
              name: 'shift',
              kind: 'shift',
              year: +col.getAttribute('data-year'),
              month: +col.getAttribute('data-month'),
              day: +col.getAttribute('data-day'),
              startMinute: +slot.getAttribute('data-minute'),
              durationMinutes: 60,
              endMinute: +slot.getAttribute('data-minute') + 60,
              staff: [],
            });
            await persist();
            render();
          };
        });
      } else if (tab === 'month') {
        let html = '<div style="display:grid;grid-template-columns:repeat(7,1fr);gap:4px">';
        for (let d = 1; d <= 31; d++) {
          html += `<div style="border:1px solid #eee;min-height:64px">${d} <button type="button" data-day="${d}">+</button>`;
          (book.shifts || []).filter((s) => s.day === d && visibleShift(s)).forEach((s) => {
            html += `<div data-shift="${s.shiftId}"><input data-edit="${s.shiftId}" value="${esc(s.name)}"></div>`;
          });
          html += '</div>';
        }
        html += '</div>';
        main.innerHTML = html;
        main.querySelectorAll('button[data-day]').forEach((btn) => {
          btn.onclick = async () => {
            const day = +btn.getAttribute('data-day');
            pushUndo();
            book.shifts.push({ shiftId: String(Date.now()), name: 'shift', kind: 'shift', year: 2026, month: 12, day, startMinute: 540, durationMinutes: 480, endMinute: 1020, staff: [] });
            await persist();
            render();
          };
        });
        main.querySelectorAll('[data-shift]').forEach((el) => {
          el.onclick = () => { selected = el.getAttribute('data-shift'); renderProps(); };
        });
        main.querySelectorAll('input[data-edit]').forEach((input) => {
          input.onchange = async () => {
            const shift = (book.shifts || []).find((s) => s.shiftId === input.getAttribute('data-edit'));
            if (!shift) return;
            pushUndo();
            shift.name = input.value;
            selected = shift.shiftId;
            await persist();
            render();
          };
        });
      } else {
        main.innerHTML = `<label>Staff <input id="staff"></label><button type="button" id="add-staff">Add staff</button>
          <pre>${(book.staffPool || []).join('\n')}</pre>
          <label>Time off <input id="toff"></label><button type="button" id="add-off">Add</button>
          <pre>${(book.timeOff || []).join('\n')}</pre>
          <button type="button" id="fill">Round robin auto fill</button>`;
        main.querySelector('#add-staff').onclick = async () => {
          const v = main.querySelector('#staff').value.trim();
          if (!v) return;
          pushUndo();
          book.staffPool = book.staffPool || [];
          book.staffPool.push(v);
          await persist();
          render();
        };
        main.querySelector('#add-off').onclick = async () => {
          const v = main.querySelector('#toff').value.trim();
          if (!v) return;
          pushUndo();
          book.timeOff = book.timeOff || [];
          book.timeOff.push(v);
          await persist();
          render();
        };
        main.querySelector('#fill').onclick = async () => {
          pushUndo();
          const pool = (book.staffPool || []).filter((p) => !(book.timeOff || []).includes(p));
          let cursor = book.roundRobinCursor || 0;
          (book.shifts || []).forEach((s) => {
            if (kindOf(s) !== 'shift') return;
            s.staff = [];
            if (pool.length) {
              s.staff.push(pool[cursor % pool.length]);
              cursor++;
            }
          });
          book.roundRobinCursor = cursor;
          await persist();
          render();
        };
      }
      renderProps();
    };
    container.querySelectorAll('button[data-tab]').forEach((btn) => {
      btn.onclick = () => { tab = btn.getAttribute('data-tab'); render(); };
    });
    render();
  },
});

registerApp({
  id: 'HrEmployee',
  title: 'HR Employees',
  async mount(container) {
    container.innerHTML = '<pre id="hr-out">Loading employees…</pre>';
    try {
      const payload = await hrEmployeeRequest({});
      container.querySelector('#hr-out').textContent = JSON.stringify(payload, null, 2);
    } catch (e) {
      container.querySelector('#hr-out').textContent = e.message;
    }
  },
});

registerApp({
  id: 'ServiceRoster',
  title: 'Service Roster',
  async mount(container) {
    container.innerHTML = '<pre id="roster-out">Loading roster…</pre>';
    try {
      const payload = await serviceRosterRequest({});
      container.querySelector('#roster-out').textContent = JSON.stringify(payload, null, 2);
    } catch (e) {
      container.querySelector('#roster-out').textContent = e.message;
    }
  },
});

openWindow('TelecomDialer');
openWindow('TelecomTerminal');
