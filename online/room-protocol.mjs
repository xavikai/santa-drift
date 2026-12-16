const legacyCharacters = 8;
const styleSizes=[10,6,3,3,4,3];
export const validStyle=a=>Array.isArray(a)&&a.length===6&&a.every((v,i)=>Number.isInteger(v)&&v>=0&&v<styleSizes[i]);
export class RoomProtocol {
 constructor(io,meta={racing:false,preparing:false,round:0,circuit:0,seq:-1}){this.io=io;this.meta=meta;}
 peers(){return this.io.peers().filter(([,p])=>p?.Peer);}
 send(ws,p){this.io.send(ws,p);}
 broadcast(p,except=null){for(const [ws] of this.peers())if(ws!==except)this.send(ws,p);}
 roster(){
  const peers = this.peers();
  for (const [ws, receiver] of peers) {
   const characters = receiver.Characters ?? legacyCharacters;
   const players = peers.map(([, p]) => ({
    Peer: p.Peer, Slot: p.Slot, Name: p.Name, Ready: p.Ready,
    Style: p.Style[0] < characters ? p.Style : [0, ...p.Style.slice(1)]
   }));
   this.send(ws, {op: 'roster', players});
  }
 }
 error(ws,message){this.send(ws,{op:'error',message});if(!this.io.session(ws)?.Peer)this.io.close(ws,1008,'Cannot join room');}
 async receive(ws,raw){if(typeof raw!=='string'||raw.length>131072)return this.io.close(ws,1009,'Message too large');let m;try{m=JSON.parse(raw);}catch{return this.io.close(ws,1007,'Invalid JSON');}if(!m||typeof m.op!=='string')return;
 let p=this.io.session(ws);const now=Date.now();
 if(m.op==='create'||m.op==='join'){
  if(p?.Peer)return;let peers=this.peers();if(m.op==='create'&&peers.length)return this.error(ws,'Aquest codi ja existeix. Torna a crear una sala.');if(m.op==='join'&&!peers.some(([,x])=>x.Peer===1))return this.error(ws,'No trobem aquesta sala. Revisa el codi.');if(this.meta.racing)return this.error(ws,'La cursa ja ha començat. Espera la següent.');if(peers.length>=8)return this.error(ws,'La sala és plena.');if(!validStyle(m.style))return this.error(ws,'Equip no vàlid.');
  let slots=new Set(peers.map(([,x])=>x.Slot)),slot=0;while(slots.has(slot))slot++;let peer=m.op==='create'?1:Math.max(1,...peers.map(([,x])=>x.Peer))+1;
  const characters = Number.isInteger(m.characters) ? Math.min(styleSizes[0], Math.max(legacyCharacters, m.characters)) : legacyCharacters;
  p={Peer:peer,Slot:slot,Characters:characters,Name:String(m.name||'Noel').replace(/[\x00-\x1f\x7f]/g,'').trim().slice(0,20)||'Noel',Style:m.style.slice(),Ready:false,Loaded:false,Seen:now,Rates:{}};this.io.save(ws,p);this.send(ws,{op:'welcome',peer,slot,code:this.io.code,characters});this.roster();await this.io.alarm(now+10000);return;
 }
 if(!p?.Peer)return this.error(ws,'Primer entra en una sala.');p.Seen=now;this.io.save(ws,p);
 if(m.op==='ping'){this.send(ws,{op:'pong'});return;}
 if(m.op==='ready'&&!this.meta.racing){p.Ready=m.ready===true;this.io.save(ws,p);this.roster();return;}
 if(m.op==='style'&&!this.meta.racing&&validStyle(m.style)){p.Style=m.style.slice();p.Ready=false;this.io.save(ws,p);this.roster();return;}
 if(m.op==='start'&&p.Peer===1&&!this.meta.racing){let peers=this.peers();if(peers.length<2||!peers.every(([,x])=>x.Ready))return this.error(ws,'Calen almenys dos jugadors preparats.');Object.assign(this.meta,{racing:true,preparing:true,round:this.meta.round+1,circuit:this.io.randomCircuit(),seq:-1});for(const [socket,s] of peers){s.Loaded=false;this.io.save(socket,s);}await this.io.persist(this.meta);this.broadcast({op:'prepare',round:this.meta.round,circuit:this.meta.circuit});return;}
 if(m.op==='loaded'&&this.meta.preparing){p.Loaded=true;this.io.save(ws,p);if(this.peers().every(([,s])=>s.Loaded)){this.meta.preparing=false;await this.io.persist(this.meta);this.broadcast({op:'start',round:this.meta.round});}return;}
 if(m.op==='lobby'&&p.Peer===1){Object.assign(this.meta,{racing:false,preparing:false});for(const [socket,s] of this.peers()){s.Ready=false;this.io.save(socket,s);}await this.io.persist(this.meta);this.broadcast({op:'lobby'});this.roster();return;}
 if(!this.meta.racing||this.meta.preparing)return;
 const gaps={input:22,frame:30,action:100,notice:150};let last=p.Rates[m.op]||0;if(now-last<(gaps[m.op]||100))return;p.Rates[m.op]=now;this.io.save(ws,p);
 const host=this.peers().find(([,s])=>s.Peer===1)?.[0];
 if(m.op==='input'&&p.Peer!==1&&Number.isFinite(m.steer)){this.send(host,{op:'input',peer:p.Peer,steer:Math.max(-1,Math.min(1,m.steer)),throttle:m.throttle===true,brake:m.brake===true,drift:m.drift===true,climb:Number.isFinite(m.climb)?Math.max(-1,Math.min(1,m.climb)):0,manual:m.manual===true,level:Number.isFinite(m.level)&&m.level>=0?Math.min(1,m.level):-1});return;}
 if(m.op==='action'&&p.Peer!==1&&[1,2,3].includes(m.action)){this.send(host,{op:'action',peer:p.Peer,action:m.action});return;}
 if(m.op==='frame'&&p.Peer===1&&m.round===this.meta.round&&Number.isSafeInteger(m.seq)&&m.seq>this.meta.seq&&typeof m.data==='string'&&m.data.length<120000){this.meta.seq=m.seq;this.broadcast({op:'frame',round:m.round,seq:m.seq,data:m.data},ws);return;}
 if(m.op==='notice'&&p.Peer===1&&typeof m.message==='string'){const target=this.peers().find(([,s])=>s.Slot===m.slot)?.[0];if(target)this.send(target,{op:'notice',message:m.message.slice(0,140)});}
 }
 async left(ws){const p=this.io.session(ws);this.io.remove(ws);if(!p?.Peer)return;if(p.Peer===1){this.broadcast({op:'closed'});for(const [socket] of this.peers())this.io.close(socket,1000,'Host left');Object.assign(this.meta,{racing:false,preparing:false});await this.io.persist(this.meta);}else{this.broadcast({op:'left',slot:p.Slot});this.roster();if(this.meta.preparing&&this.peers().every(([,s])=>s.Loaded)){this.meta.preparing=false;await this.io.persist(this.meta);this.broadcast({op:'start',round:this.meta.round});}}}
}
