import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js'
// Pig Pop's three walk-around sets. Coordinates are metres, with the
// original cabinet at the origin and the player looking towards +Z.
import * as T from 'three'
import {GLTFExporter} from 'three/addons/exporters/GLTFExporter.js'
import {mergeGeometries} from 'three/addons/utils/BufferGeometryUtils.js'
import validator from 'gltf-validator'
import fs from 'node:fs'
globalThis.FileReader=class{async readAsArrayBuffer(b){this.result=await b.arrayBuffer();this.onloadend()}}
const pi=Math.PI,tau=pi*2,{sin,cos}=Math,V=T.Vector3
const gold='#ffbd49',ivory='#fff3c7',rose='#ff5277',mint='#4afce3',ink='#241732'
const pieces=[],key=new V(-.45,.8,-.4).normalize()
let frame=new T.Matrix4(),seed
function random(){seed=(Math.imul(1664525,seed)+1013904223)>>>0;return seed/4294967296}
function at(x,y,z,yaw,draw,scale=1){
 const prev=frame
 frame=frame.clone().multiply(new T.Matrix4().makeRotationY(yaw).setPosition(x,y,z)).scale(new V(scale,scale,scale))
 draw()
 frame=prev
}
function around(a,r,draw,scale=1){at(r*sin(a),0,r*cos(a),a,draw,scale)}
// A single material reads baked linear colours. UV.x selects subtle motion
// for bulbs (1), flakes (2 + start phase) and horizontal water glints (3).
function part(g,c,x,y,z,lit=true,fx=0){
 g.translate(x,y,z).applyMatrix4(frame)
 const {position,normal}=g.attributes,n=position.count
 const colors=new Float32Array(n*3),uv=new Float32Array(n*2)
 const base=typeof c==='function'?null:new T.Color(c),p=new V(),face=new V()
 for(let i=0;i<n;i++){
  p.fromBufferAttribute(position,i)
  if(!Number.isFinite(p.lengthSq()))throw Error('Invalid position in '+g.type+' at '+[x,y,z])
  const col=base?base.clone():c(p)
  if(lit){
   face.fromBufferAttribute(normal,i)
   col.multiplyScalar(Math.min(1,.50+.16*face.y+.48*Math.max(0,face.dot(key))))
  }
  col.toArray(colors,i*3)
  uv[i*2]=fx
 }
 g.setAttribute('color',new T.BufferAttribute(colors,3))
 g.setAttribute('uv',new T.BufferAttribute(uv,2))
 g.deleteAttribute('normal')
 if(!g.index)g.setIndex(Array.from({length:n},(_,i)=>i))
 pieces.push(g)
}
function box(c,x,y,z,w,h,d,angle=0,lit=true,fx=0){
 part(new T.BoxGeometry(w,h,d).rotateZ(angle),c,x,y,z,lit,fx)
}
function bulb(c,x,y,z,r,h=r,d=r,fx=1){
 part(new T.SphereGeometry(1,7,4).scale(r,h,d),c,x,y,z,false,fx)
}
function ball(c,x,y,z,w,h=w,d=w,angle=0){
 part(new T.SphereGeometry(1,12,7).scale(w,h,d).rotateZ(angle),c,x,y,z)
}
function tower(c,x,y,z,b,t,h,n=12,lit=true){
 part(new T.CylinderGeometry(t,b,h,n),c,x,y,z,lit)
}
function rod(c,a,b,r,lit=true,n=6){
 const start=new V(...a),axis=new V(...b).sub(start),center=start.addScaledVector(axis,.5)
 const g=new T.CylinderGeometry(r,r,axis.length(),n)
 g.applyQuaternion(new T.Quaternion().setFromUnitVectors(new V(0,1,0),axis.normalize()))
 part(g,c,...center.toArray(),lit)
}
function hoop(c,x,y,z,r,width,flat=false){
 const g=new T.RingGeometry(r-width,r,64)
 if(flat)g.rotateX(-pi/2)
 part(g,c,x,y,z,false)
}
function star(c,x,y,z,r,flat=false,tips=5){
 const g=new T.CircleGeometry(r,2*tips),pos=g.attributes.position
 for(let i=2;i<=tips*2;i+=2){
  pos.setX(i,pos.getX(i)*.44);pos.setY(i,pos.getY(i)*.44)
 }
 g.rotateZ(pi/2)
 if(flat)g.rotateX(-pi/2)
 part(g,c,x,y,z,false,1)
}
function rope(c,a,b,sag,r,lamps=[]){
 const n=12,from=new V(...a),to=new V(...b)
 let prev=a
 for(let i=1;i<=n;i++){
  const p=from.clone().lerp(to,i/n)
  p.y-=sag*4*i*(n-i)/(n*n)
  rod(c,prev,p.toArray(),r,true,4)
  if(lamps.length&&i<n)bulb(lamps[i%lamps.length],p.x,p.y-.05,p.z,.052,.075)
  prev=p.toArray()
 }
}
function ramp(t,stops){
 for(let i=1;i<stops.length;i++){
  const [lo,a]=stops[i-1],[hi,b]=stops[i]
  if(t<hi)return new T.Color(a).lerp(new T.Color(b),Math.max(0,(t-lo)/(hi-lo)))
 }
 return new T.Color(stops.at(-1)[1])
}
// Bake soft contact shadows and pools of lamplight into the ground vertices.
// Floor details have no colliders or live light sources.
function ground(c,lights){
 const base=new T.Color(c)
 return p=>{
  const col=base.clone()
  for(const [x,z,r,tint,strength] of lights){
   const d=((p.x-x)**2+(p.z-z)**2)/(r*r)
   if(d<1)col.lerp(tint,(1-d)**2*strength)
  }
  return col
 }
}
function pool(a,r,width,color,strength){
 return [sin(a)*r,cos(a)*r,width,new T.Color(color),strength]
}
function sky(stops,azimuth,height,sun,r,stars){
 const focus=new V(sin(azimuth),height,cos(azimuth)).normalize()
 const dome=new T.SphereGeometry(66,88,44,0,tau,0,pi*.56)
 part(dome,p=>{
  const dir=p.normalize(),glow=Math.max(0,dir.dot(focus))
  return ramp(dir.y,stops).lerp(new T.Color(sun),.45*glow**23+.33*glow**110)
 },0,0,0,false)
 if(r)around(azimuth,49,()=>part(new T.CircleGeometry(r,64),sun,0,height*49,0,false))
 for(let i=0;i<stars;i++){
  const a=random()*tau,y=.12+.86*random(),d=46*Math.sqrt(1-y*y)
  if(new V(sin(a)*d,y*46,cos(a)*d).normalize().dot(focus)>.986)continue
  around(a,d,()=>star(i%4?'#a0ceff':ivory,0,y*46,0,.05+random()**4*.24,false,4))
 }
}
async function save(id){
 const g=mergeGeometries(pieces)
 pieces.length=0
 const model=new T.Mesh(g,new T.MeshBasicMaterial({vertexColors:true,side:T.DoubleSide}))
 model.name='Space'+id
 const bytes=new Uint8Array(await new GLTFExporter().parseAsync(model,{binary:true}))
 const check=await validator.validateBytes(bytes)
 console.log(model.name,g.attributes.position.count,'vertices',g.index.count/3,'triangles',bytes.length,'bytes',check.issues.numErrors,'errors')
 if(check.issues.numErrors)throw Error(JSON.stringify(check.issues.messages.slice(0,4)))
 fs.writeFileSync('Game/Assets/Resources/'+model.name+'.glb',bytes)
}

