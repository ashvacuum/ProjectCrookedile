// The Crookedile card as separate SVG parts, in the card spec's 300 x 420 units (750 x 1050 px master = x2.5).
// Class owns the frame, plate, banner, badge and paper; rarity owns the inner frame, gem and the trim line laid over
// the plate and banner, so one painted plate serves every rarity; type owns the
// inner frame's outline and icon. Each part is drawn alone, so it can move at its own depth and sit in its own cell
// of a sprite sheet. No text is drawn here: the page (and the game) sets names, costs and rules.
const INK = '#1E1814';

const CLASSES = {
  faith: { label: 'Faith Leader', main: '#5B3422', second: '#D98B48', accent: '#F09C2B', shadow: '#75352B', deep: '#2A160E', paper: '#FBE6C8', ink: '#2A160E', sigil: 'sun',
    art: { src: 'art/faith.webp', x: 12, y: 50, w: 250 }, cards: { pressure: ['Stir the Flock', 1, 'Push Opinion up by 5.'], rhetoric: ['Break Bread', 1, 'Pacify 4. If the target becomes Receptive, draw 1 card.'], policy: ['Open Doors', 2, 'Persistent. Your first Pacify each turn also draws 1 card.'] } },
  nepo: { label: 'Nepo Baby', main: '#5D223C', second: '#C25A79', accent: '#EF992A', shadow: '#462034', deep: '#24101B', paper: '#F3E4CE', ink: '#24101B', sigil: 'crown',
    art: { src: 'art/nepo.webp', x: 58, y: 48, w: 178 }, cards: { pressure: ['I Know a Guy', 1, 'Return the last Rhetoric you played from discard to your hand.'], rhetoric: ['Name Drop', 1, 'Aggravate 3. Draw 1 card.'], policy: ["Old Boys' Club", 2, 'The first Rhetoric you play each turn refunds 1 energy.'] } },
  celebrity: { label: 'Celebrity', main: '#395052', second: '#788C83', accent: '#DF963B', shadow: '#363F4E', deep: '#1B232C', paper: '#F8E4C8', ink: '#1B232C', sigil: 'star',
    art: { src: 'art/celebrity.webp', x: 52, y: 46, w: 196 }, cards: { pressure: ['Soundbite', 0, 'Push Opinion up by 3.'], rhetoric: ['Photo Op', 1, 'Gain 5 Composure. Gain 2 Glamour.'], policy: ['IOU', 1, 'Persistent. Your next card is free; pay its cost next turn.'] } },
  neutral: { label: 'Neutral', main: '#77726A', second: '#9A948A', accent: '#D8423A', shadow: '#2B2926', deep: '#161514', paper: '#EFE9DC', ink: '#1E1B18', sigil: 'news',
    art: { src: 'art/neutral.webp', x: 28, y: 72, w: 246 }, cards: { scandal: ['Leaked Photo', 0, 'Unplayable. When drawn, lose 3 Opinion.'], heckle: ['Heckle', 0, 'Unplayable. Clogs your hand until discarded.'] } },
};

// shine: how strongly light runs over the rarity metal. halo: the glow behind the card. foil: gold lines over the art.
const RARITIES = {
  basic: { label: 'Basic', c: '#A3A9B2', hi: '#DCE1E8', lo: '#626873', shine: 0, halo: 0, foil: 0 },
  enhanced: { label: 'Enhanced', c: '#62B8EC', hi: '#D6F1FF', lo: '#22699A', shine: 0.55, halo: 0.55, foil: 0 },
  rare: { label: 'Rare', c: '#F4C34F', hi: '#FFF6C9', lo: '#A8681A', shine: 1, halo: 1, foil: 1 },
  special: { label: 'Special', c: '#D8423A', hi: '#F39A8C', lo: '#7E1D1C', shine: 0, halo: 0, foil: 0 },
};

