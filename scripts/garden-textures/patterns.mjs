// Tileable procedural surfaces for the garden models. Each pattern maps (u, v) in 0..1 to
// { h: height, c: [r, g, b] linear colour multiplier, r: roughness multiplier, m: metal multiplier }.
// The grain of directional patterns runs along v.
const TAU = Math.PI * 2;
export const clamp = (x, a = 0, b = 1) => Math.min(b, Math.max(a, x));
export const smooth = (a, b, x) => { const t = clamp((x - a) / (b - a)); return t * t * (3 - 2 * t); };
const mix = (a, b, t) => a + (b - a) * t;
const tint = (a, b, t) => a.map((x, i) => mix(x, b[i], t));
const grey = x => [x, x, x];
const wrap = (i, n) => ((i % n) + n) % n;

export function hash(x, y = 0, z = 0) {
  let h = Math.imul(x | 0, 374761393) ^ Math.imul(y | 0, 668265263) ^ Math.imul(z | 0, 2147483647 - 1274126177);
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  h = Math.imul(h ^ (h >>> 15), 2246822519);
  return ((h ^ (h >>> 16)) >>> 0) / 2 ** 32;
}

// Periodic value noise: nx by ny cells around the texture.
function noise(u, v, nx, ny, seed) {
  const x = u * nx, y = v * ny, ix = Math.floor(x), iy = Math.floor(y);
  const fx = smooth(0, 1, x - ix), fy = smooth(0, 1, y - iy);
  const at = (i, j) => hash(wrap(ix + i, nx), wrap(iy + j, ny), seed);
  return mix(mix(at(0, 0), at(1, 0), fx), mix(at(0, 1), at(1, 1), fx), fy);
}

function fbm(u, v, nx, ny, octaves, seed) {
  let sum = 0, weight = 0.5, total = 0;
  for (let o = 0; o < octaves; o++, weight /= 2) {
    sum += weight * noise(u, v, nx << o, ny << o, seed + o * 17);
    total += weight;
  }
  return sum / total;
}

// Periodic cells: distance to the nearest and second nearest point, and the id of the nearest.
function cells(u, v, nx, ny, seed) {
  const x = u * nx, y = v * ny, ix = Math.floor(x), iy = Math.floor(y);
  let d1 = 9, d2 = 9, id = 0;
  for (let j = -1; j <= 1; j++) for (let i = -1; i <= 1; i++) {
    const cx = wrap(ix + i, nx), cy = wrap(iy + j, ny);
    const d = Math.hypot(ix + i + hash(cx, cy, seed) - x, iy + j + hash(cx, cy, seed + 1) - y);
    if (d < d1) { d2 = d1; d1 = d; id = hash(cx, cy, seed + 2); } else if (d < d2) d2 = d;
  }
  return { d1, d2, id };
}

// Overlapping rounded plates (fish scales, body feathers): height rises to the free edge at +v.
function plates(u, v, nx, ny) {
  let best = null;
  for (let row = Math.floor(v * ny) + 1; row >= Math.floor(v * ny) - 1; row--) {
    const shift = wrap(row, 2) / 2, col = Math.floor(u * nx - shift);
    const x = u * nx - shift - col - 0.5, y = v * ny - row;
    const reach = 0.55 + Math.sqrt(Math.max(0, 1 - 3.2 * x * x)) * 0.75;
    if (y >= 0 && y <= reach) { best = { x, t: y / reach, id: hash(wrap(col, nx), wrap(row, ny), 5) }; break; }
  }
  return best ?? { x: 0, t: 0, id: 0.5 };
}

