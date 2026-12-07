 'use strict';
const net=require('node:net'), fs=require('node:fs'), path=require('node:path');
const map=JSON.parse(fs.readFileSync(path.join(__dirname,'../Assets/Resources/IslandMap.json'),'utf8'));
const CAP=[30,20,8,5], RATE=[.15,.24,.72,1.05], DMG=[22,32,48,67], DT=.05;
const solid=map.blocks.filter(b=>b.solid&&b.y+b.h/2>.2);
const clamp=(n,a,b)=>Math.max(a,Math.min(b,n));
const num=(n,a,b)=>typeof n==='number'&&Number.isFinite(n)?clamp(n,a,b):0;
function collision(x,z,r=.32){return solid.some(b=>Math.abs(x-b.x)<b.w/2+r&&Math.abs(z-b.z)<b.d/2+r);}
function clearLine(x,z,tx,tz){let d=Math.hypot(tx-x,tz-z);for(let i=.35;i<d;i+=.3)if(collision(x+(tx-x)*i/d,z+(tz-z)*i/d,0))return false;return true;}
function spawn(i){for(let j=0;j<100;j++){const angle=(i*.9+j*.6),r=38+(j%5)*5,x=Math.cos(angle)*r,z=Math.sin(angle)*r;if(!collision(x,z,.8))return {x,z};}return {x:0,z:0};}
function createGame(){
 const players=new Map();let next=1,phase='waiting',time=0,radius=70,winner=0,loot=[],blasts=[],waiting=0;const vehicles=map.vehicles.map((v,i)=>({id:i+1,...v,yaw:0,driver:0}));
 function resetLoot(){loot=[];for(let i=0;i<100;i++){let x=Math.sin(i*12.9898)*67,z=Math.cos(i*7.233)*67;if(!collision(x,z,.6))loot.push({id:i+1,x,z,kind:i%5});}}
 resetLoot();
 function join(name,skin,parachute=false){if(phase!=='waiting'||players.size>=24)return null;const id=next++,p={id,name:String(name||'Operador').slice(0,24),skin:Math.floor(num(skin,0,3)),...spawn(id),y:0,yaw:0,hp:100,armor:0,weapon:0,mag:30,reserve:90,medkits:2,grenades:2,kills:0,moving:false,car:0,air:false,parachute:parachute===true,mags:[30,20,8,5],input:{},last:0,fireAt:0,reloadAt:0,crouched:false,vertical:0};players.set(id,p);return p;}
 function damage(p,n,attacker){if(p.hp<=0)return;let a=Math.min(p.armor,n*.45);p.armor-=a;p.hp=Math.max(0,p.hp-(n-a));if(!p.hp){if(attacker&&attacker!==p)attacker.kills++;if(p.car){const car=vehicles.find(v=>v.id===p.car);if(car)car.driver=0;p.car=0;}p.air=false;}}
 function input(p,m){if(!p||!m||m.type!=='input'||p.hp<=0)return;const old=p.input; p.input={x:num(m.x,-1,1),z:num(m.z,-1,1),yaw:num(m.yaw,-100000,100000),pitch:num(m.pitch,-22,63),shoot:m.shoot===true,sprint:m.sprint===true,weapon:Number.isInteger(m.weapon)&&m.weapon>=0&&m.weapon<4?m.weapon:(old.weapon??-1),reload:m.reload===true||old.reload,heal:m.heal===true||old.heal,grenade:m.grenade===true||old.grenade,jump:m.jump===true||old.jump,crouch:m.crouch===true||old.crouch,vehicle:m.vehicle===true||old.vehicle};p.last=time;}
 function tick(){
  if(phase==='waiting'){if(players.size<2){waiting=0;return;}waiting+=DT;if(waiting<5&&players.size<24)return;phase='running';for(const p of players.values())if(p.parachute){p.y=42;p.air=true;}}
  if(phase!=='running')return;
  time+=DT;radius=Math.max(7,70-Math.max(0,time-25)*.25);
  for(const p of players.values()){
   if(p.hp<=0){p.moving=false;continue;}
   if(time-p.last>.6)p.input={};
   let m=p.input,dx=m.x||0,dz=m.z||0,len=Math.hypot(dx,dz);
   if(m.crouch)p.crouched=!p.crouched;
   if(m.vehicle&&!p.air){if(p.car){const v=vehicles.find(v=>v.id===p.car);if(v)v.driver=0;p.car=0;}else{const v=vehicles.find(v=>!v.driver&&Math.hypot(v.x-p.x,v.z-p.z)<3);if(v){v.driver=p.id;p.car=v.id;p.x=v.x;p.z=v.z;p.y=0;p.vertical=0;}}}
   const speed=p.air?7:p.car?13:p.crouched?2:m.sprint?6:4;
   if(len>1){dx/=len;dz/=len;}
   const x=clamp(p.x+dx*speed*DT,-74,74),z=clamp(p.z+dz*speed*DT,-74,74);
   if(p.air||!collision(x,p.z,p.car?.85:.32))p.x=x;if(p.air||!collision(p.x,z,p.car?.85:.32))p.z=z;p.moving=len>.05;
   if(Number.isFinite(m.yaw))p.yaw=m.yaw;
   if(p.air){p.y=Math.max(0,p.y-5.5*DT);if(p.y<=0){p.air=false;if(collision(p.x,p.z)){let spot=spawn(p.id);p.x=spot.x;p.z=spot.z;}}}
   else if(!p.car){if(m.jump&&p.y<=.01&&!p.crouched)p.vertical=5.5;if(p.y>0||p.vertical>0){p.y=Math.max(0,p.y+p.vertical*DT);p.vertical-=18*DT;if(p.y===0)p.vertical=0;}}
   if(p.car){const v=vehicles.find(v=>v.id===p.car);if(v){v.x=p.x;v.z=p.z;v.yaw=p.yaw;}}
   if(p.reloadAt&&time>=p.reloadAt){let n=Math.min(CAP[p.weapon]-p.mag,p.reserve);p.mag+=n;p.reserve-=n;p.reloadAt=0;}
   if(Number.isInteger(m.weapon)&&m.weapon>=0&&m.weapon<4&&m.weapon!==p.weapon){p.mags[p.weapon]=p.mag;p.weapon=m.weapon;p.mag=p.mags[p.weapon];p.reloadAt=0;}
   if(m.reload&&p.mag<CAP[p.weapon]&&p.reserve>0&&!p.reloadAt)p.reloadAt=time+1.6;
   if(m.heal&&p.medkits>0&&p.hp<100){p.medkits--;p.hp=Math.min(100,p.hp+40);}
   if(m.grenade&&p.grenades>0&&!p.air&&!p.car){p.grenades--;let a=p.yaw*Math.PI/180;let x=clamp(p.x+Math.sin(a)*8,-74,74),z=clamp(p.z+Math.cos(a)*8,-74,74);if(!clearLine(p.x,p.z,x,z)){x=p.x;z=p.z;}blasts.push({x,z,at:time+2.4,p});}
   if(m.shoot&&!p.reloadAt&&time>=p.fireAt&&!p.air&&!p.car){
    if(!p.mag){if(p.reserve)p.reloadAt=time+1.6;}else{
     p.mag--;p.fireAt=time+RATE[p.weapon];let a=p.yaw*Math.PI/180,fx=Math.sin(a),fz=Math.cos(a),pitch=(m.pitch||0)*Math.PI/180,target=null,best=80;
     for(const t of players.values()){if(t===p||t.hp<=0)continue;let tx=t.x-p.x,tz=t.z-p.z,along=tx*fx+tz*fz,side=Math.abs(tx*fz-tz*fx),height=p.y+1.25-Math.tan(pitch)*along;if(along>.1&&along<best&&side<.65&&height>=t.y&&height<=t.y+1.8&&clearLine(p.x,p.z,t.x,t.z)){best=along;target=t;}}
     if(target)damage(target,DMG[p.weapon],p);
    }
   }
   for(let i=loot.length-1;i>=0;i--){const l=loot[i];if(p.air||Math.hypot(l.x-p.x,l.z-p.z)>1.5)continue;let ok=true;switch(l.kind){case 0:if(p.reserve>=450)ok=false;else p.reserve=Math.min(450,p.reserve+30);break;case 1:if(p.medkits>=8)ok=false;else p.medkits++;break;case 2:if(p.grenades>=6)ok=false;else p.grenades++;break;case 3:if(p.armor>=100)ok=false;else p.armor=Math.min(100,p.armor+35);break;case 4:if(p.hp>=100)ok=false;else p.hp=Math.min(100,p.hp+20);break;}if(ok)loot.splice(i,1);}
   if(Math.hypot(p.x,p.z)>radius)damage(p,(3+Math.floor(time/90))*DT);
   m.weapon=-1;m.reload=m.heal=m.grenade=m.jump=m.crouch=m.vehicle=false;
  }
  for(let i=blasts.length-1;i>=0;i--){const b=blasts[i];if(time<b.at)continue;for(const p of players.values())if(Math.hypot(p.x-b.x,p.z-b.z)<5)damage(p,45,b.p);blasts.splice(i,1);}
  const alive=[...players.values()].filter(p=>p.hp>0);if(alive.length<=1){phase='finished';winner=alive[0]?.id||0;}
 }
 function snapshot(self){return {type:'snapshot',self,phase,winner,radius,time,players:[...players.values()].map(({id,name,skin,x,y,z,yaw,hp,armor,weapon,mag,reserve,medkits,grenades,kills,moving,car,air})=>({id,name,skin,x,y,z,yaw,hp,armor,weapon,mag,reserve,medkits,grenades,kills,moving,car,air})),loot,vehicles};}
 return {players,join,input,tick,snapshot,get phase(){return phase;},leave(id){for(const v of vehicles)if(v.driver===id)v.driver=0;players.delete(id);}};
}
function start(port=7777,host='0.0.0.0'){
 let game=createGame();const peers=new Map(),sockets=new Set();
 const server=net.createServer(socket=>{
  if(sockets.size>=32){socket.destroy();return;}sockets.add(socket);
  socket.setNoDelay(true);socket.setTimeout(15000);socket.setEncoding('utf8');let buf='',p=null,rate=0,window=Date.now();
  socket.on('data',chunk=>{buf+=chunk;if(buf.length>32768){socket.destroy();return;}let idx;while((idx=buf.indexOf('\n'))>=0){const line=buf.slice(0,idx);buf=buf.slice(idx+1);if(Date.now()-window>1000){rate=0;window=Date.now();}if(++rate>60||line.length>4096){socket.destroy();return;}let m;try{m=JSON.parse(line);}catch{socket.destroy();return;}if(!m||typeof m!=='object'){socket.destroy();return;}
    if(!p&&m.type==='hello'){p=game.join(m.name,m.skin,m.parachute);if(!p){socket.end(JSON.stringify({type:'error',message:'Partida cheia ou em andamento. Tente novamente depois.'})+'\n');return;}peers.set(socket,p);}
    else if(p)game.input(p,m);
  }});
  socket.on('timeout',()=>socket.destroy());socket.on('error',()=>{});socket.on('close',()=>{sockets.delete(socket);peers.delete(socket);if(p)game.leave(p.id);if(!peers.size)game=createGame();});
 });
 const interval=setInterval(()=>{game.tick();for(const [s,p] of peers){if(s.destroyed)continue;if(s.writableLength>262144){s.destroy();continue;}s.write(JSON.stringify(game.snapshot(p.id))+'\n');}},50);
 server.on('close',()=>clearInterval(interval));server.listen(port,host);return server;
}
if(require.main===module){const port=Number(process.env.PORT||7777);if(!Number.isInteger(port)||port<1||port>65535)throw Error('PORT inválida');const s=start(port,process.env.HOST||'0.0.0.0');s.on('listening',()=>console.log('Ilha Zero LAN TCP '+port));}
module.exports={createGame,start,collision,clearLine};