const TYPES = {
  pressure: { label: 'Pressure', bannerY: 222, outer: [0,0,100,0,100,86,50,100,0,86], hole: [0,0,100,0,100,84,50,100,0,84],
    icon: '<path d="M3 10v4h3l7 4V6l-7 4H3z"/><path d="M16 9a4 4 0 0 1 0 6"/>' },
  rhetoric: { label: 'Rhetoric', bannerY: 197, outer: [0,0,100,0,100,89,22,89,10,100,10,89,0,89], hole: [0,0,100,0,100,86,22,86,10,97,10,86,0,86],
    icon: '<path d="M4 5h16v10H9l-5 4z"/>' },
  policy: { label: 'Policy', bannerY: 222, outer: [0,0,100,0,100,100,0,100], hole: 'arch',
    icon: '<path d="M6 3h9l4 4v14H6z"/><path d="M14 3v5h5M9 13h7M9 17h7"/>' },
  scandal: { label: 'Scandal', bannerY: 218, outer: [0,0,100,0,100,92,92,99,84,93,75,100,66,93,57,99,48,92,39,100,30,93,21,99,12,92,5,98,0,93], hole: [0,0,100,0,100,88,92,97,84,89,75,99,66,90,57,98,48,89,39,99,30,90,21,98,12,89,5,97,0,90],
    icon: '<path d="M4 5h13v14H6a2 2 0 0 1-2-2z"/><path d="M17 9h3v8a2 2 0 0 1-2 2M7 9h7M7 13h7M7 16h4"/>' },
  heckle: { label: 'Heckle', bannerY: 220, outer: [1,3,26,0,52,2.5,77,0,99,3,100,30,98,55,100,80,98.5,97,74,100,50,97,26,100,1.5,97.5,0,78,2,52,0,28], hole: [2,3,30,0,55,4,80,0,98,4,100,30,96,55,100,80,97,97,70,100,45,95,20,100,3,96,0,70,4,45,0,20],
    icon: '<path d="M13 3L5 14h6l-1 7 8-11h-6z"/>' },
};

const SIGILS = {
  sun: { label: 'Faith Leader sun', svg: '<path d="M4 17a8 8 0 0 1 16 0z"/><path d="M11 3h2v4h-2zM4.2 6.6l1.4-1.4 2.8 2.8-1.4 1.4zM15.6 8l2.8-2.8 1.4 1.4-2.8 2.8zM1 12h4v2H1zM19 12h4v2h-4z"/>' },
  star: { label: 'Celebrity star', svg: '<path d="M12 1l2.6 8.4L23 12l-8.4 2.6L12 23l-2.6-8.4L1 12l8.4-2.6z"/>' },
  crown: { label: 'Nepo Baby crown', svg: '<path d="M3 7l4.5 4L12 4l4.5 7L21 7l-2 11H5z"/><path d="M5 19.5h14V21H5z"/>' },
  news: { label: 'Neutral alarm mark', svg: '<path d="M10.4 3h3.2l-.6 11h-2zM10.4 17h3.2v3.2h-3.2z"/>' },
};

// How far each part floats above (+) or sinks below (-) the card face, in card units at full depth.
const DEPTH = { frame: 0, artBack: -52, artFigure: -20, ring: 9, rules: 5, sigil: 13, gem: 18, plate: 26, banner: 34, upgrade: 30, badge: 44 };

