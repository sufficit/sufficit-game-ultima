// Dresses the garden GLBs with colour, normal and occlusion/roughness/metal maps, texture coordinates
// and per-vertex weathering. The shape is untouched. Safe to run again on models already dressed.
// Usage: node scripts/build-garden-textures.mjs <folder with node_modules/sharp> [model ids...]
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { bake, clamp, hash, patterns, smooth } from './garden-textures/patterns.mjs';

const sharp = createRequire(path.resolve(process.argv[2] ?? '.', 'package.json'))('sharp');
const all = ['prop.stone-lantern', 'prop.moon-gate', 'prop.gate-pier', 'prop.pagoda', 'fauna.koi', 'fauna.deer', 'fauna.crane', 'flora.lotus', 'flora.peach', 'flora.persimmon', 'flora.ipe-yellow', 'flora.ipe-pink'];
const ids = process.argv.length > 3 ? process.argv.slice(3) : all;
const MAX_BYTES = 1.9 * 1024 * 1024, TINT = 0.82;
const kinds = {
  granite: 'granite', stone: 'stone', stone_warm: 'stone', stone_dark: 'stone', mortar: 'stone', plaster: 'plaster', lacquer: 'lacquer', dark_wood: 'wood',
  tile: 'tile', tile_rib: 'tile', tile_ridge: 'tile', bronze: 'bronze', lamp: 'paper', glow: 'paper',
  koi_white: 'scales', koi_red: 'scales', koi_fin: 'fin', coat: 'fur', coat_light: 'fur', crown_red: 'fur', antler: 'horn', hoof: 'horn', beak: 'horn', leg: 'horn',
  feather_white: 'feather', feather_black: 'feather', pad: 'pad', pad_light: 'pad', seed_head: 'pad', calyx: 'pad', petal: 'petal', petal_mid: 'petal', petal_light: 'petal',
  bark: 'bark', Leaves: 'leaf', Flowers: 'blossom', fruit: 'skin',
};
const alongX = new Set(['scales', 'fur', 'feather']); // Animals face +X; their coat lies along the body.
const baked = new Map();
const surface = (kind, size) => {
  const key = `${kind}@${size}`;
  if (!baked.has(key)) baked.set(key, bake(kind, size));
  return baked.get(key);
};

function readGlb(file) {
  const b = fs.readFileSync(file), length = b.readUInt32LE(12), json = JSON.parse(b.subarray(20, 20 + length)), bin = b.subarray(28 + length);
  const read = index => {
    const a = json.accessors[index], view = json.bufferViews[a.bufferView], n = { SCALAR: 1, VEC2: 2, VEC3: 3, VEC4: 4 }[a.type];
    const [size, get] = { 5126: [4, 'readFloatLE'], 5125: [4, 'readUInt32LE'], 5123: [2, 'readUInt16LE'], 5121: [1, 'readUInt8'] }[a.componentType];
    const stride = view.byteStride ?? size * n, start = (view.byteOffset ?? 0) + (a.byteOffset ?? 0), out = new Array(a.count * n);
    for (let i = 0; i < a.count; i++) for (let k = 0; k < n; k++) out[i * n + k] = bin[get](start + i * stride + k * size);
    return out;
  };
  return { json, read };
}

// Pieces joined by position, so every petal, post or leaf gets its own frame, offset and shade.
function pieces(pos, idx) {
  const parent = Array.from({ length: pos.length / 3 }, (_, i) => i), seen = new Map();
  const find = i => { while (parent[i] !== i) i = parent[i] = parent[parent[i]]; return i; };
  for (let i = 0; i < parent.length; i++) {
    const key = [0, 1, 2].map(k => Math.round(pos[i * 3 + k] * 1e5)).join();
    if (seen.has(key)) parent[find(i)] = find(seen.get(key)); else seen.set(key, i);
  }
  for (let t = 0; t < idx.length; t += 3) { parent[find(idx[t])] = find(idx[t + 1]); parent[find(idx[t + 2])] = find(idx[t + 1]); }
  const groups = new Map();
  parent.forEach((_, i) => { const r = find(i); if (!groups.has(r)) groups.set(r, []); groups.get(r).push(i); });
  return { of: parent.map((_, i) => find(i)), groups };
}

