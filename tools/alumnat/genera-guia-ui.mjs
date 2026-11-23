// Esquemes de la interfície amb el nom de cada peça (guia per a l'alumnat).
import { chromium } from '/opt/npm-tools/node_modules/playwright/index.mjs';
import fs from 'fs'; import path from 'path';
const [pieces, fontDir, out] = process.argv.slice(2);
const img = f => `data:image/png;base64,${fs.readFileSync(path.join(pieces, f + '.png')).toString('base64')}`;
const font = f => `data:font/ttf;base64,${fs.readFileSync(path.join(fontDir, f)).toString('base64')}`;
const css = `@font-face{font-family:Lilita;src:url(${font('LilitaOne-Regular.ttf')})}@font-face{font-family:Atk;src:url(${font('AtkinsonHyperlegible-Bold.ttf')})}
body{margin:0;width:1920px;height:1080px;position:relative;overflow:hidden;font-family:Atk;color:#eff6ff;
 background:linear-gradient(#8fb4cf,#dfeaf2 60%,#f4f8fb)}
.i{position:absolute;background-size:100% 100%}
.s{position:absolute;border-style:solid;box-sizing:border-box}
.t{position:absolute;display:flex;align-items:center;justify-content:center;font-size:30px;letter-spacing:1px}
.tag{position:absolute;background:#ff8a2a;color:#111;font:700 19px Atk;padding:3px 9px;border-radius:7px;white-space:nowrap;box-shadow:0 2px 6px rgba(0,0,0,.4)}
h1{position:absolute;left:24px;bottom:12px;margin:0;font:700 26px Atk;color:#0b1b28;background:rgba(255,255,255,.85);padding:6px 14px;border-radius:8px}`;
// Peça amb 9-slice a qualsevol mida (border-image) i peça estirada.
const slice = (f, x, y, w, h, s, inner = '') => `<div class="s" style="left:${x}px;top:${y}px;width:${w}px;height:${h}px;border-width:${s / 2}px;border-image:url(${img(f)}) ${s} fill stretch"></div>` + (inner ? `<div class="t" style="left:${x}px;top:${y}px;width:${w}px;height:${h}px">${inner}</div>` : '');
const pic = (f, x, y, w, h) => `<div class="i" style="left:${x}px;top:${y}px;width:${w}px;height:${h}px;background-image:url(${img(f)})"></div>`;
const tag = (t, x, y) => `<div class="tag" style="left:${x}px;top:${y}px">${t}</div>`;

const menu = pic('fons-menu', 0, 0, 1920, 1080) + pic('logo', 560, 60, 800, 206) + tag('logo.png', 900, 250) + tag('fons-menu.png', 30, 30)
 + slice('panell', 300, 330, 620, 520, 48) + tag('panell.png', 310, 300)
 + `<div class="t" style="left:300px;top:350px;width:620px;height:60px;font-family:Lilita;font-size:44px;color:#ffd782">UN JUGADOR</div>`
 + slice('boto-fletxa-esquerra', 340, 440, 96, 92, 0) + pic('boto-fletxa-esquerra', 340, 440, 96, 92) + pic('boto-fletxa-dreta', 784, 440, 96, 92)
 + `<div class="t" style="left:440px;top:440px;width:340px;height:92px;font-size:30px">Viaducte Polar</div>` + tag('boto-fletxa-esquerra / -dreta.png', 340, 536)
 + slice('boto-principal', 350, 600, 520, 108, 36, 'A LA GRAELLA!') + tag('boto-principal.png', 640, 712)
 + slice('boto-secundari', 350, 740, 520, 90, 36, 'GARATGE') + tag('boto-secundari.png', 640, 834)
 + slice('panell', 1000, 330, 620, 520, 48)
 + `<div class="t" style="left:1000px;top:350px;width:620px;height:60px;font-family:Lilita;font-size:44px;color:#ffd782">ONLINE</div>`
 + slice('boto', 1050, 450, 520, 108, 36, 'CREA UNA SALA') + tag('boto.png', 1330, 562)
 + slice('boto', 1050, 600, 520, 108, 36, 'ENTRA AMB CODI')
 + slice('xip', 1040, 900, 200, 80, 38, '<span style="font-size:24px;color:#a6bdce">SO</span>') + slice('xip-actiu', 1260, 900, 260, 80, 38, '<span style="font-size:24px;color:#8be9ed">INCLINACIÓ</span>') + tag('xip.png / xip-actiu.png', 1530, 920)
 + `<h1>Menú principal · on va cada peça</h1>`;