const poly = (pts, x, y, w, h) => pts.reduce((d, v, i) => d + (i % 2 ? ' ' + +(y + v * h / 100).toFixed(2) : (i ? 'L' : 'M') + +(x + v * w / 100).toFixed(2)), '') + 'Z';
const outerPath = (type, grow = 0) => poly(TYPES[type].outer, 9 - grow, 10 - grow, 282 + 2 * grow, 228 + 2 * grow);
// grow widens the opening, so the art behind it always reaches under the inner frame.
function holePath(type, grow = 0) {
  const x = 20 - grow, y = 50 - grow, w = 260 + 2 * grow, h = 176 + 2 * grow, t = TYPES[type].hole;
  if (t !== 'arch') return poly(t, x, y, w, h);
  const rx = w * 0.46, ry = h * 0.3;
  return `M${x} ${y + h}V${y + ry}A${rx} ${ry} 0 0 1 ${x + rx} ${y}H${x + w - rx}A${rx} ${ry} 0 0 1 ${x + w} ${y + ry}V${y + h}Z`;
}
const platePath = 'M15 10H285L294 19V43L285 52H15L6 43V19Z';
const bannerPath = y => `M74 ${y}H226L217 ${y + 15}L226 ${y + 30}H74L83 ${y + 15}Z`;
const metal = (id, r) => `<linearGradient id="${id}" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="${r.hi}"/><stop offset=".22" stop-color="${r.c}"/><stop offset=".5" stop-color="${r.lo}"/><stop offset=".68" stop-color="${r.c}"/><stop offset=".85" stop-color="${r.hi}"/><stop offset="1" stop-color="${r.lo}"/></linearGradient>`;
const down = (id, a, b) => `<linearGradient id="${id}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${a}"/><stop offset="1" stop-color="${b}"/></linearGradient>`;

function tornPath(x, y, w, h, bite) {
  // Fixed wobble, so the paper's edge is the same on every card and in every sheet.
  const n = k => Math.sin(k * 12.9898) * 43758.5453 % 1 * bite, pts = [], step = 9;
  for (let i = 0; i < w; i += step) pts.push([x + i, y + n(i + 1)]);
  for (let i = 0; i < h; i += step) pts.push([x + w + n(i + 401), y + i]);
  for (let i = w; i > 0; i -= step) pts.push([x + i, y + h + n(i + 801)]);
  for (let i = h; i > 0; i -= step) pts.push([x + n(i + 1201), y + i]);
  return 'M' + pts.map(p => p.map(v => v.toFixed(1)).join(' ')).join('L') + 'Z';
}

