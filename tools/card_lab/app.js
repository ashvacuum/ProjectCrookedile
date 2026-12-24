{
const $ = id => document.getElementById(id);
const SHEET_W = 1536, SHEET_H = 1024, MARGIN = 32, KEY = '#FF00FF';
const state = { cls: 'faith', rar: 'rare', type: 'pressure', up: false, tilt: 16, depth: 1, shine: 1, kind: 'class', one: 'frame' };
const junk = () => TYPES[state.type].junk; // a Heckle or Scandal
const painted = {}; // part key -> { href, cell: [x, y, w, h] in card units }, from a repainted sheet
const still = matchMedia('(prefers-reduced-motion: reduce)');
let cards = [];

// ---- One card -------------------------------------------------------------------------------------------------
const svg = body => `<svg viewBox="0 0 300 420" aria-hidden="true">${body}</svg>`;
const layer = (d, body, cls = '') => `<div class="L ${cls}" style="--d:${d}">${body}</div>`;
// A part is drawn as a picture of itself, so its ink filters run once and not on every frame of the tilt.
const pictures = {};
const standalone = (box, body, W, H) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="${box.join(' ')}" width="${W}" height="${H}"><defs>${FILTERS}</defs>${body}</svg>`;
const image = (href, [x, y, w, h]) => `<image href="${href}" x="${x}" y="${y}" width="${w}" height="${h}" preserveAspectRatio="none"/>`;
function drawn(part) {
  const p = painted[part.key];
  if (p) return image(p.href, p.cell);
  pictures[part.key] ??= 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(standalone(part.box, part.svg, part.box[2] * 3, part.box[3] * 3));
  return image(pictures[part.key], part.box);
}

// A bright band clipped to a part's outline. It slides with the tilt, so light runs across the metal.
function sheen({ path, turn = '', key }, strength) {
  if (!strength) return '';
  const u = 's' + serial++;
  return svg(`<defs><clipPath id="${u}c"><path d="${path}" transform="${turn}" ${key.startsWith('ring') ? 'clip-rule="evenodd"' : ''}/></clipPath><linearGradient id="${u}g"><stop offset="0" stop-color="#fff" stop-opacity="0"/><stop offset=".38" stop-color="#fff" stop-opacity=".25"/><stop offset=".5" stop-color="#fff" stop-opacity=".95"/><stop offset=".62" stop-color="#fff" stop-opacity=".25"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></linearGradient></defs>
<g clip-path="url(#${u}c)" style="opacity:calc(${strength}*var(--lit))"><path class="band" d="M-20 -20H80L-40 440H-140Z" fill="url(#${u}g)"/><path class="band" d="M100 -20H116L-4 440H-20Z" fill="#fff" opacity=".4"/></g>`);
}

// A part, the flat shadow it throws on the layer below, and the light on it.
function raised(part, d, extra = '', shine = 0) {
  const cast = part.path ? layer(d * 0.35, svg(`<path d="${part.path}" transform="translate(2.5 4) ${part.turn || ''}" fill-rule="evenodd" fill="#000"/>`), 'cast') : '';
  return cast + layer(d, svg(drawn(part)) + sheen(part, shine) + extra);
}

const GLINTS = [[24, 52], [277, 12], [30, 236], [274, 234], [272, 391], [160, -16]];
function build(host, cls, rar, type) {
  const pal = paletteOf(cls, type), p = PALETTES[pal], r = RARITIES[rar], [name, cost, target, text] = CLASSES[cls].cards[type], a = CLASSES[cls].art, s = r.shine, up = state.up, own = TYPES[type].junk;
  const foil = r.foil ? svg(`<g class="band" style="opacity:calc(.3*var(--lit))">${Array.from({ length: 9 }, (_, i) => `<path d="M${i * 34 - 150} 20h${i % 3 ? 5 : 14}l-70 240h-${i % 3 ? 5 : 14}z" fill="${i % 2 ? r.hi : '#fff'}"/>`).join('')}</g>`) : '';
  const D = DEPTH, ribbon = RIBBONS[rar], who = PART.target(target === 'All' ? 'many' : 'one', p.text);
  const size = Math.min(31, (cost === null ? 232 : 196) / name.length / 0.43);
  host.innerHTML = `<div class="slot"><div class="card" role="img" aria-label="${name}, ${own ? '' : r.label + ' '}${TYPES[type].label} card${own ? '' : ', ' + p.label}"><div class="rig">
<div class="floor"></div><div class="halo" style="background:${r.c};box-shadow:0 0 26px 10px ${r.c},0 0 70px 22px ${r.c}88"></div>
${svg(drawn(PART.frame(pal)) + (own ? '' : drawn({ ...PART.motif(type, p.accent), key: `motif:${type}:${pal}` })))}
<div class="L win" style="--d:${D.ring};clip-path:path('${holePath(type, 4)}')">${layer(D.artBack - D.ring, svg(drawn(PART.burst(type))))}${layer(D.artFigure - D.ring, type === 'heckle' ? '<img src="art/heckle.webp" alt="" style="left:52px;top:52px;width:204px">' : `<img src="${a.src}" alt="" style="left:${a.x}px;top:${a.y}px;width:${a.w}px">`)}<div class="foil">${foil}</div></div>
${raised(PART.ring(rar, type), D.ring, '', s)}
${raised(PART.rules(pal), D.rules, `<div class="t text">${text}</div>`)}
${raised(PART.strip(pal), D.strip, `<div class="t target" style="color:${p.text}"><svg viewBox="${who.box.join(' ')}" style="width:${who.box[2]}px" aria-hidden="true">${who.svg}</svg>${target}</div>`)}
${raised(PART.plate(pal), D.plate, `<div class="t type" style="color:${p.text}">${TYPES[type].label}</div>`)}
${raised(PART.mark(p.mark), D.mark)}${own ? '' : raised(PART.gem(rar), D.gem, '', s)}
${up ? raised(PART.upgrade(), D.upgrade) : ''}
${raised(PART.ribbon(rar), D.ribbon, `<div class="t name" style="font-size:${size}px;color:${ribbon.ink};${cost === null ? 'left:22px;' : ''}${ribbon.line ? `-webkit-text-stroke:5px ${ribbon.line};paint-order:stroke fill` : ''}">${name}${up ? '+' : ''}</div>`, s * 0.6)}
${cost === null ? '' : raised(PART.badge(pal), D.badge, `<div class="t cost">${cost}</div>`)}
${r.foil ? layer(D.ring + 6, svg(GLINTS.map(([x, y], i) => `<path class="glint" data-x="${x + y * 0.26}" d="M0 -13L2.2 -2.2L13 0L2.2 2.2L0 13L-2.2 2.2L-13 0L-2.2 -2.2Z" transform="translate(${x} ${y}) scale(${i % 2 ? 0.75 : 1.1})" fill="#FFFDF0" stroke="${r.lo}" stroke-width=".6" opacity="0"/>`).join(''))) : ''}
</div></div></div>`;
  const rig = host.querySelector('.rig'), slot = host.querySelector('.slot');
  const card = { rig, r, glints: [...host.querySelectorAll('.glint')], rx: 0, ry: 0, aim: null, left: -9, phase: cards.length * 1.3 };
  const point = e => { const b = slot.getBoundingClientRect(), k = v => Math.max(-1, Math.min(1, v)); card.aim = [k((e.clientX - b.left) / b.width * 2 - 1), k((e.clientY - b.top) / b.height * 2 - 1)]; };
  slot.addEventListener('pointermove', point);
  slot.addEventListener('pointerdown', point);
  for (const end of ['pointerleave', 'pointercancel']) slot.addEventListener(end, () => { card.aim = null; card.left = performance.now() / 1000; });
  cards.push(card);
}
function frame(ms) {
  const t = ms / 1000, max = state.tilt;
  for (const c of cards) {
    let x = 0.42, y = -0.3; // turned a little when motion is off, so depth and light still show
    if (c.aim) [x, y] = c.aim;
    else if (!still.matches) { const w = Math.min(1, Math.max(0, t - c.left - 0.4)); x = Math.sin(t * 0.8 + c.phase) * 0.75 * w; y = Math.sin(t * 1.1 + c.phase * 2) * 0.45 * w; }
    const ease = still.matches ? 1 : 0.13;
    c.ry += (x * max - c.ry) * ease;
    c.rx += (-y * max - c.rx) * ease;
    const sx = Math.sin(c.ry * Math.PI / 180) * state.depth, sy = -Math.sin(c.rx * Math.PI / 180) * state.depth;
    const p = 190 + (c.ry / 16) * 190 - (c.rx / 16) * 60;
    const pulse = still.matches ? 0.8 : 0.78 + 0.22 * Math.sin(t * 2.2 + c.phase) * c.r.foil;
    const set = (k, v) => c.rig.style.setProperty(k, v.toFixed(4));
    set('--rx', c.rx); set('--ry', c.ry); set('--sx', sx); set('--sy', sy); set('--p', p);
    set('--glow', Math.min(1, c.r.halo * state.shine * pulse * 0.8));
    c.rig.style.setProperty('--lit', state.shine);
    for (const g of c.glints) g.setAttribute('opacity', Math.max(0, Math.min(1, (1 - Math.abs(p - g.dataset.x) / 55) * 1.3 * state.shine)).toFixed(3));
  }
  requestAnimationFrame(frame);
}

function draw() {
  cards = [];
  build($('hero'), state.cls, state.rar, state.type);
  const hand = junk() ? [['special', 'scandal'], ['special', 'heckle']] : ['basic', 'enhanced', 'rare'].map(r => [r, state.type]);
  $('hand').innerHTML = hand.map(([r, t]) => `<figure><div></div><figcaption>${junk() ? TYPES[t].label : RARITIES[r].label}</figcaption></figure>`).join('');
  hand.forEach(([r, t], i) => build($('hand').children[i].firstChild, state.cls, r, t));
  fit();
  sheetView();
}

// Cards take the room their row has, up to 390 px for the big one and hand size (180 px) for the small ones.
function fit() {
  const size = (host, count, gap, most) => { const z = Math.min(most, (host.clientWidth - 16 - gap * (count - 1)) / count / 300); for (const s of host.querySelectorAll('.slot')) s.style.setProperty('--z', z.toFixed(3)); };
  size($('hero'), 1, 0, 1.3);
  size($('hand'), 3, 22, 0.6);
}
addEventListener('resize', fit);

// ---- Sheets ---------------------------------------------------------------------------------------------------
const BIG = { frame: 'Outer frame', ring: 'Inner frame', ribbon: 'Name ribbon', rules: 'Rules paper', burst: 'Burst behind the picture' };
const own = () => paletteOf(state.cls, state.type);
const make = id => ({ frame: () => PART.frame(own()), ring: () => PART.ring(state.rar, state.type), ribbon: () => PART.ribbon(state.rar), rules: () => PART.rules(own()), burst: () => PART.burst(state.type) }[id]());
const all = Object.keys(TYPES), plain = all.filter(t => !TYPES[t].junk);
const KINDS = {
  class: { label: 'Class parts', cols: 3, rows: 2, parts: () => [PART.frame(own()), PART.rules(own()), PART.strip(own()), PART.plate(own()), PART.badge(own()), PART.mark(PALETTES[own()].mark)] },
  rarity: { label: 'Rarity parts', cols: 3, rows: 2, parts: () => [...(junk() ? all.filter(t => TYPES[t].junk) : plain).map(t => PART.ring(state.rar, t)), PART.ribbon(state.rar), ...(junk() ? [] : [PART.gem(state.rar)])] },
  type: { label: 'Type parts', cols: 4, rows: 3, parts: () => [...all.map(PART.burst), ...plain.map(t => PART.motif(t)), PART.target('one'), PART.target('many'), PART.upgrade()] },
  one: { label: 'One part, full size', cols: 1, rows: 1, parts: () => [make(state.one)] },
};

function sheet() {
  const k = KINDS[state.kind], parts = k.parts(), tall = state.kind === 'one' && parts[0].box[3] > parts[0].box[2];
  const W = tall ? SHEET_H : SHEET_W, H = tall ? SHEET_W : SHEET_H, cw = W / k.cols, ch = H / k.rows;
  const cells = parts.map((part, i) => {
    const [x, y, w, h] = part.box, s = Math.min((cw - 2 * MARGIN) / w, (ch - 2 * MARGIN) / h), left = (i % k.cols) * cw, top = Math.floor(i / k.cols) * ch;
    return { part, s, left, top, card: [x + w / 2 - cw / 2 / s, y + h / 2 - ch / 2 / s, cw / s, ch / s] };
  });
  const body = cells.map(c => `<g transform="translate(${c.left} ${c.top}) scale(${c.s}) translate(${-c.card[0]} ${-c.card[1]})">${c.part.svg}</g>`).join('');
  return { W, H, cw, ch, k, cells, svg: `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${W} ${H}" width="${W}" height="${H}"><defs>${FILTERS}</defs><rect width="${W}" height="${H}" fill="${KEY}"/>${body}</svg>` };
}

