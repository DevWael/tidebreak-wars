// Makes every sound of the game from maths, so nothing needs a licence.   node tools/make_sounds.mjs
import fs from 'node:fs';
const R = 32000, OUT = new URL('../game/sounds/', import.meta.url), T = Math.PI * 2;
let seed = 7;
const rnd = () => ((seed = (seed * 1103515245 + 12345) & 0x7fffffff) / 0x3fffffff) - 1;
const make = (s, f) => { const b = new Float32Array(Math.round(s * R)); for (let i = 0; i < b.length; i++) b[i] = f(i / R, i); return b; };
const env = (t, a, d) => Math.min(1, t / a) * Math.exp(-Math.max(0, t - a) / d);
const add = (a, b, at = 0, g = 1) => { const o = Math.round(at * R); for (let i = 0; i < b.length && i + o < a.length; i++) a[i + o] += b[i] * g; return a; };
// Two-pole filter. The cutoff may change over time.
function filt(b, fc, q = 0.7, type = 'low') {
  let lo = 0, ba = 0; const f = typeof fc === 'number' ? () => fc : fc;
  return b.map((x, i) => { const k = 2 * Math.sin(Math.PI * Math.min(0.165, f(i / R) / R)); lo += k * ba; const hi = x - lo - ba / q; ba += k * hi; return type === 'low' ? lo : type === 'high' ? hi : ba; });
}
const noise = s => make(s, rnd);
const sweep = (s, f, shape = Math.sin) => { let p = 0; return make(s, t => shape((p += f(t) / R) * T)); };
const mul = (b, f) => b.map((x, i) => x * f(i / R));
const drive = (b, g) => b.map(x => Math.tanh(x * g));
// A small room: a few echoes that get darker.
function room(b, wet, size = 1, tail = 0.6) {
  const o = new Float32Array(b.length + Math.round(tail * R)); o.set(b);
  for (const [d, g] of [[.031, .6], [.047, .5], [.071, .42], [.113, .34], [.171, .26], [.263, .18], [.39, .11]]) add(o, filt(b, 3800 / (1 + d * 9)), d * size, g * wet);
  return o;
}
const saw = x => { x = x / T % 1; return 2 * x - 1; };
function save(name, b, peak = 0.89, loop = 0) {
  if (loop) { const n = Math.round(loop * R), body = b.slice(0, b.length - n); for (let i = 0; i < n; i++) { const k = i / n; body[i] = body[i] * Math.sqrt(k) + b[body.length + i] * Math.sqrt(1 - k); } b = body; }
  let dc = 0, max = 0; for (const x of b) dc += x; dc /= b.length; for (const x of b) max = Math.max(max, Math.abs(x - dc)); if (!(max > 0)) throw new Error(name + " is silent or broken");
  const w = Buffer.alloc(44 + b.length * 2), fade = loop ? 0 : 200;
  w.write('RIFF', 0); w.writeUInt32LE(36 + b.length * 2, 4); w.write('WAVEfmt ', 8); w.writeUInt32LE(16, 16); w.writeUInt16LE(1, 20); w.writeUInt16LE(1, 22);
  w.writeUInt32LE(R, 24); w.writeUInt32LE(R * 2, 28); w.writeUInt16LE(2, 32); w.writeUInt16LE(16, 34); w.write('data', 36); w.writeUInt32LE(b.length * 2, 40);
  b.forEach((x, i) => w.writeInt16LE(Math.round((x - dc) / max * peak * 32767 * Math.min(1, fade ? (b.length - i) / fade : 1)), 44 + i * 2));
  fs.writeFileSync(new URL(name + '.wav', OUT), w);
}
// ---- Weapons ----
for (let v = 0; v < 4; v++) {
  const p = 1 + (v - 1.5) * 0.06;
  // Halberd: an energy lance. A crack, a falling electric tone and a punch.
  let a = make(0.7, () => 0);
  add(a, mul(filt(noise(0.05), 5200, .7, 'high'), t => Math.exp(-t / .008)), 0, .5);
  add(a, mul(drive(sweep(0.4, t => (180 + 1900 * Math.exp(-t * 26)) * p, x => Math.sin(x + 2.4 * Math.sin(x * 1.51))), 1.6), t => env(t, .002, .085)), 0, .75);
  add(a, mul(sweep(0.4, t => 48 + 120 * Math.exp(-t * 32)), t => env(t, .003, .11)), 0, 1.2);
  add(a, mul(filt(noise(0.6), t => 2600 * Math.exp(-t * 7) + 180), t => env(t, .004, .14)), 0, .8);
  save(`lance${v}`, room(drive(a, 1.8), .5));
  // Skiff Lancer: two light, quick bolts.
  a = make(0.36, () => 0);
  for (const at of [0, .075]) add(a, mul(sweep(0.16, t => (420 + 2600 * Math.exp(-t * 42)) * p * (at ? 1.07 : 1), x => Math.sin(x + 1.5 * Math.sin(x * 2.01))), t => env(t, .001, .03)), at), add(a, mul(filt(noise(.08), 3000, .8, 'high'), t => Math.exp(-t / .01)), at, .5);
  save(`bolt${v}`, room(a, .35, .8, .35), .8);
  // Lamplighter: a heavy naval gun.
  a = make(1.3, () => 0);
  add(a, mul(filt(noise(1.2), t => 5200 * Math.exp(-t * 11) + 110), t => env(t, .002, .24)), 0, 1.7);
  add(a, mul(sweep(1, t => (36 + 95 * Math.exp(-t * 17)) * p), t => env(t, .004, .26)), 0, 1.5);
  add(a, mul(noise(.03), t => Math.exp(-t / .004)), 0, 1);
  save(`naval${v}`, room(drive(a, 1.5), .75, 1.7, 1.1));
  // Shell on armour.
  a = make(.5, () => 0);
  [311, 523, 797, 1190, 1733, 2411].forEach((f, n) => add(a, mul(sweep(.5, () => f * p * (1 + n * .013 * v)), t => Math.exp(-t / (.11 / (1 + n * .5)))), 0, .5 / (1 + n * .4)));
  add(a, mul(filt(noise(.2), 2600), t => env(t, .001, .03)), 0, 1.3);
  save(`hit${v}`, room(a, .3), .75);
  // Shell in sand or water.
  a = mul(filt(noise(.7), t => 900 + 2600 * Math.exp(-t * 9), 1.1, 'band'), t => env(t, .012, .13));
  save(`splash${v}`, room(add(a, mul(sweep(.3, t => 60 + 70 * Math.exp(-t * 20)), t => env(t, .003, .06)), 0, .8), .3), .7);
}
for (let v = 0; v < 3; v++) {
  const boom = (s, low, len) => { const a = make(s, () => 0);
    add(a, mul(filt(noise(s), t => 4200 * Math.exp(-t * 6) + 90), t => env(t, .004, len)), 0, 2);
    add(a, mul(sweep(s, t => low + 85 * Math.exp(-t * 13)), t => env(t, .005, len * .9)), 0, 1.6);
    for (let n = 0; n < 16; n++) add(a, mul(filt(noise(.05), 1800 + 2600 * Math.abs(rnd()), 1.4, 'band'), t => Math.exp(-t / .012)), .1 + Math.abs(rnd()) * len * 2.6, .5 * Math.abs(rnd()));
    return drive(a, 1.4); };
  save(`explode${v}`, room(boom(1.7, 42 + v * 4, .34), .7, 1.5, 1));
  save(`sink${v}`, room(add(boom(2.6, 31 + v * 3, .6), mul(sweep(2.4, t => 92 - 22 * t + 5 * Math.sin(t * 9), x => saw(x) * .5 + Math.sin(x * .5)), t => env(t, .5, .7)), .3, .28), .9, 2, 1.4));
}
// A drowning tank: a rush of water, a dying engine and bubbles.
{ const a = mul(filt(noise(2.2), t => 500 + 1700 * Math.exp(-t * 2), .9, 'band'), t => env(t, .12, .6));
  add(a, mul(filt(sweep(1.4, t => 95 * Math.exp(-t * 1.1), saw), 480), t => env(t, .02, .5)), 0, .7);
  for (let n = 0; n < 26; n++) { const f = 220 + 420 * Math.abs(rnd()); add(a, mul(sweep(.09, t => f * (1 + t * 9)), t => env(t, .008, .022)), .35 + Math.abs(rnd()) * 1.6, .45); }
  save('drown', room(a, .4)); }