let serial = 0;
/** One part: {key, label, box: [x, y, w, h] it fills, path: its outline for shadows and light, svg}. */
const PART = {
  frame(cls) {
    const c = CLASSES[cls], u = 'p' + serial++;
    const rays = Array.from({ length: 13 }, (_, i) => { const a = Math.PI * (i / 12 + 1), b = a + 0.12, r = 420; return `M150 262L${(150 + r * Math.cos(a)).toFixed(1)} ${(262 + r * Math.sin(a)).toFixed(1)}L${(150 + r * Math.cos(b)).toFixed(1)} ${(262 + r * Math.sin(b)).toFixed(1)}Z`; }).join('');
    return { key: 'frame:' + cls, label: 'outer frame', box: [0, 0, 300, 420], path: 'M16 0H284A16 16 0 0 1 300 16V404A16 16 0 0 1 284 420H16A16 16 0 0 1 0 404V16A16 16 0 0 1 16 0Z',
      svg: `<defs><linearGradient id="${u}a" x1=".1" y1="0" x2=".7" y2="1"><stop offset="0" stop-color="${c.main}"/><stop offset="1" stop-color="${c.shadow}"/></linearGradient><pattern id="${u}b" width="7" height="7" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><circle cx="3.5" cy="3.5" r="1.5" fill="${c.deep}"/></pattern><clipPath id="${u}c"><rect x="4" y="4" width="292" height="412" rx="12"/></clipPath></defs>
<rect width="300" height="420" rx="16" fill="${INK}"/><g clip-path="url(#${u}c)"><rect width="300" height="420" fill="url(#${u}a)"/><path d="${rays}" fill="${c.second}" opacity=".32"/><path d="M0 420V330L300 250V420Z" fill="url(#${u}b)" opacity=".5"/></g>
<rect x="6.5" y="6.5" width="287" height="407" rx="10" fill="none" stroke="${c.accent}" stroke-width="1.6"/><path d="M5 60V17A12 12 0 0 1 17 5H120" fill="none" stroke="#fff" stroke-opacity=".45" stroke-width="2" stroke-linecap="round"/>` };
  },
  ring(rar, type) {
    const r = RARITIES[rar], u = 'p' + serial++, d = outerPath(type) + holePath(type);
    return { key: `ring:${rar}:${type}`, label: `${TYPES[type].label} inner frame`, box: [7, 8, 286, 232], path: d,
      svg: `<defs>${metal(u, r)}</defs><path d="${d}" fill="url(#${u})" fill-rule="evenodd" stroke="${INK}" stroke-width="3" stroke-linejoin="round"/><path d="${holePath(type, 3)}" fill="none" stroke="${r.hi}" stroke-opacity=".8" stroke-width="1.2" stroke-linejoin="round"/>` };
  },
  rules(cls) {
    const c = CLASSES[cls], d = tornPath(11, 256, 278, 151, 1.6);
    return { key: 'rules:' + cls, label: 'rules paper', box: [8, 253, 284, 157], path: d,
      svg: `<path d="${d}" fill="${c.paper}" stroke="${INK}" stroke-width="3" stroke-linejoin="round"/><path d="${tornPath(16, 261, 268, 141, 1.2)}" fill="none" stroke="${c.second}" stroke-opacity=".5" stroke-width="1.2"/><path d="M22 268H278" stroke="#fff" stroke-opacity=".6" stroke-width="2"/>` };
  },
  plate(cls) {
    const c = CLASSES[cls], u = 'p' + serial++;
    return { key: 'plate:' + cls, label: 'name plate', box: [4, 8, 292, 46], path: platePath,
      svg: `<defs>${down(u, c.shadow, c.deep)}</defs><path d="${platePath}" fill="url(#${u})" stroke="${INK}" stroke-width="3" stroke-linejoin="round"/><path d="M19 17.5H281" stroke="#fff" stroke-opacity=".28" stroke-width="2.4" stroke-linecap="round"/>` };
  },
  banner(cls, type) {
    const c = CLASSES[cls], y = TYPES[type].bannerY, u = 'p' + serial++;
    return { key: 'banner:' + cls, label: 'type banner', box: [71, y - 3, 158, 36], path: bannerPath(y),
      svg: `<defs>${down(u, c.main, c.deep)}</defs><path d="${bannerPath(y)}" fill="url(#${u})" stroke="${INK}" stroke-width="3" stroke-linejoin="round"/>` };
  },
  badge(cls) {
    const c = CLASSES[cls], u = 'p' + serial++;
    return { key: 'badge:' + cls, label: 'cost badge', box: [-10, -10, 54, 54], path: 'M42 17A25 25 0 1 1 -8 17A25 25 0 1 1 42 17Z',
      svg: `<defs>${down(u, c.main, c.deep)}</defs><circle cx="17" cy="17" r="25" fill="${INK}"/><circle cx="17" cy="17" r="21" fill="url(#${u})" stroke="${c.accent}" stroke-width="3.4"/><path d="M3.5 8.5A16 16 0 0 1 17 1.5" fill="none" stroke="#fff" stroke-opacity=".6" stroke-width="2.4" stroke-linecap="round"/>` };
  },
  upgrade() {
    const d = 'M257 -9H287V27L272 19L257 27Z';
    return { key: 'upgrade', label: 'upgrade tab', box: [255, -11, 34, 41], path: d,
      svg: `<path d="${d}" fill="#7CD992" stroke="${INK}" stroke-width="3" stroke-linejoin="round"/><path d="M272 -4V13M263.5 4.5H280.5" stroke="#10301A" stroke-width="4"/><path d="M260.5 -5.5V18" stroke="#fff" stroke-opacity=".55" stroke-width="2"/>` };
  },
  // A shape per rarity, so rarity still reads without colour: stud, diamond, cut gem.
  gem(rar) {
    const r = RARITIES[rar], u = 'p' + serial++;
    const [d, cuts] = { enhanced: ['M150 395L162 408L150 421L138 408Z', 'M138 408H162M150 395V421'], rare: ['M141 396H159L167 406L150 424L133 406Z', 'M133 406H167M141 396L145 406L150 424L155 406L159 396'] }[rar] || ['M159 408A9 9 0 1 1 141 408A9 9 0 1 1 159 408Z', 'M145 405A6 6 0 0 1 150 402'];
    return { key: 'gem:' + rar, label: r.label + ' gem', box: [130, 392, 40, 34], path: d,
      svg: `<defs>${metal(u, r)}</defs><path d="${d}" fill="url(#${u})" stroke="${INK}" stroke-width="3" stroke-linejoin="round"/><path d="${cuts}" fill="none" stroke="${rar === 'basic' || rar === 'special' ? r.hi : INK}" stroke-opacity=".55" stroke-width="1.2"/>` };
  },
  sigil(cls) {
    const c = CLASSES[cls], s = SIGILS[c.sigil];
    return { key: 'sigil:' + c.sigil, label: s.label, box: [15, 375, 30, 30], path: 'M43.5 390A13.5 13.5 0 1 1 16.5 390A13.5 13.5 0 1 1 43.5 390Z',
      svg: `<circle cx="30" cy="390" r="13" fill="${c.deep}" stroke="${INK}" stroke-width="1.5"/><g transform="translate(21 381) scale(.75)" fill="${c.accent}">${s.svg}</g>` };
  },
  icon(type, colour = '#F4F1EA') {
    return { key: 'icon:' + type, label: TYPES[type].label + ' icon', box: [0, 0, 24, 24], path: '', svg: `<g fill="none" stroke="${colour}" stroke-width="2.2" stroke-linejoin="round" stroke-linecap="round">${TYPES[type].icon}</g>` };
  },
};

