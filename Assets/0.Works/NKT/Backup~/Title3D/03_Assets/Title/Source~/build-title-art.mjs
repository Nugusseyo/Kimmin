// 타이틀 씬 그림. 실행: node build-title-art.mjs  (../ 에 PNG 저장)
// hero_back은 3D 캐릭터가 나오기 전까지 세워 두는 임시 그림이다.
import { execFileSync } from 'node:child_process';
import { existsSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const INK = '#17131f';
const L = (w = 9) => `stroke="${INK}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"`;
const p = (d, fill, extra = L()) => `<path d="${d}" fill="${fill}" ${extra}/>`;

const FUR = '#e8792b', FUR_D = '#b5502a', STRIPE = '#8c3524', JK = '#e02a6e', JK_D = '#a11a5c', RIM = '#ffe9a8';
const tail = 'M430 800C560 850 640 760 610 650C590 575 640 530 672 560';
const headD = 'M168 300C160 180 240 130 350 130C460 130 540 180 532 300C530 350 548 372 556 392C530 392 520 396 508 412C470 462 420 474 350 474C280 474 230 462 192 412C180 396 170 392 144 392C152 372 170 350 168 300Z';
const jacketD = 'M262 462C300 446 400 446 438 462C478 480 494 520 498 580L512 806C460 836 240 836 188 806L202 580C206 520 222 480 262 462Z';
const hero = `
<path d="${tail}" fill="none" stroke="${INK}" stroke-width="66" stroke-linecap="round"/>
<path d="${tail}" fill="none" stroke="${FUR}" stroke-width="48" stroke-linecap="round"/>
<path d="${tail}" fill="none" stroke="${STRIPE}" stroke-width="48" stroke-dasharray="20 62" stroke-dashoffset="-60"/>
${p('M232 800L222 1090H322L344 860L366 1090H470L468 800Z', '#3a3560')}
<path d="M344 860L366 1090H470L468 800H400Z" fill="#2a2749"/>
${p('M212 1076C206 1120 190 1130 186 1160H330C332 1130 326 1110 326 1076Z', '#f8f7f4')}${p('M362 1076C362 1110 356 1130 358 1160H504C500 1130 484 1120 478 1076Z', '#d9d5e2')}
${p('M186 1144H330V1164H186ZM358 1144H504V1164H358Z', '#ffb51c', L(7))}
${p('M250 486C190 500 150 590 122 660C112 690 130 708 160 724L226 768L250 716L200 668L262 590Z', JK)}
${p('M450 486C510 500 550 590 578 660C588 690 570 708 540 724L474 768L450 716L500 668L438 590Z', JK_D)}
${p(jacketD, JK)}
<clipPath id="j"><path d="${jacketD}"/></clipPath><g clip-path="url(#j)"><path d="M392 440C410 600 400 700 380 850H540V440Z" fill="${JK_D}"/><path d="M180 772H520V850H180Z" fill="${INK}"/><path d="M180 784H520" stroke="#3a3560" stroke-width="7"/></g>
<path d="${jacketD}" fill="none" ${L()}/>
<g fill="#ffd9a0" transform="translate(344 636) scale(3.1)"><path d="M0 2Q15 3 15 14Q11 25 0 21Q-11 25 -15 14Q-15 3 0 2Z"/><ellipse cx="-17" cy="-3" rx="5.5" ry="8"/><ellipse cx="-6.500" cy="-14" rx="5.500" ry="8"/><ellipse cx="6.500" cy="-14" rx="5.500" ry="8"/><ellipse cx="17" cy="-3" rx="5.500" ry="8"/></g>
${p('M250 470C290 440 410 440 450 470C440 506 400 512 350 512C300 512 260 506 250 470Z', INK)}
${p('M186 232L170 66C172 50 188 48 200 58L312 146Z', FUR)}${p('M514 232L530 66C528 50 512 48 500 58L388 146Z', FUR_D)}
${p(headD, FUR)}
<clipPath id="h"><path d="${headD}"/></clipPath><g clip-path="url(#h)"><path d="M420 110C450 240 440 380 380 490H570V110Z" fill="${FUR_D}"/>
<g fill="${STRIPE}"><path d="M334 120H366L358 270Q350 286 342 270Z"/><path d="M276 120H306L316 226Q310 240 300 226Z"/><path d="M394 120H424L400 226Q390 240 384 226Z"/><path d="M140 300L232 316Q246 326 230 332L140 336ZM140 372L240 368Q252 376 240 384L140 410ZM560 300L468 316Q454 326 470 332L560 336ZM560 372L460 368Q448 376 460 384L560 410Z"/></g></g>
<path d="${headD}" fill="none" ${L()}/>
<g fill="none" stroke="${RIM}" stroke-width="8" stroke-linecap="round"><path d="M182 292C176 208 222 162 288 148"/><path d="M182 74L194 200"/><path d="M134 662C160 594 196 520 244 496"/><path d="M212 584L198 796"/><path d="M242 826L233 1068"/></g>`;

const puff = (cx, cy, s, list) => {
  const c = list.map(([x, y, r]) => `<circle cx="${cx + x * s}" cy="${cy + y * s}" r="${r * s}"/>`).join(''), id = `c${cx}`;
  return `<clipPath id="${id}">${c}</clipPath><g fill="#fffaf0">${c}</g><g clip-path="url(#${id})" fill="#cfe3f0">${list.map(([x, y, r]) => `<circle cx="${cx + (x + r * .34) * s}" cy="${cy + (y + r * .42) * s}" r="${r * s * .86}"/>`).join('')}</g><g clip-path="url(#${id})" fill="#a9c8e4">${list.map(([x, y, r]) => `<circle cx="${cx + (x + r * .5) * s}" cy="${cy + (y + r * .95) * s}" r="${r * s * .86}"/>`).join('')}</g>`;
};
const big = [[-300, 90, 120], [-190, 0, 140], [-40, -110, 170], [110, -190, 150], [220, -60, 170], [370, 40, 140], [60, 40, 190], [-90, 90, 150], [250, 110, 150], [470, 120, 90]];
const bld = (x, w, h, c) => `<path d="M${x} 1400V${1350 - h}H${x + w}V1400Z" fill="${c}"/>`;
const city = (c, seed, lo, hi) => { let o = '', x = -20, n = seed; while (x < 2400) { n = (n * 73 + 41) % 997; const w = 70 + n % 110, h = lo + (n * 7) % (hi - lo); o += bld(x, w, h, c); x += w + n % 24; } return o; };
const sky = `<linearGradient id="s" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#1c8fc4"/><stop offset=".55" stop-color="#62cfe0"/><stop offset="1" stop-color="#d8f5e4"/></linearGradient><path d="M0 0H2400V1350H0Z" fill="url(#s)"/>
${puff(560, 900, 1.25, big)}${puff(1720, 820, 1.7, big)}${puff(1180, 330, .5, big)}${city('#8fbfd6', 311, 90, 330)}${city('#5d8fb5', 97, 30, 200)}`;
const bone = `<path d="M96 40Q70 6 44 26Q8 26 22 60Q8 96 44 96Q72 116 96 82L804 74Q828 106 856 92Q892 90 878 56Q890 22 854 24Q826 4 804 40Z" fill="#fff3d6" ${L(8)}/><path d="M110 70L790 63" stroke="#e0c795" stroke-width="9" stroke-linecap="round"/>`;

const arts = { hero_back: [730, 1190, hero], title_sky: [2400, 1350, sky], title_bone: [900, 124, bone] };
const here = dirname(fileURLToPath(import.meta.url)), out = join(here, '..');
const browser = ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(existsSync);
if (!browser) throw new Error('크롬이나 엣지를 찾지 못했습니다.');
const tmp = mkdtempSync(join(tmpdir(), 'title-'));
for (const [name, [w, h, svg]] of Object.entries(arts)) {
  const html = join(tmp, `${name}.html`);
  writeFileSync(html, `<!doctype html><meta charset="utf-8"><style>body{margin:0}svg{display:block}</style><svg width="${w}" height="${h}">${svg}</svg>`);
  execFileSync(browser, ['--headless', '--disable-gpu', '--hide-scrollbars', `--user-data-dir=${join(tmp, 'profile')}`, '--default-background-color=00000000', `--window-size=${w},${h}`, `--screenshot=${join(out, `${name}.png`)}`, pathToFileURL(html).href], { stdio: 'ignore' });
}
try { rmSync(tmp, { recursive: true, force: true }); } catch { /* 크롬이 늦게 놓으면 임시 폴더가 남는다 */ }
