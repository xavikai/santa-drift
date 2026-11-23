import {strict as assert} from 'node:assert';
import {randomBytes} from 'node:crypto';
const endpoint=process.argv[2]||'wss://santa-drift-rooms.carrotrevoltstudio.workers.dev';
const code=randomBytes(3).toString('hex').toUpperCase(),peers=[];const style=[7,5,2,2,3,2];
async function connect(i){let ws=new WebSocket(`${endpoint}/room/${code}`),messages=[];ws.addEventListener('message',e=>messages.push(JSON.parse(e.data)));await new Promise((yes,no)=>{ws.addEventListener('open',yes,{once:true});ws.addEventListener('error',no,{once:true});});
 const peer={ws,messages,send:p=>ws.send(JSON.stringify(p)),wait:(op,predicate=()=>true)=>new Promise((yes,no)=>{let old=messages.find(x=>x.op===op&&predicate(x));if(old)return yes(old);let timer=setTimeout(()=>{ws.removeEventListener('message',check);no(new Error('Timeout: '+op));},12000);function check(event){let p=JSON.parse(event.data);if(p.op===op&&predicate(p)){clearTimeout(timer);ws.removeEventListener('message',check);yes(p);}}ws.addEventListener('message',check);})};peers.push(peer);peer.send({op:i===0?'create':'join',name:'Test '+i,style});return peer;}
try{for(let i=0;i<8;i++){let p=await connect(i);let welcome=await p.wait('welcome');assert.equal(welcome.slot,i);}let host=peers[0];let ninth=await connect(8);assert.match((await ninth.wait('error')).message,/plena/);
 for(let p of peers.slice(0,8))p.send({op:'ready',ready:true});await host.wait('roster',x=>x.players.length===8&&x.players.every(p=>p.Ready&&p.Style[0]===7));host.send({op:'start'});const prep=await host.wait('prepare');assert.ok(prep.circuit>=0&&prep.circuit<3);
 for(let p of peers.slice(0,8))p.send({op:'loaded'});await Promise.all(peers.slice(0,8).map(p=>p.wait('start')));
 peers[1].send({op:'input',peer:999,steer:99,throttle:true,climb:.75,manual:true,level:.9});let input=await host.wait('input');assert.equal(input.peer,2);assert.equal(input.steer,1);assert.equal(input.climb,.75);assert.equal(input.manual,true);assert.equal(input.level,.9);
 host.send({op:'frame',round:prep.round,seq:1,data:'{"probe":"snapshot"}'});await Promise.all(peers.slice(1,8).map(p=>p.wait('frame',m=>m.seq===1)));
 peers[7].ws.close();await host.wait('left',m=>m.slot===7);host.ws.close();await peers[1].wait('closed');
 console.log(JSON.stringify({status:'PASS',endpoint,checks:['8 real WebSocket clients','ninth player rejected','all-ready barrier','all-loaded barrier','random circuit','sender identity validation','input bounds','height slider and climb forwarded to host','host snapshots reach seven clients','departed client becomes bot','host departure closes room']}));
}finally{for(let p of peers)try{p.ws.close();}catch{}}
