// 조준점 둘레의 차징, 가스 그림. 실행: node build-meters.mjs  (../ 에 PNG 저장)
import { execFileSync } from 'node:child_process';
import { existsSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url)), out = join(here, '..');
const INK = '#121114', GRAY = '#5b5965', RED = '#f0263c', WHITE = '#ffffff'; // 하얀 곳은 유니티에서 색을 입힌다
const center = (size, body) => `<g transform="translate(${size / 2} ${size / 2})">${body}</g>`;
const twice = (d, ink, color, width) => `<path d="${d}" fill="none" stroke="${INK}" stroke-width="${ink}" stroke-linecap="round"/><path d="${d}" fill="none" stroke="${color}" stroke-width="${width}" stroke-linecap="round"/>`;
// 조준경
const SCOPE = 142; // 테두리 가운데 선의 반지름
const ring = `<circle r="${SCOPE}" fill="none" stroke="${INK}" stroke-width="24"/><circle r="${SCOPE}" fill="none" stroke="${WHITE}" stroke-width="12"/>`;
const hairs = twice('M-112 0H-34M34 0H112M0 34V112', 7, '#f8f7f4', 3) + `<circle r="6" fill="${RED}" stroke="${INK}" stroke-width="4"/>`;
const rays = [232, 257.3, 282.7, 308].map(angle => {
  const a = angle * Math.PI / 180, at = r => `${r * Math.cos(a)} ${r * Math.sin(a)}`;
  return twice(`M${at(178)}L${at(200)}`, 18, '#ffb51c', 8);
}).join('');
// 차징 화살표. 아래쪽일수록 넓다
const arrow = half => `<path d="M${-half} 1L0 -19L${half} 1V19L0 -1L${-half} 19Z" fill="${WHITE}" stroke="${INK}" stroke-width="6" stroke-linejoin="round"/>`;
// 가스 막대. 아래(6시)에서 반시계로 87.2도. 둥근 끝까지 채워지도록 가운데 선은 4.8도 안쪽에서 시작한다
const point = degrees => `${84 * Math.sin(degrees * Math.PI / 180)} ${84 * Math.cos(degrees * Math.PI / 180)}`;
const arc = (color, width) => `<path d="M${point(4.8)}A84 84 0 0 0 ${point(82.4)}" fill="none" stroke="${color}" stroke-width="${width}" stroke-linecap="round"/>`;
// [너비, 높이, 배율, 그림]
const arts = {
  scope_mask: [300, 300, 2, center(300, `<circle r="${SCOPE}" fill="${WHITE}"/>`)],
  scope_ring: [320, 320, 2, center(320, ring)],
  scope_hairs: [240, 240, 2, center(240, hairs)],
  scope_burst: [440, 440, 2, center(440, rays)],
  charge_arrow_0: [140, 50, 2, `<g transform="translate(70 25)">${arrow(59)}</g>`],
  charge_arrow_1: [140, 50, 2, `<g transform="translate(70 25)">${arrow(48)}</g>`],
  charge_arrow_2: [140, 50, 2, `<g transform="translate(70 25)">${arrow(37)}</g>`],
  charge_arrow_3: [140, 50, 2, `<g transform="translate(70 25)">${arrow(26)}</g>`],
  magazine_bar: [40, 18, 2, `<path d="M8 3H37L32 15H3Z" fill="${WHITE}" stroke="${WHITE}" stroke-width="3" stroke-linejoin="round"/>`],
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
