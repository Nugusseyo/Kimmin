// 세팅 화면에서 음량을 확인할 때 나는 소리. node build-preview-sounds.mjs
import { writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
const RATE = 44100, TAU = Math.PI * 2;
const save = (name, seconds, fn) => {
  const n = Math.floor(seconds * RATE), raw = Float64Array.from({ length: n }, (_, i) => fn(i / RATE));
  const peak = raw.reduce((m, v) => Math.max(m, Math.abs(v)), 0), out = Buffer.alloc(44 + n * 2);
  out.write('RIFF', 0); out.writeUInt32LE(36 + n * 2, 4); out.write('WAVEfmt ', 8); out.writeUInt32LE(16, 16); out.writeUInt16LE(1, 20); out.writeUInt16LE(1, 22);
  out.writeUInt32LE(RATE, 24); out.writeUInt32LE(RATE * 2, 28); out.writeUInt16LE(2, 32); out.writeUInt16LE(16, 34); out.write('data', 36); out.writeUInt32LE(n * 2, 40);
  raw.forEach((v, i) => out.writeInt16LE(Math.round(v / peak * .7 * Math.min(1, (n - i) / 400) * 32767), 44 + i * 2));
  writeFileSync(fileURLToPath(new URL('../' + name + '.wav', import.meta.url)), out);
};
const wood = (t, f) => t < 0 ? 0 : Math.sin(TAU * f * t) * Math.exp(-t * 16) + .35 * Math.sin(TAU * f * 3.9 * t) * Math.exp(-t * 45);
// 전체: 나무통 두 번
save('preview_master', .34, t => wood(t, 520) + wood(t - .09, 780));
// 효과음: 펑 하고 튀는 소리
let sweep = 0, low = 0, seed = 7;
const noise = () => ((seed = (seed * 16807) % 2147483647) / 1073741823.5) - 1;
save('preview_sfx', .3, t => { sweep += TAU * (90 + 620 * Math.exp(-t * 34)) / RATE; low += (noise() - low) * .35; return Math.sin(sweep) * Math.exp(-t * 15) + low * 1.3 * Math.exp(-t * 48); });
// 배경음: 빠르게 훑는 짧은 화음
save('preview_music', .45, t => [196, 392, 494, 587].reduce((s, f, i) => s + wood((t - i * .035) * .6, f / .6), 0));
