// Builds the garden's peach, persimmon and ipe trees as GLB: EZ-Tree (MIT) grows the branches,
// this script models each leaf and fruit as geometry. Metres, Y up, base at y = 0.
// Usage: node scripts/build-fruit-trees.mjs <folder with node_modules/@dgreenheck/ez-tree and three> [model ids...]
// The result has no textures: run build-garden-textures.mjs for the same ids afterwards.
import fs from 'node:fs';
import path from 'node:path';
import { pathToFileURL } from 'node:url';

const tools = path.resolve(process.argv[2] ?? '.');
// EZ-Tree asks for its bark images on import; only its branch geometry is used here.
globalThis.document ??= { createElementNS: () => ({ style: {}, addEventListener() {}, removeEventListener() {} }) };
const { Tree } = await import(pathToFileURL(path.join(tools, 'node_modules/@dgreenheck/ez-tree/build/ez-tree.es.js')));
// EZ-Tree works best with a trunk of 10-20 units; "unit" is the length of one in metres (0.1 when absent).

const trees = {
  'flora.peach': {
    seed: 4127, length: [13, 15, 9, 4.5], radius: [1.25, 0.62, 0.6, 0.6], children: [6, 6, 4], angle: [48, 48, 45],
    start: [0.55, 0.3, 0.2], gnarl: [0.1, 0.13, 0.18, 0.12], leafCount: 16, leaf: { length: 0.15, width: 0.042, droop: 0.35 },
    bark: [0.13, 0.085, 0.06], leaves: [[0.12, 0.25, 0.05], [0.17, 0.32, 0.07], [0.09, 0.20, 0.045]],
    fruit: { count: 34, radius: 0.042, squash: 0.95, groove: 0.12, color: [0.86, 0.30, 0.13], calyx: false },
  },
  'flora.persimmon': {
    seed: 9203, length: [20, 17, 10, 4.5], radius: [1.45, 0.55, 0.6, 0.6], children: [8, 5, 4], angle: [62, 50, 45],
    start: [0.4, 0.3, 0.2], gnarl: [0.06, 0.16, 0.2, 0.12], leafCount: 11, leaf: { length: 0.15, width: 0.085, droop: 0.2 },
    bark: [0.10, 0.08, 0.065], leaves: [[0.15, 0.25, 0.045], [0.36, 0.22, 0.04], [0.42, 0.11, 0.03]],
    fruit: { count: 44, radius: 0.05, squash: 0.8, groove: 0.03, color: [0.90, 0.23, 0.02], calyx: true },
  },
  'flora.ipe-yellow': {
    seed: 6151, unit: 0.2, length: [23, 20, 11, 5], radius: [1.5, 0.6, 0.6, 0.6], children: [8, 5, 4], angle: [52, 48, 45],
    start: [0.45, 0.3, 0.2], gnarl: [0.05, 0.14, 0.18, 0.12], leafCount: 6,
    bark: [0.15, 0.115, 0.085], blossom: { radius: 0.19, color: [0.95, 0.56, 0.015] },
  },
  'flora.ipe-pink': {
    seed: 7389, unit: 0.2, length: [23, 20, 11, 5], radius: [1.5, 0.6, 0.6, 0.6], children: [8, 5, 4], angle: [52, 48, 45],
    start: [0.45, 0.3, 0.2], gnarl: [0.05, 0.14, 0.18, 0.12], leafCount: 6,
    bark: [0.13, 0.10, 0.085], blossom: { radius: 0.19, color: [0.80, 0.17, 0.42] },
  },
};

const levels = values => Object.fromEntries(values.map((value, i) => [i, value]));
const above = values => Object.fromEntries(values.map((value, i) => [i + 1, value]));
const mesh = (name, color, roughness, doubleSided = false) => ({ name, color, roughness, doubleSided, pos: [], nor: [], uv: [], idx: [] });
const sub = (a, b) => a.map((v, i) => v - b[i]);
const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
const unit = v => { const l = Math.hypot(...v) || 1; return v.map(c => c / l); };

