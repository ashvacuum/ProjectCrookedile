// The Crookedile card as separate SVG parts, in the card spec's 300 x 420 units (750 x 1050 px master = x2.5).
// The look is the poster mocks' (docs/design/crookedile-style-g2-*.png). A palette (the card's class, or Heckle or
// Scandal) owns the frame, target strip, type plate, cost badge, rules paper and mark; rarity owns the name ribbon, the
// inner frame's metal and the gem; type owns the inner frame's outline, the decorations and the burst behind the picture.
// Each part is drawn alone, so it can move at its own depth and sit in its own cell of a sprite sheet. No text is drawn
// here: the page (and the game) sets names, costs, targets and rules.
const INK = '#1B1411', PAPER = '#FBE9CB';

// accent tints the type's decorations. Heckle and Scandal draw their own decorations into their frame.
const PALETTES = {
  faith: { label: 'Faith Leader', main: '#94502A', dark: '#54290F', lite: '#CC7F3E', accent: '#FFB83D', plate: '#5C3018', text: '#FBE6C8', mark: 'faith' },
  nepo: { label: 'Nepo Baby', main: '#9C2A58', dark: '#571534', lite: '#D4517F', accent: '#FFB03D', plate: '#651A3A', text: '#F9E4CE', mark: 'nepo' },
  celebrity: { label: 'Celebrity', main: '#33747A', dark: '#1B4550', lite: '#6FB0AC', accent: '#F6B354', plate: '#23525B', text: '#F8E4C8', mark: 'celebrity' },
  neutral: { label: 'No class', main: '#77726A', dark: '#2B2926', lite: '#A39D92', accent: '#D8423A', plate: '#3A3733', text: '#EFE9DC', mark: 'neutral' },
  heckle: { label: 'Heckle', main: '#F2B21E', dark: '#B97508', lite: '#FFD75A', accent: '#F2B21E', plate: '#1F1814', deep: '#0F0B09', text: '#FFD75A', mark: 'neutral', badge: INK, line: '#C98A10' },
  scandal: { label: 'Scandal', main: '#6B3183', dark: '#3A1650', lite: '#9A57B5', accent: '#E9DFCB', plate: '#421A58', text: '#FCEBCB', mark: 'neutral' },
};
const MARKS = {
  faith: { deep: '#3B1D10', accent: '#F5A52F', svg: '<path d="M4 17a8 8 0 0 1 16 0z"/><path d="M11 3h2v4h-2zM4.2 6.6l1.4-1.4 2.8 2.8-1.4 1.4zM15.6 8l2.8-2.8 1.4 1.4-2.8 2.8zM1 12h4v2H1zM19 12h4v2h-4z"/>' },
  nepo: { deep: '#4A1530', accent: '#F5A52F', svg: '<path d="M3 7l4.5 4L12 4l4.5 7L21 7l-2 11H5z"/><path d="M5 19.5h14V21H5z"/>' },
  celebrity: { deep: '#1B3A3E', accent: '#F2B45C', svg: '<path d="M12 1l2.6 8.4L23 12l-8.4 2.6L12 23l-2.6-8.4L1 12l8.4-2.6z"/>' },
  neutral: { deep: '#2B2926', accent: '#E2493F', svg: '<path d="M10.4 3h3.2l-.6 11h-2zM10.4 17h3.2v3.2h-3.2z"/>' },
};
// shine: how strongly light runs over the rarity metal. halo: the glow behind the card. foil: gold lines over the art.
const RARITIES = {
  basic: { label: 'Basic', c: '#8C919C', hi: '#E4E7EC', lo: '#4A4E58', shine: 0, halo: 0, foil: 0 },
  enhanced: { label: 'Enhanced', c: '#2F86DC', hi: '#B9E0FF', lo: '#123F7C', shine: 0.55, halo: 0.55, foil: 0 },
  rare: { label: 'Rare', c: '#E3A02B', hi: '#FFF0B4', lo: '#8A4D0C', shine: 1, halo: 1, foil: 1 },
  special: { label: 'No rarity', c: '#4A413A', hi: '#A3978A', lo: '#241C18', shine: 0, halo: 0, foil: 0 }, // Heckles and Scandals: plain, with no gem
};
// o and h: the inner frame's outline and opening, in percent of its box.
const TYPES = {
  pressure: { label: 'Pressure', burst: ['#C9232C', '#F7D9A0'], o: [4,0,96,0,100,4,100,86,50,100,0,86,0,4], h: [3,0,97,0,100,4,100,84,50,97.5,0,84,0,4] },
  rhetoric: { label: 'Rhetoric', burst: ['#1F8C8A', '#F5E6BE'], o: [4,0,96,0,100,4,100,90,25,90,10,104,12,90,0,90,0,4], h: [3,0,97,0,100,4,100,89,23,89,11.5,99.5,13.5,89,0,89,0,4] },
  policy: { label: 'Policy', burst: ['#2B4E9E', '#F3CE74'], o: [0,0,100,0,100,95,0,95], h: 'arch' },
  heckle: { label: 'Heckle', burst: ['#F4B928', '#FFF0BE'], junk: true, o: [1,3,26,0,52,2.5,77,0,99,3,100,30,98,55,100,80,98.5,95,74,98,50,95,26,98,1.5,95.5,0,78,2,52,0,28], h: [2,3,30,0,55,3,80,0,98,4,100,30,97,55,100,80,97,95,70,98,45,94,20,98,3,94,0,70,3,45,0,20] },
  scandal: { label: 'Scandal', burst: ['#7A3A95', '#E3C4E4'], junk: true, o: [3,0,97,0,100,4,100,90,92,97,84,90,75,98,66,90,57,98,48,90,39,98,30,90,21,98,12,90,5,97,0,90,0,4], h: [3,0,97,0,100,4,100,87,92,94.5,84,87,75,95.5,66,87,57,95.5,48,87,39,95.5,30,87,21,95.5,12,87,5,94.5,0,87,0,4] },
};
/** Whose colours a card wears: its own for a Heckle or Scandal, its class's for the rest. */
const paletteOf = (cls, type) => TYPES[type].junk ? type : cls;

