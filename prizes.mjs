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
async function exportModel(name){
 const scene=new T.Scene(),m=new T.Mesh(mergeVertices(mergeGeometries(parts),.00001).scale(.001,.001,.001),new T.MeshStandardMaterial({vertexColors:true}))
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
