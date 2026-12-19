import * as T from 'three'
import {RoundedBoxGeometry as R} from 'three/addons/geometries/RoundedBoxGeometry.js'
import {GLTFExporter} from 'three/addons/exporters/GLTFExporter.js'
import {mergeGeometries} from 'three/addons/utils/BufferGeometryUtils.js'
import {ImageData,createCanvas} from '@napi-rs/canvas'
import fs from 'node:fs'
import {lang,folder,ink} from './SteamVR/i18n.mjs'
import validator from 'gltf-validator'
globalThis.ImageData=ImageData;globalThis.FileReader=class{async readAsArrayBuffer(b){this.result=await b.arrayBuffer();this.onloadend()}}
globalThis.HTMLCanvasElement=createCanvas(2,2).constructor
globalThis.document={createElement(){let c=createCanvas(1,1);c.toBlob=f=>f(new Blob([c.toBuffer('image/png')]));return c}}
const scene=new T.Scene(),pi=Math.PI,P='#fc3971',L='#ff764d',B='#7723af',D='#321052',S='#f4ebff',Y='#ffdf38',F='#ff153d',W='#fff5db',A='#50fff1',cache={}
function add(p,n,g,c,x,y,z){
let m=g?new T.Mesh(g.scale(.001,.001,.001),typeof c=='string'?(cache[c]??=new T.MeshStandardMaterial({color:c,metalness:c==S?.73:.06,roughness:c==S?.24:.38})):c):new T.Group()
m.position.set(x,y,z).multiplyScalar(.001);m.name=n;p.add(m);return m}
const group=(p,n,...a)=>add(p,n,null,null,...a),box=(p,n,c,x,y,z,w,h,d,r=0)=>add(p,n,r?new R(w,h,d,1,r):new T.BoxGeometry(w,h,d),c,x,y,z),cyl=(p,n,c,x,y,z,r,h,k=32)=>add(p,n,new T.CylinderGeometry(r,r,h,k),c,x,y,z),ball=(p,n,c,x,y,z,r)=>add(p,n,new T.SphereGeometry(r,32,20),c,x,y,z)
function art(p,n,x,y,z,w,h,flat,draw,res=2){
let cv=createCanvas(w*res,h*res),q=cv.getContext('2d');q.scale(res,res);q.translate(w/2,h/2)
function rect(c,x,y,w,h,r=0){q.fillStyle=c;q.beginPath();q.roundRect(x-w/2,y-h/2,w,h,r);q.fill()}
function txt(s,x,y,size,c=W){
 q.fillStyle=c;q.textAlign='center';q.textBaseline='middle'
 const max=({Dashboard:y===-132?(x>0?62:198):y===136?64:156,Wallet:y===-55?172:110,
   SidePrint:330,Current:192,GrabHint:228,Face:25,Reverse:25,SlopeArt:91})[n]||w*.94
 ink(q,s,x,y,size,'bold',max)
}
draw(rect,txt,q)
if(lang)fs.writeFileSync(folder+'Base'+(n==='SlopeArt'?'Deposit':n)+'.png',cv.toBuffer('image/png'))
let t=new T.Texture(q.getImageData(0,0,cv.width,cv.height));t.colorSpace=T.SRGBColorSpace;t.flipY=false
let g=new T.PlaneGeometry(w,h),uv=g.attributes.uv;for(let i=0;i<4;i++)uv.setY(i,1-uv.getY(i))
let m=add(p,n,g,new T.MeshStandardMaterial({map:t,alphaTest:.5}),x,y,z);if(flat)m.rotation.x=-pi/2;return m}
function pig(r,t,q,x,y,k){
 q.save();q.translate(x,y);q.scale(k,k)
 for(let i of [-1,1]){
 q.save();q.translate(59*i,-53);q.rotate(.38*i);r(D,0,0,48,58,16);r(P,0,0,38,48,13);r('#ffae99',0,1,21,26,8);q.restore()}
 r(D,0,0,170,134,64);r('#ffb7ad',0,0,159,122,58)
 for(let i of [-1,1]){r(D,34*i,-12,14,22,7);r(W,34*i-2,-16,5,7,3);r(P,54*i,13,23,10,6)}
 r(D,0,20,72,46,23);r('#ff7895',0,18,65,38,20)
 for(let i of [-1,1])r(D,i*13,18,9,16,5)
 q.restore()
}
const base=group(scene,'Cabinet',0,0,0)
for(let i of [-1,1]){
 box(base,'Ear',P,194*i,1342,-405,108,97,58,26).rotation.z=-i*.38
 box(base,'Inner',Y,194*i,1349,-375,65,55,7,3).rotation.z=-i*.38
}
art(scene,'Wallet',0,-500,0,270,186,false,(r,t,q)=>{
 r(Y,0,0,270,186,27);r(D,0,0,262,178,24);pig(r,t,q,-90,-56,.29)
 t('弹猪猪  ·  我的口袋',23,-55,17,Y)
 t('总弹珠',-62,-18,14,W);t('总彩票',62,-18,14,W)
})
function walletAction(id,label,color,size){
 art(scene,id,0,-500,0,222,42,false,(r,t)=>{
  r(color,0,0,222,42,21);t(label,0,0,size,D)
 },4)
}
walletAction('Refill','免费补珠 · 随 VIP 升级',Y,17)
walletAction('Exchange','1 张彩票  换  10 颗弹珠',Y,16)
walletAction('CollectExchange','收票并兑换 1 张  +10 颗',Y,15)
art(scene,'WalletHint',0,-500,0,235,38,false,(r,t)=>{
 r('#52216e',0,0,234,36,17);t('无彩票且不足 5 颗时可免费补珠',0,0,13,W)
},4)
art(scene,'LowBalance',0,-500,0,115,33,false,(r,t)=>{r(D,0,0,115,33,6);t('翻左手补珠',0,0,17,Y)},4)
// The plinth and the nested column have their own pivots. Only the column stretches.
const stand=group(scene,'Plinth',0,0,0),lift=group(scene,'LiftColumn',0,60,0)
box(stand,'Shoe',D,0,43,0,626,48,824,12)
box(stand,'Kickplate',B,0,61,0,614,26,812,8)
box(stand,'Band',Y,0,63,0,616,6,814,3)
box(lift,'Core',D,0,52.5,0,564,105,746,6)
for(let i of [-1,1]){
 box(lift,'Guide',B,i*242,52.5,376,47,105,9,4)
 box(lift,'Trim',L,i*242,52.5,381,8,105,2)
 box(lift,'Wrap',B,i*284,52.5,0,9,105,674,4)
}
box(base,'Body',P,0,432.5,0,600,575,800,14)
box(base,'Collar',B,0,152,0,607,17,806,6)
for(let i of [-1,1]){
for(let j of [-1,1])cyl(stand,'Foot',D,i*254,12,j*346,24,24)
box(base,'Side',L,i*304,486.5,0,18,683,822,9)
let grab=group(scene,i<0?'GrabLeft':'GrabRight',i*305,760,301)
box(grab,'Mount',D,0,0,0,39,65,182,17)
box(grab,'RailGrip',B,0,2,0,45,67,159,20)
for(let n=-2;n<=2;n++)box(grab,'Rib',Y,0,2,n*22,47,69,6,3)
box(base,'Fin',Y,i*308,866,-202,10,96,274,5).rotation.x=.19
box(base,'Runner',A,i*314,705,0,4,7,745)
art(base,'SidePrint',i*314,470,0,640,320,false,(r,t,q)=>{
 r(D,0,0,610,266,108);pig(r,t,q,-155,0,1.36);t('弹猪猪',110,-22,78,Y);t('P I G   P O P !',114,49,29,W)
}).rotation.y=i*pi/2
}
box(base,'Crown',L,0,1165,-403,598,358,92,38)
box(base,'Fascia',Y,0,1165,-355,568,330,10,5)
art(base,'Dashboard',0,1165,-349,562,324,false,(r,t,q)=>{
r(D,0,0,562,324)
for(let j=-1;j<=1;j++){
 r('#8c1456',j*182,-50,172,104,12)
 t(['本局投珠','可得弹珠','基础彩票'][j+1],j*182,-81,17,A)
 r(B,j*182,62,172,100,12)
 t(['上局投珠','上局获珠','上局彩票'][j+1],j*182,32,16,Y)
 t(['持有','待领取','已收彩票'][j+1],j*182-48,136,14,W)
}
pig(r,t,q,-235,-130,.27);t('弹猪猪   PIG POP!',-102,-132,23,Y)
t('倍率',125,-132,16,A)
})
let f=group(scene,'Playfield',0,803,-40);f.rotation.x=.19
box(f,'Deck',B,0,-32,0,590,64,660,10)
// Clear cover above the highest guide. All coordinates are local to the inclined board.
box(f,'Glass',new T.MeshStandardMaterial({color:'#fffaff',roughness:.16,metalness:0,transparent:true,opacity:.05}),0,38.5,-6,588,5,616,1.8)
for(let i of [-1,1]){
 box(f,'Trim',D,i*295,34,-6,7,40,622,3)
 box(f,'Inlay',Y,i*295,54,-6,3,1,612)
}
box(f,'Sill',B,0,47,301,590,15,6,2)
box(f,'Seal',D,0,47,-314,590,15,6,2)
art(f,'Current',-12,.2,0,546,608,true,(r,t,q)=>{
 r(D,0,0,546,608,45)
 q.save();q.translate(0,-23)
 for(let i=0;i<32;i++){q.rotate(pi/16);q.beginPath();q.moveTo(0,0);q.lineTo(-24,-250);q.lineTo(24,-250);q.fillStyle=i%2?'#6821ad':'#491582';q.fill()}
 q.restore()
 for(let i=0;i<48;i++){let a=i*pi/24;r(i%3?Y:P,140*Math.cos(a),-23+140*Math.sin(a),9,9,5)}
 pig(r,t,q,0,-39,1.12);r(D,0,61,216,52,24);t('弹 猪 猪',0,60,34,Y)
 t('★   P I G   P O P !   ★',0,-222,20,W)
 for(let i=0;i<12;i++)t(String(i+1),-234+42*i,217,11)
})
function rail(n,c,pts,h,w,y=h/2){for(let j=1;j<pts.length;j++){let [a,b]=pts[j-1],[x,z]=pts[j];box(f,n,c,(a+x)/2,y,(b+z)/2,w,h,Math.hypot(x-a,z-b)+2,1).rotation.y=Math.atan2(x-a,z-b)}}
let curve=[]
for(let i=0;i<=32;i++)curve.push([193+90*Math.cos(i*pi/64),-215-90*Math.sin(i*pi/64)])
curve.push([-190,-305]);for(let i=1;i<=16;i++)curve.push([-190-90*Math.sin(i*pi/32),-215-90*Math.cos(i*pi/32)])
rail('Guide',Y,[[283,330],...curve,[-280,234],[-273,250],[-252,259],[251,292]],32,7)
rail('LauncherLane',A,[[251,264],[251,-218]],33,6)
rail('Deflector',Y,[[-280,-143],[-259,-114]],29,7)
rail('Deflector',Y,[[-280,14],[-259,45]],29,7)
for(let j=0;j<7;j++)for(let i=0;i<12-j%2;i++){
let x=-246+42*i+21*(j%2),z=-186+j*56
cyl(f,'Peg',S,x,14,z,j?3.4:5,28,12)}
for(let i=0;i<12;i++){
let x=-246+i*42
if(i)box(f,'Divider',P,x-21,15,221,5,30,81,2)
box(f,'Sensor',D,x,1,211,15,2,37,1)
box(f,'Pad',W,x,2,211,10,1,24)
cyl(f,'Light_'+(i+1),[4,6,11].includes(i)?F:D,x,.47,243,10,.32)
}
cyl(f,'GatePin',S,247,0,308,4,52)
ball(f,'GameBall',F,267,11,308,11)
box(base,'Support',P,0,700,-85,590,90,620)
// One inclined console. The inlay, engraved trim and bore are entirely below
// its top surface. Geometry in mm, with the same local coordinates as FeedRamp.cs.
const panel=group(base,'Console',0,808.5,337),tilt=f.rotation.x
panel.rotation.x=tilt
box(base,'Apron',P,0,733,397,590,66,8)
box(panel,'ConsoleBack',P,0,-33,0,592,20,140,5)
art(panel,'Instructions',-161,.32,0,245,126,true,(r,t)=>{t('弹猪猪   /   玩法',0,-41,16,D);r(Y,0,1,191,49,12);t('满 5 颗可开始 · 可继续投',0,-9,12,D);t('按开始键  ·  拉杆发射',0,10,12,D);t('每赢 30 珠获 1 票 · VIP 提升上限',0,44,11,D)})
const slope=.28,front=x=>340+slope*(x+38),cornerR=19,recess=9.5,bore=15.25
const drainX=174-cornerR,drainZ=front(drainX)-cornerR*Math.hypot(1,slope)
function outline(offset=0){
 const a=new T.Shape(),r=6,phi=Math.PI/2+Math.atan(slope)
 function arc(x,z,rad,from,to,n){
  for(let i=0;i<=n;i++){
   const theta=from+(to-from)*i/n
   const p=[x+(rad+offset)*Math.cos(theta),337-z-(rad+offset)*Math.sin(theta)]
   if(!a.curves.length&&!i&&from===pi)a.moveTo(...p);else a.lineTo(...p)
  }
 }
 arc(-38+r,282+r,r,pi,pi*1.5,8)
 arc(174-r,282+r,r,-pi/2,0,8)
 arc(drainX,drainZ,cornerR,0,phi,32)
 arc(-38+r,front(-38+r)-r*Math.hypot(1,slope),r,phi,pi,8)
 a.closePath();return a
}
function cutout(shape,hole){shape.holes.push(hole);return shape}
function face(name,shape,mat,y){
 const g=new T.ShapeGeometry(shape,32)
 g.rotateX(-pi/2)
 return add(panel,name,g,mat,0,y,0)
}
const shell=new T.Shape()
shell.moveTo(-283,-68);shell.lineTo(283,-68)
shell.quadraticCurveTo(294,-68,294,-57);shell.lineTo(294,57)
shell.quadraticCurveTo(294,68,283,68);shell.lineTo(-283,68)
shell.quadraticCurveTo(-294,68,-294,57);shell.lineTo(-294,-57)
shell.quadraticCurveTo(-294,-68,-283,-68);shell.closePath()
const shellGeo=new T.ExtrudeGeometry(cutout(shell,outline()),{depth:23,bevelSize:2,bevelThickness:2,bevelSegments:4,curveSegments:8})
shellGeo.rotateX(-pi/2)
add(panel,'PanelSkin',shellGeo,P,0,-25,0)
face('TrayLip',cutout(outline(5),outline(2)),D,.08)
face('TrayLipGold',cutout(outline(4.25),outline(2.45)),Y,.15)
const disc=r=>{const c=new T.Shape();c.absarc(drainX,337-drainZ,r,0,2*pi,false);return c}
const print=art(panel,'SlopeArt',0,0,0,212,118,true,(r,t,q)=>{
 const fill=q.createLinearGradient(0,-59,0,59);fill.addColorStop(0,'#411664');fill.addColorStop(1,'#7024a0')
 r(fill,0,0,212,118)
 const dx=drainX-68,dz=drainZ-341
 for(let j=0;j<3;j++){
  q.beginPath();q.arc(dx,dz,25+j*6,pi*.98,pi*1.67);q.strokeStyle=j===0?Y:'#b465dc';q.lineWidth=1.5;q.stroke()
 }
 t('投 珠 口',-43,-31,17,W)
 for(let i=-1;i<=1;i++)r(i===0?Y:P,i*13-43,-15,9,2,1)
 q.save();q.translate(20,-7);q.rotate(Math.atan(slope))
 for(let i=-1;i<=1;i++){
  q.beginPath();q.moveTo(i*11-3,-5);q.lineTo(i*11+2,0);q.lineTo(i*11-3,5)
  q.lineCap='round';q.lineJoin='round';q.strokeStyle=i===1?Y:'#e283cb';q.lineWidth=2.5;q.stroke()
 }
 q.restore()
},5)
panel.remove(print)
const floor=face('Deposit',cutout(outline(),disc(18)),print.material,-recess)
const {position:xyz,uv}=floor.geometry.attributes
for(let i=0;i<xyz.count;i++)uv.setXY(i,(xyz.getX(i)*1000+38)/212,(xyz.getZ(i)*1000+55)/118)
face('SlotRim',cutout(disc(18),disc(16)),Y,-recess)
face('SlotInner',cutout(disc(16),disc(bore)),S,-recess)
add(panel,'SlotWall',new T.CylinderGeometry(bore,bore,12,64,1,true),new T.MeshStandardMaterial({color:D,side:T.DoubleSide}),drainX,-recess-6,drainZ-337)
cyl(panel,'Slot','#18082c',drainX,-recess-12,drainZ-337,bore,.25,64)
cyl(panel,'Bezel',B,228,3.5,6,34,9)
let start=group(scene,'StartButton',228,808.5+8.5*Math.cos(tilt)-6*Math.sin(tilt),337+8.5*Math.sin(tilt)+6*Math.cos(tilt))
start.rotation.x=tilt
cyl(start,'Cap',Y,0,3,0,28,11)
art(start,'Label',0,9,0,48,28,true,(r,t)=>t('开始',0,0,19,D))
function rod(p,n,c,z,r,d){cyl(p,n,c,0,0,z,r,d).rotation.x=pi/2}
let socket=group(scene,'Socket',267,734,402)
rod(socket,'Ring',S,2,16,10);rod(socket,'Seal',D,8,10,4)
let pull=group(scene,'Plunger',267,734,412)
rod(pull,'Shaft',S,-30,5,206);rod(pull,'Tip',F,-130,9,8);rod(pull,'Neck',S,79,10,21)
ball(pull,'Grip',S,0,0,104,24)
let pts=Array.from({length:201},(_,i)=>new T.Vector3(8*Math.cos(i*pi/10),8*Math.sin(i*pi/10),i*.34))
add(scene,'Spring',new T.TubeGeometry(new T.CatmullRomCurve3(pts),200,1.5,8),S,267,734,412)
box(base,'Door',B,0,416,404,536,520,12,6)
box(base,'DoorInset',P,0,416,411,511,495,6,3)
art(base,'PrizeLabel',0,623,415,288,54,false,(r,t)=>{r(Y,0,0,280,49,22);t('▼   奖励出珠口   ▼',0,0,20,D)})
cyl(base,'PrizeOutlet',D,0,564,416,16,5).rotation.x=pi/2
for(let i of [-1,1]){
box(base,'Bracket',B,i*149,473,476,8,125,128,4)
for(let j of [-1,1])cyl(base,'Bolt',S,i*233,418+j*214,7,6).rotation.x=pi/2}
box(base,'BinFloor',B,0,415,476,302,9,129,4)
box(base,'BinFront',B,0,452,539,302,78,8,4)
art(base,'Prize',0,452,544,258,62,false,(r,t)=>t('★   领取奖励   ★',0,0,24))
art(base,'Hull',0,280,415,436,148,false,(r,t)=>{
 r(B,0,0,430,142,22);t('P I G   P O P !',0,-18,34,A);t('弹 猪 猪   ·   快乐加倍',0,28,22,Y)
})
// The slot opens directly over the sloping peg board.
box(base,'Riser',D,0,862,-400,588,286,94,13)
box(base,'PrinterFrame',P,-166,953,-348,146,28,10,5)
box(base,'Printer',D,-166,953,-342,109,10,5,2)
art(base,'PrinterMark',-166,982,-347,170,24,false,(r,t)=>t('★    弹 猪 猪   出 票 口    ★',0,0,13,Y))
art(base,'GrabHint',101,947,-347,300,71,false,(r,t,q)=>{
 r(B,0,0,298,68,15);pig(r,t,q,-116,2,.29)
 t('双手握住两侧  ·  移动机台',29,-11,17,W)
 t('前后转向  /  上下升降  /  松手固定',29,14,11,Y)
})
// Rounded, double-sided injection-moulded card. Keep artwork separate from the rim.
let ticket=group(scene,'Ticket',-166,953,-392)
box(ticket,'Plastic',Y,0,0,0,86,3,54,1.45)
function badge(r,t,q,back){
 r(D,0,0,84,52,3);r(P,0,0,82,50,2.5)
 q.save();q.beginPath();q.roundRect(-40,-24,80,48,2);q.clip()
 for(let i=-6;i<7;i++){q.fillStyle='#ff6f75';q.beginPath();q.moveTo(-15,0);q.lineTo(i*13-8,-31);q.lineTo(i*13, -31);q.fill()}
 q.restore()
 r(D,31,0,16,49,1.5)
 for(let i=-3;i<=3;i++)r(Y,23,i*6,1.4,3,1)
 for(let i=-1;i<=1;i++)t(i?'★':'1',31,i*14,i?6:13,Y)
 pig(r,t,q,-23,-3,.173)
 r(D,-23,17,30,7,3);t('P I G   P O P',-23,17,3.6,Y)
 t(back?'好 运':'弹猪猪',7,-11,8.1,W)
 r(Y,7,2,24,10,3);t('兑 奖 票',7,2,5.7,D)
 t('★   01   ★',7,14,4.8,W)
}
art(ticket,'Face',0,1.54,0,84,52,true,(r,t,q)=>badge(r,t,q,false),12)
art(ticket,'Reverse',0,-1.54,0,84,52,true,(r,t,q)=>badge(r,t,q,true),8).rotation.x=pi/2
ball(scene,'RewardBall',S,0,428,470,8)
for(let p of [base,f,stand,lift]){
let batches={}
for(let m of [...p.children])if(m.isMesh&&!m.material.map&&!/Light_|GatePin|GameBall|Slot|PrizeOutlet|Deposit|TrayLip|BinFront|BinFloor|Bracket|Bezel|Glass/.test(m.name)){
m.updateMatrix();let a=m.geometry;(batches[m.material.uuid]??=[]).push([m.material,(a.index?a.toNonIndexed():a).applyMatrix4(m.matrix)]);p.remove(m)}
for(let list of Object.values(batches)){let m=new T.Mesh(mergeGeometries(list.map(a=>a[1])),list[0][0]);m.name=p.name+'_'+m.material.color.getHexString();p.add(m)}}
if(!lang){
let data=new Uint8Array(await new GLTFExporter().parseAsync(scene,{binary:true,trs:true}))
fs.writeFileSync('PigPop.glb',data)
let v=await validator.validateBytes(data);console.log(v.issues.numErrors,v.issues.numWarnings,v.issues.messages.slice(0,2),v.info.totalTriangleCount,data.length)
}