// Neon midway. The stage is ringed by a city skyline and a lit ferris wheel.
seed=705
const violet='#49266e',plum='#301d55',pink='#ff4795',blue='#549bff'
function pig(x,y,z,s){
 at(x,y,z,0,()=>{
  for(const side of [-1,1]){
   ball(rose,side*.37,.32,0,.16,.23,.12,-side*.5)
   ball('#ffafbd',side*.37,.32,-.035,.12,.175,.105,-side*.5)
  }
  ball('#ff9daf',0,0,0,.54,.43,.27)
  ball(rose,0,-.1,-.25,.225,.14,.09)
  for(const side of [-1,1]){
   ball(ink,.22*side,.06,-.25,.036,.061,.023)
   bulb(ivory,.22*side+.01,.082,-.272,.012)
   ball(ink,.085*side,-.105,-.337,.024,.05,.018)
   ball('#fb6392',.345*side,-.05,-.212,.069,.034,.018)
  }
 },s)
}
function arcade(){
 box(plum,0,1,0,1.25,2,.84)
 box(violet,0,.43,-.19,1.28,.77,.85)
 box('#13132e',0,1.42,-.44,1.13,.9,.05)
 box('#2661a4',0,1.42,-.48,1,.74,.04)
 box(pink,0,1.98,-.12,1.37,.24,.85,0,false)
 box('#9c437c',0,.907,-.38,1.34,.18,.78)
 box(mint,0,.8,-.775,1.23,.034,.03,0,false)
 for(const s of [-1,1]){
  box(blue,.61*s,1.42,-.46,.047,.88,.05,0,false)
  box(pink,.52*s,.39,-.625,.05,.64,.02,0,false)
  star(gold,.41*s,1.96,-.565,.092)
 }
 for(let i=0;i<3;i++)bulb([rose,mint,gold][i],.1+.144*i,1,-.63,.065,.04)
 rod(ink,[-.31,1,-.58],[-.31,1.16,-.58],.032)
 ball(rose,-.31,1.18,-.58,.075)
 pig(0,1.41,-.51,.52)
 box(ink,0,.4,-.63,.35,.33,.02)
 box(gold,0,.46,-.65,.17,.036,.015)
}
const neon=[]
for(let i=0;i<12;i++)neon.push(pool(i*pi/6-.13,5.62,1.53,i%2?mint:pink,.11))
part(new T.RingGeometry(0,6.8,84,22).rotateX(-pi/2),ground(plum,neon),0,-.016,0,false)
for(const [r,w,c] of [[5.85,.08,blue],[4.84,.2,violet],[4.6,.045,pink],[3.65,.08,mint],[3.45,.04,blue],[2.85,.023,'#9652b4'],[2.2,.06,violet],[2.12,.024,pink],[1.1,.04,'#744295']])
 hoop(c,0,-.009,0,r,w,true)
