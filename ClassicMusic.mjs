// Pig Pop — an original 32-bar swing loop in F, 96 BPM. All instruments synthesized here.
import fs from 'node:fs'
const rate=32000,beat=60/96,tau=Math.PI*2,span=beat*4*32,frames=Math.round(span*rate)
const bus=new Float64Array(frames),send=new Float64Array(frames)
let seed=6131
const rand=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/2147483648-1)
const hz=n=>440*2**((n-69)/12)
function play(at,len,level,f,space=.1){
 const start=Math.round(at*beat*rate),n=Math.ceil(len*rate)
 for(let i=0;i<n;i++){
  const k=(start+i+frames)%frames,t=i/rate
  const v=f(t)*level*Math.min(1,t*180,(n-i)/470)
  bus[k]+=v;send[k]+=v*space
 }
}
function piano(at,n,level,duration){
 const w=hz(n)*tau
 play(at,duration,level,t=>{
  const a=w*t+.28*Math.exp(-6*t)*Math.sin(w*t*2.001)
  return Math.exp(-2.55*t)*(.75*Math.sin(a)+.22*Math.sin(w*t*1.003)+.14*Math.sin(w*t*2.003)*Math.exp(-3*t))
 },.32)
}
function bass(at,n,length,level=.196){
 const w=hz(n)*tau
 play(at,length,level,t=>Math.exp(-4.25*t)*(Math.sin(w*t)+.35*Math.sin(w*t*2-.06)+.22*Math.sin(w*t*3)*Math.exp(-9*t)),.03)
}
function mallet(at,n,volume,high){
 const w=hz(n)*tau
 play(at,1.4,volume,t=>Math.exp(-(high?4.8:5.6)*t)*(Math.sin(w*t)+.25*Math.exp(-11*t)*Math.sin(3.99*w*t)+.1*Math.sin(2.002*w*t)),.36)
}
const chords=[
 [41,57,60,64,67],[38,53,57,60,65],[43,58,62,65,69],[36,52,58,62,67],
 [41,57,60,64,67],[45,55,61,64,70],[38,53,57,60,64],[36,52,58,62,69],
 [34,53,57,62,65],[39,55,61,65,70],[33,52,55,60,64],[38,54,60,64,69],
 [43,53,58,62,69],[36,52,58,62,67],[41,57,60,62,67],[36,55,58,62,64]]
const theme=[
 [72,76,77,81,79],[77,76,72,69],[70,74,77,81,79],[76,74,72],
 [69,72,76,79,81],[82,81,76,73],[74,77,81,84],[79,76,74],
 [77,81,82,86,84],[82,79,77],[76,79,81,84,79],[78,76,74],
 [74,77,79,81],[82,79,76,74],[72,69,67,65],[67,70,72]]
for(let bar=0;bar<32;bar++){
 const c=chords[bar%16],base=bar*4,spare=bar>=16&&bar<24
 const next=chords[(bar+1)%16]
 bass(base,c[0],.62)
 bass(base+2,c[0]+7,.46,.145)
 if(bar%2)bass(base+3.6,next[0]-1,.22,.096)
 for(let k=1;k<5;k++){
  piano(base+.016*k,c[k],.072,1.59)
  piano(base+(bar%2?2.61:1.59)+k*.008,c[k],.05,.85)
 }
 if(bar%4===3)piano(base+3.64,c[3]+12,.041,.82)
 const notes=theme[bar%16]
 for(let k=0;k<notes.length;k++){
  let beatAt=[.6,1,1.6,2.6,3][k]
  if(bar%2)beatAt=[.03,1.59,2,3.04][k]
  if(bar>=16&&k%2===1)beatAt+=.18
  if(spare&&k%2===1)continue
  if(bar%8===7&&k>1)continue
  const n=notes[k]-(spare?12:0)
  mallet(base+beatAt,n,(k%2?.077:.10)*(spare?.77:1),false)
  if((bar%4===0&&k===2)||(bar>=24&&bar%2===0&&k===3))mallet(base+beatAt+.024,n+12,.042,true)
 }
 for(let i=0;i<4;i++){
  if(i===0||i===2)play(base+i,.22,.105,t=>Math.sin(tau*(49*t+1.3*(1-Math.exp(-37*t))))*Math.exp(-16*t),0)
  if(i%2===1)play(base+i+.018,.14,.052,t=>(.65*rand()+.46*Math.sin(1256*t))*Math.exp(-22*t),.1)
  if(!spare||i%2===1){
   let prev=0
   play(base+i+.6,.09,.024,t=>{const n=rand(),v=n-prev;prev=n;return v*Math.exp(-31*t)},.12)
  }
 }
}
const delays=[.059,.098,.157,beat*.6,beat*1.6].map(s=>Math.round(s*rate))
let sum=0,peak=0
for(let i=0;i<frames;i++){
 let v=bus[i]
 for(let j=0;j<delays.length;j++)v+=send[(i+frames-delays[j])%frames]*[.37,.24,.18,.29,.14][j]
 bus[i]=v;peak=Math.max(peak,Math.abs(v));sum+=v*v
}
const gain=Math.min(.77/peak,.119/Math.sqrt(sum/frames))
const wav=Buffer.alloc(44+frames*2)
wav.write('RIFF');wav.writeUInt32LE(wav.length-8,4);wav.write('WAVEfmt ',8);wav.writeUInt32LE(16,16)
wav.writeUInt16LE(1,20);wav.writeUInt16LE(1,22);wav.writeUInt32LE(rate,24);wav.writeUInt32LE(rate*2,28)
wav.writeUInt16LE(2,32);wav.writeUInt16LE(16,34);wav.write('data',36);wav.writeUInt32LE(frames*2,40)
for(let i=0;i<frames;i++)wav.writeInt16LE(Math.round(32767*gain*bus[i]),44+i*2)
fs.writeFileSync('Game/Assets/Resources/Gifts/ClassicSwing.wav',wav)
console.log('Music seconds',span,'peak',peak*gain,'seam',Math.abs(bus[0]-bus[frames-1])*gain)