// Long axis (v, from root to tip) and width axis (u) of one piece, both scaled to 0..1.
function localFrame(pos, members, centre) {
  const p = i => [pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]], dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
  const mean = [0, 0, 0], cov = [[0, 0, 0], [0, 0, 0], [0, 0, 0]];
  for (const i of members) p(i).forEach((x, k) => { mean[k] += x / members.length; });
  for (const i of members) { const d = p(i).map((x, k) => x - mean[k]); for (let a = 0; a < 3; a++) for (let b = 0; b < 3; b++) cov[a][b] += d[a] * d[b]; }
  const axis = (skip, start) => {
    let v = start;
    for (let n = 0; n < 60; n++) {
      v = cov.map(row => dot(row, v));
      if (skip) { const s = dot(v, skip); v = v.map((x, k) => x - s * skip[k]); }
      const l = Math.hypot(...v) || 1;
      v = v.map(x => x / l);
    }
    return v;
  };
  let long = axis(null, [0.6, 0.5, 0.62]);
  const wide = axis(long, [0.31, -0.72, 0.62]);
  if (dot(long, mean.map((x, k) => x - centre[k])) < 0) long = long.map(x => -x);
  const range = a => { let lo = Infinity, hi = -Infinity; for (const i of members) { const s = dot(p(i), a); lo = Math.min(lo, s); hi = Math.max(hi, s); } return [lo, hi - lo || 1]; };
  const [u0, us] = range(wide), [v0, vs] = range(long);
  return i => [(dot(p(i), wide) - u0) / us, (dot(p(i), long) - v0) / vs];
}

function noise3(x, y, z) {
  const i = [x, y, z].map(Math.floor), f = [x - i[0], y - i[1], z - i[2]].map(t => t * t * (3 - 2 * t));
  let sum = 0;
  for (let c = 0; c < 8; c++) {
    const o = [c & 1, c >> 1 & 1, c >> 2], w = o.reduce((p, on, k) => p * (on ? f[k] : 1 - f[k]), 1);
    sum += w * hash(i[0] + o[0], (i[1] + o[1]) * 131 + i[2] + o[2], 77);
  }
  return sum;
}

// Large-scale colour that a repeating texture cannot give: moss, dirt, dark backs, a shade per leaf.
function weather(kind, p, n, box, piece) {
  const y = p[1] - box.min[1], blot = noise3(p[0] * 3.1 + 9, p[1] * 3.1 + 9, p[2] * 3.1 + 9);
  let c = [1, 1, 1].map(() => TINT * (0.86 + 0.28 * blot));
  const toward = (target, t) => { c = c.map((x, k) => x + (target[k] - x) * clamp(t)); };
  if (kind === 'granite' || kind === 'stone' || kind === 'plaster') {
    toward([0.5, 0.72, 0.3], (1 - smooth(0, 0.5, y)) * 0.55 * smooth(0.3, 0.7, blot) + Math.max(0, n[1]) * smooth(0.45, 0.75, blot) * 0.5);
    toward([0.42, 0.38, 0.32], (1 - smooth(0, 0.12, y)) * 0.5);
  } else if (kind === 'tile') toward([0.55, 0.7, 0.42], Math.max(0, n[1]) * smooth(0.55, 0.8, blot) * 0.45);
  else if (kind === 'fur') {
    const height = y / (box.max[1] - box.min[1]);
    toward([0.4, 0.36, 0.34], smooth(0.5, 0.95, n[1]) * smooth(0.35, 0.5, height) * 0.6);
    toward([1, 1, 1], smooth(0.3, 0.9, -n[1]) * 0.9);
    toward([0.5, 0.44, 0.4], (1 - smooth(0.02, 0.25, height)) * 0.6);
  } else if (kind === 'scales') toward([1, 1, 1], smooth(0.1, 0.8, -n[1]));
  else if (kind === 'leaf') c = c.map((x, k) => clamp(x * (0.72 + 0.5 * hash(piece, k === 0 ? 1 : 2, 3))));
  else if (kind === 'skin') c = c.map(x => clamp(x * (0.85 + 0.3 * hash(piece, 4, 3))));
  return c.map(x => clamp(x));
}

