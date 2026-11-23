import {readFile} from 'node:fs/promises';
import {gunzipSync} from 'node:zlib';
import {createHash} from 'node:crypto';
import {resolve,join} from 'node:path';

const base=(process.argv[2]||'https://santa-drift-racer.pages.dev').replace(/\/$/,'');
const html=await fetch(base);
const page=await html.text();
if(!html.ok||! /Build\/Web(?:\.[a-f0-9]{12})?\.wasm\.gz/.test(page))throw new Error('Missing published Unity build');
const local=resolve(process.argv[3]||'santa-racer-web');
const assets=[];
for(const [name,mime] of [['Web.data','application/octet-stream'],['Web.framework.js','application/javascript'],['Web.wasm','application/wasm']]){
 const suffix=name.slice(4).replaceAll('.', '\\.');
 const asset=new RegExp(`Build/Web(?:\\.[a-f0-9]{12})?\\.${suffix}\\.gz`).exec(page)?.[0];
 if(!asset)throw new Error(`${name}: missing asset reference`);
 const response=await fetch(`${base}/${asset}`);
 if(!response.ok||response.headers.get('content-encoding')!=='gzip'||!response.headers.get('content-type')?.startsWith(mime))throw new Error(`${name}: invalid HTTP status, encoding or MIME`);
 let actual=Buffer.from(await response.arrayBuffer());
 if(actual[0]===0x1f&&actual[1]===0x8b)actual=gunzipSync(actual);
 const expected=gunzipSync(await readFile(join(local,asset)));
 if(!actual.equals(expected))throw new Error(`${name}: deployment differs from local build`);
 assets.push({name,bytes:actual.length,sha256:createHash('sha256').update(actual).digest('hex')});
}
console.log(JSON.stringify({status:'PASS',url:base,assets},null,2));
