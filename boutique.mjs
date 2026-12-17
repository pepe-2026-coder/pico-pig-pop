// Artwork for the world-space shop. Text is baked to keep Chinese glyphs identical on every headset.
import {createCanvas} from '@napi-rs/canvas'
import fs from 'node:fs'
const path='Game/Assets/Resources/Gifts/'
fs.mkdirSync(path,{recursive:true})
const yellow='#ffdc64',white='#fff9ee',blush='#ff6993',pink='#ffbdb7',dark='#201338',mint='#75f3d2',lav='#ccbee4',red='#e33149',green='#06443f',ivory='#fff2d9'
let q
function draw(w,h,f,k=2){
 const c=createCanvas(w*k,h*k);q=c.getContext('2d');q.scale(k,k);q.lineJoin=q.lineCap='round';f();return c
}
function fill(c){q.fillStyle=c;q.fill()}
function rect(c,x,y,w,h,r=0){q.beginPath();q.roundRect(x,y,w,h,r);fill(c)}
function dot(c,x,y,r,b=r){q.beginPath();q.ellipse(x,y,r,b,0,0,7);fill(c)}
function line(c,w,...pts){q.beginPath();for(const p of pts)q.lineTo(...p);q.lineWidth=w;q.strokeStyle=c;q.stroke()}
function text(t,x,y,s,c=white,align='center',weight='bold'){
 q.fillStyle=c;q.font=weight+' '+s+'px "Microsoft YaHei", Arial';q.textBaseline='middle';q.textAlign=align;q.fillText(t,x,y)
}
function at(x,y,s,f,angle=0){q.save();q.translate(x,y);q.rotate(angle);q.scale(s,s);f();q.restore()}
function grad(x,y,a,b,...colors){
 const g=q.createLinearGradient(x,y,a,b);colors.forEach((c,i)=>g.addColorStop(i/(colors.length-1),c));return g
}
function sparkle(x,y,r,c=yellow){
 q.beginPath()
 for(let i=0;i<8;i++){const a=i*Math.PI/4,m=i%2?r*.32:r;q.lineTo(x+m*Math.cos(a),y+m*Math.sin(a))}
 fill(c)
}
function pig(hat=false){
 for(let s of [-1,1])at(s*26,-24,1,()=>{rect(blush,-10,-15,20,28,8);rect(pink,-5,-11,10,18,5)},s*.46)
 rect(pink,-40,-32,80,64,30);rect('#fb6888',-16,-1,32,21,11)
 for(let s of [-1,1]){
  dot(dark,16*s,-8,3.2,5);dot(white,16*s-1,-10,1.2)
  dot(blush,26*s,3,5,2.5);dot(dark,6*s,9,2,4)
 }
 if(hat)at(-8,-27,1,()=>{
  q.beginPath();q.moveTo(-28,0);q.quadraticCurveTo(-23,-52,29,-29);q.lineTo(14,-29);q.lineTo(26,0);fill(red)
  dot(white,29,-29,9);rect(white,-30,-7,60,14,7)
 },-.21)
}
function ticket(x,y,s=1){at(x,y,s,()=>{
 rect(yellow,-16,-11,32,22,4);for(const i of [-1,1])dot(dark,i*16,0,2.5)
 sparkle(-4,0,7,dark);for(let i=-1;i<=1;i++)rect(dark,7,5*i-1.4,1.5,3)
},-.16)}
function gift(x,y,s=1,c=dark){at(x,y,s,()=>{
 for(let i of [-1,1]){q.beginPath();q.moveTo(0,-3);q.bezierCurveTo(9*i,-19,14*i,-3,0,-3);q.lineWidth=2;q.strokeStyle=c;q.stroke()}
 rect(c,-11,-3,22,5,1);rect(c,-9,3,18,9,1);rect(yellow,-1.5,-3,3,15)
})}
function frame(){
 rect(grad(0,0,600,395,'#906aba','#60478a','#352657'),0,0,600,396,32)
 rect(grad(0,0,490,390,'#392360','#251744','#19142e'),1.6,1.6,596.8,392.8,31)
}
const sprites=[]
function sprite(id,w,h,f){sprites.push({id,w,h,canvas:draw(w,h,f)})}
sprite('panel',600,396,()=>{
 frame();at(43,35,.46,pig);text('彩票商城',76,34,23,white,'left')
 text('已解锁',194,35,14,lav,'left')
 rect('#120e26',335,16,143,37,19);ticket(359,35,.82)
 rect('#171029',20,66,560,47,23)
 const g=q.createRadialGradient(151,209,0,151,209,136);g.addColorStop(0,'#8367ce');g.addColorStop(.7,'#563680');g.addColorStop(1,'#40295e')
 rect(g,20,126,262,251,22)
 for(let i=0;i<44;i++){let a=i*Math.PI/22;dot('#b592cd',151+Math.cos(a)*102,208+Math.sin(a)*71,i%4?.8:1.6)}
 for(const a of [[63,181,7],[210,153,5],[232,228,9],[79,253,4],[55,239,3],[252,171,3]])sparkle(...a)
 dot('#3a225f',151,262,69,11);dot('#d7bfff',151,258,67,9);dot('#aa84e7',151,257,63,7)
})
sprite('close',42,42,()=>{dot('#584373',21,21,20);line(white,2.8,[14,14],[28,28]);line(white,2.8,[14,28],[28,14])})
sprite('help',42,42,()=>{dot('#584373',21,21,20);text('?',21,21,25)})
sprite('focus',44,44,()=>{q.beginPath();q.arc(22,22,20,0,7);q.strokeStyle=mint;q.lineWidth=2.5;q.stroke()})
for(const on of [false,true])sprite(on?'shopFocus':'shop',197,46,()=>{
 rect(on?white:yellow,0,0,197,46,23)
 if(on)rect(mint,3,3,191,40,20)
 gift(38,22);text('彩票商城',106,22,19,dark);line(dark,2,[168,18],[173,23],[168,28])
})
sprite('helpFocus',42,42,()=>{dot(white,21,21,20);dot(mint,21,21,17);text('?',21,21,25,dark)})
for(const [i,t] of ['弹珠皮肤','机台皮肤','虚拟奖品'].entries()){
 for(const [s,c] of [['',lav],['on',dark],['over',white]])sprite('tab'+i+s,184,41,()=>{
  if(s)rect(s==='on'?mint:'#65528b',0,0,184,41,21)
  text(t,92,20,18,c)
 })
}
for(const [s,c] of [['','#382853'],['on','#8062a4'],['over','#665089']])sprite('row'+s,283,68,()=>{
 rect(s==='on'?mint:c,0,0,283,68,16)
 rect(s==='on'?'#3d3362':c,2,2,279,64,14)
 dot('#271c44',32,34,23)
})
const names=['','薄荷圣诞','极光海','日耀金','圣诞小镇','可可猪杯','彗星一号','棉花兔',
 '西瓜冰沙','蜂蜜糖','银河漫游','发条小铁','围巾企鹅','星环摆件','扭蛋机','糖果列车','金冠猪猪']
