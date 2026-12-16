import {strict as assert} from 'node:assert';
import {readFileSync} from 'node:fs';
import {RoomProtocol,validStyle} from './room-protocol.mjs';
// The server still accepts all six appearance fields from Racer and older clients.
const source=readFileSync(new URL('../PodRacer/Assets/SantaDrift/Port/Core/GarageConfig.cs',import.meta.url),'utf8');
const options=source.split('string[][] Options = {')[1].split('};')[0];
const sizes=[...options.matchAll(/new\[\]\{([^}]+)\}/g)].map(m=>[...m[1].matchAll(/"[^"]*"/g)].length);
assert.equal(sizes.length,6);
assert.ok(validStyle(sizes.map(n=>n-1)),'maximum wire values accepted');
for(let row=0;row<sizes.length;row++){
 const invalid=[0,0,0,0,0,0];invalid[row]=sizes[row];
 assert.equal(validStyle(invalid),false,'out-of-range appearance field rejected');
}
const sessions=new Map(),messages=new Map();
const io={code:'A1B2C3',peers:()=>[...sessions],session:s=>sessions.get(s),save:(s,p)=>sessions.set(s,structuredClone(p)),remove:s=>sessions.delete(s),send:(s,p)=>{if(!messages.has(s))messages.set(s,[]);messages.get(s).push(p);},close:s=>sessions.delete(s),persist:async()=>{},alarm:async()=>{},randomCircuit:()=>2};
const room=new RoomProtocol(io);let players=[];const style=[6,5,2,2,3,2];
const send=(s,p)=>room.receive(s,JSON.stringify(p));const last=(s,op)=>messages.get(s)?.filter(x=>x.op===op).at(-1);
for(let i=0;i<8;i++){let s={id:i};players.push(s);await send(s,{op:i===0?'create':'join',name:'Noel'+i,style,characters:i===0?10:undefined});assert.equal(last(s,'welcome').slot,i);}
assert.equal(last(players[0], 'welcome').characters, 10);
await send(players[0], {op:'style', style:[9,5,2,2,3,2]});
assert.deepEqual(last(players[0], 'roster').players[0].Style, [9,5,2,2,3,2]);
assert.deepEqual(last(players[1], 'roster').players[0].Style, [0,5,2,2,3,2]);
const extra={};await send(extra,{op:'join',name:'Extra',style});assert.match(last(extra,'error').message,/plena/);assert.equal(room.peers().length,8);
await send(players[0],{op:'start'});assert.equal(room.meta.racing,false);
for(let s of players)await send(s,{op:'ready',ready:true});await send(players[1],{op:'start'});assert.equal(room.meta.racing,false);
await send(players[0],{op:'start'});assert.equal(room.meta.preparing,true);assert.equal(room.meta.circuit,2);
for(let s of players.slice(0,7))await send(s,{op:'loaded'});assert.equal(last(players[0],'start'),undefined);await send(players[7],{op:'loaded'});assert.equal(room.meta.preparing,false);assert.equal(last(players[0],'start').round,1);
await send(players[1],{op:'input',peer:999,steer:100,throttle:true});assert.equal(last(players[0],'input').peer,2);assert.equal(last(players[0],'input').steer,1);
// Height controls must reach the host along with steering, including neutral/default values from older clients.
async function inputControls(values){const session=io.session(players[1]);session.Rates.input=0;io.save(players[1],session);await send(players[1],{op:'input',steer:0,...values});return last(players[0],'input');}
let altitude=await inputControls({climb:.5,manual:true,level:.8});assert.equal(altitude.climb,.5);assert.equal(altitude.manual,true);assert.equal(altitude.level,.8);
altitude=await inputControls({climb:-8,manual:true,level:0});assert.equal(altitude.climb,-1);assert.equal(altitude.level,0);
altitude=await inputControls({climb:8,manual:true,level:8});assert.equal(altitude.climb,1);assert.equal(altitude.level,1);
altitude=await inputControls({climb:'bad',manual:'true',level:'bad'});assert.equal(altitude.climb,0);assert.equal(altitude.manual,false);assert.equal(altitude.level,-1);
altitude=await inputControls({});assert.equal(altitude.climb,0);assert.equal(altitude.manual,false);assert.equal(altitude.level,-1);
await send(players[1],{op:'frame',round:1,seq:100,data:'forged'});assert.equal(last(players[2],'frame'),undefined);
await send(players[0],{op:'frame',round:1,seq:1,data:'snapshot'});assert.equal(last(players[1],'frame').data,'snapshot');
await room.left(players[7]);assert.equal(last(players[0],'left').slot,7);assert.equal(room.peers().length,7);
await room.left(players[0]);assert.equal(room.peers().length,0);assert.equal(last(players[1],'closed').op,'closed');
console.log('PASS: 8 slots, capacity, all-ready and loaded barriers, random circuit, sender identity, input bounds, host-only snapshots, bot takeover and host departure.');