for(let i=0;i<32;i++)around(i*tau/32,3.97,()=>star(i%2?gold:rose,0,-.008,0,.16,true))
for(let i=0;i<12;i++)around(i*pi/6-.13,5.94,()=>{
 const c=i%2?mint:pink
 tower(violet,0,1.48,0,.22,.17,3)
 for(const y of [.2,.4,2.65,2.86])tower(c,0,y,0,.232,.232,.062,12,false)
 bulb(i%2?gold:rose,0,3.22,0,.27)
 rod(plum,[0,.6,0],[2.97,.6,-.796],.08)
 rod(c,[0,.68,0],[2.97,.68,-.796],.028,false)
 rope(ink,[0,3,0],[2.97,3,-.796],.59,.019,[pink,gold,mint])
})
for(const a of [-1.27,1.27,2.72,-2.72,pi])around(a,5.25,arcade)
around(.59,14,()=>at(0,1.12,0,0,()=>{
 const spokes=14
 for(const s of [-1,1])rod('#774194',[3.4*s,-2.1,.34],[0,4.1,.34],.21)
 for(const [r,w,c] of [[4.13,.15,pink],[3.81,.065,gold],[2.51,.06,blue],[1.42,.14,rose],[1.19,.07,mint]])
  hoop(c,0,4.1,0,r,w)
 for(let i=0;i<spokes;i++){
  const a=i*tau/spokes,x=cos(a)*3.98,y=sin(a)*3.98
  rod(blue,[0,4.1,.15],[x,y+4.1,.15],.044,false)
  ball([pink,blue,gold,mint][i%4],x,y+3.76,-.22,.49,.37,.33)
  box('#372258',x,y+4.08,-.22,.7,.4,.46)
  box(ivory,x,y+4.08,-.46,.53,.27,.04,0,false)
  box([pink,blue,gold,mint][i%4],x,y+4.33,-.22,.86,.11,.58)
 }
 pig(0,4.1,-.2,1.9)
}))
part(new T.CylinderGeometry(32,32,8,60,1,true),'#452364',0,-4,0,false)
for(let i=0;i<58;i++)around(i*tau/58,23+random()*5,()=>{
 const h=2+random()*(i>49?3:9),w=1.5+random()*1.62
 box(i%2?'#30215b':'#241b4b',0,h/2-2,0,w,h+4,2.8)
 box(i%3?blue:pink,0,h-.07,0,w+.04,.14,2.83,0,false)
 for(let k=0;k<h-1;k+=.78)
  for(let x=-w/2+.36;x<w/2-.24;x+=.6)
   if(random()<.5)part(new T.PlaneGeometry(.27,.38),[gold,'#aa73de','#56c6ed'][i%3],x,k,-1.42,false)
})
// Large retro sun with bands cut across the lower edge.
around(-.61,40,()=>{
 for(const [lo,hi] of [[-6.25,-5.6],[-5.21,-4.47],[-4.15,-3.42],[-3.16,-2.4],[-2.2,-1.39],[-1.22,6.25]]){
  const strip=new T.PlaneGeometry(1,1,1,36),v=strip.attributes.position
  for(let i=0;i<v.count;i++){
   const t=Math.asin(lo/6.25)+(v.getY(i)+.5)*(Math.asin(hi/6.25)-Math.asin(lo/6.25))
   v.setXY(i,12.5*v.getX(i)*cos(t),6.25*sin(t))
  }
  part(strip,p=>ramp(p.y,[[3.75,pink],[10,'#ff9172'],[16.25,'#ffe68a']]),0,10,0,false)
 }
})
sky([[-.1,'#ec6289'],[.08,'#dd6197'],[.28,'#602680'],[.52,'#311958'],[1,'#13143d']],-.61,.25,'#fb967f',0,320)
await save('Original')