function sheetView() {
  const s = sheet();
  $('view').innerHTML = s.svg + (state.kind === 'one' ? '' : s.cells.map(c => `<b style="left:${c.left / s.W * 100}%;top:${c.top / s.H * 100}%">${c.part.label}</b>`).join(''));
  $('onewrap').hidden = state.kind !== 'one';
  $('reset').hidden = !Object.keys(painted).length;
}

const picture = src => new Promise((ok, no) => { const i = new Image(); i.onload = () => ok(i); i.onerror = () => no(new Error('unreadable image')); i.src = src; });
async function png() {
  const s = sheet(), url = URL.createObjectURL(new Blob([s.svg], { type: 'image/svg+xml' }));
  try {
    const canvas = Object.assign(document.createElement('canvas'), { width: s.W, height: s.H });
    canvas.getContext('2d').drawImage(await picture(url), 0, 0);
    return await new Promise(ok => canvas.toBlob(ok, 'image/png'));
  } finally { URL.revokeObjectURL(url); }
}
const fileName = () => 'crookedile-' + { class: `class-${own()}`, rarity: `rarity-${junk() ? 'none' : state.rar}`, type: 'type-parts', one: { frame: `frame-${own()}`, ring: `inner-frame-${junk() ? 'none' : state.rar}-${state.type}`, ribbon: `ribbon-${junk() ? 'none' : state.rar}`, rules: `rules-${own()}`, burst: `burst-${state.type}` }[state.one] }[state.kind] + '.png';

