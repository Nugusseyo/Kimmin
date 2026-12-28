// HUD 스프라이트 원본 (B안: 야생 택티컬). 실행: node build-sprites.mjs
// SVG를 크롬(헤드리스)으로 한 장에 그린 뒤 ffmpeg로 잘라 ../Sprites 에 2배 크기 PNG로 저장한다.
import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const INK = '#17151d', WHITE = '#f3efe4', YELLOW = '#ffc21a', RED = '#ff4b1f';
const SCALE = 2;
const line = (w = 6) => `stroke="${INK}" stroke-width="${w}" stroke-linejoin="round" stroke-linecap="round"`;
const ink = (d, w = 6) => `<path d="${d}" fill="none" ${line(w)}/>`;
const dot = (x, y, r, c = INK) => `<circle cx="${x}" cy="${y}" r="${r}" fill="${c}"/>`;
// 몸통: 오른쪽 아래로 밀린 두꺼운 잉크를 깔아 선 굵기가 일정하지 않게 한다
const body = (d, c) => `<path d="${d}" fill="${INK}" ${line(8)} transform="translate(4 5)"/><path d="${d}" fill="${c}" ${line(6)}/>`;

// 얼굴 (220x220). 표정은 무기 성격대로 전부 다르게
const heads = {
  // 해맑고 멍청함. 눈이 따로 논다
  dog: body('M58 52Q104 24 158 48Q178 96 164 146Q146 194 108 196Q68 194 54 150Q40 100 58 52Z', '#f2d09a')
    + `<path d="M116 42Q160 38 163 92Q152 126 122 116Q104 78 116 42Z" fill="#8a5432"/>`
    + body('M60 50Q16 30 8 84Q2 138 28 158Q52 150 62 92Z', '#8a5432') + body('M156 46Q190 20 208 54Q222 92 198 104Q170 100 158 78Z', '#8a5432')
    + `<circle cx="84" cy="98" r="21" fill="#fff" ${line(5)}/><circle cx="138" cy="94" r="17" fill="#fff" ${line(5)}/>${dot(76, 104, 7)}${dot(145, 88, 6)}`
    + `<path d="M92 126Q110 118 128 125Q122 143 110 144Q97 142 92 126Z" fill="${INK}"/>` + `<path d="M74 152Q108 172 148 146Q150 158 142 166Q146 204 124 208Q104 206 108 172Q84 170 74 152Z" fill="#ff7280" ${line(5)}/>` + ink('M126 172L125 190', 4),
  // 새벽 3시에 우다다 하는 고양이. 동공 풀림
  cat: body('M24 28Q34 8 48 18L84 52H136L170 14Q186 6 194 28L198 116Q186 186 110 192Q34 188 22 114Z', '#8f97a8')
    + `<path d="M42 38L70 60L36 76ZM176 36L150 60L182 74Z" fill="#ffb7b7"/><path d="M96 51L103 82L110 52ZM114 52L120 80L126 51ZM22 124L50 128L24 136ZM198 122L170 128L196 135Z" fill="#4d5468"/>`
    + `<circle cx="68" cy="106" r="28" fill="#fff36b" ${line(5)}/><circle cx="152" cy="104" r="31" fill="#fff36b" ${line(5)}/>${dot(70, 106, 19)}${dot(151, 104, 22)}${dot(77, 98, 6, '#fff')}${dot(160, 95, 7, '#fff')}`
    + `<path d="M100 130L120 129L111 139Z" fill="${INK}"/><path d="M72 146Q110 138 150 144Q150 184 112 186Q74 184 72 146Z" fill="#a3202c" ${line(5)}/><path d="M80 146L87 163L95 144ZM126 143L134 162L142 144Z" fill="#fff" ${line(3)}/><path d="M92 176Q112 160 132 176Q112 188 92 176Z" fill="#ff7280"/>` + ink('M8 140L34 142M6 156L36 152M186 142L214 138M184 152L212 158', 4),
  // 주인공. 귀 찢어진 길고양이 대장. 만사 귀찮음
  player: body('M30 18L52 24L58 36L80 56H138L188 14L196 116Q188 186 110 192Q30 188 22 114Z', '#f58a2c')
    + `<path d="M178 38L152 60L182 78Z" fill="#ffc4a6"/><path d="M42 40L68 60L38 78Z" fill="#ffc4a6"/><path d="M98 54L104 92L112 55ZM74 58L88 80L88 56ZM138 57L126 80L126 56ZM24 122L54 126L25 134ZM195 118L166 126L193 132Z" fill="#a9481a"/>`
    + `<path d="M66 154Q86 134 108 146Q132 132 154 152Q150 186 110 190Q70 186 66 154Z" fill="#fff0d8"/>`
    + `<path d="M46 104L92 108Q90 130 70 130Q48 128 46 104Z" fill="#d6ea4c" ${line(5)}/><path d="M130 110L176 98Q178 124 156 128Q136 130 130 110Z" fill="#d6ea4c" ${line(5)}/>${ink('M40 102L94 107', 10)}${ink('M128 109L180 95', 9)}<path d="M66 108h9l-3 20h-5zM150 106h9l-2 20h-5z" fill="${INK}"/>`
    + `<path d="M99 138L121 137L111 150Z" fill="${INK}"/>` + ink('M78 164Q96 172 110 158Q128 170 150 156') + `<path d="M84 167L90 184L98 167Z" fill="#fff" ${line(4)}/>`
    + `<g transform="rotate(-24 160 66)"><rect x="136" y="56" width="50" height="19" rx="4" fill="#f7dcb8" ${line(4)}/>${dot(154, 63, 2)}${dot(163, 63, 2)}${dot(154, 69, 2)}${dot(163, 69, 2)}</g>`,
  // 너무 쪼아서 눈이 풀림
  woodpecker: `<path d="M104 54L88 4L76 32L40 4L46 38L8 28L32 60L4 74L52 100Z" fill="#e33227" ${line(7)}/>` + body('M46 86Q58 40 108 44Q160 50 164 106Q160 184 104 200H36Q26 134 46 86Z', '#363b52')
    + `<path d="M66 124Q100 98 142 122Q140 172 98 196H52Q46 146 66 124Z" fill="#fbf1dc"/>`
    + `<circle cx="104" cy="94" r="24" fill="#fff" ${line(5)}/><path d="M104 94q0 -6 6 -6q9 1 8 10q-2 11 -14 10q-14 -2 -13 -15q3 -15 17 -16" fill="none" ${line(4)}/>`
    + body('M132 96L216 112L214 122L130 142Q116 118 132 96Z', '#f7b52c') + ink('M132 119L206 117', 4) + ink('M184 88L196 78M196 96L211 90M190 146L204 156', 5),
  // 무표정. 화난 건지 알 수 없음
  hedgehog: (() => { let p = ''; const n = 17; for (let i = 0; i < n * 2; i++) { const a = i / n * Math.PI - Math.PI / 2, r = i % 2 ? 72 : [106, 94, 101][i / 2 % 3 | 0]; p += (i ? 'L' : 'M') + (110 + Math.cos(a + (i % 2 ? .05 : 0)) * r).toFixed(0) + ' ' + (106 + Math.sin(a) * r).toFixed(0); } return body(p + 'Z', '#6d4530'); })()
    + ink('M62 50L72 66M92 36L96 56M130 36L126 54M160 54L148 68M42 84L60 88M178 86L162 92', 5)
    + `<path d="M50 108Q62 72 110 76Q158 72 168 110Q168 164 110 190Q52 164 50 108Z" fill="#f6d8ae" ${line(6)}/>`
    + `<path d="M64 108H102Q102 130 83 130Q64 130 64 108ZM120 108H158Q158 130 139 130Q120 130 120 108Z" fill="#fff" ${line(5)}/>${ink('M60 107H106', 9)}${ink('M116 107H162', 9)}${dot(86, 117, 6)}${dot(136, 117, 6)}`
    + `<ellipse cx="111" cy="146" rx="15" ry="11" fill="${INK}"/>` + ink('M94 170L128 168', 6),
  // 저격수. 한쪽 눈 감고 조준 중
  bee: ink('M84 52Q66 10 36 20M136 50Q150 8 182 24', 7) + dot(34, 21, 12) + dot(184, 26, 11) + body('M34 118Q30 48 108 46Q186 46 188 114Q184 188 110 194Q38 188 34 118Z', '#f9bd1d')
    + `<path d="M62 60Q108 34 156 58L146 82Q108 64 74 84Z" fill="${INK}"/>`
    + `<circle cx="76" cy="122" r="32" fill="#8fe0ee" ${line(8)}/>${ink('M76 94V150M48 122H104', 4)}${dot(76, 122, 5, RED)}` + ink('M106 110Q126 100 186 92', 7) + ink('M124 126L144 118L166 128M128 134L142 130', 7) + ink('M96 172Q116 162 136 172', 6),
  // 자기 냄새에 만족
  skunk: body('M44 62Q22 60 26 36Q38 18 62 32L78 50H140L158 30Q184 20 194 40Q194 62 176 66Q188 104 176 134Q152 192 108 194Q60 190 42 134Q32 98 44 62Z', '#37344a')
    + `<path d="M92 50Q108 40 128 50Q122 94 132 128Q160 138 142 172Q108 194 78 172Q58 140 88 128Q100 92 92 50Z" fill="#fbf4e6"/>`
    + `<path d="M46 104Q66 90 90 108Q84 124 66 124Q50 122 46 104Z" fill="#fff" ${line(5)}/><path d="M130 108Q152 90 174 102Q170 122 154 124Q136 124 130 108Z" fill="#fff" ${line(5)}/><path d="M42 102Q66 84 94 107L90 113Q66 100 48 110ZM126 107Q152 84 178 100L172 108Q152 100 132 113Z" fill="${INK}"/>${dot(74, 114, 6)}${dot(146, 114, 6)}`
    + `<path d="M96 138L124 136L112 150Z" fill="${INK}"/>` + ink('M84 158Q108 182 146 152') + ink('M146 152L152 146', 6) + `<ellipse cx="56" cy="142" rx="11" ry="6" fill="#ff8f8f"/><ellipse cx="166" cy="138" rx="10" ry="6" fill="#ff8f8f"/>`,
};