// A snow-covered village square enclosed by a second line of mountains.
seed=2412
const snow='#d4e7ff',ice='#91b5e3',fir='#115863',berry='#c8374e',pine='#116359',oak='#773a41'
function tree(decorated){
 tower(oak,0,.38,0,.19,.13,.76,7)
 for(let i=0;i<3;i++){
  const y=.98+i*.72,w=1.1-i*.21
  tower(i%2?pine:fir,0,y,0,w,.09,1.35,9)
  tower(snow,0,y+.22,0,w*.84,.028,1.34,9)
  if(decorated)for(let j=0;j<10;j++){
   const a=j*tau/10+i*.5
   bulb([gold,rose,mint,ivory][(j+i)%4],sin(a)*w*.9,y-.44+sin(a*2)*.09,cos(a)*w*.9,.074)
  }
 }
 if(decorated)star(gold,0,3.44,0,.36)
}
function cottage(color){
 box(color,0,1.15,0,3.36,2.3,2.83)
 const gable=new T.CylinderGeometry(1.94,1.94,2.82,3).rotateX(pi/2).scale(1,.59,1)
 part(gable,color,0,2.77,0)
 for(let s of [-1,1]){
  box(oak,s*1.01,2.88,0,2.69,.25,3.48,-s*.66)
  box(snow,s*1.01,3.06,0,2.74,.24,3.6,-s*.66)
  box(oak,s*1.57,1.16,-1.44,.14,2.32,.15)
  const x=s*.98
  box(oak,x,1.31,-1.45,.88,1.06,.11)
  box('#ffc560',x,1.31,-1.52,.73,.89,.04,0,false)
  box(oak,x,1.31,-1.56,.064,.92,.05)
  box(oak,x,1.32,-1.56,.76,.067,.05)
  box(snow,x,.81,-1.59,.98,.1,.22)
  for(let j=0;j<6;j++)bulb(j%2?gold:ivory,s*(.18+j*.33),3.54-j*.255,-1.77,.066)
 }
 box(oak,0,.89,-1.45,.78,1.78,.13)
 box(pine,0,.85,-1.54,.64,1.68,.07)
 hoop('#84c960',0,1.19,-1.6,.235,.085)
 bulb(rose,0,1.37,-1.62,.093)
 bulb(gold,-.22,.8,-1.59,.046)
 box(berry,.98,3.34,.42,.48,1.57,.5)
 box(snow,.98,4.15,.42,.59,.16,.61)
 part(new T.CircleGeometry(.315,16),ivory,0,2.72,-1.45,false)
 star(gold,0,2.72,-1.49,.28)
}
function gift(c,x,y,z,w){
 box(c,x,y+w*.5,z,w,w,w)
 box(gold,x,y+w*.5,z,w*.17,w+.02,w+.02)
 box(gold,x,y+w*.5,z,w+.02,w+.025,w*.17)
 for(let s of [-1,1])ball(gold,x+w*.14*s,y+w*1.08,z,w*.19,w*.087,w*.095,s*.4)
}
function lantern(x,y,z,s){
 at(x,y,z,0,()=>{
  tower(ink,0,.06,0,.23,.18,.12,6)
  tower('#ffbf55',0,.31,0,.15,.18,.4,6,false)
  tower(ink,0,.63,0,.25,.045,.24,6)
  for(let a=0;a<6;a++)rod(ink,[sin(a*pi/3)*.15,.12,cos(a*pi/3)*.15],[sin(a*pi/3)*.18,.54,cos(a*pi/3)*.18],.017)
  bulb(ivory,0,.76,0,.048)
 },s)
}
function snowman(){
 ball(snow,0,.44,0,.52,.56,.52)
 tower(berry,0,.88,0,.385,.36,.14)
 box(berry,.22,.68,-.415,.16,.47,.09,.31)
 ball('#edf7ff',0,1.21,0,.4)
 for(let s of [-1,1]){
  ball(ink,.15*s,1.26,-.365,.045)
  rod(oak,[s*.34,.61,0],[s*.82,1.11,0],.035)
  ball(berry,s*.8,1.08,0,.11,.145,.11,-s*.5)
 }
 for(let y of [.28,.54])ball(ink,0,y,-.5,.055)
 part(new T.ConeGeometry(.077,.31,8).rotateX(-pi/2),'#ff781d',0,1.16,-.49)
 tower(ink,0,1.52,0,.435,.435,.067)
 tower(ink,0,1.73,0,.298,.286,.4)
 tower(berry,0,1.63,0,.306,.306,.111)
}
// Low-contrast blue snow in the foreground leaves the score easy to read.
const drifts=[]
for(const a of [-.62,1.72,3.62])drifts.push(pool(a,5.2,2.1,'#35457b',.79),pool(a,4.08,.97,'#30285b',.48))
for(const a of [.77,-2.01])drifts.push(pool(a,4.28,1.02,'#304679',.84))
for(let i=0;i<6;i++)drifts.push(pool(i*pi/3+.495,6.65,2.62,'#ffc287',.44))
for(let i=0;i<9;i++)drifts.push(pool(i*tau/9+.065,8.94,2.85,'#ff9f61',.28))
part(new T.RingGeometry(0,13,120,42).rotateX(-pi/2),ground('#829aca',drifts),0,-.018,0,false)
part(new T.RingGeometry(12.9,38,120).rotateX(-pi/2),'#829aca',0,-.021,0,false)
for(const [r,w,c] of [[3.2,.12,ice],[3,.036,snow],[2.18,.05,ice]])hoop(c,0,-.01,0,r,w,true)
for(let i=0;i<16;i++)around(i*pi/8,2.67,()=>star('#b2d0f2',0,-.008,0,.135,true,6))
for(let i=0;i<24;i++)around(i*tau/24,22+random()*5,()=>{
 const h=4+random()*7
 tower('#4e679a',0,h*.45,0,6.3,.16,h,7)
 tower('#a0c0ed',0,h*.8,0,2.34,.05,h*.42,7)
})
for(let i=0;i<9;i++){
 const a=i*tau/9+.065
 around(a,10+random()*2,()=>cottage([berry,'#435eaa',pine,'#b75940'][i%4]),.9+random()*.34)
 around(a+.34,9,()=>tree(false),1.05+random()*.79)
 around(a+.48,7,()=>tree(false),.56+random()*.37)
 around(a+.2,7.5,()=>ball(ice,0,-.04,0,2,.47,1.4))
}
for(const a of [-.62,1.72,3.62]){
 around(a,5.6,()=>tree(true),1.34)
 around(a,4.05,()=>{
  gift(berry,.51,0,0,.58);gift(pine,-.38,0,-.13,.43);gift('#e4983f',.07,0,-.39,.33)
 })
}
around(.77,4.22,snowman,1.09)
around(-2.01,4.85,snowman,.91)
for(let i=0;i<6;i++)around(i*pi/3+.495,6.65,()=>{
 tower('#253964',0,1.67,0,.1,.064,3.36,8)
 tower(oak,0,.31,0,.19,.13,.63,8)
 tower(gold,0,.58,0,.16,.16,.086,8)
 lantern(0,3.3,0,1.2)
 rope(ink,[0,3.35,0],[5.759,3.35,-3.325],.76,.016,[gold,rose,ivory,mint])
})
for(let i=0;i<670;i++){
 const a=random()*tau,r=3.2+random()*8
 around(a,r,()=>part(new T.PlaneGeometry(.011+r*.0013,.014+r*.0013),snow,0,0,0,false,2+random()*.49))
}
sky([[-.1,'#fa8a90'],[.07,'#b689bf'],[.19,'#4978ab'],[.4,'#174781'],[.72,'#182858'],[1,'#131639']],.47,.48,'#fff4d0',3.85,410)
await save('Noel')