function prompt() {
  const s = sheet(), one = state.kind === 'one', p = PALETTES[own()], r = RARITIES[state.rar], metal = state.kind === 'rarity' || (one && ['ring', 'ribbon'].includes(state.one));
  const list = s.cells.map((x, i) => `${i + 1}. ${x.part.label}`).join('\n');
  return `Repaint the attached game UI ${one ? 'piece' : 'sprite sheet'} for Crookedile, a satirical Filipino political card game. It is a production asset, not an illustration.

Keep the layout exactly. The image is ${s.W} x ${s.H} pixels. ${one ? `It holds one piece, the ${s.cells[0].part.label}. Keep its size, position and outline.` : `It is an even grid of ${s.k.cols} columns x ${s.k.rows} rows, ${s.cw} x ${Math.round(s.ch)} pixels a cell. Keep every piece in its own cell at the same size, position and outline, with nothing crossing into another cell. Do not draw the grid. Left to right, top to bottom:
${list}${s.cells.length < s.k.cols * s.k.rows ? '\nThe last cell stays empty.' : ''}`}

Style: loud hand-drawn campaign poster, like the attached card mocks: thick, confident, slightly rough ink outlines (${INK}), saturated flat colour with dry-brush streaks and specks, one clear light from the top left. Keep it bold and simple. NOT fantasy metalwork, NOT rivets and bevels, NOT realistic stone or wood.
${metal ? `Rarity: ${r.label.toLowerCase()}. Everything here is built on ${r.c} with ${r.hi} highlights and ${r.lo} shadows, except a paper ribbon, which stays cream. Keep every opening the same shape and leave it empty.` : state.kind === 'type' || (one && state.one === 'burst') ? 'Keep every colour. The decorations, figures and anything drawn in white stay pure white with ink outlines, because the game tints them.' : `Colours (${p.label}): ${p.main} main, ${p.lite} light, ${p.dark} dark, ${p.accent} accent, ${PAPER} paper.`} Leave the middle of every ribbon, strip, plate, badge and paper plain, because the game writes on it.

Background: flat pure magenta ${KEY} everywhere outside the pieces${metal ? ' and inside every opening' : ''}, with no gradient, shadow or glow on it. Front-on, no perspective. No text, letters, numbers, logos or watermarks.`;
}