const sprites = {}; // 이름: [폭, 높이, svg]
const add = (name, w, h, svg) => { sprites[name] = [w, h, svg]; };
for (const k of Object.keys(heads)) add(`head_${k}`, 224, 224, heads[k]);
add('head_foe', 190, 160, body('M20 108Q18 30 96 28Q172 30 172 106L170 122H22Z', '#6d5bb0') + body('M10 116L178 112L180 144L14 148Z', '#322a4a') + `<ellipse cx="98" cy="84" rx="46" ry="33" fill="#1b1626"/>${dot(98, 84, 22, RED)}${dot(90, 77, 6, '#fff')}` + ink('M118 34L132 10', 6) + dot(134, 9, 8, YELLOW) + ink('M36 60L52 50M40 74L50 68', 4));

// 발톱에 찢긴 자국. 판에는 진짜 구멍을 뚫는다
const claw = (x, y, s, r) => `<g transform="translate(${x} ${y}) rotate(${r}) scale(${s})"><path d="M22 0Q20 58 -14 104Q2 52 22 0ZM54 -14Q54 60 8 128Q30 54 54 -14ZM84 2Q82 56 48 98Q66 48 84 2Z"/></g>`;
const plate = (id, d, tears, bites) => `<mask id="${id}"><path d="${d}" fill="#fff"/><g fill="#000">${tears}${bites}</g></mask><g mask="url(#${id})"><path d="${d}" fill="${INK}"/><g fill="#565264" transform="translate(-5 4)">${tears}</g></g>`;
const bite = (x, y, r, a) => [0, 1, 2, 3].map(i => { const t = (a + i * 34) * Math.PI / 180; return `<circle cx="${(x + Math.cos(t) * r).toFixed(1)}" cy="${(y + Math.sin(t) * r).toFixed(1)}" r="${(r * .42).toFixed(1)}"/>`; }).join('') + `<circle cx="${x}" cy="${y}" r="${r * .95}"/>`;
add('plate_hp', 500, 150, plate('mh', 'M4 22L212 9L236 16L488 4L496 60L470 138L300 146L282 139L10 147Z', claw(424, 40, .74, 10), bite(500, 146, 34, 175)));
add('plate_weapon', 540, 150, plate('mw', 'M26 12L250 4L268 12L534 16L530 144L330 140L306 147L40 142L14 84Z', claw(50, 34, .84, 8), bite(0, 6, 30, -5)));
add('plate_feed', 330, 84, plate('mf', 'M8 16L170 8L186 15L324 6L318 70L200 78L18 74Z', '', bite(334, 82, 20, 175)));
add('name_strip', 300, 60, `<path d="M6 12L294 3L290 50L150 54L10 57Z" fill="${WHITE}" ${line(5)}/>`);

