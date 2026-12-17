import {SimplexNoise} from 'three/addons/math/SimplexNoise.js'
// Pig Pop collectibles, model units in millimetres. One vertex-coloured mesh per object.
import * as T from 'three'
import {GLTFExporter} from 'three/addons/exporters/GLTFExporter.js'
import {mergeGeometries,mergeVertices} from 'three/addons/utils/BufferGeometryUtils.js'
import {RoundedBoxGeometry} from 'three/addons/geometries/RoundedBoxGeometry.js'
import fs from 'node:fs'
import validator from 'gltf-validator'
globalThis.FileReader=class{async readAsArrayBuffer(b){this.result=await b.arrayBuffer();this.onloadend()}}
const path='Game/Assets/Resources/Gifts/'
fs.mkdirSync(path,{recursive:true})
const pi=Math.PI, cream='#fff2cf',rose='#ff5076',pink='#ffacaa',gold='#ffb72e',ink='#291c45',teal='#15c3ba',navy='#213466',ruby='#ed274c'
let parts=[]
function shape(geo,c,x,y,z,angle=0,tilt=0){
 const g=geo.index?geo.toNonIndexed():geo
 g.deleteAttribute('uv')
 const a=new Float32Array(g.attributes.position.count*3),color=new T.Color(c)
 for(let i=0;i<a.length;i+=3)color.toArray(a,i)
 g.setAttribute('color',new T.BufferAttribute(a,3))
 parts.push(g.rotateX(tilt).rotateZ(angle).translate(x,y,z))
}
const egg=(c,x,y,z,w,h=w,d=w,a=0,n=18)=>shape(new T.SphereGeometry(1,n,12).scale(w,h,d),c,x,y,z,a)
const ring=(c,x,y,z,r,width,a=pi/2)=>shape(new T.TorusGeometry(r,width,10,48),c,x,y,z,0,a)
const tube=(c,x,y,z,r,h,b=r,a=0)=>shape(new T.CylinderGeometry(r,b,h,32),c,x,y,z,0,a)
const box=(c,x,y,z,w,h,d,a=0)=>shape(new RoundedBoxGeometry(w,h,d,1,Math.min(3,w/4,h/4,d/4)),c,x,y,z,a)
function star(c,x,y,z,r){
 const points=Array.from({length:10},(_,i)=>new T.Vector2(-Math.sin(i*pi/5),Math.cos(i*pi/5)).multiplyScalar(i%2?r*.55:r))
 shape(new T.ExtrudeGeometry(new T.Shape(points),{depth:r*.22,bevelThickness:r*.07,bevelSize:r*.09,bevelSegments:2}),c,x,y,z)
}
async function exportModel(name,skin=null){
 const scene=new T.Scene(),Mesh=skin?T.SkinnedMesh:T.Mesh,m=new Mesh(mergeVertices(mergeGeometries(parts),.00001).scale(.001,.001,.001),new T.MeshStandardMaterial({vertexColors:true}))
 if(skin){
  m.add(skin.rig);m.updateMatrixWorld(true)
  m.bind(new T.Skeleton(skin.bones))
 }
 m.name=name;scene.add(m);parts=[]
 const data=new Uint8Array(await new GLTFExporter().parseAsync(scene,{binary:true}))
 const result=await validator.validateBytes(data)
 console.log(name,result.issues.numErrors,result.issues.numWarnings,result.info.totalTriangleCount,data.length)
 if(result.issues.numErrors)throw Error(JSON.stringify(result.issues.messages.slice(0,4)))
 fs.writeFileSync(path+name+'.glb',data)
}
// Ceramic cocoa cup with a sculpted snout, ring handle and two marshmallows.
shape(new T.LatheGeometry([[0,1],[26,1],[29,0],[32,1],[33,6],[37,10],[41,24],[43,64],[42,68],[39,69],[38,68],[37,65],[32,24],[28,11],[0,11]].map(v=>new T.Vector2(...v)),56),pink,0,0,0)
ring(rose,0,68,0,40,2.3)
ring(gold,0,9,0,35,1.6)
ring(rose,44,38,0,22,6,0)
tube('#743931',0,63,0,38,2)
ring('#c88254',0,64,0,36,1.3)
for(const s of [-1,1]){
 egg(rose,s*25,68,26,10,13,6,-s*.47)
 egg(cream,s*25,69,30,5,7,2,-s*.47)
 egg(ink,s*16,47,39,3,5,2.6)
 egg(cream,s*16-1,49,41,1.1)
 egg(rose,s*25,35,33,5,2.1,3)
 box(cream,s*12,67,-3*s,18,11,15,s*.28)
}
egg(rose,0,32,41,15,10,5)
for(const s of [-1,1])egg(ink,s*5,32,46,2,3,1)
await exportModel('Cocoa')
// Retro tin moon rocket.
egg(cream,0,84,0,37,63,37,0,32)
tube(teal,0,38,0,27,15,24)
tube(navy,0,23,0,17,16,23)
ring(gold,0,18,0,22,3)
ring(ruby,0,52,0,31,3)
for(const s of [-1,1]){
 egg(ruby,s*36,34,0,13,36,12,s*.5)
 egg(navy,s*51,6,0,10,6,12)
}
shape(new T.LatheGeometry([[0,151],[6,149],[16,142],[25,130],[31,117],[0,117]].map(v=>new T.Vector2(...v)).reverse(),32),ruby,0,0,0)
ring(gold,0,117,0,30,2)
tube(navy,0,87,34,20,7,20,pi/2)
ring(gold,0,87,39,19,3,0)
egg('#142b5f',0,87,39,16,16,6)
egg('#39dfe5',0,87,41,14,14,5)
egg(cream,-5,92,46,5,3,1,.6)
star(gold,0,63,35,6)
await exportModel('Comet')
// Spun-sugar rabbit with paw pads, embroidered mouth and a little star satchel.
const fur='#fff0dd',shade='#eabfb0',peach='#ff8e96',lilac='#9875ee'
egg(fur,0,31,0,34,34,30)
egg(lilac,0,36,2,36,30,32)
egg(fur,0,79,0,47,38,40,0,32)
for(const s of [-1,1]){
 egg(fur,21*s,125,-2,15,40,14,-s*.23)
 egg(peach,22*s,128,8,8,28,5,-s*.23)
 egg(fur,35*s,36,7,12,22,13,s*.46)
 egg(fur,23*s,15,22,17,16,19)
 egg(peach,23*s,14,39,8,7,2)
 for(let k=-1;k<=1;k++)egg(peach,23*s+k*5,23-Math.abs(k),38,1.8,2,1.3)
 egg(ink,16*s,82,37,4.2,5,3)
 egg('#ffffff',16*s-1.5,84,39.7,1.4)
 egg(peach,26*s,71,32,7,4,3)
 egg(ink,s*3,68,39,3.8,1,1,s*.45)
 egg(teal,10*s,48,34,11,7,5,s*.2)
}
egg(rose,0,73,40,4,2.7,2.5)
star(gold,0,48,38,8)
for(let i=-2;i<=2;i++)box(shade,0,95+i*3,40-(15+i*3)**2/64,1,2,1)
await exportModel('Bunny')
// Machine trim shares the original cabinet origin and stays clear of the hands and playfield.
const pine='#05705c'
box(cream,0,1346,-396,531,18,99)
for(let i=-8;i<=8;i++)egg(cream,28*i,1345,-354,24,10+(i*i%5)*2,13)
for(const s of [-1,1]){
 const x=254*s
 for(let j=0;j<3;j++)tube(j%2?'#12ad89':pine,x,1374+j*33,-397,3,66,53-j*9)
 for(let j=0;j<3;j++)tube(cream,x,1393+j*33,-397,1,34,31-j*8)
 star(gold,x,1482,-391,18)
 for(let i=0;i<3;i++)egg(i==1?gold:ruby,x-17*s+i*13,1361+i*27,-360-i*7,8)
 for(let i=0;i<2;i++){
  const a=s*(136-i*61),h=47+i*18
  box(i?teal:ruby,a,1353+h/2,-396,57,h,60)
  box(gold,a,1353+h/2,-396,10,h+1,62)
  box(gold,a,1356+h*.61,-396,58,8,63)
  for(let k of [-1,1])egg(gold,a+k*8,1357+h,-396,11,6,7,k*.45)
 }
 for(let i=0;i<14;i++)shape(new T.IcosahedronGeometry(7,1),i%3===0?gold:i%3===1?cream:ruby,304*s,185+i*44,410)
}
star(gold,0,1398,-386,35)
await exportModel('Snowcap')

