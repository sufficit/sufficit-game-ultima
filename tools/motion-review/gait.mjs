// Purpose: gait numbers per phase from the rendered skeleton rows written by bones.mjs (independent of the root node height).
// Usage: node gait.mjs <dir-with-rows-walk.json-and-rows-run.json>
// Last modified: 2026-11-30
import fs from 'node:fs';

const deg = radians => radians * 180 / Math.PI;
const sub = (a, b) => a.map((v, i) => v - b[i]);
const angle = (a, b, c) => {
  const u = sub(a, b), w = sub(c, b);
  const d = (u[0] * w[0] + u[1] * w[1] + u[2] * w[2]) / Math.hypot(...u) / Math.hypot(...w);
  return deg(Math.acos(Math.max(-1, Math.min(1, d))));
};
const span = values => values.length ? [+Math.min(...values).toFixed(1), +Math.max(...values).toFixed(1)] : null;

for (const gait of ['walk', 'run']) {
  const rows = JSON.parse(fs.readFileSync(`${process.argv[2]}/rows-${gait}.json`, 'utf8'));
  const first = rows[0].pelvis, last = rows.at(-1).pelvis;
  const length = Math.hypot(last[0] - first[0], last[2] - first[2]);
  const d = [(last[0] - first[0]) / length, (last[2] - first[2]) / length];
  const fwd = (p, q) => (p[0] - q[0]) * d[0] + (p[2] - q[2]) * d[1];
  const side = (p, q) => -(p[0] - q[0]) * d[1] + (p[2] - q[2]) * d[0];
  const reach = rows.map(r => fwd(r.footL, r.pelvis));
  const knee = rows.map(r => 180 - angle(r.thighL, r.calfL, r.footL));
  const leg = rows.map(r => Math.hypot(...sub(r.thighL, r.footL)) * 100);
  // Stance: the foot moves backwards relative to the pelvis. Swing: it moves forwards.
  const index = rows.map((_, i) => i).slice(1);
  const stance = index.filter(i => reach[i] < reach[i - 1]), swing = index.filter(i => reach[i] > reach[i - 1]);
  const midstance = stance.filter(i => Math.abs(reach[i]) < .06);
  console.log(JSON.stringify({
    gait,
    speed: +(length / ((rows.length - 1) / 60)).toFixed(2),
    stanceShare: +(stance.length / (rows.length - 1)).toFixed(2),
    kneeFlexAtStrike: span(stance.filter(i => reach[i] > Math.max(...reach) - .05).map(i => knee[i])),
    kneeFlexAtMidstance: span(midstance.map(i => knee[i])),
    kneeFlexSwingMax: +Math.max(...swing.map(i => knee[i])).toFixed(1),
    hipToAnkleCm: { max: +Math.max(...leg).toFixed(1), midstance: span(midstance.map(i => leg[i])) },
    armSwingDeg: span(rows.map(r => deg(Math.atan2(fwd(r.handL, r.upperarmL), r.upperarmL[1] - r.handL[1])))),
    shoulderYawDeg: span(rows.map(r => deg(Math.atan2(fwd(r.clavL, r.clavR), side(r.clavL, r.clavR))))),
    hipYawDeg: span(rows.map(r => deg(Math.atan2(fwd(r.thighL, r.thighR), side(r.thighL, r.thighR))))),
    stepWidthCm: span(rows.map(r => Math.abs(side(r.footL, r.footR)) * 100)),
    stepLengthCm: +(Math.max(...rows.map(r => fwd(r.footL, r.footR))) * 100).toFixed(1),
  }));
}