for(let i=1;i<names.length;i++)sprite('name'+i,110,30,()=>text(names[i],55,15,20))
const catalog=fs.readFileSync('Game/Assets/PachinkoVR/Scripts/Core/PrizeShop.cs','utf8')
const prices=[...new Set([...catalog.matchAll(/case Good\.\w+: return (\d+);/g)].map(m=>+m[1]))]
for(const i of prices){
 const price=i?i+' 张':'免费'
 sprite('price'+i,72,32,()=>{rect('#24193d',0,0,72,32,16);text(price,36,16,16,yellow)})
}
for(let [s,t] of Object.entries({owned:'已解锁',worn:'使用中',out:'已摆放'}))
 sprite(s,72,32,()=>{rect(s==='owned'?'#281b42':mint,0,0,72,32,16);text(t,36,16,15,s==='owned'?mint:dark)})
for(let i=0;i<10;i++)sprite('d'+i,14,28,()=>text(String(i),7,14,22,yellow))
const actions={free:'免费解锁',equip:'立即使用',reset:'恢复原款',take:'取出摆放',put:'放回口袋',poor:'彩票不足',success:'解锁成功',play:'开始体验',back:'返回商城'}
for(const i of prices)if(i)actions['buy'+i]='用 '+i+' 张彩票兑换'
sprite('slash',16,26,()=>text('/',8,13,18,lav))
for(let i of [0,1])for(let focus of [0,1])sprite('page'+i+focus,82,42,()=>{
 rect(focus?mint:'#513967',0,0,82,42,19)
 text(i?'下一页':'上一页',41,21,16,focus?dark:white)
})
for(const [s,t] of Object.entries(actions))sprite(s,238,50,()=>{
 const disabled=s==='poor',c=disabled?lav:dark
 rect(disabled?'#34244d':s==='success'?mint:grad(0,0,0,50,'#ffe987',yellow),0,0,238,50,24)
 text(t,119,24,20,c)
 if(s==='success'){sparkle(51,25,7,dark);sparkle(187,25,7,dark)}
})
function outline(x,y,w,h,r){q.beginPath();q.roundRect(x,y,w,h,r);q.lineWidth=3;q.strokeStyle=mint;q.stroke()}
sprite('actionOver',248,60,()=>outline(2,2,244,56,27))
for(let [i,t] of ['仅更换发射的大球','外观焕新，玩法不变','捏住移动，松手固定','每赢 30 颗弹珠可得 1 张票','兑换时会收取待领彩票'].entries())
 sprite('hint'+i,282,27,()=>text(t,141,13,16,i>2?yellow:lav))