// Second collection: six late-game shelf toys.
const sky='#7df5fb',berry='#9353d5',indigo='#414191',steel='#98b4e2'
box(teal,0,80,0,82,53,48)
box(navy,0,80,24,68,37,6)
tube(steel,0,114,0,2,19);egg(ruby,0,124,0,7)
box(gold,0,35,0,52,35,36);box(navy,0,33,18,38,20,4)
for(let i=-2;i<=2;i++)box(i<1?sky:rose,i*6,33,21,3,11,2)
for(let s of [-1,1]){
 egg(gold,s*41,81,0,8,13,14);box(sky,s*16,82,28,9,18,4)
 box(navy,s*15,16,0,12,21,12);box(teal,s*15,7,4,24,14,30)
 egg(navy,s*31,41,0,8);box(steel,s*37,35,1,12,22,16,s*.38);egg(ruby,s*42,25,4,10)
}
await exportModel('Robot')
egg(navy,0,53,0,47,52,42);egg(cream,0,49,14,41,45,34)
egg(navy,0,99,0,46,39,43)
for(let s of [-1,1]){
 egg(gold,s*22,10,14,20,10,26)
 egg(cream,s*13,97,30,24,23,13)
 egg(navy,s*46,50,7,12,31,15,s*.39)
 egg(ink,s*17,100,43,5,6,3);egg(cream,s*17-1,102,46,1.6)
 egg(pink,s*26,92,41,6,2,2)
}
egg(gold,0,90,44,10,6,10)
ring(ruby,0,76,4,42,7)
box(ruby,15,60,46,14,36,7,.38)
tube(teal,0,128,0,15,27,40);ring(sky,0,118,0,39,5);egg(cream,0,145,0,10)
await exportModel('Penguin')
tube(navy,0,6,0,38,12,43);ring(gold,0,8,0,40,2);tube(steel,0,29,0,4,36)
egg(berry,0,81,0,43,42,43,0,32)
for(let i=-2;i<=2;i++)ring(i%2?pink:indigo,0,81+i*9,0,Math.sqrt(43*43-i*i*81),3)
for(let i=0;i<3;i++)shape(new T.TorusGeometry(55+i*6,3,9,60),[gold,cream,teal][i],0,81,0,.34,pi*.42)
star(gold,-33,125,5,10);egg(sky,48,124,-7,10)
await exportModel('Orbit')

tube(ruby,0,29,0,32,52,43);ring(navy,0,5,0,41,4)
tube(teal,0,57,0,34,7,34);egg('#b1faff',0,92,0,39,40,39)
for(let j=0;j<4;j++)for(let i=0;i<9;i++){
 let a=(i+j*.5)*2*pi/9,d=j===0||j===3?27:33
 egg([rose,gold,teal,berry,cream][(i+2*j)%5],d*Math.cos(a),67+16*j,d*Math.sin(a),8,8,8,0,12)
}
tube(ruby,0,126,0,14,15,32);egg(gold,0,137,0,7)
tube(gold,0,33,38,13,6,13,pi/2);box(navy,0,33,43,20,5,5,.32)
box(ink,0,12,43,25,8,3)
await exportModel('Gumball')
// A candy-coloured clockwork engine, wheels visible in profile.
box(navy,0,29,0,154,15,59)
shape(new T.CylinderGeometry(23,23,87,32),teal,24,55,0,pi/2)
tube(navy,45,89,0,12,35,9);tube(gold,45,108,0,16,8)
box(ruby,-40,65,0,58,61,55);box(gold,-40,99,0,68,10,65)
for(let s of [-1,1]){
 box(sky,-40,73,s*28,35,29,4);box(gold,-40,73,s*31,4,29,2)
 for(let i=-1;i<=1;i++){
  tube(ink,50*i,18,30*s,18,9,18,pi/2)
  tube(ruby,50*i,18,35*s,14,4,14,pi/2);tube(gold,50*i,18,38*s,6,3,6,pi/2)
 }
 star(gold,23,55,s*24,12)
}
await exportModel('Train')
tube(navy,0,12,0,45,24,53);ring(gold,0,5,0,50,3);ring(gold,0,22,0,45,3)
egg(gold,0,52,0,31,29,28)
for(const s of [-1,1]){
 egg(gold,s*28,114,-3,17,21,11,-s*.36);egg(rose,s*28,115,6,11,14,4,-s*.36)
 egg(gold,s*35,53,0,11,25,13,-s*.84)
 egg(gold,s*18,29,15,13,9,15)
}
egg(gold,0,91,0,51,41,43,0,32)
egg(pink,0,82,40,19,12,7)
for(const s of [-1,1]){
 egg(ink,s*7,82,47,2.8,5,1.5);egg(ink,s*18,98,40,4,6,3)
 egg(cream,s*18-1,100,43,1.6);egg(rose,s*30,86,34,7,3,2)
}
tube(ruby,0,134,0,21,19,17)
ring(cream,0,125,0,20,3)
for(let i=-1;i<=1;i++){
 shape(new T.ConeGeometry(10,21,9),gold,i*15,147,6,-i*.27);egg(gold,i*18,157,6,4)
}
star('#fff090',0,51,29,12);star(gold,0,13,49,9)
await exportModel('CrownPig')
// The lid is a separate rigid piece, hinged upward on a pinch.
box(ruby,0,0,0,90,74,82)
box(gold,0,0,0,15,75,84)
box(gold,0,0,0,92,75,15)
star(cream,0,0,43,14)
for(const s of [-1,1])star(gold,s*29,12,42,5)
await exportModel('StarBox')
box(teal,0,0,0,98,19,90)
box(gold,0,0,0,16,21,92)
box(gold,0,0,0,100,21,16)
for(const s of [-1,1]){
 shape(new T.TorusGeometry(1,.2,8,28).scale(17,10,13),gold,s*17,21,0,s*.48)
}
egg(cream,0,17,0,9)
await exportModel('StarLid')
// Little snow walkers. Independent boot, torso, head and hat meshes allow articulated
// steps and a short ballistic scatter on impact. +Z is the front of the cabinet.
const powder='#f5fcff',frost='#cce9ff'
egg(frost,0,0,1,8,4.4,10)
await exportModel('SnowBoot')
egg(powder,0,0,0,15,13.7,14.5,0,24)
for(const s of [-1,1]){
 egg(ink,5.8*s,1.2,13.35,1.65,2.25,1.35)
 egg('#ffffff',5.8*s-.36,2,14.48,.55)
 egg('#ff8893',9*s,-2,11.25,2.7,1.6,1.1)
 egg(ink,2.3*s,-4.2,13.5,.7)
}
egg(ink,0,-4.8,13.45,.74)
shape(new T.ConeGeometry(2.65,10,12),'#ff7117',0,-1.4,18,.1,pi*.53)
await exportModel('SnowHead')
for(const [suffix,coat,trim] of [['Red','#e51c41',gold],['Mint','#008875','#ffcb55']]){
 egg(powder,0,0,0,17.6,16,16.8,0,24)
 for(let i=0;i<2;i++)egg(navy,0,3-7*i,16.35,1.8)
 for(let side of [-1,1]){
  egg('#743b2a',side*19,3,0,2,9,2,-.91*side)
  egg(coat,side*26,9,0,4.6,5.4,4,-.49*side)
  egg(coat,side*22.5,10,1,2.5,2.7,2.4)
  egg(cream,side*22.5,5,0,4,2.1,4,-.85*side)
 }
 box(coat,-9,5,14,6,17,4,-.28)
 box(trim,-10.6,-.1,14,6.4,2,4.3,-.28)
 ring(coat,0,12,0,12.2,3.9)
 ring(trim,0,12.6,0,15.95,.52)
 await exportModel('SnowBody'+suffix)
 if(suffix==='Red'){
  egg(coat,0,3,0,13.6,11.5,13.6)
  ring(cream,0,0,0,12.7,2.4)
  egg(cream,4,14,0,5.4)
 }else{
  tube(navy,0,6,0,10.3,14,11.6)
  tube(navy,0,0,0,16.5,2.5)
  tube(coat,0,3.3,0,11.9,4.2)
 }
 star(trim,0,5,12.9,3.7)
 await exportModel('SnowHat'+suffix)
}
shape(new T.IcosahedronGeometry(4.4,1),powder,0,0,0)
shape(new T.IcosahedronGeometry(2.4,0),frost,5,4,2)
shape(new T.IcosahedronGeometry(1.5,0),powder,9,7,3)
await exportModel('SnowPuff')