// ---- Abilities and orders ----
{ const a = make(1.5, () => 0);
  add(a, mul(filt(noise(1.1), t => 700 + 900 * t, 2, 'band'), t => Math.min(1, t * 6) * Math.max(0, 1 - t / 1.05)), 0, .6);
  for (const at of [.02, .55, 1.05]) { add(a, mul(sweep(.25, t => 70 + 160 * Math.exp(-t * 40)), t => env(t, .002, .05)), at, 1.2); for (const f of [410, 677, 1103]) add(a, mul(sweep(.3, () => f), t => Math.exp(-t / .05)), at, .3); }
  save('lock', room(a, .35), .8); }
save('boost', room(mul(filt(noise(1.1), t => 400 + 3800 * Math.min(1, t * 4) * Math.exp(-t * 1.6), 1.6, 'band'), t => env(t, .09, .32)), .3), .75);
const tone = (f, s, d) => mul(sweep(s, () => f, x => Math.sin(x) + .3 * Math.sin(2 * x) + .12 * Math.sin(3 * x)), t => env(t, .004, d));
const notes = (list, s, d, g = .4) => room(list.reduce((a, [f, at]) => add(a, tone(f, s, d), at), make(Math.max(...list.map(n => n[1])) + s, () => 0)), g);
save('select', notes([[880, 0]], .1, .02, .15), .5);
save('order', notes([[660, 0], [990, .045]], .14, .03, .2), .55);
save('attack', notes([[440, 0], [415, .06]], .18, .045, .2), .6);
save('deny', notes([[196, 0], [185, .09]], .2, .06, .2), .6);
save('arrive', notes([[392, 0], [523, .12], [659, .24]], .6, .18), .6);
save('taken', notes([[523, 0], [659, .1], [784, .2], [1047, .3]], 1, .3), .7);
save('lost', notes([[466, 0], [392, .16], [311, .32]], .9, .26), .7);
// ---- Siren: a hand-cranked tower siren, used for the tide and nothing else ----
save('siren', room(mul(filt(drive(sweep(4.6, t => { const k = Math.min(1, t / 1.5), e = Math.max(0, (t - 3.1) / 1.5); return (170 + 330 * (1 - (1 - k) ** 2)) * (1 - .55 * e * e); }, x => saw(x) * .6 + saw(x * 1.2) * .5), 1.3), 1500), t => Math.min(1, t * 2) * Math.min(1, (4.6 - t) * 1.6)), .9, 2.4, 1.6), .8);
// ---- Loops ----
const slow = (f, p = 0) => t => .5 + .5 * Math.sin(t * T * f + p);
{ const a = mul(filt(noise(17), t => 350 + 900 * slow(1 / 8)(t)), t => .25 + .75 * slow(1 / 8)(t) ** 2);
  add(a, mul(filt(noise(17), 2400, .7, 'band'), t => .35 * slow(1 / 8, -.9)(t) ** 4)); save('surf', a, .6, 1); }
{ const a = mul(filt(noise(25), t => 300 + 260 * slow(1 / 12)(t), 1.6, 'band'), t => .5 + .5 * slow(1 / 6, 1)(t));
  for (const at of [3, 3.5, 4.1, 11.2, 11.8, 18.5]) add(a, mul(sweep(.36, t => 1500 + 900 * Math.sin(t / .36 * Math.PI) - 500 * t, x => Math.sin(x + .8 * Math.sin(2 * x))), t => Math.sin(Math.min(1, t / .36) * Math.PI)), at, .1 + .05 * Math.abs(rnd()));
  save('wind', a, .5, 1); }