sprite('xmas',280,128,()=>{
 for(let i=0;i<13;i++)sparkle(22+i*19,18+((i*31)%80),i%2?3:5,i%2?mint:yellow)
 at(135,81,1.03,()=>pig(true))
})
sprite('move',332,43,()=>{rect(dark,0,0,332,43,22);text('捏住移动  ·  松手固定  ·  商城放回',166,21,17,mint)})
sprite('star',32,32,()=>sparkle(16,16,16,white))
sprite('guide',600,396,()=>{
 frame();at(45,37,.5,pig);text('弹猪猪怎么玩',78,36,23,white,'left')
 const steps=[
 ['投珠开局','看向投珠口，捏住连续投珠。投入 5 颗后点开始。'],
 ['拉杆发射','看向右下把手，捏住往回拉，松手发射。瞄准红灯！'],
 ['领取奖励','等大球回来后，分别看向出珠盘和彩票，捏合领取。'],
 ['逛逛商城','左手掌心朝上，看向手心。点商城换装或取出奖品。']
 ]
 for(let [i,[title,desc]] of steps.entries()){
  let y=92+i*55
  dot(i===3?yellow:mint,44,y,16);text(String(i+1),44,y,17,dark)
  text(title,72,y,17,white,'left')
  text(desc,157,y,15.5,white,'left','normal')
  if(i<3)line('#4d3869',1,[72,y+27],[568,y+27])
 }
 rect('#19122d',22,285,556,34,16);text('看向目标捏合即可操作。双手握住机台两侧可移动、转向和升降。',300,302,14.5,lav)
})
for(let i=0;i<2;i++)sprite('check'+i,172,46,()=>{
 rect(i?mint:lav,12,10,26,26,7)
 if(!i)rect('#261742',14,12,22,22,5)
 else line(dark,3,[18,23],[23,28],[32,18])
 text('不再提示',93,22,18,white)
})
sprite('hoverCheck',172,46,()=>outline(2,2,151,42,19))
// Skyline packing in a 2048px atlas, with a gutter on all sides.
const atlas=createCanvas(2048,2048),ctx=atlas.getContext('2d'),items=[]
const extent=1232,scale=2048/extent
const heights=new Array(extent).fill(1)
ctx.scale(scale,scale)
for(const {id,w,h,canvas} of sprites.sort((a,b)=>b.h-a.h||b.w-a.w)){
 let x=0,y=Infinity
 for(let j=1;j+w+1<=extent;j++){
  let z=Math.max(...heights.slice(j,j+w+2))
  if(z<y){x=j;y=z}
 }
 if(y+h>=extent)throw Error('atlas overflow '+id+' at '+y)
 heights.fill(y+h+2,x,x+w+2)
 items.push({id,x,y,w,h});ctx.drawImage(canvas,x,y,w,h)
}
fs.writeFileSync(path+'Shop.png',atlas.toBuffer('image/png'))
fs.writeFileSync(path+'Layout.json',JSON.stringify({extent,items},null,1))
console.log('Sprites',items.length,Math.max(...heights))