// Playable marbles. Local positions are in mm, centred on the same 11 mm sensor.
// Sculpt once for the player, the shop turntable and its miniature icons.
{
 const tau=pi*2, white='#fffefa', coal='#200e29', lemon='#fff08b', amber='#ffad15'
 const bead=(c,x,y,z,w,h=w,d=w,a=0)=>shape(new T.SphereGeometry(1,12,8).scale(w,h,d),c,x,y,z,a)
 const dot=(c,x,y,z,r)=>shape(new T.IcosahedronGeometry(r,0),c,x,y,z)
 const band=(c,z,r,w)=>ring(c,0,0,z,r,w,0)
 const panel=(c,z,r,h)=>shape(new T.CylinderGeometry(r,r,h,48),c,0,0,z,0,pi/2)
 const arc=(c,pts,w)=>shape(new T.TubeGeometry(new T.CatmullRomCurve3(pts.map(v=>new T.Vector3(...v))),12,w,7),c,0,0,0)
 let seed=1225
 const rand=()=>((seed=Math.imul(1664525,seed)+1013904223>>>0)/4294967296)
 const noise=new SimplexNoise({random:rand})
 const pos=new T.Vector3()
 const surface=(detail,displace)=>{
  let grid=new T.IcosahedronGeometry(1,detail)
  grid.deleteAttribute('normal');grid.deleteAttribute('uv');grid=mergeVertices(grid,.0001)
  const pts=grid.attributes.position,colors=new Float32Array(pts.count*3)
  for(let i=0;i<pts.count;i++){
   pos.fromBufferAttribute(pts,i).normalize()
   const [r,c]=displace(pos.x,pos.y,pos.z)
   pts.setXYZ(i,pos.x*r,pos.y*r,pos.z*r)
   c.toArray(colors,i*3)
  }
  grid.setAttribute('color',new T.BufferAttribute(colors,3));grid.computeVertexNormals()
  parts.push(grid.toNonIndexed())
  return pts
 }
 // Compacted snow: uneven palm pressure, large dents, fine crushed ice and loose grains.
 const powder=surface(23,(x,y,z)=>{
  const n=f=>noise.noise3d(x*f+7.1,y*f+3.8,z*f-1.3)
  const palm=n(1.24)*.75+n(2.72)*.35-.31*y*y+.19*x*x
  const crust=n(6.4)*.235+n(11.3)*.14+n(18)*.087
  const tone=T.MathUtils.clamp(.69+crust*.94+palm*.13+rand()*.13,0,1)
  return [10.93+palm+crust,new T.Color('#84b2db').lerp(new T.Color('#ffffff'),tone)]
 })
 for(let i=0;i<175;i++){
  pos.fromBufferAttribute(powder,Math.floor(rand()*powder.count)).multiplyScalar(.989)
  const size=.14+rand()*.28
  shape(new T.IcosahedronGeometry(size,0).scale(1,.88,1.1),i%4?'#fbffff':'#d7eeff',pos.x,pos.y,pos.z,rand()*pi)
 }
 await exportModel('MarbleSnowball')

 // Twisted candy canes. A strip follows its own spiral from pole to pole.
 for(let k=0;k<10;k++){
  const stripes=k%2?[[0,.19,cream],[.19,.33,'#ffb429'],[.33,1,'#008670']]:[[0,.66,'#e3123a'],[.66,.77,'#ff7487'],[.77,1,white]]
  for(let [a,b,c] of stripes){
   let geo=new T.PlaneGeometry(1,1,Math.ceil((b-a)*10),48),p=geo.attributes.position
   for(let i=0;i<p.count;i++){
    const u=a+(p.getX(i)+.5)*(b-a),v=(.5-p.getY(i))*pi
    const theta=(k+u)*tau/10+v*1.22
    const r=10.5+.59*Math.sin(pi*u)**.58*Math.sin(v)
    p.setXYZ(i,Math.sin(v)*Math.cos(theta)*r,Math.sin(v)*Math.sin(theta)*r,Math.cos(v)*r)
   }
   geo.computeVertexNormals()
   shape(geo,c,0,0,0)
  }
 }
 for(let s of [-1,1]){bead(gold,0,0,s*10.4,1.05,1.05,.64);bead(lemon,0,0,s*10.91,.58,.58,.35)}
 await exportModel('MarblePeppermint')

 // Sunwork: toothed brass bezel, enamel rays, a garnet and a jewel on each side.
 shape(new T.SphereGeometry(10.12,48,20,0,tau,Math.acos(.556),pi-2*Math.acos(.556)).rotateX(pi/2),'#49212c',0,0,0)
 for(let y of [-3.7,0,3.7])ring(y===0?gold:'#d87015',0,0,y,Math.sqrt(10.12**2-y*y),y===0?.57:.39,0)
 const offset=parts.length
 panel('#872e14',5.25,8.76,1.1)
 band('#ffc14b',5.9,8.56,.67);band('#fff19c',6.41,8.33,.17)
 panel('#221834',7.15,7.4,.95)
 band('#d07719',7.66,7.14,.36)
 for(let i=0;i<24;i++){
  let a=tau*i/24,s=Math.sin(a),c=Math.cos(a)
  box(i%2?'#e7770a':lemon,-s*7.94,c*7.94,6.53,.76,1.32,1.02,a)
  if(i%2===0){
   const g=new T.ConeGeometry(.95,3.6,4).scale(1,1,.6)
   shape(g,i%4===0?gold:lemon,-s*5.12,c*5.12,8.13,a)
  }else dot('#ff7a13',-s*5.25,c*5.25,8.07,.44)
 }
 band('#ff8614',8.45,3.92,.62);band(lemon,8.96,3.78,.23)
 shape(new T.IcosahedronGeometry(3.76,1).scale(1,1,.69),'#ff3107',0,0,8.31)
 star('#fff291',0,0,10.78,1.93)
 for(const detail of parts.slice(offset))parts.push(detail.clone().rotateY(pi))
 await exportModel('MarbleSun')

 // Green rind with a scooped-out pink face, seed freckles and two pointy teeth.
 surface(17,(x,y,z)=>{
  const u=Math.sin(10*Math.atan2(x,z)+.7*Math.sin(7*y)+Math.sin(3*y))
  return [10.18+.16*u,new T.Color('#008643').lerp(new T.Color('#8bec42'),T.MathUtils.smoothstep(u,-.47,.66))]
 })
 bead('#deff83',0,0,5.25,9.24,9.15,5.4)
 egg('#ff3152',0,0,6.43,8.55,8.52,4.32,0,32)
 for(const s of [-1,1]){
  for(let j=0;j<3;j++){
   let a=.29+j*.4
   bead(coal,s*6.84*Math.sin(a),6.84*Math.cos(a),8.94,.39,.72,.3,-s*a)
  }
  bead(coal,3.68*s,.95,10.18,1.36,1.75,.74,s*.12)
  bead(white,3.68*s-.38,1.57,10.82,.46)
  bead('#ffa9a0',5.19*s,-1.11,9.75,1.31,.65,.37)
  bead(coal,s*5.35,-3.5,9.16,.38,.78,.36,-s*.61)
 }
 bead('#420e2a',0,-2.41,10.23,3.32,2.14,.74)
 bead('#ff7189',0,-3.56,10.84,1.74,.79,.22)
 for(const s of [-1,1])shape(new T.ConeGeometry(.64,1.55,12),white,1.64*s,-1.53,10.98,pi+s*.13)
 arc('#227233',[[0,9.1,0],[0,10.6,0],[1.21,11.54,0]],.55)
 bead('#a0e940',-1.8,10.22,1,2.37,.94,1,-.36)
 await exportModel('MarbleMelon')

 // A tiny honey queen with a chocolate-striped abdomen, crown and candy wings.
 shape(new T.SphereGeometry(9.85,48,32),'#ffb417',0,0,0)
 for(let i=0;i<2;i++){
  let z=-.65-4.45*i
  shape(new T.CylinderGeometry(Math.sqrt(99-(z+1.11)**2),Math.sqrt(99-(z-1.11)**2),2.22,48),'#552338',0,0,z,0,pi/2)
  band('#442132',z,Math.sqrt(98-z*z)-.2,.57)
 }
 for(const s of [-1,1]){
  bead('#bcf5ff',s*8.26,5.25,-.01,2.53,4.18,1.83,-s*.59)
  bead('#fff8e8',s*9.56,4.34,.54,1.06,2.92,1.51,-s*.96)
  arc(coal,[[s*3.12,7.12,4.22],[s*4.01,8.92,4.93],[s*5.48,9.35,4]],.36)
  bead('#492039',s*5.48,9.35,4,.9)
  bead(coal,3.94*s,.89,8.99,1.11,1.78,.66)
  bead(white,3.94*s-.28,1.54,9.57,.4)
  bead('#ff6953',5.45*s,-1.32,8.23,1.48,.79,.56)
  arc('#5c251a',[[0,-.96,9.85],[s*.94,-1.78,9.71],[s*1.96,-1.32,9.57]],.24)
 }
 tube('#da670b',0,9.25,2.4,3.15,1.41,2.71)
 ring('#ffd847',0,9,2.4,2.85,.35)
 for(let i=0;i<5;i++){
  let a=i*tau/5
  shape(new T.ConeGeometry(1.61,2.24,6),'#ffcd19',2.43*Math.sin(a),10.22,2.4+2.43*Math.cos(a))
  bead('#fff5a1',2.43*Math.sin(a),11.28,2.4+2.43*Math.cos(a),.39)
 }
 bead('#ff2156',0,9.92,5.53,.78,1,.5)
 await exportModel('MarbleHoney')
 // Ivory grinning skull with deep sockets, mint will-o'-the-wisps and a brass-bound back.
 {
  const ivory='#fff1cb',shade='#c58c55',jet='#100921',aqua='#23ffe0'
  surface(28,(x,y,z)=>{
   const u=Math.abs(x),front=T.MathUtils.smoothstep(z,.04,.43)
   const eye=Math.hypot((u-.404)/.325,(y-.059+.28*(u-.404))/.304)
   const socket=1-T.MathUtils.smoothstep(eye,.85,1.12)
   const cheek=T.MathUtils.smoothstep(-y,.27,.54)*T.MathUtils.smoothstep(u,.34,.62)
   const mouth=T.MathUtils.smoothstep(-y,.33+.16*u,.42+.17*u)
   const cut=Math.max(cheek,mouth)
   const base=new T.Color('#14142b').lerp(new T.Color('#245064'),.45+.28*x+.23*y)
   const shell=new T.Color(shade).lerp(new T.Color(ivory),.88+.11*y)
   shell.lerp(new T.Color('#804029'),.83*(1-T.MathUtils.smoothstep(eye,1,1.24)))
   shell.lerp(new T.Color(jet),socket).lerp(new T.Color('#006366'),socket*Math.max(0,1-eye))
   shell.lerp(new T.Color(jet),cut)
   const depth=1.71*socket+.62*Math.max(0,1-eye)-.44*Math.exp(-90*(eye-1.1)**2)
   const r=10.55+(.25-depth-1.05*cut)*front
   return [r,base.lerp(shell,front)]
  })
  for(const s of [-1,1]){
   // Set the lights well inside the sockets.
   bead('#007e87',3.56*s,.51,7.75,1.6,1.73,.72)
   bead(aqua,3.56*s,.55,8.17,1.11,1.34,.63)
   bead('#eefffa',3.53*s,.61,8.65,.49,.86,.32)
   bead(jet,s*.50,-2.38,10.36,.69,1.19,.52,s*.42)
  }
  for(let j=-2;j<=2;j++){
   const x=j*1.94,y=-5.47+.157*j*j,z=Math.sqrt(10.11**2-y*y-x*x)
   const g=new RoundedBoxGeometry(1.73,3.42-.26*Math.abs(j),2.6,2,.52)
   shape(g.rotateX(.55).rotateY(j*.204),j===-1?'#ffb113':ivory,x,y,z,.09*j)
  }
  const fissure=(pts,r)=>arc('#673929',pts.map(([x,y])=>[x,y,Math.sqrt(10.77**2-x*x-y*y)]),r)
  fissure([[2.34,9.87],[1.07,8.54],[2,7.83],[.59,6.72]],.141)
  fissure([[1.95,7.87],[3.21,7.61],[3.54,7.14]],.086)
  band('#8d441f',-.12,10.56,.48);band('#ffc54b',-.24,10.78,.25)
  band('#ffbf53',-3.46,9.88,.39);band(aqua,-3.97,9.76,.15)
  for(let i=0;i<14;i++){
   const a=i*tau/14
   dot(i%2?gold:aqua,10.49*Math.sin(a),10.49*Math.cos(a),-1.93,.57)
  }
  for(const s of [-1,1]){
   const pts=[]
   for(let i=-3;i<=3;i++)pts.push([1.63*i,s*i*1.27,-Math.sqrt(10.56**2-4.27*i*i)])
   arc(ivory,pts,.84)
   for(const k of [-1,1])for(const j of [-1,1]){
    bead(ivory,k*4.98+j*.68,s*(k*3.93-j*.8),-8.46,1.12,1.15,.97)
   }
  }
  await exportModel('MarbleSkull')
 }

}

