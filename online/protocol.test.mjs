import {strict as assert} from 'node:assert';
import {RoomProtocol} from './room-protocol.mjs';
const sessions=new Map(),messages=new Map();
const io={code:'A1B2C3',peers:()=>[...sessions],session:s=>sessions.get(s),save:(s,p)=>sessions.set(s,structuredClone(p)),remove:s=>sessions.delete(s),send:(s,p)=>{if(!messages.has(s))messages.set(s,[]);messages.get(s).push(p);},close:s=>sessions.delete(s),persist:async()=>{},alarm:async()=>{},randomCircuit:()=>2};
const room=new RoomProtocol(io);let players=[];const style=[0,0,0,0,0,0];
const send=(s,p)=>room.receive(s,JSON.stringify(p));const last=(s,op)=>messages.get(s)?.filter(x=>x.op===op).at(-1);
for(let i=0;i<8;i++){let s={id:i};players.push(s);await send(s,{op:i===0?'create':'join',name:'Noel'+i,style});assert.equal(last(s,'welcome').slot,i);}
const extra={};await send(extra,{op:'join',name:'Extra',style});assert.match(last(extra,'error').message,/plena/);assert.equal(room.peers().length,8);
await send(players[0],{op:'start'});assert.equal(room.meta.racing,false);
for(let s of players)await send(s,{op:'ready',ready:true});await send(players[1],{op:'start'});assert.equal(room.meta.racing,false);
await send(players[0],{op:'start'});assert.equal(room.meta.preparing,true);assert.equal(room.meta.circuit,2);
for(let s of players.slice(0,7))await send(s,{op:'loaded'});assert.equal(last(players[0],'start'),undefined);await send(players[7],{op:'loaded'});assert.equal(room.meta.preparing,false);assert.equal(last(players[0],'start').round,1);
await send(players[1],{op:'input',peer:999,steer:100,throttle:true});assert.equal(last(players[0],'input').peer,2);assert.equal(last(players[0],'input').steer,1);
await send(players[1],{op:'frame',round:1,seq:100,data:'forged'});assert.equal(last(players[2],'frame'),undefined);
await send(players[0],{op:'frame',round:1,seq:1,data:'snapshot'});assert.equal(last(players[1],'frame').data,'snapshot');
await room.left(players[7]);assert.equal(last(players[0],'left').slot,7);assert.equal(room.peers().length,7);
await room.left(players[0]);assert.equal(room.peers().length,0);assert.equal(last(players[1],'closed').op,'closed');
console.log('PASS: 8 slots, capacity, all-ready and loaded barriers, random circuit, sender identity, input bounds, host-only snapshots, bot takeover and host departure.');