// Replacement prints use the dimensions and anchors of the machine exported by pig.mjs.
function print(name,w,h,paint){
 const canvas=draw(w,h,()=>{q.translate(w/2,h/2);paint()})
 fs.writeFileSync(path+name+'.png',canvas.toBuffer('image/png'))
}
function snow(x,y,s){
 at(x,y,s,()=>{
 for(let i=0;i<6;i++){
  q.rotate(Math.PI/3);line(ivory,2,[0,0],[0,-15]);line(ivory,2,[-4,-11],[0,-7],[4,-11])
 }
 })
}
function forest(x,y,s){
 at(x,y,s,()=>{
 for(let j=0;j<3;j++){
  const w=42-j*6,b=-24*j
  q.beginPath();q.moveTo(-w,b);q.lineTo(w,b);q.lineTo(0,b-50);fill(j%2?'#1eb88e':'#14866d')
  line(ivory,5,[-w,b],[0,b+4],[w,b])
 }
 sparkle(0,-101,10)
 })
}
print('Current',546,608,()=>{
 rect(grad(0,-304,0,304,'#062c40','#0b6257','#041f35'),-273,-304,546,608)
 for(let i=0;i<76;i++){
  let x=(i*163%540)-270,y=(i*311%488)-270
  if(i%6===0)snow(x,y,.6);else dot('#b3ffe6',x,y,2+i%2)
 }
 for(const i of [-1,1])for(let j=0;j<3;j++)forest((141+48*j)*i,115-j*28,1.4-j*.16)
 dot('#0b372e',0,-26,157)
 for(let i=0;i<56;i++){
  let a=i*Math.PI/28
  at(145*Math.cos(a),-26+145*Math.sin(a),1,()=>{
   dot(i%2?'#0b9166':'#1fb486',0,0,25,12)
   if(i%3===0)dot(i%2?red:yellow,0,0,8)
  },a+1.1)
 }
 at(0,-49,2.1,()=>pig(true))
 rect(red,-118,39,236,52,22);text('圣 诞 快 乐',0,63,32,ivory)
 text('P I G   P O P    /    N O Ë L',0,-241,20,yellow)
 for(let i=0;i<12;i++)text(String(i+1),-234+42*i,217,11)
})
print('Dashboard',562,324,()=>{
 rect('#042f30',-281,-162,562,324)
 for(let j=-1;j<=1;j++){
  rect('#922844',j*182-86,-102,172,104,12)
  text(['本局投珠','可得弹珠','可得彩票'][j+1],j*182,-81,17,ivory)
  rect('#106051',j*182-86,12,172,100,12)
  text(['上局投珠','上局获珠','上局彩票'][j+1],j*182,32,16,yellow)
  text(['持有','待领取','已收彩票'][j+1],j*182-48,136,14,ivory)
 }
 at(-236,-127,.52,()=>pig(true));text('弹猪猪  ·  圣诞小镇',-95,-132,22,yellow)
 snow(38,-132,.78);text('倍率',125,-132,16,mint)
})
print('Hull',436,148,()=>{
 rect(green,-218,-74,436,148,16)
 for(const s of [-1,1]){forest(s*163,55,1);snow(s*113,-43,.7)}
 text('P I G   P O P',0,-20,29,ivory);text('圣 诞 小 镇',0,24,23,yellow)
})
print('SidePrint',640,320,()=>{
 rect(green,-320,-160,640,320,60)
 at(-157,26,3.1,()=>pig(true))
 text('弹猪猪',100,-24,79,yellow);text('圣 诞 小 镇',100,54,36,ivory)
 for(let x=0;x<=4;x++)snow(-30+x*70,-111,.8)
})
print('GrabHint',300,71,()=>{
 rect(green,-150,-36,300,72,15);at(-116,4,.59,()=>pig(true))
 text('双手握住两侧  ·  移动机台',29,-11,17,ivory)
 text('前后转向  /  上下升降  /  松手固定',29,14,11,yellow)
})