export const patterns = {
  granite: { tile: 0.45, relief: 2.2, at(u, v) {
    const grain = cells(u, v, 58, 58, 11), broad = fbm(u, v, 4, 4, 4, 3), fine = fbm(u, v, 64, 64, 2, 9);
    const pit = smooth(0.7, 0.85, fbm(u, v, 22, 22, 3, 31));
    const mineral = grain.id < 0.16 ? [0.32, 0.32, 0.35] : grain.id > 0.86 ? [1, 0.98, 0.93] : grain.id > 0.7 ? [0.78, 0.68, 0.6] : grey(0.6 + grain.id * 0.25);
    const shade = (0.72 + 0.4 * broad) * (1 - 0.45 * pit);
    return { h: broad * 0.5 + fine * 0.22 + grain.id * 0.1 - pit * 0.5, c: mineral.map(x => x * shade), r: 0.86 + 0.14 * fine - (grain.id > 0.86 ? 0.2 : 0) };
  } },
  stone: { tile: 0.8, relief: 3, at(u, v) {
    const broad = fbm(u, v, 3, 3, 5, 41), chisel = fbm(u, v, 9, 34, 3, 43), fine = fbm(u, v, 70, 70, 2, 47);
    const crack = cells(u + 0.03 * fbm(u, v, 6, 6, 3, 50), v + 0.03 * fbm(u, v, 6, 6, 3, 51), 4, 4, 53);
    const vein = (1 - smooth(0, 0.035, crack.d2 - crack.d1)) * smooth(0.45, 0.6, broad);
    const lichen = smooth(0.6, 0.72, fbm(u, v, 7, 7, 4, 59));
    const base = tint([0.62, 0.6, 0.56], [0.95, 0.9, 0.8], clamp(broad * 1.5 - 0.25)).map(x => x * (0.78 + 0.3 * fine) * (0.85 + 0.25 * chisel));
    return { h: broad * 0.7 + chisel * 0.45 + fine * 0.15 - vein * 0.6 + lichen * 0.08,
      c: tint(base, [0.72, 0.82, 0.58], lichen * 0.4).map(x => x * (1 - 0.6 * vein)), r: 0.9 + 0.1 * fine };
  } },
  plaster: { tile: 0.9, relief: 1.2, at(u, v) {
    const broad = fbm(u, v, 3, 3, 4, 61), trowel = fbm(u, v, 24, 6, 3, 62), straw = smooth(0.8, 0.9, noise(u, v, 90, 14, 63));
    return { h: broad * 0.5 + trowel * 0.4 - straw * 0.15, c: tint([0.8, 0.76, 0.68], [1, 0.98, 0.94], broad).map(x => x * (1 - 0.14 * straw)), r: 0.95 };
  } },
  lacquer: { tile: 0.5, relief: 0.9, at(u, v) {
    const grain = fbm(u, v, 46, 3, 3, 71), broad = fbm(u, v, 4, 3, 4, 73), wear = smooth(0.68, 0.8, fbm(u, v, 18, 5, 4, 77));
    const base = tint([0.62, 0.55, 0.5], [1, 1.1, 1.05], clamp(0.25 + broad * 0.8)).map(x => x * (0.84 + 0.2 * grain));
    return { h: grain * 0.35 - wear * 0.4 + broad * 0.15, c: tint(base, [0.42, 1.6, 1.4], wear * 0.6), r: 0.68 + 0.18 * grain + 0.55 * wear };
  } },
  wood: { tile: 0.5, relief: 2, at(u, v) {
    const bend = fbm(u, v, 4, 2, 3, 81) * 0.16, rings = 0.5 + 0.5 * Math.sin(TAU * (9 * u + 7 * bend));
    const fibre = fbm(u, v, 80, 4, 3, 83), split = smooth(0.72, 0.8, fbm(u, v, 30, 2, 3, 87));
    return { h: rings * 0.3 + fibre * 0.5 - split * 0.8, c: tint([0.5, 0.42, 0.36], [1, 0.95, 0.88], rings * 0.45 + fibre * 0.55).map(x => x * (1 - 0.65 * split)), r: 0.82 + 0.18 * fibre };
  } },
  tile: { tile: 0.6, relief: 1.1, at(u, v) {
    const broad = fbm(u, v, 3, 3, 4, 91), drip = fbm(u, v, 22, 3, 3, 93), glaze = cells(u, v, 24, 24, 95);
    const craze = 1 - smooth(0, 0.05, glaze.d2 - glaze.d1), worn = smooth(0.64, 0.78, fbm(u, v, 9, 9, 4, 97));
    const base = tint([0.45, 0.62, 0.72], [0.9, 1.05, 1], clamp(broad * 0.8 + drip * 0.45 - 0.1));
    return { h: broad * 0.3 + drip * 0.12 - craze * 0.12 - worn * 0.25, c: tint(base, [1.5, 1.05, 0.8], worn * 0.45).map(x => x * (1 - 0.28 * craze)), r: 0.6 + 0.2 * drip + 0.6 * worn };
  } },
  bronze: { tile: 0.3, relief: 1.4, at(u, v) {
    const broad = fbm(u, v, 5, 5, 4, 101), fine = fbm(u, v, 50, 50, 2, 103), patina = smooth(0.5, 0.66, broad * 0.8 + fine * 0.2);
    return { h: broad * 0.3 + fine * 0.2 + patina * 0.2, c: tint(grey(0.72 + 0.35 * fine), [0.5, 1.7, 4.2], patina * 0.75), r: 0.6 + 0.2 * fine + 0.6 * patina, m: 1 - 0.8 * patina };
  } },
  paper: { tile: 0.3, relief: 0.5, at(u, v) {
    const fibre = fbm(u, v, 40, 12, 3, 111), strand = smooth(0.75, 0.85, noise(u, v, 26, 70, 113)), cloud = fbm(u, v, 4, 4, 3, 117);
    return { h: fibre * 0.3 + strand * 0.2, c: grey((0.72 + 0.28 * cloud) * (0.88 + 0.12 * fibre) * (1 - 0.18 * strand)), r: 0.95 };
  } },
  scales: { tile: 0.11, relief: 1.8, at(u, v) {
    const s = plates(u, v, 12, 14), rim = smooth(0.78, 1, s.t), ray = 0.5 + 0.5 * Math.cos(s.x * 34);
    const pearl = 0.84 + 0.16 * fbm(u, v, 5, 5, 3, 121);
    return { h: s.t * 0.55 - rim * 0.3 + ray * 0.04, c: tint(grey(pearl * (0.9 + 0.1 * s.id)), [0.66, 0.6, 0.55], (1 - smooth(0, 0.35, s.t)) * 0.6), r: 0.75 + 0.35 * (1 - s.t) };
  } },
  fin: { local: true, relief: 1.6, at(u, v) {
    const spread = (u - 0.5) / (0.35 + 0.65 * v), ray = Math.abs(Math.sin(spread * 40)), web = fbm(u, v, 12, 12, 3, 131);
    return { h: (1 - ray) * 0.6, c: tint([0.95, 0.72, 0.6], [1, 0.98, 0.95], smooth(0, 0.8, v)).map(x => x * (0.72 + 0.24 * ray) * (0.88 + 0.12 * web)), r: 0.85 + 0.15 * web };
  } },
  fur: { tile: 0.16, relief: 1.6, at(u, v) {
    const sway = 0.035 * fbm(u, v, 4, 4, 3, 141), hair = fbm(u + sway, v, 84, 7, 3, 143), tuft = fbm(u + sway, v, 20, 5, 3, 147);
    return { h: hair * 0.6 + tuft * 0.5, c: tint([0.5, 0.44, 0.38], [1, 0.98, 0.93], clamp(hair * 0.75 + tuft * 0.55 - 0.15)), r: 0.88 + 0.12 * hair };
  } },
  horn: { tile: 0.12, relief: 1.5, at(u, v) {
    const ridge = fbm(u, v, 34, 3, 3, 151), broad = fbm(u, v, 4, 4, 4, 153);
    return { h: ridge * 0.6 + broad * 0.3, c: tint([0.5, 0.45, 0.4], [1, 0.96, 0.9], ridge * 0.5 + broad * 0.5), r: 0.8 + 0.2 * ridge };
  } },
  feather: { tile: 0.26, relief: 1.5, at(u, v) {
    const f = plates(u, v, 6, 5), shaft = 1 - smooth(0.012, 0.045, Math.abs(f.x));
    const barb = 0.5 + 0.5 * Math.sin(TAU * (f.t * 15 - Math.abs(f.x) * 13)), rim = smooth(0.85, 1, f.t);
    return { h: f.t * 0.5 + shaft * 0.25 + barb * 0.12 - rim * 0.25, c: grey((0.8 + 0.12 * f.t + 0.05 * f.id + 0.05 * barb) * (1 - 0.1 * shaft) * mix(0.8, 1, smooth(0, 0.3, f.t))), r: 0.88 + 0.12 * barb };
  } },
  petal: { local: true, relief: 1, at(u, v) {
    const spread = (u - 0.5) / (0.3 + 0.7 * Math.sin(Math.PI * clamp(v * 0.8 + 0.1))), wave = fbm(u, v, 5, 3, 3, 161) * 0.25;
    const vein = Math.pow(0.5 + 0.5 * Math.cos(TAU * (spread * 8 + wave)), 5), tip = smooth(0.1, 0.95, v + wave * 0.3);
    return { h: (1 - vein) * 0.3 + wave * 0.4, c: tint([1, 1.9, 1.6], [1, 0.62, 0.74], tip).map(x => x * (1 - 0.14 * vein)), r: 0.85 + 0.15 * vein };
  } },
  pad: { tile: 0.34, relief: 1.2, at(u, v) {
    const cell = cells(u, v, 15, 15, 171), net = 1 - smooth(0, 0.09, cell.d2 - cell.d1), broad = fbm(u, v, 3, 3, 4, 173), spot = smooth(0.72, 0.82, fbm(u, v, 14, 14, 3, 177));
    const base = tint([0.55, 0.66, 0.5], [1.15, 1, 0.75], broad);
    return { h: broad * 0.3 + net * 0.25, c: tint(tint(base, [1.5, 1.25, 1], net * 0.35), [1.9, 0.7, 0.5], spot * 0.5), r: 0.7 + 0.3 * broad };
  } },
  bark: { authored: true, relief: 3.4, at(u, v) {
    const warp = 0.09 * fbm(u, v, 4, 4, 3, 181), plate = cells(u + warp, v + warp * 0.6, 9, 4, 183), groove = 1 - smooth(0, 0.2, plate.d2 - plate.d1);
    const fibre = fbm(u + warp, v, 48, 8, 3, 187), lenticel = smooth(0.74, 0.84, noise(u, v, 11, 52, 189)), lichen = smooth(0.62, 0.74, fbm(u, v, 6, 6, 4, 191));
    const base = tint([0.5, 0.45, 0.42], [1, 0.93, 0.85], clamp(fibre * 0.8 + plate.id * 0.3)).map(x => x * (1 - 0.65 * groove));
    return { h: fibre * 0.35 - groove * 0.8 + lenticel * 0.2, c: tint(tint(base, [1.15, 1, 0.88], lenticel * 0.35), [0.85, 1.05, 0.7], lichen * 0.4), r: 0.88 + 0.12 * fibre };
  } },
  leaf: { authored: true, relief: 1.5, at(u, v) {
    const x = Math.abs(u - 0.5) * 2, rib = 1 - smooth(0.02, 0.07, x), side = Math.pow(0.5 + 0.5 * Math.cos(TAU * (v * 9 - x * 2.6)), 9) * (1 - rib);
    const net = cells(u, v, 22, 30, 201), mesh = 1 - smooth(0, 0.12, net.d2 - net.d1), broad = fbm(u, v, 4, 4, 4, 203);
    const base = tint([0.62, 0.7, 0.55], [1.05, 1, 0.8], broad);
    return { h: 0.5 - rib * 0.4 - side * 0.28 - mesh * 0.05 + broad * 0.15, c: tint(base, [1.6, 1.3, 1.1], Math.max(rib * 0.7, side * 0.45, mesh * 0.12)), r: 0.78 + 0.22 * broad };
  } },
  // One open flower seen from the front: five ruffled petals around a deep throat.
  blossom: { authored: true, relief: 1.6, at(u, v) {
    const x = u * 2 - 1, y = v * 2 - 1, r = Math.min(1, Math.hypot(x, y)), a = Math.atan2(y, x) / TAU * 5;
    const petal = Math.abs(a - Math.round(a)) * 2, seam = smooth(0.72, 1, petal) * smooth(0.15, 0.5, r);
    const vein = Math.pow(0.5 + 0.5 * Math.cos(TAU * petal * 3), 4) * smooth(0.2, 0.6, r), wave = fbm(u, v, 6, 6, 3, 221);
    const throat = 1 - smooth(0.08, 0.38, r), shade = (0.86 + 0.14 * wave) * (1 - 0.38 * seam) * (1 - 0.1 * vein);
    return { h: r * 0.5 + wave * 0.2 - seam * 0.4, c: tint([1, 1, 1], [0.72, 0.5, 0.45], throat).map(c => c * shade), r: 0.85 + 0.15 * wave };
  } },
  skin: { tile: 0.09, relief: 0.6, at(u, v) {
    const blush = fbm(u, v, 2, 2, 4, 211), pore = fbm(u, v, 60, 60, 2, 213), freckle = smooth(0.8, 0.9, noise(u, v, 34, 34, 217));
    return { h: pore * 0.25 + blush * 0.2, c: tint([0.95, 0.6, 0.6], [1, 1.35, 1.25], blush).map(x => x * (0.93 + 0.07 * pore) * (1 - 0.16 * freckle)), r: 0.85 + 0.15 * pore };
  } },
};