// Sample cards for the page. A cost of null is a card that can't be played: it has no badge.
const CLASSES = {
  faith: { label: 'Faith Leader', art: { src: 'art/faith.webp', x: 30, y: 50, w: 232 }, cards: { pressure: ['Burning Conviction', 2, 'All', 'Sway 8 to each Hostile enemy, then remove their Guilt.'], rhetoric: ['Laying On of Hands', 1, '1 Target', 'Soothe 3. Sway 3. If it turns Receptive: Draw 1'], policy: ['Open Doors', 2, 'Self', 'Your first Soothe each turn also draws 1 card.'] } },
  nepo: { label: 'Nepo Baby', art: { src: 'art/nepo.webp', x: 44, y: 52, w: 206 }, cards: { pressure: ['I Know a Guy', 1, 'Self', 'Return the last Rhetoric you played to your hand.'], rhetoric: ['Name Drop', 1, '1 Target', 'Aggravate 3. Draw 1 card.'], policy: ["Old Boys' Club", 2, 'Self', 'The first Rhetoric you play each turn refunds 1 Energy.'] } },
  celebrity: { label: 'Celebrity', art: { src: 'art/celebrity.webp', x: 40, y: 42, w: 220 }, cards: { pressure: ['Soundbite', 0, '1 Target', 'Sway 3.'], rhetoric: ['Photo Op', 1, 'Self', 'Gain 5 Composure. Gain 2 Glamour.'], policy: ['IOU', 1, 'Self', 'Your next card is free; pay its cost next turn.'] } },
  neutral: { label: 'Heckle and Scandal', art: { src: 'art/neutral.webp', x: 30, y: 76, w: 240 }, cards: { scandal: ['Leaked Photo', null, 'Self', 'If discarded at turn end: Lose 3 Opinion.'], heckle: ['Self Pity', 1, 'Self', 'If discarded at turn end: Lose 1 Resolve. Exhaust'] } },
};

// How far each part floats above (+) or sinks below (-) the card face, in card units at full depth.
const DEPTH = { frame: 0, artBack: -52, artFigure: -20, ring: 9, rules: 5, mark: 13, gem: 18, strip: 20, plate: 20, upgrade: 22, ribbon: 26, badge: 44 };