save('rush', mul(filt(noise(9), t => 700 + 350 * slow(1 / 4)(t), .7), t => .75 + .25 * slow(1 / 2)(t)), .6, 1);
save('tanks', add(filt(drive(sweep(5, t => 44 + 1.5 * Math.sin(t * T * .5), x => saw(x) + .6 * saw(x * 1.5)), 1.2), 300), mul(filt(noise(5), 1500, 1.3, 'band'), t => .5 * (t * 11 % 1 < .3 ? 1 : .15))), .6, 1);
save('hovers', add(filt(noise(5), 950, 1.2, 'band'), filt(sweep(5, t => 118 + 4 * Math.sin(t * T), saw), 900), 0, .3), .55, 1);
save('ships', add(filt(sweep(5, () => 31, x => saw(x) + saw(x * 2.02) * .5), 190), mul(filt(noise(5), 600), t => .5 + .5 * slow(1)(t)), 0, .5), .6, 1);
// ---- Music: surf rock for Concord. Three layers of the same 16 bars, mixed by how hard the fight is ----
const BEAT = 60 / 138, LEN = 64 * BEAT, hz = n => 440 * 2 ** ((n - 69) / 12);
const place = f => { const a = make(LEN, () => 0), wrap = (b, at, g) => { add(a, b, at, g); const over = at + b.length / R - LEN; if (over > 0) add(a, b.slice(b.length - Math.round(over * R)), 0, g); }; f(wrap); return a; };
const roots = [40, 40, 43, 45, 40, 40, 47, 45, 40, 40, 43, 45, 48, 47, 40, 40];
function pluck(n, s, bright) { const N = Math.round(R / hz(n)), line = Array.from({ length: N }, rnd); let k = 0, last = 0; return make(s, () => { const x = line[k], y = (x + last) * .5; last = x; line[k] = (bright * x + (1 - bright) * y) * .9965; k = (k + 1) % N; return x; }); }
const kick = mul(sweep(.3, t => 45 + 130 * Math.exp(-t * 38)), t => env(t, .002, .09)), snare = add(mul(filt(noise(.24), 1500, .7, 'high'), t => env(t, .001, .06)), mul(sweep(.15, () => 190), t => env(t, .001, .04)), 0, .7);
const hat = mul(filt(noise(.06), 7000, .7, 'high'), t => Math.exp(-t / .014)), tom = f => mul(sweep(.3, t => f + 60 * Math.exp(-t * 25)), t => env(t, .002, .09));
save('music_calm', place(w => roots.forEach((r, bar) => {
  for (let e = 0; e < 8; e++) w(mul(filt(pluck(r + [0, 0, 7, 0, 12, 0, 7, 10][e] - 12 * 0, .5, .2), 900), t => env(t, .003, .2)), (bar * 4 + e / 2) * BEAT, .8);
  for (const n of [r + 12, r + 19, r + 24]) w(mul(filt(sweep(4.2 * BEAT, t => hz(n) * (1 + .002 * Math.sin(t * 30)), x => saw(x) * .5 + Math.sin(x)), 900), t => Math.min(1, t * 2.5) * Math.min(1, (4.2 * BEAT - t) * 3) * (.75 + .25 * Math.sin(t * T * 5.5))), bar * 4 * BEAT, .14);
})), .6);
save('music_drums', place(w => roots.forEach((r, bar) => { for (let b = 0; b < 4; b++) { const at = (bar * 4 + b) * BEAT;
  if (b % 2 === 0) w(kick, at, 1); if (b === 2) w(kick, at + BEAT / 2, .8); if (b % 2) { w(snare, at, .8); if (b === 1) w(snare, at + BEAT / 2, .45); } w(hat, at, .35); w(hat, at + BEAT / 2, .25); }
  if (bar % 4 === 3) [190, 160, 130, 105].forEach((f, n) => w(tom(f), (bar * 4 + 3 + n / 4) * BEAT, .8)); })), .75);