// Pig Pop: Captain Truffle's brass-and-teak deck. All parts are original.
// Static trim stays on the lifting cabinet, the beach scene stays on the floor.
{
 const tar='#182144',coat='#123864',brass='#ffae26',light='#ffe592',plank='#8c4128',oak='#ba6636',
 dark='#341f34',bone='#fff2cd',sea='#09b2b3',cloth='#e41b43',porcelain='#e0ffff',shade='#c19772'
 const pebble=(c,x,y,z,r,h=r,d=r,a=0)=>shape(new T.SphereGeometry(1,10,7).scale(r,h,d),c,x,y,z,a)
 const rod=(c,p1,p2,r)=>{
  let a=new T.Vector3(...p1),b=new T.Vector3(...p2),mid=a.clone().lerp(b,.5)
  const g=new T.CylinderGeometry(r,r,a.distanceTo(b),9)
  g.applyQuaternion(new T.Quaternion().setFromUnitVectors(new T.Vector3(0,1,0),b.sub(a).normalize()))
  shape(g,c,...mid.toArray())
 }
 const disc=(c,x,y,z,r,t)=>shape(new T.CylinderGeometry(r,r,t,28),c,x,y,z,0,pi/2)
 const bridge=(x,y,z,scale=1)=>{
  const st=parts.length
  egg(bone,0,2,0,13,11,7)
  box(bone,0,-5,0,17,12,11)
  for(let s of [-1,1]){pebble(dark,s*5,2,6,3.7,4,2);box(dark,s*3,-9,6,1.6,5,2)}
  pebble(dark,0,-3,6,1.5)
  for(let g of parts.slice(st))g.scale(scale,scale,scale).translate(x,y,z)
 }
 for(let i=0;i<3;i++)box(i===1?plank:oak,0,1346+i*12,-390,568,13,137)
 box(brass,0,1338,-390,576,8,141)
 for(let i=-5;i<=5;i++)pebble(light,i*51,1356,-320,3.6)
 for(let s of [-1,1]){
  for(let j=0;j<8;j++)box(j%2?oak:plank,302*s,193+j*81,405,24,80,27)
  for(let j=0;j<5;j++){
   box(brass,301*s,187+j*153,411,28,22,24)
   pebble(light,302*s,187+j*153,424,5)
  }
  // Mooring posts and brass lanterns.
  tube(plank,254*s,1402,-388,14,85)
  tube(brass,254*s,1442,-388,18,8)
  tube(brass,254*s,1376,-388,18,10)
  tube(light,254*s,1462,-388,14,30,16)
  tube(tar,254*s,1483,-388,4,14,24)
  pebble(brass,254*s,1492,-388,6)
  for(let k of [-1,1])box(tar,254*s+13*k,1463,-382,3,31,6)
 }
 // Mast and striped pennant.
 tube(plank,-196,1457,-422,5,170,7)
 pebble(brass,-196,1543,-422,9)
 for(let i=0;i<3;i++)box(i===1?cream:cloth,-230,1530-13*i,-422,69,14,5,-.055)
 box(plank,133,1383,-378,128,22,112)
 for(let x of [92,171]){
  disc(tar,x,1390,-321,26,15);disc(brass,x,1390,-311,19,6);disc(plank,x,1390,-307,11,6)
 }
 await exportModel('PirateDeck')
 // A cheeky pig captain in a tricorn with a skull badge.
 for(let s of [-1,1])egg(dark,23*s,9,5,21,11,25)
 egg(coat,0,40,0,47,39,35)
 for(let s of [-1,1]){
  box(brass,s*10,41,34,5,45,5,s*.2)
  for(let j=0;j<3;j++)pebble(light,s*21,27+j*11,30,3)
  egg(rose,s*53,116,-2,17,22,13,-s*.52)
  egg(pink,s*53,116,8,11,14,6,-s*.52)
 }
 ring(cloth,0,62,0,35,9)
 egg(pink,0,99,0,61,50,47,0,32)
 egg(coat,-46,43,0,15,24,16,-.7);egg(pink,-59,28,9,14)
 egg(ink,-24,102,43,6.2,9,4);pebble(cream,-26,106,46,2.2)
 egg(rose,-36,88,37,9,4,3);egg(rose,36,88,37,9,4,3)
 egg(rose,0,86,47,24,15,8)
 for(let s of [-1,1])egg(dark,10*s,86,54,3.6,6,2)
 rod(dark,[4,126,44],[52,92,32],4)
 egg(tar,25,105,42,17,15,6,-.2)
 star(brass,25,106,48,7)
 ring(brass,-55,88,19,11,2.8,0)
 egg(cloth,0,127,0,61,17,49)
 egg(tar,0,147,0,57,35,44)
 for(let s of [-1,1]){
  egg(brass,s*40,145,32,53,17,22,s*.29)
  egg(tar,s*40,148,33,50,16,22,s*.29)
 }
 bridge(0,152,54,1.29)
 await exportModel('PirateCaptain')
 // Sword arm pivots at the shoulder.
 egg(coat,18,0,0,24,15,15)
 egg(brass,31,0,0,6,17,17)
 egg(pink,44,0,0,15)
 rod(plank,[30,-18,6],[58,23,6],5)
 pebble(brass,30,-18,6,8)
 box(brass,58,22,6,42,6,11,-.62)
 const blade=new T.Shape()
 blade.moveTo(50,28);blade.quadraticCurveTo(89,66,85,101)
 blade.quadraticCurveTo(108,69,66,18);blade.closePath()
 shape(new T.ExtrudeGeometry(blade,{depth:5,bevelThickness:1,bevelSize:1,bevelSegments:1}),porcelain,0,0,3)
 await exportModel('PirateSaber')
 // +Z is the muzzle axis.
 egg(tar,0,0,-14,45,45,45)
 shape(new T.CylinderGeometry(32,44,107,28),tar,0,0,44,0,pi/2)
 for(let [z,r,w] of [[0,43,6],[36,39,3],[89,35,6]])ring(brass,0,0,z,r,w,0)
 disc('#050b1f',0,0,98,27,2)
 star(gold,0,2,100,12)
 await exportModel('PirateGun')
 egg(tar,0,0,0,21)
 ring(brass,0,0,0,20.9,1.8)
 rod(oak,[0,18,0],[7,30,0],2.3)
 star('#ffcc36',7,30,1,8)
 await exportModel('PirateShot')

 // Skull asleep against the lower left corner. A red kerchief tumbles off its temple.
 const x=-453,z=339
 function limb(a,b,r=7){
  rod(bone,a,b,r)
  for(let p of [a,b])for(let s of [-1,1])pebble(bone,p[0]+s*r*.59,p[1],p[2],r*.87)
 }
 for(let s of [-1,1]){
  limb([x+s*23,33,z],[x+s*31-26,38,z+65],9)
  limb([x+s*31-26,38,z+65],[x+s*37-56,16,z+131],7)
  egg(plank,x+s*37-56,22,z+137,17,24,20,s*.27)
  limb([x+46+s*28,102-s*17,z-14],[x+23+s*63,66,z+13],6)
  limb([x+23+s*63,66,z+13],[x+18+s*64,25,z+54],5)
  for(let i=0;i<3;i++)pebble(bone,x+10+s*64+i*7,21,z+62,4,6,11)
 }
 egg(tar,x,35,z,50,25,34)
 const torso=parts.length
 ring(cloth,x,52,z,36,8)
 rod(bone,[x,47,z],[x+14,137,z-18],9)
 for(let j=0;j<4;j++)ring(bone,x+5+j*2,66+j*14,z-j*6,26+j*3,4.6)
 let start=parts.length
 egg(bone,0,0,0,68,60,55,0,24)
 box(bone,0,-39,14,87,56,57)
 for(let s of [-1,1]){
  egg(dark,s*26,-4,50,19,23,10)
  egg('#140e23',s*26,-4,55,15,18,8)
  pebble(cream,s*26-5,3,62,4)
  egg('#ffa683',s*47,-25,37,10,4,5)
 }
 pebble(dark,0,-27,49,6,8,6)
 box(dark,0,-49,44,74,17,5)
 for(let i=-2;i<=2;i++)box(cream,i*14,-45+Math.abs(i)*1.5,48,11,16,7)
 egg(cloth,0,36,0,68,27,57,.06)
 for(let i=-2;i<=2;i++)pebble(cream,19*i,32+1.4*i,54-2.5*i*i,4)
 egg(ruby,-63,23,-6,15)
 for(let i=0;i<2;i++)egg(cloth,-80-i*9,13+i*16,-6,10,25,8,-.8+i*.5)
 ring(brass,-58,-12,32,13,3,0)
 for(let g of parts.slice(start))g.rotateZ(.15).rotateX(-.21).rotateY(-.06).translate(x-2,176,z-28)
 for(let g of parts.slice(torso))g.translate(-x,-35,0).rotateZ(-.59).translate(x,35,0)
 // Lost cutlass lying across the floor.
 start=parts.length
 rod(plank,[-40,0,0],[1,0,0],6)
 pebble(brass,-43,0,0,8)
 box(brass,0,0,0,9,10,45)
 ring(brass,-14,0,6,19,3)
 const sword=new T.Shape()
 sword.moveTo(0,-10);sword.quadraticCurveTo(92,-10,134,23);sword.quadraticCurveTo(90,9,0,11);sword.closePath()
 shape(new T.ExtrudeGeometry(sword,{depth:6,bevelThickness:1.4,bevelSize:1.4,bevelSegments:2}),porcelain,0,3,0,0,pi/2)
 for(let g of parts.slice(start))g.rotateY(.46).translate(-460,12,564)
 // An open chest lying on its front. The lid and brass ribs are separate from the coins.
 start=parts.length
 box(plank,0,10,0,135,20,88)
 box(oak,0,42,-39,135,68,12)
 box(oak,0,42,39,135,68,12)
 for(let s of [-1,1]){
  box(plank,s*62,44,0,12,65,84)
  box(brass,s*43,41,44,12,79,7)
  box(brass,s*43,41,-44,12,79,7)
  box(brass,s*43,0,0,12,6,86)
 }
 box(tar,0,42,0,116,5,62)
 for(let i=0;i<13;i++)tube(gold,(i%5)*21-42,63+(i%3)*4,Math.sin(i*72)*22,12,5)
 box(brass,0,77,39,136,6,12)
 box(brass,0,77,-39,136,6,12)
 box(brass,0,60,46,26,24,5);pebble(dark,0,61,49,4)
 for(let g of parts.slice(start))g.rotateX(pi*.5)
 box(plank,0,77,71,137,66,16)
 for(let s of [-1,1])box(brass,s*43,77,81,12,67,7)
 box(brass,0,109,78,138,8,7)
 for(let g of parts.slice(start))g.rotateY(.32).translate(-627,51,279)
 for(let i=0;i<31;i++){
  let a=i*2.4,r=22+(i%7)*13,xx=-623+Math.cos(a)*r,zz=423+Math.sin(a)*r
  let h=3+(i%3)*2
  shape(new T.CylinderGeometry(11,11,5,12),i%3?gold:light,xx,h,zz,i%8?0:.34)
 }
 for(let i=0;i<3;i++)shape(new T.OctahedronGeometry(12),[teal,ruby,'#7a4bfd'][i],-659+39*i,13,417+i*34)
 // A thin patch of sand grounds the props in passthrough.
 egg('#d5995a',-516,0,398,205,5,169)
 egg('#e8b766',-470,0,506,139,5,86)
 egg('#f6bf75',-626,0,351,117,5,115)
 for(let i=0;i<7;i++)egg(i%2?'#047d65':'#13ab69',-637+i*12,40,242,12,56,9,1.13-i*.37)
 await exportModel('PirateCamp')
 // Pieces of charred planking lifted just above the printed brass mouth.
 for(let i=0;i<13;i++){
  let a=i*2*pi/13,h=1.9+Math.cos(i*4.3)*1.2
  shape(new T.BoxGeometry(8.5,h*1.7,4.6).rotateX(.35).rotateY(a),i%3?'#743522':'#462335',23*Math.sin(a),h*.43,23*Math.cos(a))
 }
 ring('#ffd464',0,2,0,19.6,1.15)
 await exportModel('PirateRim')
 pebble('#fff0ce',0,0,0,17)
 pebble('#ffc578',9,-3,7,10)
 pebble('#ffe1a3',-11,4,-4,11)
 await exportModel('PirateSmoke')
}

