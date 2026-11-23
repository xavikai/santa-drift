// Genera la plantilla de la interfície de Santa Drift: un PNG per peça amb l'aspecte actual del joc (a 2x).
// Ús: node genera-plantilla-ui.mjs <carpeta fonts> <sortida>
import { chromium } from '/opt/npm-tools/node_modules/playwright/index.mjs';
import fs from 'fs'; import path from 'path';

const [fontDir, out] = process.argv.slice(2);
fs.mkdirSync(out, { recursive: true });
const font = f => `data:font/ttf;base64,${fs.readFileSync(path.join(fontDir, f)).toString('base64')}`;
const css = `
@font-face{font-family:Lilita;src:url(${font('LilitaOne-Regular.ttf')})}
@font-face{font-family:Atkinson;src:url(${font('AtkinsonHyperlegible-Bold.ttf')})}
html,body{margin:0;background:transparent}
.p{box-sizing:border-box;white-space:nowrap;display:flex;align-items:center;justify-content:center;color:#eff6ff;font-family:Atkinson}
.lil{font-family:Lilita}`;

const S = 2; // escala de la plantilla
const pieces = [];
const add = (file, w, h, style, inner = '') => pieces.push({ file, w, h, style, inner });
const states = (base, w, h, normal, hover, pressed, disabled, inner = '') => {
  add(base, w, h, normal, inner); add(base + '-hover', w, h, hover, inner);
  add(base + '-premut', w, h, pressed, inner); add(base + '-desactivat', w, h, disabled, inner);
};

add('fons-menu', 2560, 1440, 'background:rgba(8,21,32,.78)');
add('logo', 1400, 360, 'color:#ffd782;font-size:184px;letter-spacing:6px;text-shadow:0 8px 0 rgba(0,0,0,.35)', '<span class="lil">SANTA DRIFT</span>');
add('panell', 512, 384, 'background:rgba(13,32,46,.9);border:2px solid #3f5c70;border-radius:36px');
const r = 28;
states('boto-principal', 360, 108,
  `background:#e34858;border-radius:${r}px;border-bottom:8px solid #a72a3a`,
  `background:#f46571;border-radius:${r}px;border-bottom:8px solid #a72a3a`,
  `background:#c83a4a;border-radius:${r}px;border-top:6px solid transparent;border-bottom:2px solid #a72a3a`,
  `background:#182e3a;border-radius:${r}px;border-bottom:8px solid #10222c`);
states('boto-secundari', 360, 108,
  `background:rgba(255,255,255,.06);border:2px solid #3f5c70;border-radius:${r}px`,
  `background:rgba(255,255,255,.13);border:2px solid #6f8ea3;border-radius:${r}px`,
  `background:rgba(255,255,255,.2);border:2px solid #8be9ed;border-radius:${r}px`,
  `background:rgba(255,255,255,.03);border:2px solid #24384a;border-radius:${r}px`);
states('boto', 360, 108,
  `background:#24465b;border-radius:${r}px`, `background:#33607a;border-radius:${r}px`,
  `background:#1b384a;border-radius:${r}px`, `background:#182e3a;border-radius:${r}px`);
for (const [name, glyph] of [['boto-fletxa-esquerra', '‹'], ['boto-fletxa-dreta', '›']])
  states(name, 96, 92, `background:#24465b;border-radius:24px;font-size:64px`, `background:#33607a;border-radius:24px;font-size:64px`,
    `background:#1b384a;border-radius:24px;font-size:64px`, `background:#182e3a;border-radius:24px;font-size:64px;color:#5f7a8c`, `<span style="margin-top:-10px">${glyph}</span>`);
const pause = '<svg width="44" height="44" viewBox="0 0 44 44"><rect x="9" y="6" width="9" height="32" rx="3" fill="#eff6ff"/><rect x="26" y="6" width="9" height="32" rx="3" fill="#eff6ff"/></svg>';
states('boto-rodo', 112, 112, 'background:rgba(16,36,52,.75);border:2px solid #496378;border-radius:50%', 'background:rgba(36,70,91,.9);border:2px solid #6f8ea3;border-radius:50%',
  'background:rgba(139,233,237,.35);border:2px solid #8be9ed;border-radius:50%', 'background:rgba(16,36,52,.4);border:2px solid #2b3f4f;border-radius:50%');