const riff = [[64, 0], [64, .5], [67, 1], [69, 1.5], [71, 2], [69, 2.5], [67, 3], [64, 3.5]];
save('music_fight', room(place(w => roots.forEach((r, bar) => {
  if (bar % 4 !== 3) for (const [n, b] of riff) w(mul(pluck(n + r - 40, .7, .55), t => env(t, .001, .3) * (.7 + .3 * Math.sin(t * T * 9))), (bar * 4 + b) * BEAT, .8);
  for (const n of bar % 2 ? [r + 24, r + 28, r + 31] : [r + 24, r + 31, r + 36]) for (const b of [0, 2.5]) w(filt(mul(sweep(.5, t => hz(n) * (1 - .05 * Math.exp(-t * 40)), saw), t => env(t, .02, .15)), t => 700 + 2600 * Math.exp(-t * 7)), (bar * 4 + b) * BEAT, .3);
})), .35, 1.4, 0), .7);
const sting = (chords, s) => room(chords.reduce((a, [ns, at]) => (ns.forEach(n => add(a, filt(mul(sweep(s, t => hz(n) * (1 - .04 * Math.exp(-t * 35)), saw), t => env(t, .02, s * .3)), t => 900 + 3000 * Math.exp(-t * 3)), at, .3)), add(a, kick, at)), make(chords.at(-1)[1] + s, () => 0)), .6, 1.6, 1);
save('victory', sting([[[52, 59, 64], 0], [[55, 62, 67], .28], [[57, 64, 69], .56], [[64, 68, 71, 76], .9]], 1.8));
save('defeat', sting([[[52, 59, 64], 0], [[50, 57, 62], .5], [[48, 55, 60], 1], [[40, 47, 52, 55], 1.6]], 2));
console.log(fs.readdirSync(OUT).filter(f => f.endsWith('.wav')).length + ' sounds');
