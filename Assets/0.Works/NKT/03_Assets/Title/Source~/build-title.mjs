// 타이틀 화면 그림. 실행: node build-title.mjs  (../ 에 2배 크기 PNG 저장)
import { execFileSync } from 'node:child_process';
import { existsSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const INK = '#121114', WHITE = '#f8f7f4';
const at = (x, y, s, r, svg) => `<g transform="translate(${x} ${y}) rotate(${r}) scale(${s})">${svg}</g>`;
const ln = (d, w = 5) => `<path d="${d}" fill="none" stroke="${WHITE}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"/>`;
const so = (d, c = WHITE) => `<path d="${d}" fill="${c}"/>`;
const dash = d => `<path d="${d}" fill="none" stroke="${WHITE}" stroke-width="5" stroke-linecap="round" stroke-dasharray="20 20"/>`;

// 낙서들. 원점이 가운데
const parcel = ln('M-44 -16L4 -34L46 -14V32L-2 52L-44 30ZM-44 -16L-2 4L46 -14M-2 4V52M-22 -25L24 -5V12');
const bone = ln('M-30 -8Q-36 -26 -48 -18Q-64 -18 -58 -2Q-64 14 -48 16Q-38 24 -30 8L30 8Q38 24 48 16Q64 14 58 -2Q64 -18 48 -18Q36 -26 30 -8Z');
const fish = ln('M-46 0Q-10 -34 30 0L54 -20V20L30 0Q-10 34 -46 0Z') + `<circle cx="-24" cy="-5" r="4" fill="${WHITE}"/>` + ln('M-8 -12Q0 0 -8 12', 4);
const paw = (c = WHITE) => `<g fill="${c}"><path d="M0 2Q17 3 17 16Q13 28 0 23Q-13 28 -17 16Q-17 3 0 2Z"/><ellipse cx="-19" cy="-3" rx="6" ry="9"/><ellipse cx="-7" cy="-15" rx="6" ry="9"/><ellipse cx="7" cy="-15" rx="6" ry="9"/><ellipse cx="19" cy="-3" rx="6" ry="9"/></g>`;
const spark = so('M0 -20Q3 -3 20 0Q3 3 0 20Q-3 3 -20 0Q-3 -3 0 -20Z');
const claw = so('M22 0Q20 58 -14 104Q2 52 22 0ZM54 -14Q54 60 8 128Q30 54 54 -14ZM84 2Q82 56 48 98Q66 48 84 2Z');
const cross = ln('M-15 -15L15 15M15 -15L-15 15', 6);
const flag = ln('M0 50V-50') + so('M2 -50L44 -36L2 -20Z');
const catFace = ln('M-34 -8L-32 -40L-12 -24Q0 -28 12 -24L32 -40L34 -8Q38 28 0 30Q-38 28 -34 -8Z') + `<circle cx="-13" cy="0" r="4" fill="${WHITE}"/><circle cx="13" cy="0" r="4" fill="${WHITE}"/>` + ln('M-7 11Q0 18 7 11M-28 8L-48 4M-28 14L-46 18M28 8L48 4M28 14L46 18', 4);
const tower = (h, w) => ln(`M0 0V-${h}H${w}V0`) + Array.from({ length: Math.floor(h / 46) }, (_, i) => so(`M14 -${h - 18 - i * 46}h${w / 2 - 20}v18h-${w / 2 - 20}ZM${w / 2 + 6} -${h - 18 - i * 46}h${w / 2 - 20}v18h-${w / 2 - 20}Z`)).join('');
const solidBox = (x, y, w, h) => so(`M${x} ${y}h${w}v${h}h-${w}Z`) + `<path d="M${x} ${y + h * .3}h${w}M${x + w * .4} ${y}v${h * .5}h${w * .2}v-${h * .5}" fill="none" stroke="${INK}" stroke-width="4"/>`;

const doodles = `
${at(1700, 780, 1, 0, tower(330, 110))}${at(1590, 780, 1, 0, tower(210, 96))}${at(1824, 780, 1, 0, tower(180, 90))}
${dash('M900 180C1010 90 1090 210 1200 130S1380 60 1470 140')}${dash('M1560 420C1660 360 1700 470 1830 380')}
${at(860, 212, 1.1, -8, parcel)}${at(1530, 165, 1.9, 12, paw())}${at(1850, 330, 1.2, -14, paw())}
${at(1760, 190, 1.2, 10, parcel)}${at(900, 470, .9, 6, parcel)}
${at(1300, 90, 1, 18, bone)}${at(900, 610, 1.05, -24, bone)}
${at(1660, 330, 1, -14, fish)}${at(760, 340, .85, 14, fish)}
${at(700, 110, .9, 10, catFace)}${at(1840, 90, .9, -8, catFace)}
${[[820, 780, 24], [880, 740, 40], [930, 790, 30], [990, 745, 44]].map(([x, y, r]) => at(x, y, .9, r, paw())).join('')}
${[[640, 230, 1], [990, 90, .8], [1000, 330, 1], [1630, 80, .9], [1890, 210, .7], [820, 570, .8], [1540, 560, 1], [1400, 40, .6]].map(([x, y, s]) => at(x, y, s, 0, spark)).join('')}
${at(1200, 430, .9, 0, cross)}${at(1590, 520, .8, 0, cross)}${at(1070, 215, .7, 0, cross)}`;

// 아래 오른쪽: 바리케이드 언덕
const hill = `<path d="M560 1080L1010 890L1330 930L1920 800V1080Z" fill="${INK}"/>
${at(1010, 838, 1, 0, flag)}
${[[1090, 838, 74, 66], [1172, 850, 62, 62], [1110, 786, 58, 52], [1250, 868, 80, 60], [1560, 806, 84, 78], [1652, 796, 70, 68], [1590, 744, 66, 62], [1740, 772, 88, 74], [1766, 712, 62, 60], [1840, 764, 66, 60]].map(b => solidBox(...b)).join('')}
${at(1450, 982, 1, -4, catFace)}${at(1570, 978, 1, 14, bone)}${at(1290, 985, 1, -8, paw())}${at(1360, 1000, 1, 10, paw())}${at(1680, 960, 1, -6, paw())}${at(1800, 940, .9, 0, parcel)}${at(1110, 945, .8, 0, spark)}${at(1600, 930, .7, 0, spark)}${dash('M900 1010C1000 940 1090 1030 1190 985')}`;

const bigPaw = 'M0 -20C130 -20 190 70 186 150C180 236 90 232 0 208C-90 232 -180 236 -186 150C-190 70 -130 -20 0 -20Z';
const toes = [[-236, -40, 74, 104, -24], [-90, -170, 78, 112, -7], [90, -170, 78, 112, 7], [236, -40, 74, 104, 24]];
const pawShape = `<path d="${bigPaw}"/>` + toes.map(([x, y, rx, ry, r]) => `<ellipse transform="translate(${x} ${y}) rotate(${r})" rx="${rx}" ry="${ry}"/>`).join('');
const stage = `<defs><pattern id="ht" width="16" height="16" patternUnits="userSpaceOnUse" patternTransform="rotate(28)"><circle cx="8" cy="8" r="4.200" fill="#35dcf0"/></pattern><clipPath id="pc">${pawShape}</clipPath></defs>
<g transform="translate(400 390) rotate(8) scale(1.06)"><g fill="${INK}" transform="translate(-14 24)">${pawShape}</g><g fill="${WHITE}">${pawShape}</g><g clip-path="url(#pc)"><path d="M-400 40L400 -60V320H-400Z" fill="url(#ht)" opacity=".55"/></g></g>`;

const grad = (id, a, b, x2 = 1, y2 = 1) => `<linearGradient id="${id}" x1="0" y1="0" x2="${x2}" y2="${y2}"><stop offset="0" stop-color="${a}"/><stop offset="1" stop-color="${b}"/></linearGradient>`;
const arts = {
  title_bg: [1920, 1080, `${grad('b', '#e8107f', '#ff6a26')}<path d="M0 0H1920V1080H0Z" fill="url(#b)"/><path d="M700 1080L1240 0H1600L1500 1080Z" fill="#ff8a2e" opacity=".35"/>`],
  title_beam: [700, 1500, `${grad('bm', '#ffc928', '#ff9d1a', 0, 1)}<path d="M330 0H370L700 1500H0Z" fill="url(#bm)"/>`],
  title_doodles: [1920, 1080, doodles],
  title_hill: [1920, 1080, hill],
  title_stage: [800, 760, stage],
  title_panel: [900, 1080, `<path d="M0 0H470L872 1080H0Z" fill="#ffb51c"/><path d="M0 0H448L850 1080H0Z" fill="${INK}"/>`],
  title_cover: [2600, 1080, `<path d="M0 0H2180L2580 1080H0Z" fill="${INK}"/>`],
  title_badge: [360, 360, `<circle cx="180" cy="184" r="168" fill="${INK}"/><circle cx="180" cy="176" r="166" fill="${WHITE}"/><circle cx="180" cy="176" r="146" fill="${INK}"/>${grad('bd', '#35dcf0', '#1a7fe0')}<circle cx="180" cy="176" r="118" fill="url(#bd)"/>`],
  title_card: [560, 120, `${grad('cd', '#ffc928', '#ff8f12')}<path d="M34 10H536Q552 10 549 26L538 86Q535 100 520 100H20Q6 100 9 84L18 26Q20 10 34 10Z" fill="url(#cd)"/>`],
  title_cursor: [80, 80, `<g transform="translate(40 38) scale(1.35)">${paw('#ffb51c')}</g>`],
};
const here = dirname(fileURLToPath(import.meta.url)), out = join(here, '..');
const browser = ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(existsSync);
if (!browser) throw new Error('크롬이나 엣지를 찾지 못했습니다.');
const tmp = mkdtempSync(join(tmpdir(), 'title-'));
for (const [name, [w, h, svg]] of Object.entries(arts)) {
  const html = join(tmp, `${name}.html`), scale = w >= 1920 ? (name === 'title_bg' || name === 'title_cover' ? 1 : 2) : 2;
  writeFileSync(html, `<!doctype html><meta charset="utf-8"><style>body{margin:0}svg{display:block}</style><svg width="${w}" height="${h}">${svg}</svg>`);
  execFileSync(browser, ['--headless', '--disable-gpu', '--hide-scrollbars', `--user-data-dir=${join(tmp, 'profile')}`, '--default-background-color=00000000', `--force-device-scale-factor=${scale}`, `--window-size=${w},${h}`, `--screenshot=${join(out, `${name}.png`)}`, pathToFileURL(html).href], { stdio: 'ignore' });
}
try { rmSync(tmp, { recursive: true, force: true }); } catch { /* 크롬이 늦게 놓으면 임시 폴더가 남는다 */ }