function append(target, points, faces, normals) {
  const base = target.pos.length / 3;
  if (!normals) {
    normals = points.map(() => [0, 0, 0]);
    for (const [a, b, c] of faces) {
      const n = cross(sub(points[b], points[a]), sub(points[c], points[a]));
      for (const i of [a, b, c]) normals[i] = normals[i].map((v, k) => v + n[k]);
    }
  }
  for (const p of points) target.pos.push(...p);
  for (const n of normals) target.nor.push(...unit(n));
  for (const f of faces) target.idx.push(...f.map(i => i + base));
}

// An ipe flowers without leaves: every twig carries round clusters, here three open five-sided trumpets each.
function blossom(anchors, spec, budget, random) {
  const flowers = mesh('Flowers', spec.blossom.color, 0.75, true), sides = 5, perCluster = 3;
  const wanted = Math.min(anchors.length, Math.floor(budget / (sides * perCluster)));
  const centre = [0, 1, 2].map(k => anchors.reduce((sum, a) => sum + a.at[k], 0) / anchors.length);
  for (let n = 0; n < wanted; n++) {
    const { at } = anchors[Math.floor(n * anchors.length / wanted)], out = unit(sub(at, centre)), spin = random() * Math.PI * 2;
    for (let f = 0; f < perCluster; f++) {
      const turn = spin + f * Math.PI * 2 / perCluster, R = spec.blossom.radius * (0.8 + random() * 0.4);
      const face = unit([out[0] * 0.7 + Math.cos(turn), out[1] * 0.7 + 0.55, out[2] * 0.7 + Math.sin(turn)]);
      const side = unit(cross(face, Math.abs(face[1]) > 0.9 ? [1, 0, 0] : [0, 1, 0])), up = cross(side, face);
      const base = at.map((v, k) => v + face[k] * R * 0.35), points = [base], uvs = [0.5, 0.5], faces = [];
      for (let i = 0; i < sides; i++) {
        const angle = Math.PI * 2 * i / sides, c = Math.cos(angle), s = Math.sin(angle), r = R * (0.88 + random() * 0.24);
        points.push(base.map((v, k) => v + (side[k] * c + up[k] * s) * r + face[k] * R * 0.45));
        uvs.push(0.5 + c * 0.5, 0.5 + s * 0.5);
        faces.push([0, i + 1, (i + 1) % sides + 1]);
      }
      // Shaded partly as one round crown, so thousands of small faces do not sparkle.
      append(flowers, points, faces, points.map(p => unit(sub(p, centre)).map((v, k) => v * 0.6 + face[k] * 0.4)));
      flowers.uv.push(...uvs);
    }
  }
  return flowers;
}