/** The rarity-coloured line on the name plate and the type banner. */
const TRIM = {
  plate: r => `<path d="M17 14H283L290 21V41L283 48H17L10 41V21Z" fill="none" stroke="${r.c}" stroke-width="1.8"/>`,
  banner: (r, y) => `<path d="M82 ${y + 4}H218L211.5 ${y + 15}L218 ${y + 26}H82L88.5 ${y + 15}Z" fill="none" stroke="${r.c}" stroke-width="1.8" stroke-linejoin="round"/>`,
};

/** The painted backdrop behind the figure: a comic burst in the class colours, wider than the window so it can slide. */
function backdrop(cls) {
  const c = CLASSES[cls], u = 'p' + serial++;
  const rays = Array.from({ length: 16 }, (_, i) => { const a = i * Math.PI / 8, b = a + Math.PI / 16; return `M150 150L${(150 + 300 * Math.cos(a)).toFixed(1)} ${(150 + 300 * Math.sin(a)).toFixed(1)}L${(150 + 300 * Math.cos(b)).toFixed(1)} ${(150 + 300 * Math.sin(b)).toFixed(1)}Z`; }).join('');
  return `<defs><radialGradient id="${u}" cx="150" cy="140" r="190" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="${c.accent}"/><stop offset=".55" stop-color="${c.second}"/><stop offset="1" stop-color="${c.main}"/></radialGradient><pattern id="${u}d" width="8" height="8" patternUnits="userSpaceOnUse" patternTransform="rotate(30)"><circle cx="4" cy="4" r="1.7" fill="${c.deep}"/></pattern></defs><rect x="-30" y="10" width="360" height="260" fill="url(#${u})"/><path d="${rays}" fill="${c.paper}" opacity=".34"/><path d="M-30 270V190L330 120V270Z" fill="url(#${u}d)" opacity=".35"/>`;
}