// What makes it look hand made: ink edges wobble (ink, inkfine), and paint has dry streaks and specks (brush, speck).
const FILTERS = `<filter id="ink" x="-10%" y="-20%" width="120%" height="140%"><feTurbulence type="fractalNoise" baseFrequency=".035" numOctaves="2" seed="4"/><feDisplacementMap in="SourceGraphic" scale="3.2" xChannelSelector="R" yChannelSelector="G"/></filter><filter id="inkfine" x="-10%" y="-20%" width="120%" height="140%"><feTurbulence type="fractalNoise" baseFrequency=".07" numOctaves="2" seed="9"/><feDisplacementMap in="SourceGraphic" scale="2.4" xChannelSelector="R" yChannelSelector="G"/></filter><filter id="brush" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency=".012 .16" numOctaves="4" seed="7"/><feColorMatrix values="0 0 0 0 0  0 0 0 0 0  0 0 0 0 0  0 9 0 0 -4.9"/><feComposite in="SourceGraphic" operator="in"/></filter><filter id="speck" x="0" y="0" width="100%" height="100%"><feTurbulence type="fractalNoise" baseFrequency=".32" numOctaves="2" seed="21"/><feColorMatrix values="0 0 0 0 0  0 0 0 0 0  0 0 0 0 0  0 14 0 0 -9.6"/><feComposite in="SourceGraphic" operator="in"/></filter>`;

let serial = 0;
const rnd = seed => () => (seed = (seed * 16807) % 2147483647) / 2147483647;
const poly = (pts, x, y, w, h) => pts.reduce((d, v, i) => d + (i % 2 ? ' ' + (y + v * h / 100).toFixed(1) : (i ? 'L' : 'M') + (x + v * w / 100).toFixed(1)), '') + 'Z';
const BODY = 'M22 3H280L297 20V402L280 417H20L3 401V22Z';
const outerPath = type => poly(TYPES[type].o, 13, 37, 274, 210);
// grow widens the opening, so the picture behind it always reaches under the inner frame.
function holePath(type, grow = 0) {
  const x = 22 - grow, y = 46 - grow, w = 256 + 2 * grow, h = 192 + 2 * grow, t = TYPES[type].h;
  if (t !== 'arch') return poly(t, x, y, w, h);
  const r = h * 0.3, b = y + h * 0.945;
  return `M${x} ${b}V${y + r}C${x} ${y + 12} ${x + 60} ${y} ${x + w / 2} ${y}S${x + w} ${y + 12} ${x + w} ${y + r}V${b}Z`;
}
const barPath = (x, y, w, h) => `M${x + h / 2} ${y}H${x + w - h / 2}L${x + w} ${y + h / 2}L${x + w - h / 2} ${y + h}H${x + h / 2}L${x} ${y + h / 2}Z`;
const octagon = (x, y, r) => { const c = r * 0.42; return `M${x - c} ${y - r}H${x + c}L${x + r} ${y - c}V${y + c}L${x + c} ${y + r}H${x - c}L${x - r} ${y + c}V${y - c}Z`; };
const metal = (id, r) => `<linearGradient id="${id}" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="${r.hi}"/><stop offset=".2" stop-color="${r.c}"/><stop offset=".48" stop-color="${r.lo}"/><stop offset=".66" stop-color="${r.c}"/><stop offset=".84" stop-color="${r.hi}"/><stop offset="1" stop-color="${r.c}"/></linearGradient>`;

