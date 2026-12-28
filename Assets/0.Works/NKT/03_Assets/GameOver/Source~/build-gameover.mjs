// 게임 오버 화면 그림. 실행: node build-gameover.mjs  (../ 에 PNG 저장)
import { execFileSync } from 'node:child_process';
import { existsSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const INK = '#121114';
const here = dirname(fileURLToPath(import.meta.url)), out = join(here, '..');
const head = pathToFileURL(join(here, '../../UI/Sprites/head_player.png')).href;
// [너비, 높이, 배율, 그림]
const arts = {
  over_bg: [1920, 1080, 1, `<linearGradient id="b" x1="0" y1="0" x2="1" y2="1"><stop stop-color="#e8107f"/><stop offset="1" stop-color="#ff6a26"/></linearGradient><path d="M0 0H1920V1080H0Z" fill="url(#b)"/>`],
  over_rays: [2048, 2048, 1, Array.from({ length: 10 }, (_, i) => `<path transform="translate(1024 1024) rotate(${i * 36})" d="M0 0L-145 -1448H145Z" fill="#ffb51c"/>`).join('')],
  over_band: [3000, 520, 1, `<path d="M0 100L3000 8V520H0Z" fill="${INK}"/><path d="M0 296L3000 204" stroke="#ffb51c" stroke-width="8"/>`],
  over_badge: [330, 110, 2, `<path d="M22 8H316L300 88H8Z" fill="${INK}" transform="translate(-5 11)"/><path d="M22 8H316L300 88H8Z" fill="#35dcf0"/>`],
  // 눈만 X로 덮은 임시 얼굴. 모델이 나오면 바꾼다
  over_head: [448, 448, 1, `<image href="${head}" width="448" height="448"/><g fill="#f58a2a"><ellipse cx="130" cy="220" rx="80" ry="48"/><ellipse cx="304" cy="212" rx="72" ry="56"/></g><path d="M106 202L158 250M158 202L106 250M274 188L326 236M326 188L274 236" stroke="${INK}" stroke-width="17" stroke-linecap="round"/>`],
};
const browser = ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(existsSync);
if (!browser) throw new Error('크롬이나 엣지를 찾지 못했습니다.');
const tmp = mkdtempSync(join(tmpdir(), 'over-'));
for (const [name, [w, h, scale, svg]] of Object.entries(arts)) {
  const html = join(tmp, `${name}.html`);
  writeFileSync(html, `<!doctype html><meta charset="utf-8"><style>body{margin:0}svg{display:block}</style><svg width="${w}" height="${h}">${svg}</svg>`);
  execFileSync(browser, ['--headless', '--disable-gpu', '--hide-scrollbars', '--allow-file-access-from-files', `--user-data-dir=${join(tmp, 'profile')}`, '--default-background-color=00000000', `--force-device-scale-factor=${scale}`, `--window-size=${w},${h}`, `--screenshot=${join(out, `${name}.png`)}`, pathToFileURL(html).href], { stdio: 'ignore' });
}
try { rmSync(tmp, { recursive: true, force: true }); } catch { /* 크롬이 늦게 놓으면 임시 폴더가 남는다 */ }
