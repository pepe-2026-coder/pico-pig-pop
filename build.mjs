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
const scene=new T.Scene(),pi=Math.PI,P='#c0b3ed',L='#e2ddff',B='#7883cf',D='#212041',S='#a0abc4',Y='#ffbf42',F='#ff425d',W='#fffaff',A='#85eef2',cache={}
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
box(base,'Wing',L,i*304,1000,-331,18,390,160,9)
box(base,'Stripe',B,i*314,650,0,3,14,757)
art(base,'SidePrint',i*314,475,0,600,270,false,(r,t)=>{r(Y,0,0,550,125,37);t('欢乐弹珠城',0,-3,78);t('★   MARBLE   CLUB   ★',0,96,26,D)}).rotation.y=i*pi/2
}
box(base,'Header',P,0,989,-360,605,404,96,12)
art(base,'Marquee',0,1020,-311,580,314,false,(r,t,q)=>{
r('#ad95df',0,0,580,314)
for(let i of [-1,1]){
for(let j=0;j<6;j++){q.strokeStyle=[F,'orange',Y,'limegreen',A,B][j];q.lineWidth=6;q.beginPath();q.arc(i*231,-79,58-j*6,pi*.71,pi*1.82);q.stroke()}
t(i<0?'小乐趣':'大乐趣',i*100,-124,29)
t(i<0?'累计奖励':'本局奖励',i*164,0,17)
r(Y,i*154,54,72,72,36);t(i<0?'●ᴗ●':'♥ᴗ♥',i*154,54,19,D)
}
t('剩余弹珠',0,48,16)
for(let j=-2;j<=2;j++){r(D,j*103,90,25,25,3);t(String(6+j*2),j*103,124,19,Y);t('★',j*103+46,74,28,j%2?F:B)}
})
for(let i=-1;i<=1;i++){
let x=i*164,y=1024+Math.abs(i)*52
box(base,'DisplayFrame',D,x,y,-307,121,59,8,5)
art(base,['Bonus','Remaining','Win'][i+1],x,y,-302,112,50,false,(r,t)=>{r('#19162d',0,0,112,50);t(['90','15','0'][i+1],0,0,41,F)})
}
let f=group(scene,'Playfield',0,773,-40);f.rotation.x=.09
box(f,'Deck',L,0,-32,0,590,64,660,10)
art(f,'Happy',-16,.2,0,536,608,true,(r,t,q)=>{
r('#eafbff',0,0,536,608);r('#c5e9ff',0,0,518,590,55);r('#fffaff',0,0,503,578,48)
for(let i of [-1,1]){
t(i<0?'弹':'珠',196*i,-214,56,A);t(i<0?'乐':'园',196*i,104,54,A)
for(let j=0;j<6;j++)t('♥',i*(120+24*Math.sin(j*.7)),j*42-146,26+j%3*5,F)
t('✋',i*118,54,58,Y)}
let g=q.createRadialGradient(-34,-51,16,0,-20,110);g.addColorStop(0,'#ffed89');g.addColorStop(1,'#ff9734')
r(g,0,-20,210,210,105);r(D,0,17,52,67,26);r(F,0,34,39,25,12);r(W,0,-6,34,9,4)
r(A,0,-104,166,78,39);r(Y,-24,-107,100,72,36);r(F,-26,-91,209,24,12)
r(D,0,-47,194,12,6)
for(let i of [-1,1]){r(D,i*47,-36,85,57,23);r('#635979',i*47,-53,58,6,3)}
t('M A R B L E   ★   C L U B',0,-234,14,B)
})
function rail(n,c,pts,h,w,y=h/2){for(let j=1;j<pts.length;j++){let [a,b]=pts[j-1],[x,z]=pts[j];box(f,n,c,(a+x)/2,y,(b+z)/2,w,h,Math.hypot(x-a,z-b)+2,1).rotation.y=Math.atan2(x-a,z-b)}}
let curve=[]
for(let i=0;i<=32;i++)curve.push([193+90*Math.cos(i*pi/64),-215-90*Math.sin(i*pi/64)])
curve.push([-190,-305]);for(let i=1;i<=16;i++)curve.push([-190-90*Math.sin(i*pi/32),-215-90*Math.cos(i*pi/32)])
rail('Guide',P,[[283,330],...curve,[-280,234],[-273,250],[-252,259],[251,292]],32,7)
rail('LauncherLane',P,[[251,264],[251,-218]],33,6)
for(let j=0;j<7;j++)for(let i=0;i<12-j%2;i++){
let x=-246+42*i+21*(j%2),z=-186+j*56
cyl(f,'Peg',S,x,14,z,j?3.4:5,28,12)}
for(let i=0;i<12;i++){
let x=-246+i*42
if(i)box(f,'Divider',P,x-21,15,221,5,30,81,2)
box(f,'Sensor',D,x,1,211,15,2,37,1)
box(f,'Pad',W,x,2,211,10,1,24)
cyl(f,'Light_'+(i+1),[4,6,11].includes(i)?F:D,x,1,243,6,2)
}
cyl(f,'GatePin',S,247,0,308,4,52)
ball(f,'GameBall',F,267,11,308,11)
box(base,'Support',P,0,700,-85,590,90,620)
box(base,'Console',P,0,787,337,592,43,140,6)
box(base,'Apron',P,0,733,397,590,66,8)
art(base,'Instructions',-161,809,337,245,126,true,(r,t)=>{t('★  注意看这里  ★',0,-41,16,D);r(Y,0,1,191,49,12);t('投入五颗弹珠',0,-9,14,D);t('按开始键  ·  拉杆发射',0,10,12,D);t('请保管好您的弹珠',0,44,11,B)})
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
art(base,'Welcome',0,283,415,452,140,false,(r,t)=>{r('#ae88d9',0,0,440,130,29);t('欢迎光临',0,-17,48);t('M A R B L E    C L U B',0,35,17,Y)})
ball(scene,'RewardBall',W,0,428,470,8)
for(let p of [base,f]){
let batches={}
for(let m of [...p.children])if(m.isMesh&&!m.material.map&&!/Light_|GatePin|GameBall/.test(m.name)){
m.updateMatrix();let a=m.geometry;(batches[m.material.uuid]??=[]).push([m.material,(a.index?a.toNonIndexed():a).applyMatrix4(m.matrix)]);p.remove(m)}
for(let list of Object.values(batches)){let m=new T.Mesh(mergeGeometries(list.map(a=>a[1])),list[0][0]);m.name=p.name+'_'+m.material.color.getHexString();p.add(m)}}
let data=new Uint8Array(await new GLTFExporter().parseAsync(scene,{binary:true,trs:true}))
fs.writeFileSync('MarbleClub.glb',data)
let v=await validator.validateBytes(data);console.log(v.issues.numErrors,v.issues.numWarnings,v.issues.messages.slice(0,2),v.info.totalTriangleCount,data.length)