// Evaluates a pattern into 8-bit colour (sRGB), normal and occlusion/roughness/metal images.
export function bake(name, size) {
  const { at, relief } = patterns[name], n = size * size;
  const height = new Float32Array(n), linear = new Float32Array(n * 3), orm = Buffer.alloc(n * 3), color = Buffer.alloc(n * 3), normal = Buffer.alloc(n * 3);
  let rough = 0;
  for (let i = 0; i < n; i++) {
    const s = at((i % size + 0.5) / size, (Math.floor(i / size) + 0.5) / size);
    height[i] = s.h;
    linear.set(s.c, i * 3);
    orm[i * 3 + 1] = Math.round(clamp(s.r) * 255);
    orm[i * 3 + 2] = Math.round(clamp(s.m ?? 1) * 255);
    rough += clamp(s.r) / n;
  }
  const peak = Float32Array.from(linear).sort()[Math.floor(n * 3 * 0.995)], mean = [0, 0, 0];
  const h = (x, y) => height[wrap(y, size) * size + wrap(x, size)], step = Math.max(1, Math.round(size / 128));
  for (let i = 0; i < n; i++) {
    const x = i % size, y = Math.floor(i / size);
    for (let k = 0; k < 3; k++) {
      const c = clamp(linear[i * 3 + k] / peak);
      mean[k] += c / n;
      color[i * 3 + k] = Math.round(255 * (c <= 0.0031308 ? c * 12.92 : 1.055 * c ** (1 / 2.4) - 0.055));
    }
    // Slope is measured against a 256 px reference, so relief does not depend on the resolution.
    const gain = relief * size / 256;
    const nx = -(h(x + 1, y) - h(x - 1, y)) * gain, ny = (h(x, y + 1) - h(x, y - 1)) * gain, l = Math.hypot(nx, ny, 1);
    [nx / l, ny / l, 1 / l].forEach((c, k) => { normal[i * 3 + k] = Math.round((c * 0.5 + 0.5) * 255); });
    const around = (h(x + 3 * step, y) + h(x - 3 * step, y) + h(x, y + 3 * step) + h(x, y - 3 * step)) / 4;
    orm[i * 3] = Math.round(255 * clamp(1 - 1.4 * Math.max(0, around - height[i]), 0.35));
  }
  return { size, color, normal, orm, mean, rough };
}
