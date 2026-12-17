// Three independent, opaque PICO layers from the Pig Pop mascot's vector shapes.
import {createCanvas} from '@napi-rs/canvas'
import fs from 'node:fs'
const side=1024,dir='Game/Launcher/'
fs.mkdirSync(dir,{recursive:true})
const preview=createCanvas(side,side)
let q
function layer(name,paint){
 const image=createCanvas(side,side);q=image.getContext('2d')
 paint()
 const pixels=q.getImageData(0,0,side,side)
 let radius=0
 for(let i=0;i<pixels.data.length;i+=4){
  let a=pixels.data[i+3]=pixels.data[i+3]<128?0:255
  const x=i/4%side-511.5,y=Math.floor(i/4/side)-511.5
  if(a)radius=Math.max(radius,Math.hypot(x,y))
  if(name==='bg'&&!a)throw Error('Background must be opaque')
 }
 if(name!=='bg'&&radius>511)throw Error('Layer exceeds icon boundary '+name+' '+radius)
 q.putImageData(pixels,0,0)
 const data=image.toBuffer('image/png')
 fs.writeFileSync(dir+'icon_'+name+'.png',data)
 preview.getContext('2d').drawImage(image,0,0)
 console.log(name,data.length,Math.round(radius))
}
function gradient(g,colors){colors.forEach((c,i)=>g.addColorStop(i/(colors.length-1),c));return g}
const linear=(x,y,a,b,...c)=>gradient(q.createLinearGradient(x,y,a,b),c)
const radial=(x,y,r,...c)=>gradient(q.createRadialGradient(x,y,0,x,y,r),c)
function fill(color){q.fillStyle=color;q.fill()}
function box(x,y,w,h,r,color){
 q.beginPath();q.roundRect(x-w/2,y-h/2,w,h,r);fill(color)
}
function oval(x,y,w,h,c,angle=0){q.beginPath();q.ellipse(x,y,w,h,angle,0,Math.PI*2);fill(c)}
function at(x,y,a,f){q.save();q.translate(x,y);q.rotate(a);f();q.restore()}
function star(x,y,s,c){
 at(x,y,0,()=>{
 q.scale(s,s);q.beginPath();q.moveTo(0,-1)
 for(let i=0;i<4;i++){q.bezierCurveTo(.15,-.23,.24,-.13,1,0);q.rotate(Math.PI/2)}
 fill(c)
 })
}
layer('bg',()=>{
 q.fillStyle=radial(615,135,902,'#44dcff','#6476fa','#7031d6','#361084');q.fillRect(0,0,1024,1024)
 star(120,474,28,'#ffea9f')
 star(872,349,26,'#fff5c1')
})
layer('fg2',()=>{
 at(488,470,-.12,()=>{
  for(const i of [-1,1])at(i*213,-201,i*.49,()=>{
   box(0,0,166,214,68,linear(0,-105,0,80,'#ffac98','#ff627d','#d92258'))
   box(0,-10,106,145,48,linear(0,-80,0,60,'#c3295b','#ff6671','#ff9e73'))
  })
  box(0,8,643,533,248,linear(0,-258,0,277,'#ffe3bd','#ffbcaa','#ff767a','#e63866'))
  box(0,-7,638,508,239,radial(-99,-156,450,'#ffe6c8','#ffc6ac','#ff9b91','#ff6376'))
  const violet='#401645'
  for(const i of [-1,1])oval(i*217,42,45,22,'#ff5171',i*.08)
  oval(-128,-42,33,54,linear(0,-94,0,12,'#231244','#421644','#711a53'))
  oval(-138,-64,10,13,'#fffbe5')
  at(133,-42,-.12,()=>{
   q.beginPath();q.moveTo(-50,10);q.bezierCurveTo(-30,-59,44,-52,52,9)
   q.quadraticCurveTo(53,29,34,18);q.quadraticCurveTo(1,-16,-32,20)
   q.quadraticCurveTo(-53,34,-50,10);fill(violet)
  })
  box(0,81,256,164,78,linear(0,-3,0,165,'#dc2558','#c01f53'))
  box(-2,66,253,154,75,linear(0,-7,0,143,'#ff9f9c','#ff6483','#fd466f'))
  for(let i of [-1,1]){
   box(i*48,70,38,69,19,'#ff9f94')
   box(i*48,65,39,68,20,linear(0,30,0,100,'#551036','#961145','#bb2352'))
  }
 })
})
layer('fg3',()=>{
 // The marble and its orbit rise together on hover.
 q.beginPath();q.moveTo(70,620);q.bezierCurveTo(210,888,679,672,831,491)
 q.lineTo(867,601);q.bezierCurveTo(637,807,174,961,70,620)
 fill(linear(80,670,825,690,'#ffb321','#ffe473','#ffbf13','#ff8d0d'))
 q.beginPath();q.moveTo(79,638);q.bezierCurveTo(222,875,666,693,820,520)
 q.lineTo(830,540);q.bezierCurveTo(554,804,189,897,79,638);fill('#fff2a4')
 oval(810,548,119,119,radial(774,497,176,'#fffac2','#ffe55c','#ffb007','#ff7013'))
 star(790,515,50,'#fffbe3')
 star(307,870,38,'#ffd533')
 star(381,142,29,'#ffed85')
 star(801,227,48,'#fff8d3')
})
fs.writeFileSync(dir+'PigPop.png',preview.toBuffer('image/png'))
