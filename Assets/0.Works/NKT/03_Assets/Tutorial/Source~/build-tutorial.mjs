// 튜토리얼 그림. 실행: node build-tutorial.mjs  (../ 에 2배 크기 PNG 저장. tut_spot만 1배)
import { execFileSync } from 'node:child_process';
import { existsSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const INK = '#121114', WHITE = '#f8f7f4';

// 위를 가리키는 손. 손가락들을 겹쳐 그려 바깥에만 테두리가 남게 한다
const fingers = `<rect x="62" y="8" width="38" height="140" rx="19"/><rect x="96" y="84" width="32" height="70" rx="16"/><rect x="124" y="90" width="30" height="66" rx="15"/><rect x="150" y="100" width="27" height="58" rx="13"/><rect x="62" y="116" width="115" height="92" rx="34"/><rect x="26" y="104" width="34" height="92" rx="17" transform="rotate(-32 43 150)"/>`;
const hand = `<g stroke="${INK}" stroke-width="16" stroke-linejoin="round" fill="${INK}">${fingers}<rect x="76" y="204" width="90" height="28" rx="8"/></g>
<g fill="${WHITE}">${fingers}</g><rect x="76" y="204" width="90" height="28" rx="8" fill="#ffb51c"/>
<path d="M98 104V142M126 108V146M152 114V148" fill="none" stroke="${INK}" stroke-width="6" stroke-linecap="round"/>`;

const arts = {
  // 아래를 가리킨다. 손끝이 그림의 가운데 맨 아래 근처에 온다
  tut_hand: [240, 280, 2, `<g transform="rotate(180 120 140) translate(39 18)" style="filter:drop-shadow(0 0 7px #ffc928) drop-shadow(0 0 9px #ff8f12)">${hand}</g>`],
  tut_bubble: [980, 260, 2, `<g transform="translate(4 9)" fill="${INK}" opacity=".55"><path d="M66 14H932Q966 14 966 48V206Q966 240 932 240H66Q32 240 32 206V140L4 122L32 104V48Q32 14 66 14Z"/></g>
<path d="M66 14H932Q966 14 966 48V206Q966 240 932 240H66Q32 240 32 206V140L4 122L32 104V48Q32 14 66 14Z" fill="${WHITE}" stroke="${INK}" stroke-width="7" stroke-linejoin="round"/>`],
  // 가운데가 뚫린 어둠. 가장자리 색이 화면 끝까지 늘어나므로 끝은 고르게 검어야 한다
  tut_spot: [512, 512, 1, `<radialGradient id="g"><stop offset="0" stop-color="#000" stop-opacity="0"/><stop offset=".62" stop-color="#000" stop-opacity="0"/><stop offset=".8" stop-color="#000" stop-opacity=".55"/><stop offset=".97" stop-color="#000"/></radialGradient><rect width="512" height="512" fill="url(#g)"/>`],
};
const here = dirname(fileURLToPath(import.meta.url)), out = join(here, '..');
const browser = ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(existsSync);
if (!browser) throw new Error('크롬이나 엣지를 찾지 못했습니다.');
const tmp = mkdtempSync(join(tmpdir(), 'tutorial-'));
for (const [name, [w, h, scale, svg]] of Object.entries(arts)) {
  const html = join(tmp, `${name}.html`);
  writeFileSync(html, `<!doctype html><meta charset="utf-8"><style>body{margin:0}svg{display:block}</style><svg width="${w}" height="${h}">${svg}</svg>`);
  execFileSync(browser, ['--headless', '--disable-gpu', '--hide-scrollbars', `--user-data-dir=${join(tmp, 'profile')}`, '--default-background-color=00000000', `--force-device-scale-factor=${scale}`, `--window-size=${w},${h}`, `--screenshot=${join(out, `${name}.png`)}`, pathToFileURL(html).href], { stdio: 'ignore' });
}
try { rmSync(tmp, { recursive: true, force: true }); } catch { /* 크롬이 늦게 놓으면 임시 폴더가 남는다 */ }
