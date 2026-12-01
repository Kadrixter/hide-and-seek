// Hide and Seek live view: streams frames from the Unity Editor, fly camera, picking, marks for Claude.
const $ = id => document.getElementById(id);
const canvas = $('screen'), ctx = canvas.getContext('2d');
const D = Math.PI / 180;

const cam = { px: 0, py: 2, pz: -6, yaw: 0, pitch: 10, fov: 60 };
let speed = 4, keys = {}, looking = false;
let status = null, marks = [], sel = null, selPath = null;
let lastFrame = null; // { bmp, pose, w, h }
let frames = 0, fpsT = performance.now();

// ---------- math (Unity: left-handed, rotation Euler(pitch, yaw, 0)) ----------
function basis(p) {
  const y = p.yaw * D, x = p.pitch * D;
  return {
    f: [Math.cos(x) * Math.sin(y), -Math.sin(x), Math.cos(x) * Math.cos(y)],
    r: [Math.cos(y), 0, -Math.sin(y)],
    u: [Math.sin(x) * Math.sin(y), Math.cos(x), Math.sin(x) * Math.cos(y)],
  };
}
const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
function project(p, w, h, pt) {
  const b = basis(p), d = [pt[0] - p.px, pt[1] - p.py, pt[2] - p.pz];
  const z = dot(d, b.f);
  if (z < 0.03) return null;
  const t = Math.tan(p.fov * D / 2), a = w / h;
  return [(0.5 + dot(d, b.r) / (z * t * a) / 2) * w, (0.5 - dot(d, b.u) / (z * t) / 2) * h];
}
const poseQuery = p => `light=${$('light').value}&px=${p.px.toFixed(3)}&py=${p.py.toFixed(3)}&pz=${p.pz.toFixed(3)}&yaw=${p.yaw.toFixed(2)}&pitch=${p.pitch.toFixed(2)}&fov=${p.fov}`;
const setPose = p => Object.assign(cam, { px: p.px, py: p.py, pz: p.pz, yaw: p.yaw, pitch: p.pitch, fov: p.fov || 60 });

// ---------- frames ----------
async function frameLoop() {
  for (;;) {
    try {
      const q = parseFloat($('quality').value);
      const w = Math.max(64, Math.round(canvas.clientWidth * q)), h = Math.max(64, Math.round(canvas.clientHeight * q));
      const pose = { ...cam };
      const res = await fetch(`/frame.jpg?${poseQuery(pose)}&w=${w}&h=${h}&q=72`);
      if (!res.ok) throw new Error(res.status);
      const bmp = await createImageBitmap(await res.blob());
      if (lastFrame) lastFrame.bmp.close();
      lastFrame = { bmp, pose, w, h };
      frames++;
      draw();
    } catch (e) {
      setStatus(false, 'brak połączenia z Unity');
      await new Promise(r => setTimeout(r, 1000));
    }
  }
}

function draw() {
  const W = canvas.clientWidth, H = canvas.clientHeight;
  if (canvas.width !== W || canvas.height !== H) { canvas.width = W; canvas.height = H; }
  if (!lastFrame) return;
  const { bmp, pose } = lastFrame;
  ctx.drawImage(bmp, 0, 0, W, H);
  // marks of this target
  marks.forEach((m, i) => {
    if (!m.point || m.target !== status?.target || (m.status === 'zrobione' && !$('showDone').checked)) return;
    const s = project(pose, W, H, m.point);
    if (!s) return;
    ctx.fillStyle = m.status === 'zrobione' ? '#4caf7d' : '#e0483e';
    ctx.strokeStyle = '#000'; ctx.lineWidth = 2;
    ctx.beginPath(); ctx.arc(s[0], s[1], 11, 0, 7); ctx.fill(); ctx.stroke();
    ctx.fillStyle = '#fff'; ctx.font = 'bold 11px system-ui'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
    ctx.fillText(String(i + 1), s[0], s[1] + 0.5);
  });
  // selection: bounds box + point
  if (sel && sel.hit) {
    const a = sel.info.boundsMin, b = sel.info.boundsMax;
    const c = [0, 1, 2, 3, 4, 5, 6, 7].map(i => project(pose, W, H, [i & 1 ? b[0] : a[0], i & 2 ? b[1] : a[1], i & 4 ? b[2] : a[2]]));
    ctx.strokeStyle = '#f2c14e'; ctx.lineWidth = 1.5;
    [[0,1],[2,3],[4,5],[6,7],[0,2],[1,3],[4,6],[5,7],[0,4],[1,5],[2,6],[3,7]].forEach(([i, j]) => {
      if (!c[i] || !c[j]) return;
      ctx.beginPath(); ctx.moveTo(...c[i]); ctx.lineTo(...c[j]); ctx.stroke();
    });
    const s = project(pose, W, H, sel.point);
    if (s) { ctx.strokeStyle = '#e0483e'; ctx.lineWidth = 3; ctx.beginPath(); ctx.arc(s[0], s[1], 9, 0, 7); ctx.stroke(); }
  }
}

