// UI 스프라이트 원본 (둥근 모서리 + 그라데이션). 실행: node build-sprites-color.mjs
// SVG를 크롬(헤드리스)으로 한 장에 그린 뒤 ffmpeg로 잘라 ../SpritesColor 에 2배 크기 PNG로 저장한다.
import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const INK = '#121114', WHITE = '#f8f7f4', YELLOW = '#ffb51c', RED = '#f0263c';
const SCALE = 2;
const OUTLINE = 0.7; // 외곽선과 검정 그림자 굵기 배율. 1이면 처음 굵기
const line = (w = 6) => `stroke="${INK}" stroke-width="${w * OUTLINE}" stroke-linejoin="round" stroke-linecap="round"`;
const ink = (d, w = 6) => `<path d="${d}" fill="none" ${line(w)}/>`;
const dot = (x, y, r, c = INK) => `<circle cx="${x}" cy="${y}" r="${r}" fill="${c}"/>`;
// 몸통: 오른쪽 아래로 밀린 두꺼운 잉크를 깔아 선 굵기가 일정하지 않게 한다
const body = (d, c) => `<path d="${d}" fill="${INK}" ${line(8)} transform="translate(${4 * OUTLINE} ${5 * OUTLINE})"/><path d="${d}" fill="${c}" ${line(6)}/>`;