add('xip', 240, 80, 'background:rgba(255,255,255,.06);border:2px solid #3f5c70;border-radius:40px');
add('xip-hover', 240, 80, 'background:rgba(255,255,255,.12);border:2px solid #6f8ea3;border-radius:40px');
add('xip-actiu', 240, 80, 'background:rgba(139,233,237,.12);border:2px solid #8be9ed;border-radius:40px');
add('opcio', 640, 112, 'background:rgba(23,47,64,.92);border:2px solid #2f4b5e;border-radius:28px');
add('opcio-seleccionada', 640, 112, 'background:rgba(41,71,88,.96);border:2px solid #ffd782;border-radius:28px');
add('placa', 600, 112, 'background:#183447;border-left:12px solid #2b475a;border-radius:28px');
add('placa-jo', 600, 112, 'background:#2c4c33;border-left:12px solid #2b475a;border-radius:28px');
add('panell-hud', 320, 152, 'background:rgba(16,36,52,.86);border:2px solid #496378;border-radius:32px');
add('logo-hud', 360, 80, 'color:#ffd782;font-size:50px;letter-spacing:2px', '<span class="lil">SANTA RACER</span>');
add('avis', 400, 88, 'background:rgba(16,36,52,.84);border-radius:28px');
add('resistencia-vol-fons', 448, 12, 'background:#304b5c;border-radius:6px');
add('resistencia-vol-carrega', 448, 12, 'background:#91d6ef;border-radius:6px');
add('resistencia-vol-carrega-recarregant', 448, 12, 'background:#ffbf68;border-radius:6px');

// Controls tàctils (rodons). El text forma part de la imatge: el joc l'amaga quan hi ha imatge.
const touch = (file, fill, border, label, downFill = 'rgba(92,214,128,.6)', downBorder = '#b8ffcb', size = 256) => {
  const base = `border-radius:50%;font-size:${Math.round(size / 6)}px;letter-spacing:2px`;
  add(file, size, size, `${base};background:${fill};border:4px solid ${border}`, label);
  add(file + '-premut', size, size, `${base};background:${downFill};border:4px solid ${downBorder};transform:scale(.96)`, label);
};
const gift = (s, c = '#ffd782') => `<svg width="${s}" height="${s}" viewBox="0 0 48 48"><rect x="8" y="20" width="32" height="22" rx="3" fill="${c}"/><rect x="6" y="14" width="36" height="8" rx="2" fill="${c}"/><rect x="22" y="14" width="5" height="28" fill="#e34858"/><path d="M24 14c-6-10-14-6-10-1 2 2 7 1 10 1zm0 0c6-10 14-6 10-1-2 2-7 1-10 1z" fill="#e34858"/></svg>`;
touch('tactil-gas', 'rgba(46,125,72,.5)', 'rgba(150,240,170,.6)', '<span>GAS</span>');
touch('tactil-fre', 'rgba(16,36,52,.45)', 'rgba(255,255,255,.35)', '<span>FRENA</span>');
touch('tactil-derrapa', 'rgba(30,70,110,.5)', 'rgba(255,255,255,.35)', '<span style="font-size:36px">DERRAPA</span>');
touch('tactil-regal', 'rgba(16,36,52,.45)', 'rgba(255,255,255,.35)', gift(120));
touch('tactil-habilitat', 'rgba(16,36,52,.45)', 'rgba(255,255,255,.35)', '');
touch('tactil-recupera', 'rgba(16,36,52,.45)', 'rgba(255,255,255,.35)', '<span style="font-size:64px">↺</span>', undefined, undefined, 128);
touch('tactil-esquerra', 'rgba(16,36,52,.45)', 'rgba(255,255,255,.35)', '<span style="font-size:110px">◀</span>');
touch('tactil-dreta', 'rgba(16,36,52,.45)', 'rgba(255,255,255,.35)', '<span style="font-size:110px">▶</span>');
// Barra d'alçada del vol: el carril i el mànec que es llisca.
add('tactil-alcada', 160, 560, 'border-radius:80px;background:rgba(16,36,52,.45);border:4px solid rgba(255,255,255,.35);');
const arrowUp = '<svg width="44" height="44" viewBox="0 0 48 48"><path d="M8 32L24 12l16 20z" fill="#0b1b28"/></svg>';
add('tactil-alcada-boto', 160, 96, 'border-radius:48px;background:rgba(255,215,130,.92);border:4px solid rgba(255,255,255,.8)', arrowUp);
add('tactil-alcada-boto-premut', 160, 96, 'border-radius:48px;background:rgba(92,214,128,.95);border:4px solid #b8ffcb', arrowUp);

