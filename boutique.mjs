// Artwork for the world-space shop. Text is baked to keep Chinese glyphs identical on every headset.
import {createCanvas} from '@napi-rs/canvas'
import fs from 'node:fs'
import {lang,folder,ink} from './SteamVR/i18n.mjs'
const path=folder||'Game/Assets/Resources/Gifts/'
fs.mkdirSync(path,{recursive:true})
const yellow='#ffdc64',white='#fff9ee',blush='#ff6993',pink='#ffbdb7',dark='#201338',mint='#75f3d2',lav='#ccbee4',red='#e33149',green='#06443f',ivory='#fff2d9'
let q,area,part
function draw(w,h,f,k=2){
 const c=createCanvas(w*k,h*k);area=w;q=c.getContext('2d');q.scale(k,k);q.lineJoin=q.lineCap='round';f();return c
}
function fill(c){q.fillStyle=c;q.fill()}
function rect(c,x,y,w,h,r=0){q.beginPath();q.roundRect(x,y,w,h,r);fill(c)}
function dot(c,x,y,r,b=r){q.beginPath();q.ellipse(x,y,r,b,0,0,7);fill(c)}
function line(c,w,...pts){q.beginPath();for(const p of pts)q.lineTo(...p);q.lineWidth=w;q.strokeStyle=c;q.stroke()}
function text(t,x,y,s,c=white,align='center',weight='bold'){
 q.fillStyle=c;q.textBaseline='middle';q.textAlign=align
 let cap=area<24?area-1:area-7
 if(align==='left')cap=x===157?418:x===72?78:x===76?90:x===77?145:155
 else if(part==='guide')cap=537
 else if(part==='homePanel')cap=x===102?144:86
 else if(part==='codePanel')cap=112
 else if(part==='raceBoard'||part==='raceDone')cap=y>290||x===281?530:153
 else if(/Dashboard/.test(part))cap=y===-132?(x>0?62:210):y===136?64:156
 else if(/GrabHint/.test(part))cap=225
 else if(/SidePrint/.test(part))cap=323
 else if(/Current/.test(part))cap=201
 else if(/Tip$|pirateNote/.test(part))cap=y===31?157:area-15
 else if(/^(shot|readyShot|check|success)/.test(part))cap=94
 else if(/^(sfx|bgm|voucher)/.test(part))cap=49
 else if(part==='unwrap')cap=146
 else if(part==='shop'||part==='shopFocus')cap=110
 else if(part==='freeBanner')cap=124
 else if(part==='reefTip'||part==='skipper'||part==='lootHole')cap=24
 ink(q,t,x,y,s,weight,cap)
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
const navyBlue='#102444',coin='#ffc654',shell='#fff4d5'
function privateer(){
 pig()
 rect('#cf2940',-37,-27,74,11,4)
 line(dark,4,[4,-25],[30,1]);dot('#1a132c',16,-9,10)
 q.beginPath()
 for(let p of [[-57,-41],[-32,-39],[-16,-57],[0,-63],[16,-57],[32,-39],[58,-41],[39,-22],[-39,-22]])q.lineTo(...p)
 q.closePath();fill(navyBlue);q.lineWidth=3;q.strokeStyle=coin;q.stroke()
 dot(shell,0,-41,9);rect(shell,-5,-39,10,9,2)
 for(let i of [-1,1])dot(navyBlue,3.5*i,-41,2.6)
}
const sprites=[]
function sprite(id,w,h,f){part=id;sprites.push({id,w,h,canvas:draw(w,h,f)})}
// Card rows are rendered from the same tier table used for debits and save restoration.
const loc=(zh,en,ja)=>lang==='en'?en:lang==='ja'?ja:zh
const economy=fs.readFileSync('Game/Assets/PachinkoVR/Scripts/Core/PachinkoSession.cs','utf8')
function values(id){return economy.split('int[] '+id+'={')[1].split('}')[0].split(',').map(Number)}
const costs=values('prices'),limits=values('caps'),refills=values('refills'),rates=values('exchangeRates'),batches=values('batches')
function caption(label,x,y,s,c,w){
 q.save();q.textBaseline='middle';q.textAlign='center';q.fillStyle=c
 q.font='bold '+s+'px '+(lang==='ja'?'"Yu Gothic"':lang==='en'?'Arial':'"Microsoft YaHei"')
 q.fillText(label,x,y,w);q.restore()
}
const ranks=[
 loc('黄金','Gold','ゴールド'),loc('白金','Platinum','プラチナ'),loc('钻石','Diamond','ダイヤ'),
 loc('黑钻','Black Diamond','ブラックダイヤ'),loc('皇冠','Crown','クラウン')]
const metals=[['#fff4a4','#ffaf36'],['#f4fbff','#9db7e9'],['#a2fff8','#52bdeb'],['#5f538b','#221732'],['#ff97ce','#cc3d82']]
function crest(x,y,c){
 line(c,2,[x-9,y+6],[x+9,y+6])
 q.beginPath();for(const [a,b] of [[-9,3],[-12,-6],[-5,-2],[0,-10],[5,-2],[12,-6],[9,3]])q.lineTo(x+a,y+b);q.closePath();fill(c)
}
sprite('vipPanel',600,396,()=>{
 frame();crest(42,35,yellow)
 caption(loc('VIP 会员卡','VIP Cards','VIP カード'),131,34,24,white,140)
 rect('#16102d',264,17,142,37,18);ticket(283,35,.72)
 for(const [title,x,w] of [[loc('永久等级','Permanent','永続ランク'),89,124],[loc('票价','Cost','価格'),191,59],[loc('出票上限','Ticket cap','上限枚数'),262,78],[loc('免费补至','Refill to','無料補充'),345,78],[loc('每票换珠','Balls/ticket','玉／枚'),432,81],[loc('进度','Status','状態'),528,82]])caption(title,x,70,15,lav,w)
 for(let i=0;i<5;i++){
  const y=108+i*43,shade=metals[i]
  rect('#1a122e',20,y-20,560,40,12)
  rect(grad(30,y-15,165,y+15,...shade),24,y-17,131,34,10)
  const fg=i>2?white:dark
  crest(41,y,fg);caption(ranks[i],101,y,17,fg,96)
  for(const [value,x,c] of [[costs[i+1],191,yellow],[limits[i+1],262,mint],[refills[i+1],345,white],[rates[i+1],432,yellow]])caption(value,x,y,20,c,76)
 }
 caption(loc('每赢 30 珠出 1 张 · 金卡 5% 值 10 票 · 铂金 1% 值 20 票','30 won per draw · Gold 5% = 10 · Platinum 1% = 20','30玉で1枚 · 金 5%＝10枚 · プラチナ 1%＝20枚'),300,313,14,lav,550)
})
for(const [id,name,fg] of [['bought',loc('已解锁','Owned','取得済'),lav],['active',loc('当前','Active','使用中'),mint],['next',loc('下一档','Next','次の段階'),yellow],['later',loc('未解锁','Locked','未取得'),'#968bb0']])
 sprite('vip'+id,92,32,()=>{rect('#372750',0,0,92,32,16);caption(name,46,16,15,fg,85)})
for(let i=0;i<6;i++)sprite('benefit'+i,286,49,()=>{
 caption(loc('上限 '+limits[i]+' 票 · 补至 '+refills[i]+' 珠 · 1 票换 '+rates[i]+' 珠','Cap '+limits[i]+' · Refill '+refills[i]+' · '+rates[i]+' balls/ticket','上限 '+limits[i]+' 枚 · 補充 '+refills[i]+' 玉 · 1枚で '+rates[i]+' 玉'),143,12,15,white,277)
 caption(loc('传送门  50 珠 10% → 1000 珠 80%','Portal: 50 → 10%  /  1,000 → 80%','ゲート  50玉 10% → 1000玉 80%'),143,36,14,mint,282)
})
for(const hot of [false,true]){
 const tail=hot?'Hot':''
 sprite('vipLink'+tail,80,41,()=>{rect(hot?mint:yellow,0,0,80,41,19);crest(19,21,dark);caption('VIP',53,20,19,dark,41)})
 sprite('vipBack'+tail,108,43,()=>{rect(hot?mint:lav,0,0,108,43,20);caption(loc('返回商城','Shop','ショップ'),54,21,17,dark,98)})
 for(const [id,title] of [['upgrade',loc('升级下一档','Upgrade next tier','次のランクへ')],['confirm',loc('确认用票升级','Confirm purchase','チケットで購入')],['poor',loc('彩票不足','Need more tickets','チケット不足')],['max',loc('已达皇冠','Crown reached','最高ランク')]]){
  if(hot&&(id==='poor'||id==='max'))continue
  sprite('vip'+id+tail,245,53,()=>{rect(hot?white:id==='confirm'?mint:id==='poor'?lav:yellow,0,0,245,53,25);caption(title,122,26,20,dark,224)})
 }
 batches.forEach((n,i)=>sprite('feed'+i+tail,162,80,()=>{
  rect(hot?mint:'#68508a',0,0,162,80,19);rect('#241639',3,3,156,74,16)
  caption(loc('投珠速度','Feed speed','投入速度'),81,21,16,white,142)
  caption(loc(n+' 颗 / 次',n+' per drop',n+' 玉 / 回'),73,53,19,yellow,110)
  line(mint,3,[135,46],[142,53],[135,60])
 }))
}
sprite('panel',600,396,()=>{
 frame();at(43,35,.46,pig);text('彩票商城',76,34,23,white,'left')
 rect('#25173d',175,18,76,34,17)
 rect('#120e26',354,16,124,37,19);ticket(370,35,.73)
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
 for(let y of [16,23,30])line(dark,2.5,[31,y],[46,y]);text('游戏菜单',106,22,19,dark);line(dark,2,[168,18],[173,23],[168,28])
})
sprite('helpFocus',42,42,()=>{dot(white,21,21,20);dot(mint,21,21,17);text('?',21,21,25,dark)})
for(const [i,t] of ['弹珠皮肤','机台皮肤','虚拟奖品','手部皮肤'].entries()){
 for(const [s,c] of [['',lav],['on',dark],['over',white]])sprite('tab'+i+s,138,41,()=>{
  if(s)rect(s==='on'?mint:'#65528b',0,0,138,41,21)
  text(t,69,20,18,c)
 })
}
for(const [s,c] of [['','#382853'],['on','#8062a4'],['over','#665089']])sprite('row'+s,283,68,()=>{
 rect(s==='on'?mint:c,0,0,283,68,16)
 rect(s==='on'?'#3d3362':c,2,2,279,64,14)
 dot('#271c44',32,34,23)
})
const names=['','薄荷圣诞','极光海','日耀金','圣诞小镇','可可猪杯','彗星一号','棉花兔',
 '西瓜冰沙','蜂蜜糖','银河漫游','发条小铁','围巾企鹅','星环摆件','扭蛋机','糖果列车','金冠猪猪','雪球','海盗宝湾','猪蹄','圣诞红手套','骷髅手','骷髅球','深海水族箱']
for(let i=1;i<names.length;i++)sprite('name'+i,110,30,()=>text(names[i],55,15,20))
const catalog=fs.readFileSync('Game/Assets/PachinkoVR/Scripts/Core/PrizeShop.cs','utf8')
const prices=[...new Set([...catalog.matchAll(/case Good\.\w+: return (\d+);/g)].map(m=>+m[1]))]
for(const i of prices){
 const price=i+' 张'
 sprite('price'+i,72,32,()=>{rect('#24193d',0,0,72,32,16);text(price,36,16,i>999?14:16,yellow)})
}
for(let [s,t] of Object.entries({owned:'已解锁',worn:'使用中',out:'已摆放'}))
 sprite(s,72,32,()=>{rect(s==='owned'?'#281b42':mint,0,0,72,32,16);text(t,36,16,15,s==='owned'?mint:dark)})
for(let i=0;i<10;i++)sprite('d'+i,14,28,()=>text(String(i),7,14,22,yellow))
const actions={equip:'立即使用',reset:'恢复原款',take:'取出摆放',put:'放回口袋',poor:'彩票不足',success:'解锁成功',play:'开始体验',back:'返回商城',homeBack:'返回菜单'}
for(const i of prices)actions['buy'+i]='用 '+i+' 张彩票兑换'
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
for(let [i,t] of ['仅更换发射的大球','击散雪人，每个掉 1 张彩票','捏住移动，松手固定','每赢 30 颗弹珠可得 1 张票','兑换时会收取待领彩票'].entries())
 sprite('hint'+i,282,27,()=>text(t,141,13,16,i>2?yellow:lav))
sprite('xmas',280,78,()=>{
 for(let i=0;i<13;i++)sparkle(22+i*19,12+((i*31)%51),i%2?3:5,i%2?mint:yellow)
 at(135,48,.72,()=>pig(true))
})
sprite('move',332,43,()=>{rect(dark,0,0,332,43,22);text('捏住移动  ·  松手固定  ·  轻点互动',166,21,17,mint)})
sprite('star',32,32,()=>sparkle(16,16,16,white))
// The same glazed snout appears on the reading pointer and the action medallion.
function snout(x,y,s){
 at(x,y,s,()=>{
  dot('#411d44',0,1.6,16,12)
  dot('#fff0d7',0,-.5,15.2,11.6)
  dot(grad(0,-10,0,11,'#ffc3c8','#ff86a1','#ed4574'),0,0,13.9,10.1)
  for(const d of [-1,1]){
   dot('#ffb6be',d*5.2,1.7,2.95,5.1)
   dot('#64183d',d*5.2,.5,2.85,4.4)
  }
  line('#fff3e6',1.8,[-8,-6.2],[-5.6,-7.2],[-.6,-7.8])
 },-.1)
}
sprite('guideCursor',56,44,()=>{snout(27,23,1.45);sparkle(47,8,5,ivory)})
sprite('guideBadge',46,46,()=>{
 dot('#af562b',23,23.6,21.2);dot('#fffae3',23,22.6,20.8)
 dot(grad(0,3,0,41,'#5b376f','#231434'),23,23,19.4)
 dot('#96668d',23,23,17.9);dot('#452359',23,23,15)
 snout(23,23,.8)
})
sprite('guideFoil',96,96,()=>{
 const rim=(r,w,c)=>{q.beginPath();q.arc(48,48,r,0,Math.PI*2);q.strokeStyle=c;q.lineWidth=w;q.stroke()}
 rim(40,9,'#a65327')
 rim(40,7.7,grad(5,5,87,90,'#fffccc','#ffcf38','#ffb721','#fff9ad'))
 rim(41,2.5,'#fff6c6')
})
sprite('guideGlint',26,26,()=>{
 dot('#7f3929',13,13,7.1);dot('#ffb632',13,13,6)
 sparkle(13,13,12,'#ffdf66');sparkle(13,13,8,white)
})
sprite('guideStars',52,42,()=>{
 sparkle(14,23,9,'#e28b2a');sparkle(14,22,7,white)
 sparkle(29,12,5.5,'#fff9de');dot('#e69b31',28,29,2)
})
sprite('guideOver',248,60,()=>{
 q.beginPath();q.roundRect(2,2,244,56,27);q.lineWidth=2.6;q.strokeStyle='#fff5cb';q.stroke()
})
sprite('guide',600,396,()=>{
 frame();at(45,37,.5,pig);text('弹猪猪怎么玩',78,36,23,white,'left')
 if(!lang){
  rect('#281841',270,17,259,39,20)
  snout(293,37,.78);text('指向扣扳机 · 看向捏合',407,36,16,ivory)
 }
 const steps=!lang?[
 ['投珠开局','对准投珠口，按住扳机或持续捏合，投满 5 颗后点开始。'],
 ['拉杆发射','对准右下拉杆，按住扳机或捏住，往回拉，松开发射。'],
 ['领取奖励','大球回来后，分别点出珠盘和彩票，领取奖励。'],
 ['彩票商城','点机台上方的彩票商城，或按手柄 B / Y 直接进入。']
 ]:[
 ['投珠开局','看向投珠口，捏住连续投珠。投入 5 颗后点开始。'],
 ['拉杆发射','看向右下把手，捏住往回拉，松手发射。瞄准红灯！'],
 ['领取奖励','等大球回来后，分别看向出珠盘和彩票，捏合领取。'],
 ['游戏菜单','翻开左手点「游戏菜单」，关掉 MR 进入机台主题空间。']
 ]
 for(let [i,[title,desc]] of steps.entries()){
  let y=92+i*55
  dot(i===3?yellow:mint,44,y,16);text(String(i+1),44,y,17,dark)
  text(title,72,y,17,white,'left')
  text(desc,157,y,15.5,white,'left','normal')
  if(i<3)line('#4d3869',1,[72,y+27],[568,y+27])
 }
 rect('#19122d',22,285,556,34,16);text(lang?'击中传送门可免费连射，奖励为底注 × 倍率 × 进球数。':'按 A / X 或翻开左手打开菜单 · 握住两侧把手可移动机台',300,302,14.5,lav)
})
for(let i=0;i<2;i++)sprite('check'+i,172,46,()=>{
 rect(i?mint:lav,12,10,26,26,7)
 if(!i)rect('#261742',14,12,22,22,5)
 else line(dark,3,[18,23],[23,28],[32,18])
 text('不再提示',93,22,18,white)
})
sprite('hoverCheck',172,46,()=>outline(2,2,151,42,19))
sprite('homeLink',42,42,()=>{
 dot('#584373',21,21,20)
 for(let y of [14,21,28])line(white,2.6,[12,y],[30,y])
})
sprite('homePanel',600,396,()=>{
 frame();at(45,36,.46,pig);text('游戏菜单',78,35,24,white,'left')
 rect(grad(0,70,560,210,'#19394c','#553262','#49233c'),24,73,552,151,21)
 for(const x of [138,462]){
  rect('#211938',x-65,117,130,36,18)
  text(x===138?'我的弹珠':'我的彩票',x+10,96,17,ivory)
 }
 dot(grad(85,88,102,106,white,mint,'#277690'),92,95,9);dot(white,89,92,2)
 ticket(415,96,.78)
 // The feed selector occupies the middle of the wallet.
 for(const [x,y,r] of [[226,113,9],[368,143,11],[356,89,6],[246,152,5]])sparkle(x,y,r)
 rect(grad(0,251,0,371,ivory,yellow),24,251,156,120,20)
 gift(102,288,1.68);text('彩票商城',102,335,22,dark)
 for(const y of [277,345])rect('#171128',195,y-30,384,60,20)
})
for(const hot of [false,true])sprite(hot?'directShopHot':'directShop',292,86,()=>{
 rect('#261538',0,0,292,86,32)
 rect(hot?white:'#f89248',3,3,286,78,30)
 rect(hot?mint:yellow,6,6,280,69,27)
 dot(dark,44,40,27);ticket(44,40,1.04)
 text('彩票商城',158,lang?39:28,lang?32:26,dark)
 if(!lang)text('B / Y  直达    ·    A / X  菜单',158,56,13,dark)
 line(dark,4,[252,31],[261,40],[252,49])
})
if(lang){
 for(const [i,title] of ['中文','日本語','EN'].entries()){
  for(const [state,bg,fg] of [['','#513967',white],['On',mint,dark],['Hot',yellow,dark]])
   sprite('language'+i+state,72,40,()=>{
    rect(bg,0,0,72,40,20);q.fillStyle=fg;q.textAlign='center';q.textBaseline='middle'
    q.font='bold 18px "'+['Microsoft YaHei','Yu Gothic','Arial'][i]+'"';q.fillText(title,36,20)
   })
 }
 sprite('miss',99,39,()=>text('未命中',49,19,26,yellow))
}
 for(const [id,label] of [['free','免费补珠'],['empty','补珠需彩票'],['center','机台归位']])
  for(const hot of [false,true])sprite(id+(hot?'Hot':''),140,48,()=>{
   rect(hot?mint:'#49366e',0,0,140,48,23);text(label,70,24,17,hot?dark:id==='empty'?lav:ivory)
  })
rates.forEach((n,i)=>{
 const trade=loc('1 票换 '+n+' 珠','1 tkt → '+n+' balls','１枚 → '+n+'玉')
 for(const hot of [false,true])sprite('trade'+i+(hot?'Hot':''),140,48,()=>{
  rect(hot?mint:'#49366e',0,0,140,48,23);caption(trade,70,24,17,hot?dark:ivory,128)
 })
 for(const collect of [false,true])sprite((collect?'palmCollect':'palmTrade')+i,222,42,()=>{
  rect(yellow,0,0,222,42,21)
  const msg=collect?loc('收票并兑换 1 张  +'+n+' 颗','Collect and trade 1 for '+n,'回収して１枚を'+n+'玉に交換'):
   loc('1 张彩票  换  '+n+' 颗弹珠','1 ticket for '+n+' balls','１枚で'+n+'玉と交換')
  caption(msg,111,21,16,dark,202)
 })
})
if(!lang)for(const on of [false,true])sprite(on?'mrOn':'mrOff',244,50,()=>{
 rect('#171128',0,0,244,50,24)
 const accent=on?mint:yellow
 text('MR',32,25,19,accent)
 line('#584373',1.5,[58,13],[58,37])
 text(on?'现实房间':'沉浸空间',110,25,18)
 rect(on?mint:'#584373',161,8,74,34,17)
 dot(on?dark:ivory,on?217:179,25,12.5)
 text(on?'开':'关',on?184:212,25,17,on?dark:ivory)
})
sprite('mrFocus',248,54,()=>outline(2,2,244,50,24))
for(let [id,msg] of [['resume','继续游戏'],['rushResume','继续免费连射']])sprite(id,238,50,()=>{
 rect(mint,0,0,238,50,25);text(msg,119,24,21,dark)
})
for(const on of [false,true]){
 for(const [id,label] of [['bgm','音乐'],['sfx','音效']])sprite(id+(on?'On':'Off'),88,52,()=>{
  rect(on?'#44315e':'#5c2947',0,0,88,52,16)
  const c=on?mint:pink
  q.beginPath();for(const [x,y] of [[9,22],[14,22],[21,16],[21,36],[14,30],[9,30]])q.lineTo(x,y);fill(c)
  if(on){q.beginPath();q.arc(20,26,10,-.93,.93);q.strokeStyle=c;q.lineWidth=2.4;q.stroke()}
  else{line(c,2,[25,22],[32,30]);line(c,2,[25,30],[32,22])}
  text(label,59,25,18,white)
 })
 for(const id of ['minus','plus'])sprite(id+(on?'Focus':''),52,52,()=>{
  const c=on?dark:ivory
  dot(on?mint:'#513967',26,26,25);line(c,3.5,[16,26],[36,26])
  if(id==='plus')line(c,3.5,[26,16],[26,36])
 })
}
for(let level=0;level<=10;level++)sprite('volume'+level,150,50,()=>{
 text(level*10+'%',75,12,18,level?white:pink)
 for(let i=0;i<10;i++)rect(i<level?mint:'#513c6e',2+14.7*i,30,11.5,10,4)
})
for(const [id,w,h] of [['storeGlow',160,124],['muteGlow',92,56]])
 sprite(id,w,h,()=>outline(2,2,w-4,h-4,18))
for(const [id,title,sub] of [
 ['classicTip','弹猪猪','投满 5 颗，按开始后拉杆'],
 ['guideTip','新手传送门','拉到约 75% 撞进光环'],
 ['aimTip','免费连射','对准双灯，听音松手'],
 ['retryTip','奖励结算','按开始键返回经典局']
])sprite(id,242,122,()=>{
 rect(dark,0,0,242,122,13)
 at(37,33,.47,pig);text(title,136,31,21,yellow)
 text(sub,121,68,16,white);text(id==='guideTip'?'免费连射 30 秒':id==='aimTip'?'松手锁靶  ·  无需投珠':id==='retryTip'?'稍后自动返回':'击中光环开启免费连射',121,99,15,mint)
})
sprite('raceBoard',562,324,()=>{
 rect(grad(0,0,540,315,'#151535','#342255','#12334a'),0,0,562,324,12)
 at(40,32,.54,()=>pig(true));text('∞  无限发射',77,31,25,yellow,'left')
 text('无需投珠',275,32,18,mint)
 for(let i=0;i<6;i++){
  const x=13+i%3*182,y=60+Math.floor(i/3)*111
  rect(i===1?'#873657':'#514572',x,y,172,102,13)
  rect(i===1?'#612442':'#211b40',x+2,y+2,168,98,11)
  text(['倒计时','进球数','倍率','本轮底注','可得弹珠','奖励时长'][i],x+86,y+21,17,i===1?yellow:lav)
 }
 text('对准双灯松手锁靶    ·    每进一球赢得 底注 × 倍率 颗弹珠',281,299,15,ivory)
})
sprite('raceDone',562,324,()=>{
 rect(grad(0,0,540,315,'#211536','#512748','#182747'),0,0,562,324,12)
 text('传送门  ·  奖励结算',281,35,26,yellow);at(281,121,1.02,()=>pig(true));sparkle(194,110,13);sparkle(368,98,17)
 for(let x of [110,452])sparkle(x,35,12)
 for(let i=0;i<3;i++){
  const x=13+i*182
  rect('#221b3b',x,171,172,105,15)
  text(['进球数','底注 × 倍率','奖励弹珠'][i],x+86,194,17,mint)
 }
 text('自动返回经典局   ·   从出珠盘领取奖励',281,300,16,ivory)
})
for(let [i,msg] of ['固定靶','移动靶','极速靶'].entries())sprite('rush'+i,152,38,()=>{
 rect([mint,yellow,pink,white][i],0,0,152,38,19);text(msg,76,18,20,dark)
})
sprite('freeBanner',208,85,()=>{
 rect(dark,0,0,208,85,19);rect(yellow,2,2,204,81,17)
 rect(grad(0,0,210,82,green,'#145858'),5,5,198,75,15)
 text('∞ 无限发射',139,29,20,yellow);text('无需投珠  直接拉杆',139,57,13,white);rect(dark,9,11,65,63,17)
})
sprite('snowPrint',64,64,()=>{
 const patch=q.createRadialGradient(32,32,4,32,32,30)
 patch.addColorStop(0,'#062b46aa');patch.addColorStop(.7,'#1e60866b');patch.addColorStop(1,'#9ef5ff00')
 dot(patch,32,32,30)
 for(let i=0;i<14;i++){
  let a=i*Math.PI/7
  dot('#beefffcc',32+27*Math.cos(a),32+27*Math.sin(a),1.15)
 }
 for(let s of [-1,1])sparkle(32+26*s,32,4,'#f1ffff')
})
sprite('portalAura',98,98,()=>{
 const g=q.createRadialGradient(49,49,12,49,49,49)
 g.addColorStop(0,'#ffd85700');g.addColorStop(.38,'#fff6a2e6')
 g.addColorStop(.66,'#ffb93088');g.addColorStop(1,'#ff991900')
 dot(g,49,49,49)
})
sprite('doorPointer',48,34,()=>{
 for(const [shift,c] of [[1,dark],[-2,yellow]]){
  q.beginPath();q.moveTo(3,4+shift);q.lineTo(24,10+shift);q.lineTo(45,4+shift);q.lineTo(24,32+shift)
  fill(c)
 }
 line(white,2,[12,7],[24,11],[36,7])
})
sprite('portalRing',114,114,()=>{
 dot(dark,57,57,53);dot(grad(5,6,108,111,ivory,yellow,'#b95f19'),57,57,51)
 dot('#4a2467',57,57,48);dot(grad(28,7,70,88,'#19b9bf','#4d37ad','#150e2d'),57,57,40)
 for(let i=0;i<16;i++){
  let a=i*Math.PI/8;dot(i%2?yellow:ivory,57+44*Math.cos(a),57+44*Math.sin(a),2.6)
  if(i%4===0)sparkle(57+34*Math.cos(a),57+34*Math.sin(a),6,white)
 }
 for(let i=0;i<3;i++)at(57,57,1,()=>{
  q.beginPath();q.arc(0,0,29,.2,1.75);q.lineWidth=2.5;q.strokeStyle=mint;q.stroke()
 },i*2.094)
})
for(let i=0;i<3;i++)sprite('door'+i,64,48,()=>{
 text((i+1)*10+'s',32,16,21,white);text('免费',32,35,12,yellow)
})
sprite('catcher',88,51,()=>{
 rect('#321631',0,0,88,51,22);rect(yellow,2,2,84,47,20)
 rect(green,5,5,78,41,18);rect('#137a6a',9,9,70,33,16)
 sparkle(16,26,5);sparkle(72,26,5);at(44,26,.44,pig)
})
sprite('unwrap',195,38,()=>{rect(dark,0,0,195,38,17);gift(22,19);text('捏开礼盒  +1 票',112,19,17,yellow)})
sprite('unwrapped',166,38,()=>{rect(mint,0,0,166,38,19);text('彩票 +1  已入袋',83,19,16,dark)})
for(const [id,msg,base,ink] of [
 ['readyShot','松手发射',mint,green],['shotShort','再拉一点','#46244a',ivory],
 ['shotLong','回收一点','#46244a',ivory]
])sprite(id,148,40,()=>{
 rect('#190e26',0,0,148,40,20)
 rect(grad(0,1,0,39,ivory,yellow,'#af6028'),1.5,1.5,145,37,18)
 rect(dark,3.5,3.5,141,33,16.5)
 rect(base,5,5,138,30,15)
 sparkle(20,20,6,ink);sparkle(128,20,6,ink)
 text(msg,74,19,18,ink)
})

sprite('reefTip',278,28,()=>text('撞鱼加珠，撞龟反弹，落洞后开箱',139,14,15,yellow))
sprite('skipper',274,78,()=>{
 for(let i=0;i<9;i++)sparkle(24+i*28,14+(i*31)%46,i%2?3:5)
 at(139,48,.78,privateer)
})
sprite('lootTip',278,28,()=>text('炮弹炸开金洞，进球即中奖',139,14,16,yellow))
sprite('lootHole',64,64,()=>{
 at(32,32,1,()=>{
  for(let i=0;i<12;i++)at(0,0,1,()=>{line('#291429',2.7,[0,-19],[1,-24],[-1,-28],[0,-31]);dot('#ffc42a',1,-25,1.3)},i*Math.PI/6)
  dot('#58212b',0,0,24);dot('#ffc531',0,0,22);dot('#fff596',0,0,19)
  dot('#932725',0,0,17);dot('#271026',0,1,16);dot('#090619',0,3,14)
  for(let i=0;i<8;i++)dot(i%2?'#e65819':white,20*Math.cos(i*Math.PI/4),20*Math.sin(i*Math.PI/4),1.6)
  text('奖',0,1,17,yellow)
 })
})
sprite('pirateNote',242,122,()=>{
 rect('#102444',0,0,242,122,13);at(39,37,.48,privateer)
 text('海盗宝湾',138,31,21,yellow)
 text('投满 5 颗，按开始后拉杆',121,68,16,white)
 text('击中金洞与亮灯通道同奖',121,99,15,mint)
})
sprite('handTip',282,28,()=>text('双手一起换装，可随时恢复',141,14,16,lav))

// A single large keypad for touch and gaze. The 16 slots never log or echo through TextMesh.
for(const hot of [false,true]){
 const h=hot?'Hot':''
 sprite('voucher'+h,92,40,()=>{
  rect(hot?mint:yellow,0,0,92,40,20);gift(17,21,.78,dark);text('兑换码',58,20,16,dark)
 })
 sprite('pad'+h,89,58,()=>{rect(hot?mint:'#59447b',0,0,89,58,15);rect(hot?'#385364':'#3d305a',2,2,85,54,13)})
 for(const [k,label,w] of [['clear','清空',112],['erase','退一位',128],['submit','确认兑换',202],['return','返回商城',126]]){
  sprite('code'+k+h,w,52,()=>{
   rect(hot?mint:k==='submit'?yellow:'#59437d',0,0,w,52,20)
   text(label,w/2,26,19,hot||k==='submit'?dark:white)
  })
 }
}
sprite('codeOff',202,52,()=>{rect('#3b3054',0,0,202,52,20);text('确认兑换',101,26,19,'#ab9ac8')})
sprite('codePanel',600,396,()=>{
 frame();gift(46,37,1.22,yellow);text('兑换奖励',74,35,24,white,'left')
 text('每个存档限领一次',321,36,15,lav)
 for(let i=0;i<4;i++){
  const x=46+129*i
  rect('#171029',x,75,121,53,13)
  for(let j=0;j<4;j++)rect('#72648c',x+18+j*24,117,13,2.3,1)
 }
})
for(const [k,label,c] of [
 ['Enter','输入 16 位数字兑换码',lav],['Invalid','兑换码无效，请核对后再试',pink],
 ['Used','这个存档已经领过啦',yellow],['Owned','已经拥有这件物品，未使用兑换码',yellow],
 ['Full','彩票余额已满，暂时无法兑换',yellow],['Unavailable','暂时无法读取兑换码，请重新进入游戏',pink]
])sprite('claim'+k,430,35,()=>text(label,215,17,18,c))
sprite('claimTickets',320,35,()=>{ticket(55,18,.8);text('已到账',227,18,19,mint)})
sprite('claimItem',308,35,()=>{sparkle(28,18,8,yellow);text('已解锁',223,18,19,mint)})
// Skyline packing in a 2048px atlas, with a gutter on all sides.
const atlas=createCanvas(2048,2048),ctx=atlas.getContext('2d'),items=[]
const extent=2090,scale=2048/extent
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
 part=name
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
  text(['本局投珠','可得弹珠','基础彩票'][j+1],j*182,-81,17,ivory)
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

// Pirate chart, port lights, map and brass-inlaid teak.
function wheel(){
 for(let i=0;i<8;i++)at(0,0,1,()=>{rect('#632e29',-9,-154,18,154,9);rect(coin,-4,-153,8,24,4)},i*Math.PI/4)
 for(let [r,c] of [[126,'#632e29'],[119,coin],[114,'#a25629'],[101,'#572430'],[98,'#11324f']])dot(c,0,0,r)
 for(let i=0;i<12;i++)dot(shell,108*Math.cos(i*Math.PI/6),108*Math.sin(i*Math.PI/6),3)
}
function teak(w,h){
 rect('#4b2224',-w/2,-h/2,w,h,9)
 for(let i=0;i<=h/38;i++){
  let y=i*38-h/2
  rect(i%2?'#813e28':'#953e27',-w/2,y,w,36,5)
  for(let j of [-1,1])dot(coin,(w/2-17)*j,y+18,3)
  for(let j=0;j<4;j++){let x=(i*173+j*61)%(w-93)-w/2+15;line('#ab592d',2,[x,y+7+j*6],[x+64,y+8+j*6])}
 }
}
print('PirateCurrent',546,608,()=>{
 rect(grad(0,-304,0,304,'#071531','#0f5464','#092440'),-273,-304,546,608)
 for(let i=-3;i<=3;i++)for(let j=-4;j<=4;j++){
  let x=i*79,y=j*64
  line('#2f796e',1,[x-6,y],[x+6,y]);line('#2f796e',1,[x,y-6],[x,y+6])
 }
 for(let i=0;i<23;i++)for(let s of [-1,1]){
  let x=(197+24*Math.sin(i*.41))*s,y=i*16-188
  if(i%11===1){line(coin,5,[x-12,y-12],[x+12,y+12]);line(coin,5,[x+12,y-12],[x-12,y+12])}
  else dot('#eaaf58',x,y,2.5)
 }
 at(0,-32,1.04,wheel)
 at(0,-29,1.88,privateer)
 rect('#ac292b',-108,42,216,47,18);text('海 盗 宝 湾',0,65,29,shell)
 text('P I G   P O P    /    B O O T Y   B A Y',0,-241,18,coin)
 for(let i=0;i<12;i++)text(String(i+1),-234+42*i,217,11)
})
print('PirateDashboard',562,324,()=>{
 rect(navyBlue,-281,-162,562,324)
 for(let j=-1;j<=1;j++){
  rect('#883028',j*182-86,-102,172,104,12)
  text(['本局投珠','可得弹珠','基础彩票'][j+1],j*182,-81,17,shell)
  rect('#154e65',j*182-86,12,172,100,12)
  text(['上局投珠','上局获珠','上局彩票'][j+1],j*182,32,16,coin)
  text(['持有','待领取','已收彩票'][j+1],j*182-48,136,14,shell)
 }
 at(-236,-123,.52,privateer);text('弹猪猪  ·  海盗宝湾',-95,-132,22,coin)
 sparkle(51,-132,10);text('倍率',125,-132,16,mint)
})
print('PirateHull',436,148,()=>{
 teak(436,148)
 for(let s of [-1,1])at(s*162,0,.39,wheel)
 rect(navyBlue,-104,-54,208,108,12)
 text('P I G   P O P',0,-20,26,shell);text('海 盗 宝 湾',0,23,23,coin)
})
print('PirateSidePrint',640,320,()=>{
 teak(640,320)
 at(-151,0,1,wheel);at(-151,13,1.78,privateer)
 rect(navyBlue,-21,-91,301,182,35)
 text('弹猪猪',128,-30,64,coin);text('海 盗 宝 湾',128,43,34,shell)
})
print('PirateGrabHint',300,71,()=>{
 rect(navyBlue,-150,-36,300,72,15);at(-116,6,.53,privateer)
 text('双手握住两侧  ·  移动机台',29,-11,17,shell)
 text('前后转向  /  上下升降  /  松手固定',29,14,11,coin)
})

print('AquariumCurrent',546,608,()=>{
 rect(grad(0,-304,0,304,'#0fadc7','#075699','#071542'),-273,-304,546,608)
 for(let j=0;j<13;j++)for(let i=0;i<18;i++){
  let x=i*33-280,y=j*48-290+10*Math.sin(i*1.4+j)
  line('#78effb25',3,[x,y],[x+33,j*48-290+10*Math.sin((i+1)*1.4+j)])
  if((i+j*7)%4===0)dot('#6bedff88',x,y,2+i%3)
 }
 for(let s of [-1,1])for(let i=0;i<14;i++){
  let x=s*(226-i*14),y=270-38*Math.cos(i*1.35)-40
  let c=['#7955df','#21c9c4','#ff6686'][i%3]
  line(c,8,[x,304],[x,y+22],[x+6,y])
  line(c,5,[x,y+35],[x-7,y+24],[x-8,y+16])
 }
 text('P I G   P O P    /    A Q U A R I U M',0,-241,18,'#a5fff6')
 for(let i=0;i<12;i++)text(String(i+1),-234+42*i,217,11)
})

function reefFish(){
 for(let s of [-1,1])line('#ffac29',13,[-20,0],[-36,14*s])
 dot('#ff772e',0,0,24);dot('#fff6cc',10,-4,9);dot('#09214e',12,-5,5)
 line('#fff6cc',5,[-9,-19],[-9,19]);dot('#4ffdf0',30,-13,4);dot('#99fefa',38,-26,6)
}
print('AquariumDashboard',562,324,()=>{
 rect(navyBlue,-281,-162,562,324)
 for(let j=-1;j<=1;j++){
  rect('#0f6397',j*182-86,-102,172,104,12)
  text(['本局投珠','可得弹珠','基础彩票'][j+1],j*182,-81,17,shell)
  rect('#07556b',j*182-86,12,172,100,12)
  text(['上局投珠','上局获珠','上局彩票'][j+1],j*182,32,16,coin)
  text(['持有','待领取','已收彩票'][j+1],j*182-48,136,14,shell)
 }
 at(-236,-123,.52,reefFish);text('深海水族箱',-95,-132,22,coin)
 sparkle(51,-132,10);text('倍率',125,-132,16,mint)
})
print('AquariumHull',436,148,()=>{
 rect('#075699',-218,-74,436,148)
 for(let s of [-1,1])at(s*162,0,.39,reefFish)
 rect(navyBlue,-104,-54,208,108,12)
 text('P I G   P O P',0,-20,26,shell);text('深海水族箱',0,23,23,coin)
})
print('AquariumSidePrint',640,320,()=>{
 rect('#075699',-320,-160,640,320)
 at(-151,13,1.78,reefFish)
 rect(navyBlue,-21,-91,301,182,35)
 text('弹猪猪',128,-30,64,coin);text('深海水族箱',128,43,34,shell)
})
print('AquariumGrabHint',300,71,()=>{
 rect(navyBlue,-150,-36,300,72,15);at(-116,6,.53,reefFish)
 text('双手握住两侧  ·  移动机台',29,-11,17,shell)
 text('前后转向  /  上下升降  /  松手固定',29,14,11,coin)
})