// ---- Decorations ----------------------------------------------------------------------------------------------
const zig = (x, y, dx, dy, n, a, seed) => { const r = rnd(seed); let d = `M${x} ${y}`; for (let i = 1; i <= n; i++) d += `L${(x + dx * i / n + (dy ? (i % 2 ? a : -a * r()) : 0)).toFixed(1)} ${(y + dy * i / n + (dx ? (i % 2 ? a : -a * r()) : 0)).toFixed(1)}`; return d; };
const bolt = (x, y, s, rot) => `<path transform="translate(${x} ${y}) rotate(${rot}) scale(${s})" d="M4 -14L-6 2H0L-5 15L8 -3H1L7 -14Z"/>`;
const crown = (x, y, s, rot) => `<path transform="translate(${x} ${y}) rotate(${rot}) scale(${s})" d="M-11 7L-13 -6L-5 1L0 -9L5 1L13 -6L11 7Z" fill="none" stroke-width="2.6"/>`;
const cross = (x, y, s, rot = 0) => `<path transform="translate(${x} ${y}) rotate(${rot}) scale(${s})" d="M-6 -7L6 6M6 -7L-7 7" fill="none" stroke-width="3.6"/>`;
const leaf = (x, y, s, rot) => `<g transform="translate(${x} ${y}) rotate(${rot}) scale(${s})"><path d="M0 18C-2 6 -1 -6 3 -18" fill="none" stroke-width="1.8"/>${[-14, -7, 0, 7, 13].map((v, i) => `<path d="M${1 - i * .4} ${v}c-9 -1 -11 -6 -11 -9c6 0 10 3 11 9zM${1 - i * .4} ${v}c8 -2 9 -7 9 -10c-5 1 -9 4 -9 10z" stroke="none"/>`).join('')}</g>`;
/** What a type draws on the frame, in the palette's accent; the game tints a white one. Heckle's and Scandal's are fixed. */
const MOTIF = {
  pressure: colour => `<g fill="${colour}" stroke="${INK}" stroke-width="1.2" stroke-linejoin="round">${bolt(33, 252, 1.05, 24)}${bolt(267, 252, 1.05, -24)}</g><path d="M8 236L16 262L9 276L15 300L9 318M292 236L284 262L291 276L285 300L291 318M8 344L13 372L22 384M292 344L287 372L278 384" stroke="${colour}" stroke-width="2.4" fill="none" stroke-linejoin="round"/><path d="M14 246L22 250L13 256ZM286 246L278 250L287 256ZM46 409L60 402L66 410ZM254 409L240 402L234 410Z" fill="${colour}"/>`,
  rhetoric: colour => `<g fill="none" stroke="${colour}" stroke-width="2.6" stroke-linecap="round"><path d="M12 330C5 314 18 306 12 290S10 262 26 258S44 246 34 242S20 252 30 254M288 330C295 314 282 306 288 290S290 262 274 258S256 246 266 242S280 252 270 254M13 346C10 360 18 368 12 380M287 346C290 360 282 368 288 380"/></g><g fill="${colour}"><circle cx="46" cy="256" r="2.6"/><circle cx="254" cy="256" r="2.6"/><circle cx="12" cy="338" r="2.2"/><circle cx="288" cy="338" r="2.2"/></g>`,
  policy: colour => `<g fill="${colour}" stroke="${colour}">${leaf(24, 256, .95, -34)}${leaf(276, 256, .95, 34)}</g><path d="M11 284V374M289 284V374M15.5 296V362M284.5 296V362" stroke="${colour}" stroke-width="2"/>`,
  heckle: () => `<g fill="${INK}"><path d="${zig(0, 236, 0, 186, 13, 12, 5)}L-4 422V236Z"/><path d="${zig(300, 236, 0, 186, 13, -12, 8)}L304 422V236Z"/><path d="${zig(2, 420, 296, 0, 17, -11, 13)}L298 426H2Z"/><path d="${zig(2, 1, 296, 0, 19, 9, 17)}L298 -4H2Z"/></g><g stroke="${INK}" stroke-linecap="round" stroke-linejoin="round">${cross(31, 253, 1.05, 8)}${cross(48, 246, .5, 20)}${crown(270, 252, .95, 9)}${cross(56, 402, .8, -12)}${cross(246, 401, .7, 14)}</g>`,
  scandal: () => { const b = (x, y, w, rot, n) => `<g transform="translate(${x} ${y}) rotate(${rot})"><path d="M-3 -8L${w * .3} -10L${w + 3} -7L${w + 1} 9L${w * .55} 7L-4 10Z" fill="#EADFC9" stroke="${INK}" stroke-width="1.6"/><path d="M2 -3H${w - 3}M2 2.5H${w * n}" stroke="${INK}" stroke-width="3"/></g>`; return b(16, 252, 34, -18, .6) + b(252, 246, 34, 14, .8) + b(9, 292, 32, 94, .7) + b(293, 306, 34, 86, .5) + b(8, 350, 24, 84, .9) + b(48, 405, 20, -6, .5) + b(234, 404, 20, 7, .8); },
};
const star = (x, y, s) => `<path transform="translate(${x} ${y}) scale(${s})" d="M0 -9L2.4 -2.8L9 -2.4L4 2L5.6 8.5L0 5L-5.6 8.5L-4 2L-9 -2.4L-2.4 -2.8Z"/>`;
/** The name's ribbon, at the top edge, each rarity its own. ink and line colour the name; edge is the outline light runs over. */
const TILT = 'rotate(-1.8 172 16)';
const RIBBONS = {
  basic: { ink: INK, edge: 'M14 -3L60 -5L130 -3L200 -5L283 -3L293 16L284 36L210 34L140 37L60 35L10 37Z', svg: () => `<g filter="url(#ink)"><path d="M14 -3L60 -5L130 -3L200 -5L283 -3L290 3L285 9L293 16L287 23L291 31L284 36L210 34L140 37L60 35L10 37L16 26L8 16L15 7Z" fill="#F6E8CF" stroke="${INK}" stroke-width="3.6" stroke-linejoin="round"/></g><g filter="url(#inkfine)"><path d="M54 2.5H280M54 30H280" stroke="${RARITIES.basic.c}" stroke-width="2"/><g fill="${RARITIES.basic.c}" stroke="${INK}" stroke-width="1.6"><circle cx="278" cy="16.5" r="4"/></g></g>` },
  enhanced: { ink: '#FFF6E2', line: '#0C2A57', edge: 'M6 -4C60 -9 110 -1 160 -5S250 -8 291 -5V36C250 33 206 40 160 36S60 33 6 38Z', svg: () => `<defs><linearGradient id="ne" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#5DB0F4"/><stop offset=".45" stop-color="#2A7AD0"/><stop offset="1" stop-color="#164C94"/></linearGradient></defs><g filter="url(#ink)"><path d="M262 30L303 46L296 31L305 18L284 8Z" fill="#123F7C" stroke="${INK}" stroke-width="3.2" stroke-linejoin="round"/><path d="M6 -4C60 -9 110 -1 160 -5S250 -8 291 -5V36C250 33 206 40 160 36S60 33 6 38Z" fill="url(#ne)" stroke="${INK}" stroke-width="3.8" stroke-linejoin="round"/></g><g filter="url(#inkfine)" fill="none"><path d="M12 1.5C60 -3 110 5 160 1S250 -2 286 1" stroke="#CDEBFF" stroke-width="2.2"/><path d="M12 31C60 27 110 34 160 30S250 27 286 30" stroke="#8CCBFA" stroke-width="1.8"/></g><g fill="#CDEBFF" stroke="${INK}" stroke-width="1.4"><path d="M279 8L286 15.5L279 23L272 15.5Z"/></g>` },
  rare: { ink: INK, edge: 'M4 -6L44 -9L58 -14L74 -9L150 -11L160 -16L172 -20L184 -16L194 -11L262 -9L277 -14L290 -8L297 15L290 38L276 42L262 37L190 39L172 44L154 39L74 37L58 42L44 37L4 38Z', svg: () => { const rays = Array.from({ length: 26 }, (_, k) => { const a = Math.PI * k / 13; return `M172 16L${(172 + 260 * Math.cos(a)).toFixed(1)} ${(16 + 260 * Math.sin(a)).toFixed(1)}L${(172 + 260 * Math.cos(a + .11)).toFixed(1)} ${(16 + 260 * Math.sin(a + .11)).toFixed(1)}Z`; }).join('');
    const d = 'M4 -6L44 -9L58 -14L74 -9L150 -11L160 -16L172 -20L184 -16L194 -11L262 -9L277 -14L290 -8L297 15L290 38L276 42L262 37L190 39L172 44L154 39L74 37L58 42L44 37L4 38Z';
    return `<defs><linearGradient id="nr" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#FFE9A0"/><stop offset=".3" stop-color="#F1B233"/><stop offset=".52" stop-color="#FFF1B8"/><stop offset=".7" stop-color="#EFA92A"/><stop offset="1" stop-color="#C67A17"/></linearGradient><clipPath id="nrc"><path d="${d}" transform="translate(150 14) scale(.982 .92) translate(-150 -14)"/></clipPath></defs><g filter="url(#ink)"><path d="M258 32L301 53L297 36L309 22L286 6Z" fill="#8A4D0C" stroke="${INK}" stroke-width="3.2" stroke-linejoin="round"/><path d="${d}" fill="url(#nr)" stroke="${INK}" stroke-width="4" stroke-linejoin="round"/></g><g clip-path="url(#nrc)"><path d="${rays}" fill="#FFF7D2" opacity=".5"/></g><g filter="url(#inkfine)" fill="none"><path d="M12 -1L46 -4L58 -8L72 -4L152 -6L172 -14L192 -6L264 -4L277 -8L286 -4L291 15L286 33L276 36L262 32L188 34L172 38L156 34L72 32L58 36L46 32L12 33" stroke="#8A4D0C" stroke-width="1.8"/></g><g fill="#FFFBE6" stroke="${INK}" stroke-width="1.5" stroke-linejoin="round">${star(277, 15, 1)}</g>`; } },
  special: { ink: INK, edge: 'M0 -4L36 -9L144 -8L208 -10L302 -9L304 8L302 28L258 37L150 46L60 39L12 45L-4 33Z', svg: () => `<g filter="url(#ink)"><path d="M0 -4L36 -9L30 -14L84 -9L92 -15L144 -8L200 -14L208 -7L264 -13L302 -9L292 -1L304 8L291 15L302 28L288 31L297 42L258 37L250 45L198 38L150 46L96 38L70 47L60 39L12 45L18 36L-4 33L10 22Z" fill="${INK}"/><path d="M10 0L42 -3L38 -7L90 -4L140 -5L196 -9L262 -9L288 -5L281 2L291 9L279 15L288 24L276 26L283 33L254 31L198 32L148 37L96 31L66 37L26 37L32 30L12 28L22 21Z" fill="#FFF3D6"/></g>` },
};

