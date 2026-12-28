// 조준점 둘레의 차징, 가스 그림. 실행: node build-meters.mjs  (../ 에 PNG 저장)
import { execFileSync } from 'node:child_process';
import { existsSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url)), out = join(here, '..');
const INK = '#121114', YELLOW = '#ffb51c', GRAY = '#5b5965', RED = '#f0263c';
const HEX = 'M0 -45H26L52 0L26 45H-26L-52 0L-26 -45Z'; // cross_bee와 같은 자리
const hex = (color, width, ink) => (ink ? `<path d="${HEX}" fill="none" stroke="${INK}" stroke-width="${width + ink}" stroke-linejoin="round"/>` : '')
  + `<path d="${HEX}" fill="none" stroke="${color}" stroke-width="${width}" stroke-linejoin="round"/>`;
const center = (size, body) => `<g transform="translate(${size / 2} ${size / 2})">${body}</g>`;
const dot = `<circle r="4.5" fill="${RED}" stroke="${INK}" stroke-width="3"/>`;
const rays = [...Array(6)].map((_, i) => {
  const a = (i + 0.5) * Math.PI / 3, at = r => `${r * Math.cos(a)} ${r * Math.sin(a)}`;
  return `<path d="M${at(72)}L${at(86)}" stroke="${INK}" stroke-width="12" stroke-linecap="round"/><path d="M${at(72)}L${at(86)}" stroke="${YELLOW}" stroke-width="6" stroke-linecap="round"/>`;
}).join('');
// 가스 막대. 아래(6시)에서 반시계로 87.2도. 둥근 끝까지 채워지도록 가운데 선은 4.8도 안쪽에서 시작한다
const point = degrees => `${84 * Math.sin(degrees * Math.PI / 180)} ${84 * Math.cos(degrees * Math.PI / 180)}`;
const arc = (color, width) => `<path d="M${point(4.8)}A84 84 0 0 0 ${point(82.4)}" fill="none" stroke="${color}" stroke-width="${width}" stroke-linecap="round"/>`;
// [너비, 높이, 배율, 그림]
const arts = {
  charge_track: [140, 140, 2, center(140, hex(GRAY, 8, 7) + dot)],
  charge_fill: [140, 140, 2, center(140, hex(YELLOW, 8, 0))],
  charge_full: [140, 140, 2, center(140, hex(YELLOW, 11, 7) + dot)],
  charge_burst: [200, 200, 2, center(200, rays)],
  gas_track: [200, 200, 2, center(200, arc(INK, 23) + arc(GRAY, 14))],
  gas_fill: [200, 200, 2, center(200, arc('#ffffff', 14))], // 색은 유니티에서 입힌다
};
const browser = ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(existsSync);
if (!browser) throw new Error('크롬이나 엣지를 찾지 못했습니다.');
const tmp = mkdtempSync(join(tmpdir(), 'meters-'));
for (const [name, [w, h, scale, svg]] of Object.entries(arts)) {
  const html = join(tmp, `${name}.html`);
  writeFileSync(html, `<!doctype html><meta charset="utf-8"><style>body{margin:0}svg{display:block}</style><svg width="${w}" height="${h}">${svg}</svg>`);
  execFileSync(browser, ['--headless', '--disable-gpu', '--hide-scrollbars', '--allow-file-access-from-files', `--user-data-dir=${join(tmp, 'profile')}`, '--default-background-color=00000000', `--force-device-scale-factor=${scale}`, `--window-size=${w},${h}`, `--screenshot=${join(out, `${name}.png`)}`, pathToFileURL(html).href], { stdio: 'ignore' });
}
try { rmSync(tmp, { recursive: true, force: true }); } catch { /* 크롬이 늦게 놓으면 임시 폴더가 남는다 */ }