const hud = pic('fons-menu', 0, 0, 0, 0)
 + `<div style="position:absolute;left:0;top:0;width:1920px;height:1080px;background:linear-gradient(#5d86a8,#cfe0ec 55%,#eef4f8)"></div>`
 + slice('panell-hud', 30, 24, 260, 116, 34, '<span style="font-family:Lilita;font-size:44px">2 / 3</span>') + tag('panell-hud.png', 40, 146)
 + slice('panell-hud', 310, 24, 200, 116, 34, '<span style="font-family:Lilita;font-size:44px">3r</span>')
 + pic('logo-hud', 540, 40, 300, 66) + tag('logo-hud.png', 600, 112)
 + pic('boto-rodo', 1810, 24, 84, 84) + pic('icona-pausa', 1830, 44, 44, 44) + tag('boto-rodo.png + icona-pausa.png', 1560, 116)
 + pic('compte-2', 800, 360, 320, 240) + tag('compte-3 / 2 / 1 / som-hi.png', 820, 600)
 + pic('tactil-alcada', 56, 472, 152, 560) + pic('tactil-alcada-boto', 64, 760, 136, 88) + pic('icona-amunt', 110, 782, 44, 44) + tag('tactil-alcada.png', 30, 440) + tag('tactil-alcada-boto.png', 40, 712)
 + slice('panell-hud', 690, 760, 380, 104, 34)
 + '<div class="t" style="left:705px;top:774px;width:348px;height:27px;font-size:20px">RESISTÈNCIA DE VOL</div>'
 + pic('resistencia-vol-fons', 708, 818, 344, 12) + pic('resistencia-vol-carrega', 708, 818, 210, 12)
 + tag('resistencia-vol-fons.png', 708, 876)
 + tag('resistencia-vol-carrega.png / -recarregant.png', 708, 914)
 + pic('tactil-regal', 248, 848, 184, 184) + tag('tactil-regal.png', 440, 940)
 + pic('tactil-habilitat', 260, 644, 160, 160) + pic('icona-habilitat-bola', 300, 684, 80, 80) + tag('tactil-habilitat.png + icona-habilitat-*.png', 430, 700)
 + pic('tactil-recupera', 282, 484, 116, 116) + tag('tactil-recupera.png', 400, 520)
 + pic('tactil-fre', 1664, 568, 168, 168) + tag('tactil-fre.png', 1680, 536) + pic('tactil-derrapa', 1344, 816, 224, 224) + tag('tactil-derrapa.png', 1360, 784)
 + pic('tactil-gas', 1600, 768, 272, 272) + tag('tactil-gas.png', 1660, 736)
 + tag('Es gira inclinant el mòbil · amb botons: tactil-esquerra / -dreta.png', 640, 1036)
 + `<h1>Cursa (HUD i controls tàctils) · on va cada peça</h1>`;

const browser = await chromium.launch(); const page = await browser.newPage({ viewport: { width: 1920, height: 1080 } });
for (const [name, html] of [['guia-ui-menu', menu], ['guia-ui-cursa', hud]]) {
  await page.setContent(`<style>${css}</style>${html}`); await page.evaluate(() => document.fonts.ready);
  await page.screenshot({ path: path.join(out, name + '.png') });
}
await browser.close(); console.log('ok');