// Magenta to transparent. How magenta a pixel is sets its alpha, and the pink left on a soft edge is taken back out.
function key(data) {
  for (let i = 0; i < data.length; i += 4) {
    const m = Math.min(data[i], data[i + 2]) - data[i + 1];
    if (m <= 70) continue;
    const a = Math.max(0, 1 - (m - 70) / 130);
    data[i + 3] *= a;
    data[i] = Math.max(data[i + 1], data[i] - m); data[i + 2] = Math.max(data[i + 1], data[i + 2] - m);
  }
}
async function load(file) {
  const url = URL.createObjectURL(file);
  try {
    const img = await picture(url), s = sheet(), W = img.naturalWidth, H = img.naturalHeight, kx = W / s.W, ky = H / s.H;
    const canvas = Object.assign(document.createElement('canvas'), { width: W, height: H }), g = canvas.getContext('2d', { willReadFrequently: true });
    g.drawImage(img, 0, 0);
    const px = g.getImageData(0, 0, W, H), [r, gr, b, a] = px.data;
    if (a > 16 && !(r > 170 && b > 170 && gr < 110)) return say('That image has no magenta or transparent background, so the pieces can’t be cut out. Ask ChatGPT for a flat #FF00FF background and load it again.');
    if (a > 16) key(px.data);
    g.putImageData(px, 0, 0);
    for (const c of s.cells) {
      const cut = Object.assign(document.createElement('canvas'), { width: Math.round(s.cw * kx), height: Math.round(s.ch * ky) });
      cut.getContext('2d').drawImage(canvas, -c.left * kx, -c.top * ky);
      painted[c.part.key] = { href: cut.toDataURL('image/png'), cell: c.card };
    }
    draw();
    say(Math.abs(kx / ky - 1) > 0.03 ? `Loaded, but that image is ${W} × ${H} and the sheet is ${s.W} × ${s.H}, so pieces may sit off centre.` : `Loaded ${s.cells.length === 1 ? 'the piece' : s.cells.length + ' pieces'} onto the cards. They stay until you reload the page.`);
  } catch { say('That file could not be read as an image.'); } finally { URL.revokeObjectURL(url); }
}

