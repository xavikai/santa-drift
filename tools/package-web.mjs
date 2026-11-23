import { mkdir, readFile, writeFile, copyFile, readdir } from 'node:fs/promises';
import { gzipSync, gunzipSync } from 'node:zlib';
import { createHash } from 'node:crypto';
import { resolve, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('../', import.meta.url));
const source = resolve(process.argv[2] || join(root, 'PodRacer/Builds/Web'));
const output = resolve(process.argv[3] || join(root, 'santa-racer-web'));
const names = ['Web.data', 'Web.framework.js', 'Web.wasm'];
let html = await readFile(join(source, 'index.html'), 'utf8');
await mkdir(join(output, 'Build'), { recursive: true });
let rawBytes = 0, compressedBytes = 0;
for (const name of names) {
  const raw = await readFile(join(source, 'Build', name));
  const compressed = gzipSync(raw, { level: 9 });
  if (!gunzipSync(compressed).equals(raw)) throw new Error(`Compression failed: ${name}`);
  const fingerprint = createHash('sha256').update(raw).digest('hex').slice(0, 12);
  const publishedName = name.replace('Web.', `Web.${fingerprint}.`) + '.gz';
  await writeFile(join(output, 'Build', publishedName), compressed);
  html = html.replaceAll(`Build/${name}'`, `Build/${publishedName}'`);
  rawBytes += raw.length; compressedBytes += compressed.length;
}
const loader = await readFile(join(source, 'Build/Web.loader.js'));
const loaderName = `Web.${createHash('sha256').update(loader).digest('hex').slice(0, 12)}.loader.js`;
await writeFile(join(output, 'Build', loaderName), loader);
html = html.replaceAll('Build/Web.loader.js', `Build/${loaderName}`);
await writeFile(join(output, 'index.html'), html);
// Fitxers de la plantilla web (manifest per instal·lar-lo a pantalla completa i icones).
for (const entry of await readdir(source, { withFileTypes: true }))
  if (entry.isFile() && entry.name !== 'index.html') await copyFile(join(source, entry.name), join(output, entry.name));
await writeFile(join(output, '_headers'), `/*
  X-Content-Type-Options: nosniff
  Referrer-Policy: strict-origin-when-cross-origin
  Cache-Control: public, max-age=0, must-revalidate
/manifest.webmanifest
  Content-Type: application/manifest+json
/Build/*.wasm.gz
  Content-Type: application/wasm
  Content-Encoding: gzip
/Build/*.data.gz
  Content-Type: application/octet-stream
  Content-Encoding: gzip
/Build/*.framework.js.gz
  Content-Type: application/javascript
  Content-Encoding: gzip
`);
console.log(JSON.stringify({ source, output, rawBytes, compressedBytes, verifiedRoundTrip: true }));