// A timber wharf, a full-rigged brig and palm islands at sunset.
seed=1717
const teak='#a55636',ropeGold='#da9557',tar='#452138',sail='#ffdfab',brass='#ffad2e',sea='#127c94'
function palm(){
 let p=[0,0,0]
 for(let i=1;i<=8;i++){
  const q=[.012*i*i,i*.42,0]
  rod(i%2?teak:oak,p,q,.19-i*.009,true,7)
  p=q
 }
 for(let i=0;i<8;i++)at(...p,i*pi/4,()=>{
  const g=new T.PlaneGeometry(1,2.08,2,5),v=g.attributes.position
  for(let n=0;n<v.count;n++){
   const x=v.getX(n),t=.5+v.getY(n)/2.08
   v.setXYZ(n,x*(.1+sin(t*pi)),t*(i%2?2.6:1.4)-2.48*t*t-Math.abs(x)*.32,t*2.25)
  }
  g.computeVertexNormals()
  part(g,i%3?'#269768':'#84ba59',0,0,0)
 })
 for(const x of [-.2,.12,.36])ball(oak,p[0]+x,3.21,-.23,.17,.22,.17)
}
function ship(){
 // Flared hull, raised quarterdeck and brass portholes.
 for(const [y,w,h,c] of [[-.34,3,.45,tar],[.1,3.55,.57,teak],[.46,3.88,.18,brass],[.75,4,.44,oak],[.99,4.11,.09,brass]])
  part(new T.CylinderGeometry(w+.14,w-.22,h,14).scale(1,1,.32),c,0,y,0)
 for(let i=-3;i<=3;i++){
  const z=-1.275*Math.sqrt(1-(i*.85/4)**2)
  ball(tar,i*.85,.73,z,.14,.14,.09)
  bulb(gold,i*.85,.73,z-.076,.081)
 }
 box(oak,-2.62,1.37,0,1.54,.81,1.49)
 box(brass,-2.62,1.8,0,1.73,.12,1.59)
 for(let i=0;i<3;i++)box(gold,-3.08+.48*i,1.44,-.76,.28,.38,.05,0,false)
 rod(oak,[3,.89,0],[5.42,1.88,0],.092)
 for(const [x,h,w] of [[-1.08,7.2,3.46],[1.97,5.45,2.19]]){
  tower(teak,x,h/2,0,.12,.065,h)
  rod(tar,[x,h-.37,.28],[-3.46,1.1,.28],.026)
  rod(tar,[x,h-.37,.28],[x<0?2:5.42,1.88,.28],.026)
  for(let i=0;i<2;i++){
   const y=i===0?1.68:h*.64,sw=i?w*.74:w,sh=i?h*.24:h*.64-1.93
   rod(teak,[x-sw*.55,y+sh,0],[x+sw*.55,y+sh,0],.084)
   const flag=new T.PlaneGeometry(sw,sh,6,6),v=flag.attributes.position
   for(let k=0;k<v.count;k++){
    const t=.5+v.getY(k)/sh
    v.setZ(k,-.42*sin(t*pi))
    v.setY(k,v.getY(k)+.13*cos(v.getX(k)*pi/sw)*(t-1))
   }
   flag.computeVertexNormals()
   part(flag,x<0&&!i?'#202139':sail,x,y+sh/2,-.108)
  }
  part(new T.CircleGeometry(.59,3).scale(1.59,.74,1),berry,x+.51,h-.37,-.07,false)
 }
 // Skull and crossed bones on the big sail.
 for(let s of [-1,1]){
  rod(ivory,[-1.08-s*.91,2.21,-.62],[-1.08+s*.91,3.08,-.62],.07,false)
  for(let k of [-1,1])bulb(ivory,-1.08+s*k*.91,2.645+k*.435,-.62,.135)
 }
 bulb(ivory,-1.08,3.61,-.61,.69,.59,.13)
 box(ivory,-1.08,3.08,-.66,.76,.46,.11,0,false)
 for(let s of [-1,1])ball(tar,-1.08+.278*s,3.57,-.74,.164,.18,.054)
 for(let i=-1;i<=1;i++)box(tar,-1.08+.178*i,2.96,-.74,.052,.2,.03)
}
function barrel(x,z){
 for(const [y,r,t,h] of [[.237,.32,.4,.47],[.7,.4,.32,.47]])tower(teak,x,y,z,r,t,h)
 for(const y of [.15,.47,.79])tower(tar,x,y,z,y===.47?.41:.366,y===.47?.41:.366,.075)
 tower(ropeGold,x,.95,z,.32,.32,.045)
}
function chest(){
 box(teak,0,.27,0,1.14,.55,.72)
 for(let i=0;i<5;i++)box(oak,0,.1*i+.06,-.362,1.15,.014,.012)
 box(oak,0,.8,.38,1.16,.69,.16,-.03)
 for(let s of [-1,1]){
  box(brass,s*.48,.27,0,.11,.57,.74)
  box(brass,s*.48,.8,.38,.11,.73,.2)
 }
 box(brass,0,.44,-.39,.217,.234,.064)
 ball(tar,0,.44,-.433,.035,.058,.018)
 for(let i=0;i<48;i++){
  const x=random()-.5,z=random()*.53-.265
  tower(i%3?gold:brass,x,.56+.26*(1-Math.abs(x*1.9))*(1-Math.abs(z*3)),z,.11,.11,.083,9)
 }
 for(let i=0;i<16;i++)tower(gold,random()*1.7-.85,.024,-.51-random()*.5,.084,.084,.042,9)
 for(let i=-1;i<=1;i++)star(ivory,.31*i,.86+.15*cos(i*3),-.32,.085,false,4)
}
part(new T.CircleGeometry(62,88).rotateX(-pi/2),sea,0,-.57,0,false)
for(let i=0;i<790;i++){
 const a=random()*tau,r=4+random()**2*36
 around(a,r,()=>part(new T.PlaneGeometry(.17+random()*.88,.02+random()*.12).rotateX(-pi/2),
  Math.abs(a-.41)<.15?gold:i%4?'#30a7ac':'#7cc8c6',0,-.55,0,false,3))
}
const deckLights=[]
for(let i=0;i<4;i++)for(const s of [-1,1])deckLights.push(pool(i*pi/2+s*.464,4.23,1.6,'#ffb65c',.4))
for(const a of [-.86,.81,2.87])deckLights.push(pool(a,a>2?3.27:4.2,1.41,tar,.82))
for(let i=-14;i<=14;i++){
 const z=i*.284
 const wood=ground([teak,'#ae633f','#b06b4b','#965338'][(i+16)%4],deckLights)
 part(new T.PlaneGeometry(8,.279,36,1).rotateX(-pi/2),wood,0,-.009,z,false)
 for(const x of [-3.72,-2.01,2.01,3.72])tower(tar,x,-.009,z,.019,.019,.012,7)
}
box(tar,0,-.227,0,7.99,.22,8.1)
for(let i=0;i<4;i++)around(i*pi/2,3.83,()=>{
 for(let j=-2;j<2;j++){
  const x=j*1.915
  tower(oak,x,.17,0,.126,.119,1.64,9)
  tower(ropeGold,x,.73,0,.137,.137,.164,9)
  tower(teak,x,1,0,.144,.144,.07,9)
  rope(ropeGold,[x,.79,0],[x+1.915,.79,0],.28,.033)
  if(j===-1||j===1)lantern(x,1.04,0,.8)
 }
})
around(-.86,4.1,chest)
around(.81,4.45,()=>{barrel(.27,0);barrel(-.52,.32);lantern(.27,.966,0,.75)})
around(2.87,3.25,()=>{barrel(0,0);barrel(.81,0)})
around(-.49,13,ship,1.08)
for(const [i,a] of [.91,-1.46,2.06,-2.67,3.06].entries())around(a,11+i%2*6,()=>{
 ball('#e5ae67',0,-.69,0,4.45,1.32,3.2)
 ball('#54934a',0,.14,.15,3.41,.73,2.18)
 at(1,.56,0,0,palm,1.26)
 at(-1.44,.62,.05,pi,palm,.99)
 if(i%2){
  for(let j=0;j<7;j++)tower(j%2?berry:ivory,0,1.18+j*.75,1.36,.95-j*.071,.88-j*.071,.75)
  tower(tar,0,6.13,1.36,.83,.83,.18)
  bulb(gold,0,6.65,1.36,.48,.72,.48)
  tower(berry,0,7.36,1.36,.78,0,.74)
 }
})
for(let i=0;i<30;i++)around(i*tau/30,36+random()*9,()=>{
 const h=1+random()*(i<5?1.2:5)
 ball('#556082',0,-1,0,7,h,4)
})
for(let i=0;i<17;i++)around(i*tau/17,36,()=>{
 const h=5+random()*9
 for(let j=-1;j<=1;j++)bulb('#ffd0a2',j*2.26,h,0,2.9,j?.54:1.24,.95,0)
})
for(let i=0;i<8;i++)around(.13+i*.075,24,()=>{
 const y=6+1.03*sin(i*2.27)
 for(const s of [-1,1])rod(tar,[0,y,0],[s*.47,y+.2,0],.041)
})
sky([[-.05,'#ff8b74'],[.084,'#ffc27b'],[.25,'#ff9782'],[.43,'#ad7a98'],[.68,'#536ca2'],[1,'#1c3971']],.41,.16,'#fff5ae',4.36,0)
await save('Pirate')

