import * as T from 'three'
import {RoundedBoxGeometry as R} from 'three/addons/geometries/RoundedBoxGeometry.js'
import {GLTFExporter} from 'three/addons/exporters/GLTFExporter.js'
import {mergeGeometries} from 'three/addons/utils/BufferGeometryUtils.js'
import {ImageData,createCanvas} from '@napi-rs/canvas'
import fs from 'node:fs'
import validator from 'gltf-validator'
globalThis.ImageData=ImageData;globalThis.FileReader=class{async readAsArrayBuffer(b){this.result=await b.arrayBuffer();this.onloadend()}}
globalThis.HTMLCanvasElement=createCanvas(2,2).constructor
globalThis.document={createElement(){let c=createCanvas(1,1);c.toBlob=f=>f(new Blob([c.toBuffer('image/png')]));return c}}
const scene=new T.Scene(),pi=Math.PI,P='#103348',L='#25757a',B='#0b1e30',D='#041322',S='#d2e3ed',Y='#ffc56c',F='#ff553c',W='#edfffa',A='#55fcd6',cache={}
function add(p,n,g,c,x,y,z){
let m=g?new T.Mesh(g.scale(.001,.001,.001),typeof c=='string'?(cache[c]??=new T.MeshStandardMaterial({color:c,metalness:c==S?.73:.06,roughness:c==S?.24:.38})):c):new T.Group()
m.position.set(x,y,z).multiplyScalar(.001);m.name=n;p.add(m);return m}
const group=(p,n,...a)=>add(p,n,null,null,...a),box=(p,n,c,x,y,z,w,h,d,r=0)=>add(p,n,r?new R(w,h,d,1,r):new T.BoxGeometry(w,h,d),c,x,y,z),cyl=(p,n,c,x,y,z,r,h,k=32)=>add(p,n,new T.CylinderGeometry(r,r,h,k),c,x,y,z),ball=(p,n,c,x,y,z,r)=>add(p,n,new T.SphereGeometry(r,32,20),c,x,y,z)
function art(p,n,x,y,z,w,h,flat,draw){
let cv=createCanvas(w*2,h*2),q=cv.getContext('2d');q.scale(2,2);q.translate(w/2,h/2)
function rect(c,x,y,w,h,r=0){q.fillStyle=c;q.beginPath();q.roundRect(x-w/2,y-h/2,w,h,r);q.fill()}
function txt(s,x,y,size,c=W){q.fillStyle=c;q.textAlign='center';q.textBaseline='middle';q.font='bold '+size+'px "Microsoft YaHei", Arial';q.fillText(s,x,y)}
draw(rect,txt,q)
let t=new T.Texture(q.getImageData(0,0,cv.width,cv.height));t.colorSpace=T.SRGBColorSpace;t.flipY=false
let g=new T.PlaneGeometry(w,h),uv=g.attributes.uv;for(let i=0;i<4;i++)uv.setY(i,1-uv.getY(i))
let m=add(p,n,g,new T.MeshStandardMaterial({map:t,alphaTest:.5}),x,y,z);if(flat)m.rotation.x=-pi/2;return m}
const base=group(scene,'Cabinet',0,0,0)
box(base,'Body',P,0,375,0,600,690,800,14)
box(base,'Kickplate',B,0,60,0,580,70,795,10)
for(let i of [-1,1]){
for(let j of [-1,1])cyl(base,'Foot',D,i*254,16,j*346,24,32)
box(base,'Side',L,i*304,428,0,18,800,822,9)
box(base,'Fin',Y,i*308,866,-202,10,96,274,5).rotation.x=.19
box(base,'Runner',A,i*314,705,0,4,7,745)
art(base,'SidePrint',i*314,470,0,640,320,false,(r,t,q)=>{
 for(let j=0;j<7;j++){q.beginPath();q.ellipse(0,0,260-j*26,112-j*10,-.32,0,2*pi);q.strokeStyle=j%2?Y:A;q.lineWidth=2;q.stroke()}
 r(B,0,0,350,62,24);t('T I D A L    /    0 7',0,0,34,Y)
}).rotation.y=i*pi/2
}
box(base,'Crown',L,0,1074,-403,598,358,92,38)
box(base,'Fascia',Y,0,1074,-355,568,330,10,5)
art(base,'Dashboard',0,1074,-349,562,324,false,(r,t,q)=>{
r(D,0,0,562,324)
for(let j=-1;j<=1;j++){
 r(P,j*182,-50,172,104,12)
 t(['本局投珠','可得弹珠','可得彩票'][j+1],j*182,-81,17,A)
 r(B,j*182,62,172,100,12)
 t(['上局投珠','上局获珠','上局彩票'][j+1],j*182,32,16,Y)
 t(['持有','待领取','已收彩票'][j+1],j*182-48,136,14,W)
}
t('潮  汐    /    T I D A L   0 7',-117,-132,21,Y)
t('倍率',125,-132,16,A)
})
let f=group(scene,'Playfield',0,803,-40);f.rotation.x=.19
box(f,'Deck',B,0,-32,0,590,64,660,10)
art(f,'Current',-12,.2,0,546,608,true,(r,t,q)=>{
 r(P,0,0,546,608,45)
 for(let i=0;i<25;i++){
 q.beginPath();q.moveTo(-280,130-i*11);q.bezierCurveTo(-56,260-i*18,64,-280+i*12,280,-120+i*9)
 q.strokeStyle=i%4?'#205468':'#328287';q.lineWidth=1.4;q.stroke()}
 for(let j=0;j<3;j++){q.beginPath();q.arc(0,-25,82+j*10,.22,5.86);q.strokeStyle=j==1?Y:A;q.lineWidth=2;q.stroke()}
 t('潮  汐',0,-34,44,Y);t('T I D A L   /   0 7',0,7,13,A)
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
box(base,'Console',P,0,787,337,592,43,140,6)
box(base,'Apron',P,0,733,397,590,66,8)
art(base,'Instructions',-161,809,337,245,126,true,(r,t)=>{t('潮汐   /   玩法',0,-41,16,D);r(Y,0,1,191,49,12);t('投入五颗弹珠',0,-9,14,D);t('按开始键  ·  拉杆发射',0,10,12,D);t('每赢 30 珠获 1 票 · 单局至多 5 票',0,44,11,A)})
box(base,'Deposit',B,68,811,336,216,6,97,3)
for(let i of [-1,1]){
box(base,'TrayLip',L,68,821,336+i*48,220,22,6,3)
box(base,'TrayLip',L,68+i*107,821,336,6,22,96,3)}
cyl(base,'Slot',D,145,815,363,12,2)
cyl(base,'Lock',S,-14,815,330,14,3)
box(base,'Key',D,-14,817,330,2,1,12)
art(base,'DepositLabel',70,815,329,130,48,true,(r,t)=>t('投珠口  ↘',0,0,18))
cyl(base,'Bezel',B,228,812,343,34,9)
let start=group(scene,'StartButton',228,817,343)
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
 r(B,0,0,430,142,22);t('T I D A L    /    0 7',0,-18,34,A);t('潮  汐    ·    弹  珠  社',0,28,22,Y)
})
box(base,'Printer',D,-164,691,419,141,14,8,4)
art(base,'PrinterMark',-164,716,416,146,28,false,(r,t)=>t('彩 票    /    TICKET',0,0,14,Y))
art(scene,'Ticket',-164,691,416,120,55,false,(r,t)=>{r(Y,0,0,118,54,8);r(D,0,0,110,47,6);r(Y,0,0,106,43,5);t('潮汐  ★  彩票',0,-6,14,D);t('T I D A L    /    0 7',0,10,8,D)})
ball(scene,'RewardBall',S,0,428,470,8)
for(let p of [base,f]){
let batches={}
for(let m of [...p.children])if(m.isMesh&&!m.material.map&&!/Light_|GatePin|GameBall|Slot|PrizeOutlet/.test(m.name)){
m.updateMatrix();let a=m.geometry;(batches[m.material.uuid]??=[]).push([m.material,(a.index?a.toNonIndexed():a).applyMatrix4(m.matrix)]);p.remove(m)}
for(let list of Object.values(batches)){let m=new T.Mesh(mergeGeometries(list.map(a=>a[1])),list[0][0]);m.name=p.name+'_'+m.material.color.getHexString();p.add(m)}}
let data=new Uint8Array(await new GLTFExporter().parseAsync(scene,{binary:true,trs:true}))
fs.writeFileSync('Tidal.glb',data)
let v=await validator.validateBytes(data);console.log(v.issues.numErrors,v.issues.numWarnings,v.issues.messages.slice(0,2),v.info.totalTriangleCount,data.length)