// A pig's cloven foot in mm. Sections run along the leg from wrist to toe.
// The two mirrored horn shells have a flat inner wall, convex outer edge and a curved sole.
{
 let seed=7301
 const random=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296)
 const grain=new SimplexNoise({random})
 const tau=Math.PI*2
 const lerp=(x,y,s)=>x+(y-x)*s
 // Each section controls height, half width, depth, centre offset, and local pigmentation.
 function loft(rows,kind){
  const vertices=[],indices=[],tints=[],steps=3,N=48
  const colors=rows.map(r=>new T.Color(r[5]))
  for(let j=0;j<=(rows.length-1)*steps;j++){
   const k=Math.min(rows.length-2,Math.floor(j/steps)),s=j/steps-k,t=j/((rows.length-1)*steps)
   function sample(dim){
    const a=rows[Math.max(0,k-1)][dim],b=rows[k][dim],c=rows[k+1][dim],d=rows[Math.min(rows.length-1,k+2)][dim]
    return b+.5*s*((c-a)+s*((2*a-5*b+4*c-d)+s*(3*b-3*c+d-a)))
   }
   const y=sample(0),w=sample(1),depth=sample(2),cx=sample(3),cz=sample(4)
   const color=colors[k].clone().lerp(colors[k+1],s)
   for(let i=0;i<N;i++){
    const a=tau*i/N,cs=Math.cos(a),sn=Math.sin(a)
    const horn=kind===2
    const grainline=.52*Math.sin(23*a+t)+.28*Math.sin(39*a+3*t)+.2*Math.sin(12*a-2*t)
    const n=grain.noise3d(2.2*cs,2.2*sn,t*6.2)
    const wrinkle=.4*Math.sin(4*a+1.8*t)+.21*Math.cos(8*a-2*t)+n*.29
    let x=cs,z=sn
    if(kind>0){
     // The concave split runs along the medial face of each toe.
     x=cs<0?-Math.pow(-cs,.60):cs
     if(horn&&sn<0)z=-Math.pow(-sn,.42)
    }
    const texture=horn?.006*grainline+.006*n:.004*n+.002*grainline
    let height=y+Math.sin(Math.PI*t)*(horn?wrinkle*1.6:wrinkle*.94)
    if(horn)height+=Math.min(1,3*t)*(1-t)*sn*4.3
    vertices.push(cx+x*w*(1+texture),height,cz+depth*z*(1+texture))
    let tone=(horn?1+.13*grainline+.06*n:1+.035*grainline+.065*n)+.038*(random()-.5)
    if(kind>0&&cs<0)tone*=1-.23*cs*cs
    tints.push(color.r*tone,color.g*tone,color.b*tone)
    if(j>0){
      const m=(j-1)*N+i,b=(j-1)*N+(i+1)%N
      indices.push(m,m+N,b,b,m+N,b+N)
    }
   }
  }
  const g=new T.BufferGeometry()
  g.setAttribute('position',new T.Float32BufferAttribute(vertices,3))
  g.setAttribute('color',new T.Float32BufferAttribute(tints,3))
  g.setIndex(indices);g.computeVertexNormals();parts.push(g.toNonIndexed())
 }
 const flesh='#efbba6',warm='#ebac9a',crease='#c4887c',milk='#f4caba'
 loft([
  [-43,.2,.2,0,1,'#d59c8c'],[-41,22,21,0,1,'#e7b09b'],[-35,29,27,0,1,flesh],
  [-14,28,26,0,2,milk],[7,26,24,0,3,'#f3c5b1'],[24,27,25,0,3,flesh],
  [39,30,26,0,2,'#f1bfa8'],[54,35,28,0,1,warm],[65,38,29,0,0,flesh],
  [78,39,28,0,-1,flesh],[90,37,25,0,-1,'#e7a998'],[101,29,19,0,-1,crease],
  [106,13,12,0,-1,'#c58175'],[107,.2,.2,0,-1,crease]
 ],0)
 await exportModel('HoofPalm')
 loft([
  [-26,.15,.15,0,0,crease],[-22,11,12,0,0,warm],[-11,17,18,0,0,flesh],
  [3,20,23,0,1,flesh],[12,21,25,0,1,flesh],[17,21.3,25,0,1,warm],
  [22,21.7,25.5,0,1,flesh],[29,21,24.5,0,1,'#e6a08a'],[32,19.9,23.7,0,1,crease],
  [34,20,24,0,1,'#e6ae98'],[37,19.3,23,0,0,warm],[42,16,19,0,0,crease],
  [46,.1,.1,0,0,crease]
 ],1)
 await exportModel('HoofJoint')
 // Pale horn grows from the coronet, darkening and narrowing toward the ground.
 loft([
  [-9,.1,.1,0,0,crease],[-7,16,18,0,0,'#ae7060'],[-4,19.5,22,-.2,0,'#dca688'],
  [-1,20,23,-.5,0,'#cda785'],[2,20.3,23.4,0,0,'#af8868'],[8,20,22.7,.7,0,'#a17a5e'],
  [16,19,21,1.4,-.5,'#8c664c'],[25,16.5,18,1.3,-2,'#77523d'],
  [32,13,14,.2,-4,'#674936'],[37,9,10,-.8,-5,'#563f31'],
  [39,6,7,-1,-4,'#47332a'],[40,.2,.2,0,0,'#47332a']
 ],2)
 await exportModel('HoofTip')
}