// ---- Parts ----------------------------------------------------------------------------------------------------
/** One part: {key, label, box: [x, y, w, h] it fills, path: its outline for shadows and light, svg}. */
const bar = (key, label, p, box, x, y, w, h) => { const u = 'p' + serial++;
  return { key, label, box, path: barPath(x - 3, y - 3, w + 6, h + 6), svg: `<defs><linearGradient id="${u}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${p.plate}"/><stop offset="1" stop-color="${p.deep || p.dark}"/></linearGradient></defs><g filter="url(#inkfine)"><path d="${barPath(x - 3, y - 3, w + 6, h + 6)}" fill="${INK}" stroke="${INK}" stroke-width="2.4" stroke-linejoin="round"/><path d="${barPath(x, y, w, h)}" fill="url(#${u})" stroke="#FCEBCB" stroke-width="1.7" stroke-linejoin="round"/></g>` }; };
const PART = {
  frame(pal) {
    const p = PALETTES[pal], u = 'p' + serial++, junk = TYPES[pal];
    return { key: 'frame:' + pal, label: 'outer frame', box: [-4, -4, 308, 432], path: BODY,
      svg: `<defs><linearGradient id="${u}" x1="0" y1="0" x2=".35" y2="1"><stop offset="0" stop-color="${p.lite}"/><stop offset=".3" stop-color="${p.main}"/><stop offset="1" stop-color="${p.dark}"/></linearGradient><clipPath id="${u}c"><path d="${BODY}" transform="translate(150 210) scale(.972 .98) translate(-150 -210)"/></clipPath></defs>
<g filter="url(#ink)"><path d="${BODY}" transform="translate(0 4)" fill="${INK}" stroke="${INK}" stroke-width="5" stroke-linejoin="round"/><path d="${BODY}" fill="url(#${u})" stroke="${INK}" stroke-width="5" stroke-linejoin="round"/></g>
<g clip-path="url(#${u}c)"><rect width="300" height="420" fill="${p.lite}" opacity=".75" filter="url(#brush)" transform="rotate(-9 150 210) scale(1.15) translate(-20 -20)"/><rect width="300" height="420" fill="${INK}" opacity=".4" filter="url(#speck)"/>${junk ? `<g filter="url(#inkfine)">${MOTIF[pal]()}</g>` : ''}</g>
${pal === 'heckle' ? '' : `<path d="M25 8.5H277L291.5 23V398L277 411.5H23L8.5 398V24Z" filter="url(#inkfine)" fill="none" stroke="${p.accent}" stroke-width="1.8" opacity="${junk ? 0.55 : 0.95}"/>`}` };
  },
  motif(type, colour = '#fff') {
    return { key: 'motif:' + type, label: TYPES[type].label + ' decorations', box: [0, 230, 300, 186], path: '', svg: `<g filter="url(#inkfine)">${MOTIF[type](colour)}</g>` };
  },
  ring(rar, type) {
    const r = RARITIES[rar], u = 'p' + serial++, d = outerPath(type) + holePath(type);
    return { key: `ring:${rar}:${type}`, label: `${TYPES[type].label} inner frame`, box: [8, 32, 284, 230], path: d,
      svg: `<defs>${metal(u, r)}<clipPath id="${u}c"><path d="${d}" clip-rule="evenodd"/></clipPath></defs><g filter="url(#inkfine)"><path d="${d}" fill="url(#${u})" fill-rule="evenodd" stroke="${INK}" stroke-width="3.6" stroke-linejoin="round"/><g clip-path="url(#${u}c)"><g transform="rotate(-52 150 130)"><rect x="-60" y="-60" width="420" height="400" fill="${r.hi}" opacity=".5" filter="url(#brush)"/></g></g><path d="${holePath(type, 3)}" fill="none" stroke="${r.hi}" stroke-width="1.3" stroke-linejoin="round" opacity=".9"/></g>` };
  },
  rules(pal) {
    const d = 'M30 262L268 260L281 272L279 372L268 385L33 386L20 373L21 273Z', u = 'p' + serial++, p = PALETTES[pal];
    return { key: 'rules:' + pal, label: 'rules paper', box: [14, 254, 273, 138], path: d,
      svg: `<defs><clipPath id="${u}"><path d="${d}"/></clipPath></defs><g filter="url(#ink)"><path d="${d}" fill="${PAPER}" stroke="${INK}" stroke-width="3.6" stroke-linejoin="round"/></g><g clip-path="url(#${u})"><g transform="rotate(-32 150 320)"><rect x="-20" y="180" width="340" height="290" fill="#D9A96B" opacity=".2" filter="url(#brush)"/></g><rect y="250" width="300" height="150" fill="#7A4A22" opacity=".18" filter="url(#speck)"/></g><path d="M34 267.5L265 266L275.5 275L274 369L265 379.5L36 380.5L26 370L26.5 276Z" filter="url(#inkfine)" fill="none" stroke="${p.line || p.main}" stroke-width="1.5" opacity=".75"/>` };
  },
  strip: pal => bar('strip:' + pal, 'target strip', PALETTES[pal], [50, 231, 200, 41], 58, 238, 184, 27),
  plate: pal => bar('plate:' + pal, 'type plate', PALETTES[pal], [64, 378, 172, 42], 72, 385, 156, 28),
  badge(pal) {
    const p = PALETTES[pal];
    return { key: 'badge:' + pal, label: 'cost badge', box: [-9, -9, 66, 66], path: octagon(24, 24, 30),
      svg: `<g filter="url(#inkfine)"><path d="${octagon(24, 24, 30)}" fill="${INK}"/><path d="${octagon(24, 23, 26.5)}" fill="${p.badge || p.main}" stroke="${p.accent}" stroke-width="2"/><path d="${octagon(24, 23, 20.5)}" fill="${PAPER}" stroke="${INK}" stroke-width="2.6"/><path d="M9 16L16 7.5" stroke="#fff" stroke-width="2.4" stroke-linecap="round"/></g>` };
  },
  mark(id) {
    const m = MARKS[id];
    return { key: 'mark:' + id, label: 'class mark', box: [9, 374, 38, 38], path: 'M43.5 393A15.5 15.5 0 1 1 12.5 393A15.5 15.5 0 1 1 43.5 393Z',
      svg: `<g filter="url(#inkfine)"><circle cx="28" cy="393" r="15.5" fill="${INK}"/><circle cx="28" cy="392.5" r="12.5" fill="${m.deep}" stroke="${m.accent}" stroke-width="1.8"/></g><g transform="translate(19 383.5) scale(.75)" fill="${m.accent}">${m.svg}</g>` };
  },
  ribbon(rar) {
    return { key: 'ribbon:' + rar, label: 'name ribbon', box: [-10, -28, 326, 86], path: RIBBONS[rar].edge, turn: TILT, svg: `<g transform="${TILT}">${RIBBONS[rar].svg()}</g>` };
  },
  // A shape per rarity, so rarity still reads without colour: stud, diamond, cut gem.
  gem(rar) {
    const r = RARITIES[rar], u = 'p' + serial++;
    const d = { enhanced: 'M272 379L285 393L272 407L259 393Z', rare: 'M263 381H281L289 391L272 409L255 391Z' }[rar] || 'M282 393A10 10 0 1 1 262 393A10 10 0 1 1 282 393Z';
    return { key: 'gem:' + rar, label: 'gem', box: [250, 375, 44, 40], path: d,
      svg: `<defs><linearGradient id="${u}" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="${r.hi}"/><stop offset=".5" stop-color="${r.c}"/><stop offset="1" stop-color="${r.lo}"/></linearGradient></defs><g filter="url(#inkfine)"><path d="${d}" fill="url(#${u})" stroke="${INK}" stroke-width="3.6" stroke-linejoin="round"/>${rar === 'rare' ? `<path d="M256 391H288M267 391L272 407L277 391L280 382M267 391L264 382" fill="none" stroke="${INK}" stroke-width="1.2" opacity=".6"/>` : ''}<path d="M267 388L271 385" stroke="#fff" stroke-width="2.2" stroke-linecap="round"/></g>` };
  },
  // Hangs from the ribbon.
  upgrade() {
    const d = 'M254 24H284V72L269 63L254 72Z';
    return { key: 'upgrade', label: 'upgrade tab', box: [250, 20, 38, 57], path: d,
      svg: `<g filter="url(#inkfine)"><path d="${d}" fill="#5FCB79" stroke="${INK}" stroke-width="3.6" stroke-linejoin="round"/><path d="M269 42V58M261 50H277" stroke="#10301A" stroke-width="4.4"/><path d="M258.5 40V63" stroke="#fff" stroke-opacity=".6" stroke-width="2"/></g>` };
  },
  /** Who the card aims at, beside the words on the strip: one figure, or a group. */
  target(id, colour = '#fff') {
    const many = id === 'many';
    return { key: 'target:' + id, label: many ? 'a group' : 'one figure', box: many ? [-15, -9, 30, 18] : [-9, -9, 18, 18], path: '',
      svg: `<g fill="${colour}">${many ? '<circle cx="-8" cy="-2.5" r="2.7"/><path d="M-13.5 6C-13.5 -.5 -3 -.5 -3 6Z"/><circle cx="8" cy="-2.5" r="2.7"/><path d="M13.5 6C13.5 -.5 3 -.5 3 6Z"/><circle cx="0" cy="-4" r="3.7"/><path d="M-7 7C-7 -1 7 -1 7 7Z"/>' : '<circle cx="0" cy="-3.5" r="3.6"/><path d="M-7 7C-7 -1 7 -1 7 7Z"/>'}</g>` };
  },
  /** The burst behind the figure, wider than the opening so it can slide. */
  burst(type) {
    const [a, b] = TYPES[type].burst, u = 'p' + serial++, r = rnd(11), cx = 150, cy = 158;
    const rays = Array.from({ length: 17 }, (_, i) => { const s = i * Math.PI * 2 / 17 + r() * 0.12, w = 0.09 + r() * 0.12; return `M${cx} ${cy}L${(cx + 330 * Math.cos(s)).toFixed(1)} ${(cy + 330 * Math.sin(s)).toFixed(1)}L${(cx + 330 * Math.cos(s + w)).toFixed(1)} ${(cy + 330 * Math.sin(s + w)).toFixed(1)}Z`; }).join('');
    const all = 'x="-6" y="20" width="312" height="248"';
    return { key: 'burst:' + type, label: TYPES[type].label + ' burst', box: [-6, 20, 312, 248], path: '',
      svg: `<defs><radialGradient id="${u}" cx="${cx}" cy="${cy}" r="120" gradientUnits="userSpaceOnUse"><stop offset="0" stop-color="${b}"/><stop offset="1" stop-color="${b}" stop-opacity="0"/></radialGradient><pattern id="${u}d" width="7" height="7" patternUnits="userSpaceOnUse" patternTransform="rotate(30)"><circle cx="3.5" cy="3.5" r="1.7" fill="${INK}"/></pattern><clipPath id="${u}c"><rect ${all}/></clipPath></defs><rect ${all} fill="${a}"/><g clip-path="url(#${u}c)"><path d="${rays}" fill="${b}" filter="url(#ink)"/></g><rect ${all} fill="url(#${u})"/><path d="M-6 268V150L84 268ZM306 268V150L216 268Z" fill="url(#${u}d)" opacity=".28"/><rect ${all} fill="${INK}" opacity=".25" filter="url(#speck)"/>` };
  },
};
