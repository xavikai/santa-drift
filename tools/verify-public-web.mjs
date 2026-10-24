import {readFile} from 'node:fs/promises';
import {gunzipSync} from 'node:zlib';
import {createHash} from 'node:crypto';

const base=(process.argv[2]||'https://santa-drift-xavikai.netlify.app').replace(/\/$/,'');
const html=await fetch(base);
if(!html.ok||!(await html.text()).includes('Build/Web.wasm.gz'))throw new Error('Missing published Unity build');
const assets=[];
for(const [name,mime] of [['Web.data','application/octet-stream'],['Web.framework.js','application/javascript'],['Web.wasm','application/wasm']]){
 const response=await fetch(`${base}/Build/${name}.gz`);
 if(!response.ok||response.headers.get('content-encoding')!=='gzip'||!response.headers.get('content-type')?.startsWith(mime))throw new Error(`${name}: invalid HTTP status, encoding or MIME`);
 const actual=Buffer.from(await response.arrayBuffer());
 const expected=gunzipSync(await readFile(new URL(`../web/Build/${name}.gz`,import.meta.url)));
 if(!actual.equals(expected))throw new Error(`${name}: deployment differs from local build`);
 assets.push({name,bytes:actual.length,sha256:createHash('sha256').update(actual).digest('hex')});
}
console.log(JSON.stringify({status:'PASS',url:base,assets},null,2));