function build(id, spec) {
  const UNIT = spec.unit ?? 0.1;
  const tree = new Tree(), o = tree.options, anchors = [];
  o.seed = spec.seed;
  o.branch.levels = 3;
  Object.assign(o.branch.length, levels(spec.length));
  Object.assign(o.branch.radius, levels(spec.radius));
  Object.assign(o.branch.children, levels(spec.children));
  Object.assign(o.branch.angle, above(spec.angle));
  Object.assign(o.branch.start, above(spec.start));
  Object.assign(o.branch.gnarliness, levels(spec.gnarl));
  Object.assign(o.branch.sections, levels([10, 7, 4, 2]));
  Object.assign(o.branch.segments, levels([12, 6, 4, 3]));
  o.leaves.count = spec.leafCount;
  o.leaves.start = 0.1;
  o.leaves.angle = 55;
  tree.generateLeaf = (origin, orientation) => anchors.push({
    at: origin.clone().multiplyScalar(UNIT).toArray(),
    dir: origin.clone().set(0, 1, 0).applyEuler(orientation).toArray(),
    side: origin.clone().set(1, 0, 0).applyEuler(orientation).toArray(),
  });
  tree.generate();

  let seed = spec.seed;
  const random = () => { seed = (seed * 1664525 + 1013904223) >>> 0; return seed / 2 ** 32; };
  const bark = mesh('bark', spec.bark, 0.92);
  bark.pos = tree.branches.verts.map(v => v * UNIT);
  bark.nor = tree.branches.normals.slice();
  bark.idx = tree.branches.indices.slice();
  // EZ-Tree restarts v on every ring; measure it along the branch so the bark keeps its proportions.
  const around = tree.branches.uvs, count = bark.pos.length / 3;
  for (let i = 0, along = 0, last = null; i < count;) {
    let end = i + 1;
    while (end < count && around[end * 2] > around[end * 2 - 2]) end++;
    const centre = [0, 1, 2].map(k => { let sum = 0; for (let j = i; j < end; j++) sum += bark.pos[j * 3 + k]; return sum / (end - i); });
    if (last) along += Math.hypot(...sub(centre, last)) / 0.35;
    last = centre;
    for (; i < end; i++) bark.uv.push(around[i * 2] * 2, along);
  }
  // Root flare, so the trunk does not leave the ground as a plain cylinder.
  for (let i = 0; i < bark.pos.length; i += 3) {
    const y = bark.pos[i + 1], r = Math.hypot(bark.pos[i], bark.pos[i + 2]);
    if (y >= 0.4 || r > 3 * UNIT) continue;
    const swell = 1 + (1 - y / 0.4) ** 2 * (0.55 + 0.2 * Math.sin(5 * Math.atan2(bark.pos[i + 2], bark.pos[i])));
    bark.pos[i] *= swell;
    bark.pos[i + 2] *= swell;
  }

  if (spec.blossom) {
    save(id, [bark, blossom(anchors, spec, 29000 - bark.idx.length / 3, random)]);
    return;
  }

  // Each leaf is folded along its midrib and droops towards the tip.
  const foliage = spec.leaves.map(color => mesh('Leaves', color, 0.7, true));
  for (const a of anchors) {
    const size = 0.75 + random() * 0.5, L = spec.leaf.length * size, W = spec.leaf.width * size / 2;
    const dir = unit(a.dir), side = unit(a.side), up = cross(side, dir);
    const point = (t, s, lift) => a.at.map((v, k) => v + dir[k] * L * t + side[k] * W * s + up[k] * lift * L - (k === 1 ? spec.leaf.droop * L * t * t : 0));
    const points = [point(0, 0, 0), point(0.38, -1, 0.05), point(0.45, 0, 0), point(0.38, 1, 0.05), point(1, 0, 0)];
    const leaves = foliage[Math.floor(random() * foliage.length)];
    append(leaves, points, [[0, 2, 1], [0, 3, 2], [1, 2, 4], [2, 3, 4]]);
    leaves.uv.push(0.5, 0, 0, 0.38, 0.5, 0.45, 1, 0.38, 0.5, 1);
  }

  const fruit = mesh('fruit', spec.fruit.color, 0.5), calyx = mesh('calyx', [0.16, 0.22, 0.05], 0.8, true), hung = [];
  for (let tries = 0; hung.length < spec.fruit.count && tries < 5000; tries++) {
    const at = anchors[Math.floor(random() * anchors.length)].at, R = spec.fruit.radius * (0.88 + random() * 0.24);
    const c = [at[0], at[1] - R * 1.25, at[2]];
    if (hung.some(h => Math.hypot(...sub(h, c)) < 0.2)) continue;
    hung.push(c);
    const rings = 7, segs = 12, points = [], faces = [];
    for (let i = 0; i <= rings; i++) for (let j = 0; j < segs; j++) {
      const v = Math.PI * i / rings, u = 2 * Math.PI * j / segs;
      const groove = 1 - spec.fruit.groove * Math.max(0, Math.cos(u)) ** 8 * Math.sin(v);
      const dip = i === 0 ? 0.85 : 1;
      points.push([c[0] + R * Math.sin(v) * Math.cos(u) * groove, c[1] + R * Math.cos(v) * spec.fruit.squash * dip, c[2] + R * Math.sin(v) * Math.sin(u) * groove]);
      if (i === rings) continue;
      const p = i * segs + j, q = i * segs + (j + 1) % segs;
      if (i > 0) faces.push([p, q, p + segs]);
      if (i < rings - 1) faces.push([q, q + segs, p + segs]);
    }
    append(fruit, points, faces, points.map(p => sub(p, c)));
    if (!spec.fruit.calyx) continue;
    for (let s = 0; s < 4; s++) {
      const u = s * Math.PI / 2, y = c[1] + R * spec.fruit.squash;
      const p = (r, turn, lift) => [c[0] + R * r * Math.cos(u + turn), y + lift * R, c[2] + R * r * Math.sin(u + turn)];
      append(calyx, [p(0, 0, 0.06), p(0.55, -0.5, 0.03), p(0.95, 0, -0.08), p(0.55, 0.5, 0.03)], [[0, 2, 1], [0, 3, 2]]);
    }
  }
  save(id, [bark, ...foliage, fruit, calyx].filter(m => m.idx.length));
}