// 무기 카드: 흰색으로 그려 유니티에서 색을 입힌다
const card = 'M22 14L226 6L244 228L8 244Z';
add('card', 252, 252, `<path d="${card}" fill="${INK}" transform="translate(5 6)"/><path d="${card}" fill="#fff" ${line(7)}/><clipPath id="cc"><path d="${card}"/></clipPath><g clip-path="url(#cc)" stroke="#d2d0d8" stroke-width="9" stroke-linecap="round">${[...Array(9)].map((_, i) => `<path d="M${130 + i * 15} ${258 - (i % 3) * 9}L${222 + i * 9} ${150 - (i * 7) % 23 + i * 3}"/>`).join('')}</g>`);
add('slot_card', 96, 96, `<path d="M10 9L86 5L91 85L5 91Z" fill="#fff" ${line(6)}/>`);

const track = 'M5 8L210 4L424 7L418 30L190 33L3 30Z';
add('hp_track', 430, 38, `<path d="${track}" fill="#5b5868"/>`);
add('hp_fill', 430, 38, `<path d="${track}" fill="#fff"/><path d="M12 25L190 28L412 25L411 30L190 33L4 30Z" fill="#c9c7d0"/>`);

// 바리케이드: 택배 상자
const tape = `<path d="M27 5L38 4L39 20L28 21Z" fill="#f4e3b4" ${line(3)}/>`;
add('box_full', 68, 60, body('M5 7L60 4L62 51L6 53Z', '#d6a25e') + ink('M6 20L61 17', 4) + tape);
add('box_broken', 68, 60, body('M7 28L22 19L31 29L45 16L63 25L60 52L5 53Z', '#b98445') + ink('M22 19L29 42M45 16L41 38M8 40L20 46', 4));
add('box_empty', 68, 60, `<path d="M8 9L59 6L60 50L8 52Z" fill="none" stroke="#6a6776" stroke-width="4" stroke-dasharray="11 9" stroke-linecap="round"/>`);