// ---------- fly camera ----------
let lastT = performance.now();
function tick(t) {
  const dt = Math.min(0.1, (t - lastT) / 1000); lastT = t;
  const typing = document.activeElement && /INPUT|TEXTAREA|SELECT/.test(document.activeElement.tagName);
  if (!typing) {
    const b = basis(cam), v = [0, 0, 0];
    const add = (d, s) => { v[0] += d[0] * s; v[1] += d[1] * s; v[2] += d[2] * s; };
    if (keys.KeyW) add(b.f, 1); if (keys.KeyS) add(b.f, -1);
    if (keys.KeyD) add(b.r, 1); if (keys.KeyA) add(b.r, -1);
    if (keys.KeyE) add([0, 1, 0], 1); if (keys.KeyQ) add([0, 1, 0], -1);
    const k = speed * (keys.ShiftLeft || keys.ShiftRight ? 4 : 1) * dt;
    cam.px += v[0] * k; cam.py += v[1] * k; cam.pz += v[2] * k;
  }
  if (t - fpsT > 1000) { $('fps').textContent = frames + ' kl/s'; frames = 0; fpsT = t; }
  requestAnimationFrame(tick);
}

canvas.addEventListener('contextmenu', e => e.preventDefault());
canvas.addEventListener('mousedown', e => {
  document.activeElement?.blur();
  if (e.button === 2) { looking = true; canvas.requestPointerLock(); }
  if (e.button === 0) pick(e.offsetX / canvas.clientWidth, e.offsetY / canvas.clientHeight);
});
addEventListener('mouseup', e => { if (e.button === 2 && looking) { looking = false; document.exitPointerLock(); } });
addEventListener('mousemove', e => {
  if (!looking) return;
  cam.yaw = (cam.yaw + e.movementX * 0.15) % 360;
  cam.pitch = Math.max(-89, Math.min(89, cam.pitch + e.movementY * 0.15));
});
canvas.addEventListener('wheel', e => {
  e.preventDefault();
  speed = Math.max(0.1, Math.min(200, speed * (e.deltaY < 0 ? 1.25 : 0.8)));
  $('speed').textContent = speed < 1 ? speed.toFixed(2) : speed.toFixed(1);
}, { passive: false });
addEventListener('keydown', e => {
  if (/INPUT|TEXTAREA|SELECT/.test(document.activeElement?.tagName)) return;
  keys[e.code] = true;
  if (e.code === 'KeyH') goHome();
  if (e.code === 'KeyF') focusSel();
  if (e.code === 'KeyR' && !e.ctrlKey) post('/reload');
  if (e.code === 'KeyL') { const l = $('light'); l.value = String((+l.value + 1) % 3); }
  if (e.code === 'Escape') { sel = null; renderSel(); draw(); }
});
addEventListener('keyup', e => { keys[e.code] = false; });
addEventListener('blur', () => { keys = {}; });
addEventListener('resize', draw);

