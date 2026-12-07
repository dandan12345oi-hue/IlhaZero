 'use strict';
const {test}=require('node:test'),assert=require('node:assert/strict'),net=require('node:net');
const {createGame,collision,clearLine,start}=require('./server');
function begin(g){for(let i=0;i<102;i++)g.tick();assert.equal(g.phase,'running');}
const inp=(g,p,m)=>g.input(p,{type:'input',...m});
test('lobby, limits, spawn, start and late join',()=>{const g=createGame(),a=g.join('A',9);assert.equal(a.skin,3);assert.equal(collision(a.x,a.z),false);g.tick();assert.equal(g.phase,'waiting');g.join('B',0);begin(g);assert.equal(g.join('Late',0),null);assert.equal(g.snapshot(a.id).self,a.id);});
test('authoritative movement, clamp and collision',()=>{const g=createGame(),a=g.join('A',0);g.join('B',0);begin(g);a.x=0;a.z=0;inp(g,a,{x:999,z:0,sprint:true,xPosition:700,hp:999});g.tick();assert.ok(a.x<=.301&&a.x>0);assert.equal(a.hp,100);a.x=73.9;a.z=0;for(let i=0;i<10;i++){inp(g,a,{x:1,sprint:true});g.tick();}assert.ok(a.x<=74);});
test('server damage, ammunition, reload, armor, elimination',()=>{const g=createGame(),a=g.join('A',0),b=g.join('B',0);begin(g);a.x=0;a.z=0;b.x=0;b.z=4;b.armor=10;inp(g,a,{shoot:true,yaw:0,pitch:0});g.tick();assert.equal(a.mag,29);assert.ok(b.hp<100&&b.hp>78);a.mag=0;a.reserve=90;inp(g,a,{reload:true});for(let i=0;i<35;i++)g.tick();assert.equal(a.mag,30);assert.equal(a.reserve,60);b.hp=1;inp(g,a,{shoot:true,yaw:0,pitch:0});g.tick();assert.equal(g.phase,'finished');assert.equal(g.snapshot(a.id).winner,a.id);assert.equal(a.kills,1);});
test('airborne, landing, weapon swap and vehicle ownership',()=>{const g=createGame(),a=g.join('A',0,true),b=g.join('B',0);begin(g);assert.equal(a.air,true);for(let i=0;i<160;i++)g.tick();assert.equal(a.air,false);a.x=-60;a.z=0;inp(g,a,{vehicle:true});g.tick();assert.ok(a.car>0);const id=a.car;b.x=a.x;b.z=a.z;inp(g,b,{vehicle:true});g.tick();assert.equal(b.car,0);inp(g,a,{x:1});g.tick();assert.equal(g.snapshot(a.id).vehicles.find(v=>v.id===id).x,a.x);inp(g,a,{vehicle:true,weapon:2});g.tick();assert.equal(a.car,0);assert.equal(a.weapon,2);assert.equal(a.mag,8);});
test('disconnect clears ownership and ends active match',()=>{const g=createGame(),a=g.join('A',0),b=g.join('B',0);begin(g);g.leave(b.id);g.tick();assert.equal(g.snapshot(a.id).winner,a.id);});
test('two real TCP clients receive snapshots',{timeout:4000},async t=>{
 const s=start(0,'127.0.0.1');let clients=[];
 t.after(()=>{for(const c of clients)c.destroy();s.close();});
 await new Promise((r,j)=>{s.once('listening',r);s.once('error',j);});
 const port=s.address().port;
 function connect(name){return new Promise((resolve,reject)=>{const c=net.createConnection({port,host:'127.0.0.1'});clients.push(c);let buf='';c.setEncoding('utf8');c.once('error',reject);c.once('connect',()=>c.write(JSON.stringify({type:'hello',name,skin:1})+'\n'));c.on('data',chunk=>{buf+=chunk;let i;while((i=buf.indexOf('\n'))>=0){let m=JSON.parse(buf.slice(0,i));buf=buf.slice(i+1);if(m.type==='snapshot'&&m.players.length===2)resolve(m);}});});}
 const [a,b]=await Promise.all([connect('A'),connect('B')]);assert.notEqual(a.self,b.self);assert.equal(a.players.length,2);assert.ok(a.vehicles.length===4);
});

test('loot cap and zone damage',()=>{const g=createGame(),a=g.join('A',0);g.join('B',0);begin(g);const l=g.snapshot(a.id).loot.find(l=>l.kind===0);a.x=l.x;a.z=l.z;a.reserve=449;g.tick();assert.equal(a.reserve,450);assert.equal(g.snapshot(a.id).loot.some(v=>v.id===l.id),false);a.x=74;a.z=0;const hp=a.hp;for(let i=0;i<20;i++)g.tick();assert.ok(a.hp<hp);});
test('grenades have server fuse and inventory cost',()=>{const g=createGame(),a=g.join('A',0),b=g.join('B',0);begin(g);a.x=0;a.z=0;b.x=0;b.z=8;inp(g,a,{grenade:true,yaw:0});g.tick();assert.equal(a.grenades,1);assert.equal(b.hp,100);for(let i=0;i<50;i++)g.tick();assert.equal(b.hp,55);});
test('room cap and nonfinite inputs',()=>{const g=createGame();for(let i=0;i<24;i++)assert.ok(g.join('P'+i,0));assert.equal(g.join('X',0),null);g.tick();const a=g.players.get(1),x=a.x;inp(g,a,{x:NaN,z:Infinity,weapon:99});g.tick();assert.equal(a.x,x);assert.equal(a.weapon,0);});