function dress(pos, nor, uv, idx, kind, box) {
  const { tile, local, authored } = patterns[kind], { of, groups } = pieces(pos, idx), frames = new Map();
  const centre = [0, 1, 2].map(k => k === 1 ? box.min[1] : (box.min[k] + box.max[k]) / 2), at = i => [pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]];
  if (local) for (const [root, members] of groups) frames.set(root, localFrame(pos, members, centre));
  const out = { pos: [], nor: [], uv: [], col: [], idx: [] }, made = new Map();
  for (let t = 0; t < idx.length; t += 3) {
    const tri = [idx[t], idx[t + 1], idx[t + 2]], q = tri.map(at), root = of[tri[0]];
    let project;
    if (authored && uv) project = i => [uv[i * 2], uv[i * 2 + 1]];
    else if (local) project = frames.get(root);
    else {
      // Box projection by the facing of the triangle, with the grain on its longest run.
      const e = q.map((a, i) => q[(i + 1) % 3].map((x, k) => x - a[k]));
      const face = [0, 1, 2].map(k => Math.abs(e[0][(k + 1) % 3] * e[1][(k + 2) % 3] - e[0][(k + 2) % 3] * e[1][(k + 1) % 3]));
      const flat = face.indexOf(Math.max(...face)), rest = [0, 1, 2].filter(k => k !== flat);
      const height = (q[0][1] - box.min[1]) / (box.max[1] - box.min[1]);
      const longest = e.reduce((a, b) => Math.hypot(...a) >= Math.hypot(...b) ? a : b);
      let grain = Math.abs(longest[rest[0]]) > Math.abs(longest[rest[1]]) ? rest[0] : rest[1];
      if (alongX.has(kind)) grain = kind === 'fur' && height < 0.4 && flat !== 1 ? 1 : flat === 0 ? 1 : 0;
      const across = rest.find(k => k !== grain), du = hash(root, 1, 9), dv = hash(root, 2, 9), sign = alongX.has(kind) ? -1 : 1;
      project = i => [pos[i * 3 + across] / tile + du, sign * pos[i * 3 + grain] / tile + dv];
    }
    for (const i of tri) {
      const [u, v] = project(i), key = `${i}|${u.toFixed(4)}|${v.toFixed(4)}`;
      let index = made.get(key);
      if (index === undefined) {
        made.set(key, index = out.pos.length / 3);
        const n = [nor[i * 3], nor[i * 3 + 1], nor[i * 3 + 2]];
        out.pos.push(...at(i)); out.nor.push(...n); out.uv.push(u, v);
        out.col.push(...weather(kind, at(i), n, box, root).map(c => Math.round(c * 255)), 255);
      }
      out.idx.push(index);
    }
  }
  return out;
}

function write(file, json, primitives, images) {
  const chunks = [], views = [], accessors = [];
  let offset = 0;
  const view = (bytes, target) => {
    const pad = (4 - bytes.length % 4) % 4;
    views.push({ buffer: 0, byteOffset: offset, byteLength: bytes.length, ...(target && { target }) });
    chunks.push(bytes, Buffer.alloc(pad));
    offset += bytes.length + pad;
    return views.length - 1;
  };
  const add = (array, type, componentType, target, extra) => {
    accessors.push({ bufferView: view(Buffer.from(array.buffer, array.byteOffset, array.byteLength), target), componentType, count: array.length / { SCALAR: 1, VEC2: 2, VEC3: 3, VEC4: 4 }[type], type, ...extra });
    return accessors.length - 1;
  };
  for (const { target, data } of primitives) {
    const min = [0, 1, 2].map(k => { let m = Infinity; for (let i = k; i < data.pos.length; i += 3) m = Math.min(m, Math.fround(data.pos[i])); return m; });
    const max = [0, 1, 2].map(k => { let m = -Infinity; for (let i = k; i < data.pos.length; i += 3) m = Math.max(m, Math.fround(data.pos[i])); return m; });
    target.attributes = { POSITION: add(new Float32Array(data.pos), 'VEC3', 5126, 34962, { min, max }), NORMAL: add(new Float32Array(data.nor), 'VEC3', 5126, 34962) };
    if (data.uv?.length) target.attributes.TEXCOORD_0 = add(new Float32Array(data.uv), 'VEC2', 5126, 34962);
    if (data.col?.length) target.attributes.COLOR_0 = add(new Uint8Array(data.col), 'VEC4', 5121, 34962, { normalized: true });
    const wide = data.pos.length / 3 > 65534;
    target.indices = add(wide ? new Uint32Array(data.idx) : new Uint16Array(data.idx), 'SCALAR', wide ? 5125 : 5123, 34963);
  }
  json.images = images.map(({ name, bytes }) => ({ name, mimeType: 'image/webp', bufferView: view(bytes) }));
  json.samplers = [{ magFilter: 9729, minFilter: 9987, wrapS: 10497, wrapT: 10497 }];
  json.textures = images.map((_, i) => ({ sampler: 0, extensions: { EXT_texture_webp: { source: i } } }));
  json.extensionsUsed = [...new Set([...(json.extensionsUsed ?? []), 'EXT_texture_webp'])];
  json.extensionsRequired = [...new Set([...(json.extensionsRequired ?? []), 'EXT_texture_webp'])];
  Object.assign(json, { accessors, bufferViews: views, buffers: [{ byteLength: offset }] });
  const raw = Buffer.from(JSON.stringify(json)), text = Buffer.concat([raw, Buffer.alloc((4 - raw.length % 4) % 4, 32)]), head = Buffer.alloc(20), binHead = Buffer.alloc(8);
  head.write('glTF', 0); head.writeUInt32LE(2, 4); head.writeUInt32LE(28 + text.length + offset, 8); head.writeUInt32LE(text.length, 12); head.write('JSON', 16);
  binHead.writeUInt32LE(offset, 0); binHead.write('BIN\0', 4, 'latin1');
  const glb = Buffer.concat([head, text, binHead, ...chunks]);
  if (file) fs.writeFileSync(file, glb);
  return glb.length;
}