function goHome() { if (status?.home) setPose(status.home); }
function focusSel() {
  if (!sel?.hit) return;
  const a = sel.info.boundsMin, b = sel.info.boundsMax;
  const c = [(a[0] + b[0]) / 2, (a[1] + b[1]) / 2, (a[2] + b[2]) / 2];
  const r = Math.max(0.15, Math.hypot(b[0] - a[0], b[1] - a[1], b[2] - a[2]) / 2);
  const f = basis(cam).f, d = r * 2.2 / Math.tan(cam.fov * D / 2) * 0.6;
  cam.px = c[0] - f[0] * d; cam.py = c[1] - f[1] * d; cam.pz = c[2] - f[2] * d;
}

// ---------- picking & marks ----------
let pickAt = null;
async function pick(x, y, path) {
  const pose = lastFrame ? lastFrame.pose : { ...cam };
  pickAt = { x, y, pose };
  const aspect = canvas.clientWidth / canvas.clientHeight;
  const r = await fetch(`/pick?${poseQuery(pose)}&x=${x}&y=${y}&aspect=${aspect}` + (path ? '&path=' + encodeURIComponent(path) : ''));
  sel = await r.json();
  selPath = sel.hit ? sel.target : null;
  renderSel(); draw();
}

function renderSel() {
  const box = $('sel');
  $('markForm').hidden = !(sel && sel.hit);
  if (!sel) { box.innerHTML = '<span class="muted">Kliknij lewym w obraz, żeby zaznaczyć element.</span>'; return; }
  if (!sel.hit) { box.innerHTML = '<span class="muted">Nic tu nie ma (pusto / niebo).</span>'; return; }
  const chain = sel.chain.map(c => `<div data-p="${esc(c.path)}" class="${c.path === selPath ? 'on' : ''}">${esc(c.name)}</div>`).join('');
  box.innerHTML = `<div class="small muted">Kliknij wyżej, żeby zaznaczyć całego rodzica:</div>
    <div class="chain">${chain}</div>
    <div class="kv">ścieżka: ${esc(sel.info.path)}<br>materiał: ${esc(sel.material || '-')}<br>komponenty: ${esc(sel.info.components.join(', ') || '-')}<br>dzieci: ${sel.info.children}, odległość: ${sel.distance} m</div>`;
  box.querySelectorAll('.chain div').forEach(d => d.onclick = () => pick(pickAt.x, pickAt.y, d.dataset.p));
}

async function saveMark() {
  if (!sel?.hit || !pickAt) return;
  const text = $('comment').value.trim();
  const aspect = canvas.clientWidth / canvas.clientHeight;
  const url = `/mark?${poseQuery(pickAt.pose)}&x=${pickAt.x}&y=${pickAt.y}&aspect=${aspect}&path=${encodeURIComponent(selPath || '')}`;
  await fetch(url, { method: 'POST', body: text });
  $('comment').value = '';
  toast('Znacznik zapisany - Claude go zobaczy');
  loadMarks();
}
$('saveMark').onclick = saveMark;
$('comment').addEventListener('keydown', e => { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); saveMark(); } });

async function loadMarks() {
  try { marks = await (await fetch('/marks')).json(); } catch { return; }
  const show = marks.map((m, i) => ({ m, i })).filter(({ m }) => m.status !== 'zrobione' || $('showDone').checked);
  $('markCount').textContent = `(${marks.filter(m => m.status !== 'zrobione').length} otwarte)`;
  const html = show.reverse().map(({ m, i }) => `
    <div class="mark" data-id="${m.id}">
      <img src="/marks/${m.id}.jpg?${m.status}" loading="lazy">
      <div class="c"><b>#${i + 1}</b> ${esc(m.comment || '(bez opisu)')}</div>
      <div class="p">${esc(targetName(m.target))} - ${esc(m.path || '-')}</div>
      ${m.reply ? `<div class="r">Claude: ${esc(m.reply)}</div>` : ''}
      <div class="row"><span class="badge ${m.status.replace(' ', '-')}">${esc(m.status)}</span>
        <span><button data-done="${m.id}">${m.status === 'zrobione' ? 'otwórz' : 'zrobione'}</button> <button data-del="${m.id}">usuń</button></span></div>
    </div>`).join('');
  const el = $('marks');
  if (el.dataset.html !== html) { el.innerHTML = html; el.dataset.html = html; }
  draw();
}
$('marks').addEventListener('click', async e => {
  const del = e.target.dataset.del, done = e.target.dataset.done;
  if (del) { if (confirm('Usunąć znacznik?')) { await post('/mark/delete?id=' + del); loadMarks(); } return; }
  if (done) { const m = marks.find(x => x.id === done); await post(`/mark/edit?id=${done}&status=${m.status === 'zrobione' ? 'nowe' : 'zrobione'}`); loadMarks(); return; }
  const card = e.target.closest('.mark'); if (!card) return;
  const m = marks.find(x => x.id === card.dataset.id); if (!m) return;
  if (m.target && m.target !== status?.target) { await post('/open?id=' + encodeURIComponent(m.target)); await pollStatus(true); }
  setPose(m);
});
$('showDone').onchange = loadMarks;