// Icones (96 x 96).
const icon = (file, svg) => add(file, 96, 96, '', `<svg width="96" height="96" viewBox="0 0 48 48">${svg}</svg>`);
const giftSvg = gift(96).replace(/<svg[^>]*>|<\/svg>/g, '');
icon('icona-regal', giftSvg);
icon('icona-caganer', '<path d="M12 30c0-10 6-18 14-18 6 0 10 4 10 8l-6-2c-2 3-4 6-4 12z" fill="#e34858"/><circle cx="24" cy="32" r="9" fill="#ffd7bb"/><circle cx="21" cy="31" r="1.5" fill="#21233a"/><circle cx="27" cy="31" r="1.5" fill="#21233a"/>');
icon('icona-estrella', '<path d="M24 4l6 13 14 1-11 9 4 14-13-8-13 8 4-14-11-9 14-1z" fill="#ffd782"/>');
icon('icona-pausa', '<rect x="13" y="10" width="8" height="28" rx="3" fill="#eff6ff"/><rect x="27" y="10" width="8" height="28" rx="3" fill="#eff6ff"/>');
icon('icona-recupera', '<path d="M24 8a16 16 0 1 1-15 10" fill="none" stroke="#eff6ff" stroke-width="5" stroke-linecap="round"/><path d="M4 12l6 9 8-6z" fill="#eff6ff"/>');
icon('icona-esquerra', '<path d="M32 8L12 24l20 16z" fill="#eff6ff"/>');
icon('icona-dreta', '<path d="M16 8l20 16-20 16z" fill="#eff6ff"/>');
icon('icona-amunt', '<path d="M8 32L24 12l16 20z" fill="#eff6ff"/>');
icon('icona-floc', '<g stroke="#8be9ed" stroke-width="4" stroke-linecap="round"><path d="M24 4v40M6.7 14l34.6 20M6.7 34l34.6-20"/></g>');
icon('icona-habilitat-buida', '<circle cx="24" cy="24" r="16" fill="none" stroke="#a6bdce" stroke-width="4" stroke-dasharray="6 5"/>');
icon('icona-habilitat-bola', '<circle cx="24" cy="25" r="16" fill="#eef5ff"/><circle cx="18" cy="19" r="4" fill="#c6dfeb"/>');
icon('icona-habilitat-escut', '<path d="M24 4l16 6v12c0 11-7 18-16 22C15 40 8 33 8 22V10z" fill="#8be9ed"/><path d="M24 10l10 4v8c0 7-4 12-10 15z" fill="#53aee6"/>');
icon('icona-habilitat-galetes', '<circle cx="24" cy="24" r="17" fill="#c99a62"/><circle cx="18" cy="18" r="2.5" fill="#4a2c1a"/><circle cx="29" cy="22" r="2.5" fill="#4a2c1a"/><circle cx="21" cy="30" r="2.5" fill="#4a2c1a"/>');
icon('icona-habilitat-carbo', '<path d="M10 30l6-14 12-6 10 8 2 14-12 8z" fill="#2b2a33"/><path d="M16 16l12-6 4 8-10 4z" fill="#594552"/>');
icon('icona-habilitat-reis', '<path d="M6 36l4-22 9 10 5-14 5 14 9-10 4 22z" fill="#ffd782"/><rect x="6" y="36" width="36" height="5" fill="#eab44f"/>');

// Compte enrere.
for (const [file, text, size] of [['compte-3', '3', 300], ['compte-2', '2', 300], ['compte-1', '1', 300], ['compte-som-hi', 'SOM-HI!', 120]])
  add(file, 512, 384, `color:#ffd782;font-size:${size}px;-webkit-text-stroke:10px #0b1b28;paint-order:stroke fill`, `<span class="lil">${text}</span>`);

const browser = await chromium.launch();
const page = await browser.newPage({ deviceScaleFactor: 1 });
const sizes = [];
for (const p of pieces) {
  await page.setViewportSize({ width: p.w, height: p.h });
  await page.setContent(`<style>${css}</style><div class="p" style="width:${p.w}px;height:${p.h}px;${p.style}">${p.inner}</div>`);
  await page.evaluate(() => document.fonts.ready);
  await page.screenshot({ path: path.join(out, p.file + '.png'), omitBackground: true, clip: { x: 0, y: 0, width: p.w, height: p.h } });
  sizes.push(`${p.file},${p.w},${p.h}`);
}
await browser.close();
fs.writeFileSync(path.join(out, '..', 'mides-peces.txt'), sizes.join('\n'));
console.log(pieces.length, 'peces');