// Reef amphitheatre
seed=17452
sky([[-.2,'#051330'],[.02,'#073974'],[.4,'#0986ad'],[1,'#69fae9']],.26,.91,'#c2fff9',0,0)
part(new T.CircleGeometry(60,96).rotateX(-pi/2),p=>new T.Color('#072344').lerp(new T.Color('#168ba1'),.26+.14*sin(p.x*2+p.z*3)) ,0,-.03,0,false)
for(let i=0;i<21;i++)around(i*tau/21,3.8+random()*5,()=>{
 const h=.5+random()*2.3
 ball('#14426a',0,.05,0,1.15,h,.97)
 ball('#166381',.43,.08,-.6,.65,h*.65,.61)
 for(let k=0;k<4;k++){
  let x=k*.36-.6,c=['#fb577a','#ff9657','#a264ee','#18ccab'][k]
  let top=.55+random()*1.2
  rod(c,[x,0,-1],[x,top,-1],.056)
  for(let s of [-1,1]){
   rod(c,[x,top*.42,-1],[x+.17*s,top*.65,-1],.045)
   rod(c,[x+.17*s,top*.65,-1],[x+.17*s,top*.89,-1],.041)
   bulb('#ffd294',x+.17*s,top*.89,-1,.048)
  }
 }
 for(let j=0;j<6;j++)bulb('#79fafa',random(),random()*4,-1.4,.012+random()*.026)
})
// Distant groups use the same species, combined with the scenery in one draw.
const fishBytes=fs.readFileSync('Game/Assets/Resources/ReefShoal.glb')
const shoal=await new GLTFLoader().parseAsync(fishBytes.buffer.slice(fishBytes.byteOffset,fishBytes.byteOffset+fishBytes.byteLength),'')
const reefModels=[]
shoal.scene.traverse(obj=>{if(obj.isMesh)reefModels.push(obj.geometry)})
for(let i=0;i<6;i++)around(i*1.047,4.3+random(),()=>{
 for(let j=0;j<2;j++){
  const g=reefModels[(i+j)%6].clone().scale(.013,.013,.013)
  g.translate(j*.65,2.1+random()*.52,j*.27).applyMatrix4(frame)
  const uv=g.attributes.uv
  for(let k=0;k<uv.count;k++)uv.setXY(k,3,0)
  pieces.push(g)
 }
})
await save('Aquarium')