// ---------- targets & status ----------
let items = [];
async function loadTargets() {
  try { items = (await (await fetch('/targets')).json()).items; } catch { setTimeout(loadTargets, 1500); return; }
  renderTargets();
}
const targetName = id => (items.find(i => i.id === id) || { name: id || '-' }).name;
function renderTargets() {
  const f = $('filter').value.toLowerCase();
  let html = '', g = null;
  for (const it of items.filter(i => i.name.toLowerCase().includes(f))) {
    if (it.group !== g) { g = it.group; html += `<div class="group">${esc(g)}</div>`; }
    html += `<div class="item ${it.id === status?.target ? 'on' : ''}" data-id="${esc(it.id)}">${esc(it.name)}</div>`;
  }
  $('targets').innerHTML = html;
}
$('filter').oninput = renderTargets;
$('targets').onclick = async e => {
  const id = e.target.dataset.id; if (!id) return;
  $('banner').hidden = false; $('banner').textContent = 'Wczytywanie...';
  sel = null; renderSel();
  await post('/open?id=' + encodeURIComponent(id));
  await pollStatus(true);
};

let lastVersion = -1, lastTarget = null;
async function pollStatus(forceHome) {
  try { status = await (await fetch('/status')).json(); } catch { setStatus(false, 'brak połączenia z Unity'); return; }
  setStatus(true, targetName(status.target) === '-' ? 'nic nie wybrano' : targetName(status.target));
  const b = $('banner');
  if (status.compiling) { b.hidden = false; b.textContent = 'Unity kompiluje zmiany...'; }
  else if (status.error) { b.hidden = false; b.textContent = 'Błąd: ' + status.error; }
  else b.hidden = true;
  if (status.version !== lastVersion) {
    if (forceHome || status.target !== lastTarget) goHome();
    else if (lastVersion >= 0) toast('Wczytano zmiany');
    if (sel && pickAt) pick(pickAt.x, pickAt.y, selPath);
    lastVersion = status.version; lastTarget = status.target;
    renderTargets();
  }
}

$('home').onclick = goHome;
$('reload').onclick = () => post('/reload');
$('copyPose').onclick = () => {
  const t = `pozycja: ${targetName(status?.target)} ${poseQuery(cam)}`;
  navigator.clipboard.writeText(t).then(() => toast('Skopiowano - wklej Claude na czacie'));
};

// ---------- helpers ----------
const post = url => fetch(url, { method: 'POST' });
function esc(s) { return String(s ?? '').replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c])); }
function setStatus(ok, text) { const s = $('status'); s.className = 'status ' + (ok ? 'ok' : 'bad'); s.textContent = text; }
let toastT;
function toast(t) { const el = $('toast'); el.textContent = t; el.hidden = false; clearTimeout(toastT); toastT = setTimeout(() => el.hidden = true, 2200); }

loadTargets();
pollStatus(true);
setInterval(pollStatus, 1000);
setInterval(loadMarks, 2000);
loadMarks();
frameLoop();
requestAnimationFrame(tick);