function save(id, meshes) {
  const chunks = [], views = [], accessors = [];
  let offset = 0;
  const add = (array, type, target, extra = {}) => {
    const bytes = Buffer.from(array.buffer, array.byteOffset, array.byteLength), pad = (4 - bytes.length % 4) % 4;
    views.push({ buffer: 0, byteOffset: offset, byteLength: bytes.length, target });
    chunks.push(bytes, Buffer.alloc(pad));
    offset += bytes.length + pad;
    accessors.push({ bufferView: views.length - 1, componentType: array instanceof Float32Array ? 5126 : array instanceof Uint16Array ? 5123 : 5125,
      count: array.length / { VEC3: 3, VEC2: 2, SCALAR: 1 }[type], type, ...extra });
    return accessors.length - 1;
  };
  const primitives = meshes.map((m, material) => {
    const position = new Float32Array(m.pos), min = [Infinity, Infinity, Infinity], max = [-Infinity, -Infinity, -Infinity];
    position.forEach((v, i) => { min[i % 3] = Math.min(min[i % 3], v); max[i % 3] = Math.max(max[i % 3], v); });
    return { material, attributes: { POSITION: add(position, 'VEC3', 34962, { min, max }), NORMAL: add(new Float32Array(m.nor), 'VEC3', 34962),
      ...(m.uv.length && { TEXCOORD_0: add(new Float32Array(m.uv), 'VEC2', 34962) }) },
      indices: add(m.pos.length / 3 < 65535 ? new Uint16Array(m.idx) : new Uint32Array(m.idx), 'SCALAR', 34963) };
  });
  const json = Buffer.from(JSON.stringify({
    asset: { version: '2.0', generator: 'build-fruit-trees.mjs' }, scene: 0, scenes: [{ nodes: [0] }], nodes: [{ mesh: 0, name: id }],
    meshes: [{ name: id, primitives }],
    materials: meshes.map(m => ({ name: m.name, doubleSided: m.doubleSided, pbrMetallicRoughness: { baseColorFactor: [...m.color, 1], metallicFactor: 0, roughnessFactor: m.roughness } })),
    buffers: [{ byteLength: offset }], bufferViews: views, accessors,
  }));
  const text = Buffer.concat([json, Buffer.alloc((4 - json.length % 4) % 4, 32)]), bin = Buffer.concat(chunks);
  const head = Buffer.alloc(20), binHead = Buffer.alloc(8);
  head.write('glTF', 0); head.writeUInt32LE(2, 4); head.writeUInt32LE(28 + text.length + bin.length, 8);
  head.writeUInt32LE(text.length, 12); head.write('JSON', 16);
  binHead.writeUInt32LE(bin.length, 0); binHead.write('BIN\0', 4, 'latin1');
  const file = new URL(`../assets/glb/${id}.glb`, import.meta.url), glb = Buffer.concat([head, text, binHead, bin]);
  const triangles = meshes.reduce((sum, m) => sum + m.idx.length / 3, 0);
  if (triangles > 30000 || glb.length > 2 * 1024 * 1024) throw new Error(`${id} is over the asset limits: ${triangles} triangles, ${glb.length} bytes`);
  fs.writeFileSync(file, glb);
  const bounds = accessors.filter(a => a.min);
  console.log(id, { triangles, bytes: glb.length, parts: meshes.map(m => `${m.name}:${m.idx.length / 3}`).join(' '),
    min: [0, 1, 2].map(k => +Math.min(...bounds.map(b => b.min[k])).toFixed(2)), max: [0, 1, 2].map(k => +Math.max(...bounds.map(b => b.max[k])).toFixed(2)) });
}

const wanted = process.argv.slice(3);
for (const [id, spec] of Object.entries(trees)) if (!wanted.length || wanted.includes(id)) build(id, spec);