// 웨이브 진행: 발자국
const paw = f => `<path d="M24 25Q37 26 37 36Q34 46 24 42Q14 46 11 36Q11 26 24 25Z" ${f}/><ellipse cx="10" cy="21" rx="5" ry="7" ${f}/><ellipse cx="19" cy="11" rx="5" ry="7" ${f}/><ellipse cx="31" cy="11" rx="5" ry="7" ${f}/><ellipse cx="39" cy="22" rx="5" ry="7" ${f}/>`;
add('paw_on', 50, 52, `<g transform="translate(1 2)">${paw(`fill="${INK}" ${line(9)}`)}${paw(`fill="${WHITE}"`)}</g>`);
add('paw_off', 50, 52, `<g transform="translate(1 2)" opacity=".5">${paw(`fill="${INK}"`)}</g>`);
add('icon_feed', 90, 96, body('M16 10L26 15L34 7L43 15L52 8L60 15L68 7L74 12L70 26L78 87Q44 94 9 86L19 25Z', YELLOW) + ink('M20 25L70 27', 5) + `<path d="M29 53Q22 42 34 44Q40 46 38 55L53 53Q50 45 57 43Q67 42 61 53Q72 58 61 65Q54 68 53 61L38 62Q37 70 29 66Q18 60 29 53Z" fill="${INK}"/>`);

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
const two = (d, w = 6) => `<path d="${d}" fill="none" stroke="${INK}" stroke-width="${w + 7}" stroke-linecap="round"/><path d="${d}" fill="none" stroke="${WHITE}" stroke-width="${w}" stroke-linecap="round"/>`;
const cross = {
  dog: `<circle r="44" fill="none" stroke="${INK}" stroke-width="13"/><circle r="44" fill="none" stroke="${WHITE}" stroke-width="6"/><path d="M-10 16L0 32L10 16Z" fill="${WHITE}" ${line(4)}/>`,
  cat: [-24, 0, 24].map(x => `<path d="M${x + 8} -40Q${x - 6} 0 ${x - 8} 40Q${x + 10} 4 ${x + 8} -40Z" fill="${WHITE}" ${line(4)}/>`).join(''),
  woodpecker: two('M-46 -22V-46H-22M22 -46H46V-22M46 22V46H22M-22 46H-46V22'),
  hedgehog: [0, 60, 120, 180, 240, 300].map(a => `<path transform="rotate(${a})" d="M-7 -58L0 -30L7 -58Z" fill="${WHITE}" ${line(4)}/>`).join(''),
  bee: two('M-52 0L-26 -45H26L52 0L26 45H-26Z', 5),
  skunk: two('M-14 34L-54 -30Q0 -66 54 -30L14 34'),
};
for (const k of Object.keys(cross)) add(`cross_${k}`, 140, 140, `<g transform="translate(70 70)">${cross[k]}${k === 'cat' ? '' : `<circle r="4" fill="${k === 'bee' ? RED : WHITE}" ${line(3)}/>`}</g>`);