// ---- Controls -------------------------------------------------------------------------------------------------
const say = text => { $('say').textContent = text; };
function radios(id, name, options) {
  $(id).insertAdjacentHTML('beforeend', Object.entries(options).map(([k, v]) => `<label class="opt"><input type="radio" name="${name}" id="${name}-${k}" value="${k}"><span>${v.label}</span></label>`).join(''));
  $(id).addEventListener('change', e => { state[name] = e.target.value; sync(); });
}
function sync() {
  const neutral = state.cls === 'neutral';
  if (!CLASSES[state.cls].cards[state.type]) state.type = neutral ? 'scandal' : 'pressure';
  if (neutral !== (state.rar === 'special')) state.rar = neutral ? 'special' : 'rare';
  for (const k of all) $('type-' + k).parentNode.hidden = !CLASSES[state.cls].cards[k];
  for (const k of Object.keys(RARITIES)) $('rar-' + k).parentNode.hidden = neutral !== (k === 'special');
  for (const k of ['cls', 'rar', 'type', 'kind']) $(`${k}-${state[k]}`).checked = true;
  $('up').checked = state.up; $('one').value = state.one;
  for (const k of ['tilt', 'depth', 'shine']) $(k).value = state[k];
  draw();
}
radios('f-cls', 'cls', CLASSES); radios('f-rar', 'rar', RARITIES); radios('f-type', 'type', TYPES); radios('f-kind', 'kind', KINDS);
$('one').innerHTML = Object.entries(BIG).map(([k, v]) => `<option value="${k}">${v}</option>`).join('');
$('one').addEventListener('change', e => { state.one = e.target.value; sheetView(); });
$('up').addEventListener('change', e => { state.up = e.target.checked; draw(); });
for (const k of ['tilt', 'depth', 'shine']) $(k).addEventListener('input', e => { state[k] = +e.target.value; });
$('load').addEventListener('change', async e => { const [file] = e.target.files; if (file) await load(file); e.target.value = ''; });
$('reset').addEventListener('click', () => { for (const k in painted) delete painted[k]; draw(); say(''); });
$('copy').addEventListener('click', async () => { try { await navigator.clipboard.writeText(prompt()); say('Prompt copied.'); } catch { say('The browser blocked copying. Click the page and try again.'); } });

const saver = window.claude?.use ? window.claude.use('downloads') : null;
saver?.then(d => { $('save').hidden = !d; });
$('save').addEventListener('click', async () => {
  try {
    const data = await png(), filename = fileName();
    if (saver) {
      await (await saver).save({ filename, data });
    } else {
      const url = URL.createObjectURL(data);
      Object.assign(document.createElement('a'), { href: url, download: filename }).click();
      setTimeout(() => URL.revokeObjectURL(url), 5000);
    }
    say(`Saved ${filename}.`);
  } catch { say('The file wasn’t saved.'); }
});

window.claude?.hot?.snapshot?.(() => state);
const start = data => { Object.assign(state, data); sync(); requestAnimationFrame(frame); };
window.claude?.hot?.ready ? window.claude.hot.ready(start) : start({});
window.cardLab = { state, sync, png, prompt, load, fileName }; // for exporting sheets from a script
}