// The XR joint at the start of each segment also names its skinning bone.
// Both hands use one draw each. Finger lengths and rotations come from tracking.
for(const glove of [true,false]){
 const red='#dc0e26',berry='#9f0023',scarlet='#f92030',wool='#fff7e6',oat='#ebd8ba'
 const ivory='#ffefc8',bone='#ecd3a0',umber='#ac7848',azure='#05ead5'
 const rig=new T.Bone(),bones=[rig],starts=[0]
 rig.name='Carpus'
 function joint(id,y){
  const b=new T.Bone()
  b.name='Joint'+id;b.position.y=y*.001
  bones.push(b);starts.push(y)
  rig.add(b)
 }
 // Geometry is authored along +Y. The glove shares vertices across knuckles.
 let first=0
 function attach(flex=false,base=0){
  const index=bones.length-1
  for(const g of parts.slice(first)){
   const p=g.attributes.position,ids=new Uint16Array(p.count*4),weights=new Float32Array(p.count*4)
   for(let i=0;i<p.count;i++){
    const y=p.getY(i)
    let j=index
    if(flex)while(starts[j]>y+7&&j>base)j--
    const k=j>base&&flex?T.MathUtils.smoothstep(y,starts[j]-7,starts[j]+7):1
    ids[i*4]=k>0?j:0;weights[i*4]=k
    if(k<1){ids[i*4+1]=j-1;weights[i*4+1]=1-k}
   }
   g.setAttribute('skinIndex',new T.Uint16BufferAttribute(ids,4))
   g.setAttribute('skinWeight',new T.Float32BufferAttribute(weights,4))
  }
  first=parts.length
 }
 // [height, half width, half depth, colour, Z offset]. Flatten the glove across the back.
 function section(rows,n=16,flat=1){
  const verts=[],colors=[],indices=[]
  for(let j=0;j<rows.length;j++){
   const [y,w,d,tint,z=0]=rows[j],c=new T.Color(tint)
   for(let i=0;i<n;i++){
    const t=i*pi*2/n,pow=x=>Math.sign(x)*Math.pow(Math.abs(x),flat)
    verts.push(w*pow(Math.cos(t)),y,z+d*pow(Math.sin(t)))
    colors.push(c.r,c.g,c.b)
    if(j>0){
     const a=(j-1)*n+i,b=(j-1)*n+(i+1)%n
     indices.push(a,a+n,b,b,a+n,b+n)
    }
   }
  }
  const g=new T.BufferGeometry()
  g.setAttribute('position',new T.Float32BufferAttribute(verts,3))
  g.setAttribute('color',new T.Float32BufferAttribute(colors,3))
  g.setIndex(indices);g.computeVertexNormals();parts.push(g.toNonIndexed())
 }
 const oval=(c,x,y,z,w,h,d,angle=0)=>shape(new T.SphereGeometry(1,12,8).scale(w,h,d),c,x,y,z,angle)
 function seam(c,pts,r){
  shape(new T.TubeGeometry(new T.CatmullRomCurve3(pts.map(p=>new T.Vector3(...p))),5,r,6),c,0,0,0)
 }
 joint(1,0)
 if(glove){
  section([[-31,.1,.1,berry],[-30,30,22,berry],[-14,31,20,red],[0,31,21,red],
   [8,32,20,berry],[10,33,20,red],[12,33.5,20,'#ffce5a'],[14,34,20.5,'#ffcc62'],
   [15,34,20.5,berry],[19,35,21,red],[32,38,21,scarlet],[50,40,19.7,red],
   [70,41,17,red],[80,40,15,red],[85,37,12,red],[89,25,7,berry],[90,.1,.1,berry]],32,.73)
  // Thick rolled shearling with uneven scallops along both edges.
  section([[-33,24,19,oat],[-32,39,27,wool],[-24,43,31,wool],[-5,44,32,wool],
           [3,39,29,wool],[5,28,20,oat]],28)
  for(let i=0;i<23;i++){
   const a=2*pi*i/23
   oval(i%3?'#fff9f0':'#ffefd2',35*Math.sin(a),-14+1.4*Math.sin(4*a),24*Math.cos(a),
      10+Math.sin(7*a),20+1.5*Math.cos(9*a),10,.13*Math.cos(3*a))
  }
  // Raised six-arm stitched snowflake with gold seed stitches between its arms.
  for(let k=0;k<6;k++){
   function P(u,v){
    const a=k*pi/3,x=u*Math.cos(a)-v*Math.sin(a),y=46+v*Math.cos(a)+u*Math.sin(a)
    return [x,y,20.8-.00064*(y-27)**2-.00067*Math.abs(x)**2.58]
   }
   seam(wool,[P(0,0),P(0,12),P(0,24)],1.36)
   for(let sign of [-1,1])seam(wool,[P(0,12),P(sign*3,15),P(sign*6.2,18.1)],1.24)
   oval(wool,...P(0,24),1.5,1.5,1.5)
   oval('#ffe5a1',...P(10,17.32),1.58,1.58,1.48)
  }
  // Tiny running stitches following the top of the gold cuff braid.
  for(let i=-7;i<=7;i++){
   const x=i*4.5,z=20.65*Math.pow(1-Math.pow(Math.abs(x)/35,2/.73),.73/2)
   oval('#ffdd9b',x,18,z,1.16,.52,.52,.23)
  }
  oval('#ffd051',0,46,21.1,4.45,4.45,2.5)
  oval('#fffde0',0,46,23,2.8,2.8,1.3)
 }else{
  // Distal radius and ulna disappear into a double brass bangle below the carpus.
  for(let s of [-1,1]){
   const start=parts.length
   section([[-31,.1,.1,umber],[-30,7,8,bone],[-26,8,8,ivory],[-18,9,9,ivory],[-4,13,12,bone],
    [0,12,12,ivory],[4,8,8,bone],[5,.1,.1,umber]])
   parts[start].translate(12*s,0,0)
  }
  for(let i=0;i<8;i++){
   const x=(i%4-1.5)*13.5,y=(i<4?6:18)+2*Math.cos(i*1.9)
   const piece=new T.IcosahedronGeometry(1,2),p=piece.attributes.position
   for(let j=0;j<p.count;j++){
    const u=p.getX(j),v=p.getY(j),w=p.getZ(j)
    const bulge=1+.09*Math.sin(i+3*u+v)*Math.cos(4*w-v)+.07*Math.cos(4*u-2*v+i)
    p.setXYZ(j,8*u*bulge,7.7*v*bulge,9*w*bulge)
   }
   shape(piece,i%2?bone:ivory,x,y+(i%4===1?2:-1),-.8+Math.cos(i)*1.5,i*.68)
  }
  section([[-24,22,11,'#663328'],[-23,25,14,gold],[-20,26,14,'#ffe190'],[-19,25,13,'#3f2023'],
     [-12,25,13,'#162537'],[-11,26,14,gold],[-8,26,14,'#ffdf85'],[-7,22,11,'#7c4520']],28,.85)
  for(let i=-2;i<=2;i++)oval(azure,i*8,-15.5,13-i*i*.58,1.5,1.5,1)
 }
 attach()

 for(const [finger,id] of [2,6,11,16,21].entries()){
  const thumb=finger===0,count=thumb?3:4,start=glove&&!thumb?1:0
  const base=bones.length
  for(let k=start;k<count;k++){
   const end=k===count-1,h=40*k
   joint(id+k,h)
   if(glove)continue
   // Concave shafts, flared knuckles and a flatter, tapered distal tuft.
   const width=thumb?1.17:[1.2,1,.88,.84][k]
   const outline=end?
    [[0,.1,umber],[1,5,bone],[5,6.5,ivory],[11,5,ivory],[19,3.8,bone],[28,4.8,ivory],[34,5.9,ivory],[38,4,ivory],[40,.1,bone]]:
    [[0,.1,umber],[.9,4.8,bone],[2,6.2,ivory],[5,6.5,ivory],[10,4.2,bone],[17,3.6,ivory],[25,3.7,ivory],[31,4.7,ivory],[35,6.6,bone],[38,6.4,ivory],[39.6,4.3,bone],[40,.1,umber]]
   section(outline.map(([y,r,c])=>[h+y,r*width,r*width*(end?.74:.94),c,Math.sin(y*pi/40)*.88]),12)
   if(!end)for(let s of [-1,1])oval(ivory,s*3*width,h+36,0,3.8*width,3.8,5.15*width)
   if(finger===3&&k===1){
    section([[h+8,4.2,4.2,umber],[h+8.5,6.7,6.7,gold],[h+10,7,7,'#ffec91'],[h+15,7,7,gold],[h+17,6.7,6.7,umber],[h+17,4.3,4.3,bone]],16)
    oval('#e68911',0,h+12,6.8,5.4,5.4,2.1)
    shape(new T.OctahedronGeometry(4.6).scale(.82,1,.72),azure,0,h+12,8.6)
   }
   attach()
  }
  if(!glove)continue
  const w=[13.8,11.1,11.4,10.9,9.8][finger]
  const rows=[]
  function row(y,r,c=red){rows.push([y,r*w,r*w*.97,c])}
  const h=start*40
  row(h-18,.01,berry);row(h-13,.86);row(h-6,1.06);row(h,1.08)
  for(let k=start;k<count-1;k++){
   const y=k*40
   row(y+12,k===0?1.32:1.04);row(y+25,k===0?1.24:.99)
   row(y+33,1,red);row(y+37,.98,'#c80723');row(y+40,1,red);row(y+45,.98)
  }
  const tip=count*40
  row(tip-27,.94);row(tip-16,.9);row(tip-9,.75,scarlet);row(tip-4,.55,scarlet)
  row(tip-1,.31,scarlet);row(tip,.01,scarlet)
  section(rows,16)
  attach(true,base)
 }
 await exportModel(glove?'HandSantaGlove':'HandSkeleton',{rig,bones})
}