// ---- 세팅 화면 ----
// 가장자리를 찢긴 종이처럼 흔든다. 같은 그림이 나오도록 난수 씨앗을 고정
let seed = 7;
const rnd = (a, b) => { seed = seed * 16807 % 2147483647; return a + (b - a) * seed / 2147483647; };
const torn = (points, jitter = 5, step = 34) => points.map((a, i) => {
  const b = points[(i + 1) % points.length], len = Math.hypot(b[0] - a[0], b[1] - a[1]), n = Math.max(1, len / step | 0);
  return [...Array(n)].map((_, k) => { const t = k / n, o = k ? rnd(-jitter, jitter) : 0; return `${(a[0] + (b[0] - a[0]) * t + o * (b[1] - a[1]) / len).toFixed(1)} ${(a[1] + (b[1] - a[1]) * t - o * (b[0] - a[0]) / len).toFixed(1)}`; }).join('L');
}).join('L').replace(/^/, 'M') + 'Z';
add('set_plate', 1200, 770, `<path d="${torn([[26, 26], [620, 12], [1182, 26], [1150, 380], [1172, 746], [560, 758], [10, 742], [38, 380]], 7, 36)}" fill="${INK}"/>`);
add('set_slab', 860, 1130, `<path d="${torn([[250, 6], [856, 6], [856, 1126], [12, 1126], [110, 660]], 16, 46)}" fill="${RED}"/>`);
add('set_row', 1280, 126, `<path d="${torn([[10, 18], [670, 8], [1270, 16], [1260, 112], [570, 108], [22, 118]], 4, 30)}" fill="${WHITE}" ${line(8)}/>`);
add('set_tab', 200, 100, `<path d="${torn([[8, 12], [192, 7], [188, 88], [13, 93]], 2.5, 24)}" fill="#fff" ${line(7)}/>`);
add('set_list', 640, 860, `<path d="${torn([[14, 22], [330, 8], [626, 20], [612, 430], [630, 842], [300, 852], [10, 838], [26, 430]], 6, 36)}" fill="${INK}"/>`);
add('set_key', 100, 58, `<path d="${torn([[8, 8], [92, 6], [94, 50], [6, 52]], 1.5, 20)}" fill="${WHITE}" ${line(5)}/>`);
add('set_block', 40, 84, '<path d="M8 4L38 2L33 80L2 82Z" fill="#fff"/>');
add('set_arrow', 40, 52, '<path d="M6 5L36 26L7 47Z" fill="#fff"/>');
add('claw_mark', 116, 150, `<g fill="#fff">${claw(24, 18, .95, 6)}</g>`);
// 흐르는 배경 무늬(512x512, 이어 붙여도 티 안 나게 가장자리 도형은 반대쪽에도 그린다)
const basic = [
  f => `<circle r="38" ${f}/>`,
  f => `<path d="M0 -44L42 32L-42 32Z" ${f}/>`,
  f => `<path d="M-35 -35H35V35H-35Z" ${f}/>`,
  f => `<path d="M-34 -34L34 34M34 -34L-34 34" ${f}/>`,
];
const tile = (cells, scale, solid) => {
  const size = 512 / cells; let out = '';
  for (let j = 0; j < cells; j++) for (let i = 0; i < cells; i++) {
    const kind = (i + j * 2 + (j >> 1)) % 4, turn = rnd(-28, 28).toFixed(1);
    const cx = (i + .5 + (j % 2) / 2) * size, cy = (j + .5) * size;
    const style = solid && kind !== 3 ? 'fill="#fff"' : `fill="none" stroke="#fff" stroke-width="${solid ? 24 : 13}" stroke-linejoin="round"`;
    for (const dx of [-512, 0, 512]) for (const dy of [-512, 0, 512]) out += `<g transform="translate(${cx + dx} ${cy + dy}) rotate(${turn}) scale(${scale})">${basic[kind](style)}</g>`;
  }
  return out;
};
add('tile_big', 512, 512, tile(2, 1.7, true));
add('tile_small', 512, 512, tile(4, .62, false));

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
const out = join(here, '..', 'Sprites');
const browser = [
  'C:/Program Files/Google/Chrome/Application/chrome.exe',
  'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
].find(existsSync);
if (!browser) throw new Error('크롬이나 엣지를 찾지 못했습니다.');
mkdirSync(out, { recursive: true });
const tmp = mkdtempSync(join(tmpdir(), 'hud-'));
const html = join(tmp, 'sheet.html'), sheet = process.argv[2] ?? join(tmp, 'sheet.png');
writeFileSync(html, `<!doctype html><meta charset="utf-8"><style>body{margin:0}svg{position:absolute}</style><svg width="0" height="0"><filter id="hand" x="-5%" y="-5%" width="110%" height="110%"><feTurbulence type="fractalNoise" baseFrequency=".028" numOctaves="2" seed="4"/><feDisplacementMap in="SourceGraphic" scale="6" xChannelSelector="R" yChannelSelector="G"/></filter></svg>${placed.map(p => `<svg style="left:${p.x}px;top:${p.y}px" width="${p.w}" height="${p.h}">${/^(cross|pip|tile)/.test(p.name) ? p.svg : `<g filter="url(#hand)">${p.svg}</g>`}</svg>`).join('')}`);
execFileSync(browser, ['--headless', '--disable-gpu', '--hide-scrollbars', `--user-data-dir=${join(tmp, 'profile')}`, '--default-background-color=00000000',
  `--force-device-scale-factor=${SCALE}`, `--window-size=${W},${H}`, `--screenshot=${sheet}`, pathToFileURL(html).href], { stdio: 'ignore' });
for (const p of placed) {
  execFileSync('ffmpeg', ['-y', '-loglevel', 'error', '-i', sheet, '-vf',
    `crop=${p.w * SCALE}:${p.h * SCALE}:${p.x * SCALE}:${p.y * SCALE}`, '-pix_fmt', 'rgba', '-update', '1', '-frames:v', '1', join(out, `${p.name}.png`)]);
}
try { rmSync(tmp, { recursive: true, force: true }); } catch { /* 크롬이 프로필을 늦게 놓을 때가 있음. 임시 폴더라 남아도 무방 */ }
console.log(`${placed.length}개 저장: ${out}`);
