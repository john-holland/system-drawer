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
      <div class="schedule">
        <div>
          <button type="button" data-tab="week">Week</button>
          <button type="button" data-tab="month">Month</button>
          <button type="button" data-tab="robin">Round robin auto fill</button>
        </div>
        <div style="display:flex;gap:12px">
          <div id="sched-main" style="flex:1"></div>
          <aside id="sched-props" style="width:220px"></aside>
        </div>
      </div>`;
    let book = await scheduleRequest({ op: 'load' });
    let tab = 'week';
    let selected = null;
    const main = container.querySelector('#sched-main');
    const props = container.querySelector('#sched-props');
    const snap = (m) => Math.max(0, Math.min(24 * 60, Math.round(m / 5) * 5));
    const renderProps = () => {
      const shift = (book.shifts || []).find((s) => s.shiftId === selected);
      if (!shift) {
        props.textContent = 'Select an hour component.';
        return;
      }
      props.innerHTML = `<div>Shift hours</div>
        <label>Name <input id="nm" value="${shift.name || ''}"></label>
        <label>Start <input id="st" type="number" value="${shift.startMinute}"></label>
        <label>End <input id="en" type="number" value="${shift.endMinute}"></label>
        <div>Staff</div><pre>${(shift.staff || []).join('\n')}</pre>`;
      props.querySelector('#nm').onchange = async (e) => {
        shift.name = e.target.value;
        book = await scheduleRequest({ op: 'save', book });
        render();
      };
      props.querySelector('#st').onchange = async (e) => {
        shift.startMinute = snap(+e.target.value);
        book = await scheduleRequest({ op: 'save', book });
        render();
      };
      props.querySelector('#en').onchange = async (e) => {
        shift.endMinute = snap(+e.target.value);
        book = await scheduleRequest({ op: 'save', book });
        render();
      };
    };
    const render = () => {
      if (tab === 'week') {
        let html = '<div><button type="button" id="plus-above">+</button></div><table><tr><th></th>';
        ['Sun','Mon','Tue','Wed','Thu','Fri','Sat'].forEach((d) => { html += `<th>${d}</th>`; });
        html += '</tr>';
        for (let h = 0; h < 24; h++) {
          html += `<tr><td>${String(h).padStart(2,'0')}:00</td>`;
          for (let d = 0; d < 7; d++) {
            const minute = h * 60;
            const shift = (book.shifts || []).find((s) => s.day === d + 1 && minute >= s.startMinute && minute < s.endMinute);
            html += `<td data-shift="${shift ? shift.shiftId : ''}" style="position:relative;height:36px;border:1px solid #444">
              ${shift ? `${String(Math.floor(shift.startMinute/60)).padStart(2,'0')}:${String(shift.startMinute%60).padStart(2,'0')} ${shift.name}` : ''}
              ${shift ? '<span class="grab" data-edge="top" style="position:absolute;right:0;top:0;width:8px;height:8px;background:#8cf"></span><span class="grab" data-edge="bot" style="position:absolute;right:0;bottom:0;width:8px;height:8px;background:#8cf"></span>' : ''}
            </td>`;
          }
          html += '</tr>';
        }
        html += '</table><div><button type="button" id="plus-below">+</button></div>';
        main.innerHTML = html;
        main.querySelectorAll('td[data-shift]').forEach((td) => {
          td.onclick = () => { selected = td.getAttribute('data-shift'); renderProps(); };
        });
        main.querySelectorAll('.grab').forEach((g) => {
          g.onmousedown = async (ev) => {
            ev.stopPropagation();
            const td = g.parentElement;
            const shift = (book.shifts || []).find((s) => s.shiftId === td.getAttribute('data-shift'));
            if (!shift) return;
            const delta = ev.clientY > td.getBoundingClientRect().top + 18 ? 5 : -5;
            if (g.getAttribute('data-edge') === 'top') shift.startMinute = snap(shift.startMinute + delta);
            else shift.endMinute = snap(shift.endMinute + delta);
            book = await scheduleRequest({ op: 'save', book });
            render();
          };
        });
        const add = async () => {
          book.shifts = book.shifts || [];
          book.shifts.push({ shiftId: String(Date.now()), name: 'shift', year: 2026, month: 12, day: 1, startMinute: 480, endMinute: 540, staff: [] });
          book = await scheduleRequest({ op: 'save', book });
          render();
        };
        main.querySelector('#plus-above').onclick = add;
        main.querySelector('#plus-below').onclick = add;
      } else if (tab === 'month') {
        let html = '<div style="display:grid;grid-template-columns:repeat(7,1fr);gap:4px">';
        for (let d = 1; d <= 31; d++) {
          html += `<div style="border:1px solid #444;min-height:64px">${d} <button type="button" data-day="${d}">+</button>`;
          (book.shifts || []).filter((s) => s.day === d).forEach((s) => {
            html += `<div data-shift="${s.shiftId}"><input data-edit="${s.shiftId}" value="${s.name}"></div>`;
          });
          html += '</div>';
        }
        html += '</div>';
        main.innerHTML = html;
        main.querySelectorAll('button[data-day]').forEach((btn) => {
          btn.onclick = async () => {
            const day = +btn.getAttribute('data-day');
            book.shifts = book.shifts || [];
            book.shifts.push({ shiftId: String(Date.now()), name: 'shift', year: 2026, month: 12, day, startMinute: 540, endMinute: 1020, staff: [] });
            book = await scheduleRequest({ op: 'save', book });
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
            shift.name = input.value;
            selected = shift.shiftId;
            book = await scheduleRequest({ op: 'save', book });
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
          book.staffPool = book.staffPool || [];
          book.staffPool.push(v);
          book = await scheduleRequest({ op: 'save', book });
          render();
        };
        main.querySelector('#add-off').onclick = async () => {
          const v = main.querySelector('#toff').value.trim();
          if (!v) return;
          book.timeOff = book.timeOff || [];
          book.timeOff.push(v);
          book = await scheduleRequest({ op: 'save', book });
          render();
        };
        main.querySelector('#fill').onclick = async () => {
          const pool = (book.staffPool || []).filter((p) => !(book.timeOff || []).includes(p));
          let cursor = book.roundRobinCursor || 0;
          (book.shifts || []).forEach((s) => {
            s.staff = [];
            if (pool.length) {
              s.staff.push(pool[cursor % pool.length]);
              cursor++;
            }
          });
          book.roundRobinCursor = cursor;
          book = await scheduleRequest({ op: 'save', book });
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
