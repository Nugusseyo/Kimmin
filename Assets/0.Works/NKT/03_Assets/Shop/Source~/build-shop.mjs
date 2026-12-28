// 강화 창 그림. 실행: node build-shop.mjs  (../ 에 PNG 저장)
import { execFileSync } from 'node:child_process';
import { existsSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url)), out = join(here, '..');
// [너비, 높이, 배율, 그림]
const arts = {
  shop_header: [1364, 204, 2, '<linearGradient id="g"><stop stop-color="#ffc928"/><stop offset="1" stop-color="#ff8f12"/></linearGradient><path d="M19 6Q7 6 6 19L1 203H1357L1363 14Q1363 0 1350 0Z" fill="url(#g)"/>'],
  shop_card: [640, 246, 2, '<path d="M26 4H624Q637 4 636 16L625 230Q624 242 611 242H18Q5 242 6 230L14 16Q15 4 26 4Z" fill="#f8f7f4"/>'],
};
const browser = ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(existsSync);
if (!browser) throw new Error('크롬이나 엣지를 찾지 못했습니다.');
const tmp = mkdtempSync(join(tmpdir(), 'shop-'));
for (const [name, [w, h, scale, svg]] of Object.entries(arts)) {
  const html = join(tmp, `${name}.html`);
  writeFileSync(html, `<!doctype html><meta charset="utf-8"><style>body{margin:0}svg{display:block}</style><svg width="${w}" height="${h}">${svg}</svg>`);
  execFileSync(browser, ['--headless', '--disable-gpu', '--hide-scrollbars', '--allow-file-access-from-files', `--user-data-dir=${join(tmp, 'profile')}`, '--default-background-color=00000000', `--force-device-scale-factor=${scale}`, `--window-size=${w},${h}`, `--screenshot=${join(out, `${name}.png`)}`, pathToFileURL(html).href], { stdio: 'ignore' });
}
try { rmSync(tmp, { recursive: true, force: true }); } catch { /* 크롬이 늦게 놓으면 임시 폴더가 남는다 */ }