async function build(id) {
  const file = new URL(`../assets/glb/${id}.glb`, import.meta.url), { json, read } = readGlb(file), box = { min: [Infinity, Infinity, Infinity], max: [-Infinity, -Infinity, -Infinity] };
  if (json.nodes.some(n => n.matrix || n.translation || n.rotation || n.scale)) throw new Error(`${id}: node transforms are not supported`);
  const targets = json.meshes.flatMap(m => m.primitives);
  for (const t of targets) { const a = json.accessors[t.attributes.POSITION]; for (let k = 0; k < 3; k++) { box.min[k] = Math.min(box.min[k], a.min[k]); box.max[k] = Math.max(box.max[k], a.max[k]); } }
  const primitives = targets.map(target => {
    const kind = kinds[json.materials[target.material].name], a = target.attributes, pos = read(a.POSITION), nor = read(a.NORMAL), idx = read(target.indices);
    return { target, kind, data: kind ? dress(pos, nor, a.TEXCOORD_0 === undefined ? null : read(a.TEXCOORD_0), idx, kind, box) : { pos, nor, idx } };
  });
  const used = [...new Set(primitives.map(p => p.kind).filter(Boolean))];
  for (const m of json.materials) {
    const kind = kinds[m.name], pbr = m.pbrMetallicRoughness ??= {};
    if (!kind) continue;
    // The plain colour stays in extras, so a second run starts from the same values.
    const plain = (m.extras ??= {}).plain ??= { color: pbr.baseColorFactor ?? [1, 1, 1, 1], rough: pbr.roughnessFactor ?? 1 };
    const s = surface(kind, 512), first = used.indexOf(kind) * 3;
    pbr.baseColorFactor = [0, 1, 2].map(k => clamp(plain.color[k] / s.mean[k] / TINT)).concat(plain.color[3] ?? 1);
    pbr.roughnessFactor = clamp(plain.rough / s.rough);
    pbr.baseColorTexture = { index: first };
    pbr.metallicRoughnessTexture = { index: first + 2 };
    m.normalTexture = { index: first + 1, scale: 1 };
    m.occlusionTexture = { index: first + 2 };
    if (kind === 'paper') m.emissiveTexture = { index: first };
  }
  for (const quality of [90, 82, 74, 64, 52]) {
    const images = [];
    for (const kind of used) {
      const s = surface(kind, 512);
      for (const [part, options] of [['color', { quality }], ['normal', { quality: Math.min(92, quality + 6), smartSubsample: true }], ['orm', { quality: quality - 8, smartSubsample: true }]])
        images.push({ name: `${kind}-${part}`, bytes: await sharp(s[part], { raw: { width: s.size, height: s.size, channels: 3 } }).webp({ effort: 5, ...options }).toBuffer() });
    }
    if (write(null, json, primitives, images) > MAX_BYTES) continue;
    const bytes = write(file, json, primitives, images);
    console.log(id, { bytes, quality, textures: used.join(' '), textureBytes: images.reduce((n, i) => n + i.bytes.length, 0), triangles: primitives.reduce((n, p) => n + p.data.idx.length / 3, 0),
      vertices: primitives.reduce((n, p) => n + p.data.pos.length / 3, 0), pieces: primitives.filter(p => p.kind && patterns[p.kind].local).map(p => pieces(p.data.pos, p.data.idx).groups.size).join() });
    return;
  }
  throw new Error(`${id} does not fit the asset limit`);
}

for (const id of ids) await build(id);