// 동물·적 머리와 흐르는 배경 무늬는 Sprites 폴더의 그림을 그대로 쓴다
const ROUND = 16;
const shape = (pts, k = 1) => pts.map((p, i) => {
  const a = pts[(i + pts.length - 1) % pts.length], b = pts[(i + 1) % pts.length];
  const to = q => { const l = Math.hypot(q[0] - p[0], q[1] - p[1]), t = Math.min(ROUND * k, l / 2) / l; return [p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t].map(v => v.toFixed(1)).join(' '); };
  return ROUND ? (i ? 'L' : 'M') + to(a) + 'Q' + p.join(' ') + ' ' + to(b) : (i ? 'L' : 'M') + p.join(' ');
}).join('') + 'Z';
const edge = w => `stroke="${INK}" stroke-width="${w * OUTLINE}" stroke-linejoin="${ROUND ? 'round' : 'miter'}"`;
const GRAD = { pink: ['#f0148c', '#ff7a1e'], cyan: ['#35dcf0', '#1a7fe0'], yellow: ['#ffc928', '#ff8f12'], green: ['#7cf03c', '#19c463'] };
// 두꺼운 검정 그림자가 아래로 깔린 판
const slabby = (d, fill, w, dx, dy, id) => `<path d="${d}" fill="${INK}" ${edge(w)} transform="translate(${dx * OUTLINE} ${dy * OUTLINE})"/>${GRAD[fill] ? `<linearGradient id="${id}" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="${GRAD[fill][0]}"/><stop offset="1" stop-color="${GRAD[fill][1]}"/></linearGradient>` : ''}<path d="${d}" fill="${GRAD[fill] ? `url(#${id})` : fill}" ${edge(w)}/>`;
const sprites = {}; // 이름: [폭, 높이, svg]
const add = (name, w, h, svg) => { sprites[name] = [w, h, svg]; };
// 발톱에 찢긴 자국. 판에는 진짜 구멍을 뚫는다
const claw = (x, y, s, r) => `<g transform="translate(${x} ${y}) rotate(${r}) scale(${s})"><path d="M22 0Q20 58 -14 104Q2 52 22 0ZM54 -14Q54 60 8 128Q30 54 54 -14ZM84 2Q82 56 48 98Q66 48 84 2Z"/></g>`;
const plate = (id, d, tears, bites) => `<mask id="${id}"><path d="${d}" fill="#fff"/><g fill="#000">${tears}${bites}</g></mask><g mask="url(#${id})"><path d="${d}" fill="${INK}"/><g fill="#565264" transform="translate(-5 4)">${tears}</g></g>`;
add('plate_hp', 500, 150, plate('mh', shape([[8, 20], [494, 8], [466, 140], [14, 146]]), claw(410, 34, .74, 10), ''));
add('plate_weapon', 540, 150, plate('mw', shape([[8, 8], [532, 18], [526, 144], [38, 140]]), claw(62, 30, .84, 8), ''));
add('plate_feed', 330, 84, plate('mf', shape([[8, 14], [324, 8], [306, 74], [18, 77]], .8), '', ''));
add('name_strip', 300, 60, slabby(shape([[12, 7], [293, 5], [286, 46], [16, 47]]), WHITE, 5, -4, 6));

// 무기 카드: 흰색으로 그려 유니티에서 색을 입힌다
const card = shape([[26, 12], [238, 8], [244, 224], [16, 230]]);
for (const c of ['cyan', 'yellow']) add('card_' + c, 252, 252, slabby(card, c, 8, -7, 12, 'gc' + c));
for (const [n, c] of [['white', WHITE], ['pink', 'pink'], ['locked', '#4b4a55']]) add('slot_' + n, 96, 96, slabby(shape([[13, 8], [89, 6], [90, 80], [10, 83]]), c, 6, -3, 6, 'gs' + n));

const track = shape([[8, 6], [426, 6], [418, 32], [2, 32]], .5);
add('hp_track', 430, 38, `<path d="${track}" fill="#5b5868"/>`);
add('hp_fill_low', 430, 38, `<clipPath id="hfl"><path d="${track}"/></clipPath><linearGradient id="hgl"><stop offset="0" stop-color="#e0104f"/><stop offset="1" stop-color="#ff5a2a"/></linearGradient><path d="${track}" fill="url(#hgl)"/><path clip-path="url(#hfl)" d="M0 25H430V38H0Z" fill="#8a0b35" opacity=".55"/>`);
add('hp_fill', 430, 38, `<clipPath id="hf"><path d="${track}"/></clipPath><linearGradient id="hg"><stop offset="0" stop-color="#19c463"/><stop offset="1" stop-color="#9cf53c"/></linearGradient><path d="${track}" fill="url(#hg)"/><path clip-path="url(#hf)" d="M0 25H430V38H0Z" fill="#0b7f49" opacity=".55"/>`);

// 바리케이드: 택배 상자
const tape = `<path d="M27 5L38 4L39 20L28 21Z" fill="#f4e3b4" ${line(3)}/>`;
add('box_full', 68, 60, body('M5 7L60 4L62 51L6 53Z', '#d6a25e') + ink('M6 20L61 17', 4) + tape);
add('box_broken', 68, 60, body('M7 28L22 19L31 29L45 16L63 25L60 52L5 53Z', '#b98445') + ink('M22 19L29 42M45 16L41 38M8 40L20 46', 4));
add('box_empty', 68, 60, `<path d="M8 9L59 6L60 50L8 52Z" fill="none" stroke="#6a6776" stroke-width="4" stroke-dasharray="11 9" stroke-linecap="round"/>`);

// 웨이브 진행: 발자국
const paw = f => `<path d="M24 25Q37 26 37 36Q34 46 24 42Q14 46 11 36Q11 26 24 25Z" ${f}/><ellipse cx="10" cy="21" rx="5" ry="7" ${f}/><ellipse cx="19" cy="11" rx="5" ry="7" ${f}/><ellipse cx="31" cy="11" rx="5" ry="7" ${f}/><ellipse cx="39" cy="22" rx="5" ry="7" ${f}/>`;
add('paw_on', 50, 52, `<g transform="translate(1 2)">${paw(`fill="${INK}" ${line(9)}`)}${paw(`fill="${WHITE}"`)}</g>`);
add('paw_off', 50, 52, `<g transform="translate(1 2)" opacity=".5">${paw(`fill="${INK}"`)}</g>`);
add('icon_gold', 90, 96, slabby('M46 9A37 37 0 1 1 45.9 9Z', 'yellow', 7, -3, 6, 'gold') + `<circle cx="46" cy="46" r="28" fill="none" stroke="${INK}" stroke-width="3" opacity=".35"/><g transform="translate(46 47) scale(1.05)" fill="${INK}"><path d="M0 2Q17 3 17 16Q13 28 0 23Q-13 28 -17 16Q-17 3 0 2Z"/><ellipse cx="-19" cy="-3" rx="6" ry="9"/><ellipse cx="-7" cy="-15" rx="6" ry="9"/><ellipse cx="7" cy="-15" rx="6" ry="9"/><ellipse cx="19" cy="-3" rx="6" ry="9"/></g>`);

// 탄약 조각(48x48, 위쪽이 바깥). 무기마다 실루엣이 다르다
const pips = {
  dog: f => `<path d="M17 15Q8 18 8 10Q9 3 17 5Q24 0 31 5Q39 3 40 10Q40 18 31 15V33Q40 30 40 38Q39 45 31 43Q24 48 17 43Q9 45 8 38Q8 30 17 33Z" ${f}/>`,
  cat: f => `<path d="M28 3Q43 24 18 45Q24 26 15 14Q23 15 28 3Z" ${f}/>`,
  woodpecker: f => `<path d="M24 3L33 17V45H15V17Z" ${f}/>`,
  hedgehog: f => `<path d="M24 2L32 45Q24 39 16 45Z" ${f}/>`,
  bee: f => `<path d="M24 4L42 14V34L24 44L6 34V14Z" ${f}/>`,
  skunk: f => `<path d="M13 40Q3 38 6 28Q5 19 14 18Q17 6 28 9Q38 9 38 19Q46 23 42 32Q40 41 30 39Q22 46 13 40Z" ${f}/>`,
};
const pipColor = { dog: WHITE, cat: WHITE, woodpecker: '#f0a45c', hedgehog: WHITE, bee: YELLOW, skunk: '#b5d936' };
for (const k of Object.keys(pips)) {
  add(`pip_${k}`, 48, 48, pips[k](`fill="${pipColor[k]}" ${line(5)}`));
  add(`pip_${k}_empty`, 48, 48, pips[k](`fill="${INK}" fill-opacity=".45" ${line(3)}`));
}

// 조준점(140x140)
const two = (d, w = 6) => `<path d="${d}" fill="none" stroke="${INK}" stroke-width="${w + 7 * OUTLINE}" stroke-linecap="round"/><path d="${d}" fill="none" stroke="${WHITE}" stroke-width="${w}" stroke-linecap="round"/>`;
const cross = {
  dog: `<circle r="44" fill="none" stroke="${INK}" stroke-width="${6 + 7 * OUTLINE}"/><circle r="44" fill="none" stroke="${WHITE}" stroke-width="6"/><path d="M-10 16L0 32L10 16Z" fill="${WHITE}" ${line(4)}/>`,
  cat: [-24, 0, 24].map(x => `<path d="M${x + 8} -40Q${x - 6} 0 ${x - 8} 40Q${x + 10} 4 ${x + 8} -40Z" fill="${WHITE}" ${line(4)}/>`).join(''),
  woodpecker: two('M-46 -22V-46H-22M22 -46H46V-22M46 22V46H22M-22 46H-46V22'),
  hedgehog: [0, 60, 120, 180, 240, 300].map(a => `<path transform="rotate(${a})" d="M-7 -58L0 -30L7 -58Z" fill="${WHITE}" ${line(4)}/>`).join(''),
  bee: two('M-52 0L-26 -45H26L52 0L26 45H-26Z', 5),
  skunk: two('M-14 34L-54 -30Q0 -66 54 -30L14 34'),
};
for (const k of Object.keys(cross)) add(`cross_${k}`, 140, 140, `<g transform="translate(70 70)">${cross[k]}${k === 'cat' ? '' : `<circle r="4" fill="${k === 'bee' ? RED : WHITE}" ${line(3)}/>`}</g>`);

// ---- 무기 회전판 ----
add('wheel_disc', 484, 484, `<circle cx="242" cy="242" r="240" fill="${INK}"/>`);
add('wheel_ring', 400, 400, `<circle cx="200" cy="200" r="186" fill="none" stroke="#4b4a55" stroke-width="9" stroke-linecap="round" pathLength="720" stroke-dasharray="5 19"/>`);
add('plate_wheel', 400, 140, `<path d="${shape([[6, 6], [396, 12], [396, 134], [32, 128]])}" fill="${INK}"/>`);
add('icon_swap', 60, 56, `<g transform="translate(30 27)" fill="none" stroke="${WHITE}" stroke-width="7" stroke-linecap="round" stroke-linejoin="round"><path d="M-22 -9H18M8 -20L20 -9L8 2"/><path d="M22 11H-18M-8 0L-20 11L-8 22"/></g>`);

// ---- 세팅 화면 ----
add('set_plate', 1200, 770, `<path d="${shape([[30, 22], [1184, 16], [1162, 748], [12, 744]], 1.6)}" fill="${INK}"/>`);
for (const c of ['pink', 'cyan', 'yellow']) add('slab_' + c, 860, 1130, `<linearGradient id="sl${c}" x1="0" y1="0" x2=".5" y2="1"><stop offset="0" stop-color="${GRAD[c][0]}"/><stop offset="1" stop-color="${GRAD[c][1]}"/></linearGradient><path d="M262 0H860V1130H16Z" fill="url(#sl${c})"/>`);
add('set_row', 1280, 126, slabby(shape([[32, 9], [1272, 7], [1258, 104], [18, 107]]), WHITE, 7, -8, 11));
for (const [n, c] of [['pink', 'pink'], ['cyan', 'cyan'], ['yellow', 'yellow'], ['off', '#4b4a55']]) add('tab_' + n, 200, 100, slabby(shape([[20, 8], [194, 7], [186, 80], [12, 82]]), c, 6, -5, 9, 'gt' + n));
// 상점 구매 단추: 살 수 있으면 초록, 없으면 빨강. 그라데이션 대신 아래쪽에 단단한 그늘을 깐다
const cel = (d, base, shade, cut, id) => `<path d="${d}" fill="${INK}" ${edge(6)} transform="translate(${-5 * OUTLINE} ${9 * OUTLINE})"/><clipPath id="${id}"><path d="${d}"/></clipPath><path d="${d}" fill="${base}"/><path clip-path="url(#${id})" d="${cut}" fill="${shade}"/><path d="${d}" fill="none" ${edge(6)}/>`;
for (const [n, base, shade] of [['green', '#54d14b', '#36b244'], ['red', '#cc2a3a', '#a71c30']]) add('tab_' + n, 200, 100, cel(shape([[16, 8], [190, 8], [190, 81], [16, 81]], .9), base, shade, 'M0 65H200V100H0Z', 'gt' + n));
// 상점에 살 수 있는 것이 있을 때 뜨는 느낌표. 빨간 몸통에 흰 테두리, 그 밖에 잉크 외곽선
const bang = (c, w) => `<g fill="${c}" stroke="${c}" stroke-width="${w}" stroke-linejoin="round"><path d="M30 15Q39 11 48 16L43 57Q39 61 34 57Z"/><circle cx="38.5" cy="74" r="8.5"/></g>`;
add('icon_alert', 84, 104, `<g transform="rotate(10 39 48)"><g transform="translate(-2 4)">${bang(INK, 19)}</g>${bang(INK, 19)}${bang(WHITE, 11)}${bang(RED, 0.01)}</g>`);
add('set_list', 640, 860, `<path d="${shape([[28, 14], [630, 10], [612, 848], [10, 844]], 1.6)}" fill="${INK}"/>`);
add('set_key', 100, 58, slabby(shape([[12, 6], [95, 6], [92, 45], [9, 45]]), WHITE, 5, -3, 6));
for (const [n, a, b] of [['pink', '#f0148c', '#ff7a1e'], ['cyan', '#35dcf0', '#1a7fe0'], ['yellow', '#ffc928', '#ff8f12'], ['off', '#3a3942', '#3a3942']]) add('block_' + n, 40, 84, `<linearGradient id="b${n}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${a}"/><stop offset="1" stop-color="${b}"/></linearGradient><path d="${shape([[8, 3], [38, 3], [32, 81], [2, 81]], .3)}" fill="url(#b${n})"/>`);
add('set_arrow', 40, 52, '<path d="M6 5L36 26L7 47Z" fill="#fff"/>');
add('claw_mark', 116, 150, `<g fill="#fff">${claw(24, 18, .95, 6)}</g>`);
// 오른쪽 위 세팅 버튼. 가운데 구멍은 반대로 돌려 뚫는다
const gear = Array.from({ length: 8 }, (_, i) => [[-15, 28], [-9, 39], [9, 39], [15, 28]].map(([deg, rad]) => {
  const a = (i * 45 + deg) * Math.PI / 180;
  return `${(48 + Math.sin(a) * rad).toFixed(1)} ${(45 - Math.cos(a) * rad).toFixed(1)}`;
}).join('L')).join('L');
add('icon_gear', 96, 96, slabby(`M${gear}ZM48 33A12 12 0 1 0 48 57A12 12 0 1 0 48 33Z`, WHITE, 7, -3, 6));
// 한 장에 배치
const W = 1400, GAP = 10;
let x = GAP, y = GAP, row = 0;
const placed = Object.entries(sprites).map(([name, [w, h, svg]]) => {
  if (x + w + GAP > W) { x = GAP; y += row + GAP; row = 0; }
  const p = { name, w, h, svg, x, y };
  x += w + GAP; row = Math.max(row, h);
  return p;
});
const H = y + row + GAP;

const here = dirname(fileURLToPath(import.meta.url));
const out = join(here, '..', 'SpritesColor');
const browser = [
  'C:/Program Files/Google/Chrome/Application/chrome.exe',
  'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
].find(existsSync);
if (!browser) throw new Error('크롬이나 엣지를 찾지 못했습니다.');
mkdirSync(out, { recursive: true });
const tmp = mkdtempSync(join(tmpdir(), 'hud-'));
const html = join(tmp, 'sheet.html'), sheet = process.argv[2] ?? join(tmp, 'sheet.png');
writeFileSync(html, `<!doctype html><meta charset="utf-8"><style>body{margin:0}svg{position:absolute}</style>${placed.map(p => `<svg style="left:${p.x}px;top:${p.y}px" width="${p.w}" height="${p.h}">${p.svg}</svg>`).join('')}`);
execFileSync(browser, ['--headless', '--disable-gpu', '--hide-scrollbars', `--user-data-dir=${join(tmp, 'profile')}`, '--default-background-color=00000000',
  `--force-device-scale-factor=${SCALE}`, `--window-size=${W},${H}`, `--screenshot=${sheet}`, pathToFileURL(html).href], { stdio: 'ignore' });
for (const p of placed) {
  execFileSync('ffmpeg', ['-y', '-loglevel', 'error', '-i', sheet, '-vf',
    `crop=${p.w * SCALE}:${p.h * SCALE}:${p.x * SCALE}:${p.y * SCALE}`, '-pix_fmt', 'rgba', '-update', '1', '-frames:v', '1', join(out, `${p.name}.png`)]);
}
try { rmSync(tmp, { recursive: true, force: true }); } catch { /* 크롬이 프로필을 늦게 놓을 때가 있음. 임시 폴더라 남아도 무방 */ }
console.log(`${placed.length}개 저장: ${out}`);
