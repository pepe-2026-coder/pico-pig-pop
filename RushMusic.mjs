// Original arcade cue for the three 10-second portal stages. Render with node RushMusic.mjs.
import fs from 'node:fs'
const rate=32000
const samples=new Float64Array(rate*30),tau=Math.PI*2
let seed=1027
const noise=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/2147483648-1)
function voice(start,length,volume,synth){
 const pos=Math.round(start*rate)
 for(let k=0;k<length*rate&&pos+k<samples.length;k++){
  const t=k/rate
  samples[pos+k]+=volume*Math.min(1,t*270,(length-t)*80)*synth(t)
 }
}
function chime(at,midi,gain,beat){
 const w=tau*440*2**((midi-69)/12)
 voice(at,.64,gain,t=>Math.exp(-6.2*t)*(Math.sin(w*t+.45*Math.sin(2*w*t)*Math.exp(-10*t))+.31*Math.sin(w*2.003*t)+.11*Math.sin(w*3*t)))
 voice(at+beat*.75,.34,gain*.15,t=>Math.sin(w*t)*Math.exp(-11*t))
}
const chords=[[48,60,64,67,72],[45,57,60,64,69],[41,57,60,65,69],[43,59,62,67,71],
 [45,60,64,69,72],[41,60,65,69,72],[43,59,62,67,74],[48,60,64,67,76]]
for(let section=0;section<3;section++){
 const count=20+4*section,b=10/count
 for(let k=0;k<count;k++){
  const at=section*10+k*b,bar=k>>2,beat=k%4
  const chord=chords[(bar+section*2)%8],bass=tau*440*2**((chord[0]-69)/12)
  // Soft kick, off-beat bass and sleigh bells.
  voice(at,.21,.30,t=>Math.sin(tau*(55*t+1.8*(1-Math.exp(-34*t))))*Math.exp(-17*t))
  voice(at+.32*b,.53*b,.19,t=>Math.exp(-3*t)*(Math.sin(t*bass)+.22*Math.sin(2*t*bass)))
  if(beat%2)voice(at,.15,.085,t=>Math.exp(-25*t)*(noise()+.35*Math.sin(tau*182*t)))
  voice(at+.5*b,.105,.054,t=>(noise()+Math.sin(17772*t)+Math.sin(26090*t))*Math.exp(-33*t))
  if(section===2)voice(at+.75*b,.055,.055,t=>noise()*Math.exp(-46*t))
  if(!beat)for(const n of chord.slice(1,4)){
   const w=tau*440*2**((n-69)/12)
   voice(at,3.7*b,.047,t=>Math.sin(w*t)*Math.min(1,t*10)*Math.exp(-2*t))
  }
  const note=chord[1+([0,1,3,2,1,2,3,1][k%8])]
  if(beat!==3||section)chime(at,note+12,.148,b)
  if(beat===2||section===2||section===1&&beat===0)chime(at+b*.5,chord[2+beat%3]+12,.09,b)
 }
}
const wav=Buffer.alloc(44+samples.length*2)
wav.write('RIFF');wav.writeUInt32LE(wav.length-8,4);wav.write('WAVEfmt ',8);wav.writeUInt32LE(16,16)
wav.writeUInt16LE(1,20);wav.writeUInt16LE(1,22);wav.writeUInt32LE(rate,24);wav.writeUInt32LE(rate*2,28)
wav.writeUInt16LE(2,32);wav.writeUInt16LE(16,34);wav.write('data',36);wav.writeUInt32LE(samples.length*2,40)
for(let i=0;i<samples.length;i++){
 const t=i/rate,fade=Math.min(1,(10-t%10)*11)
 wav.writeInt16LE(Math.round(31000*Math.tanh(samples[i]*1.55)*fade),44+2*i)
}
fs.writeFileSync('Game/Assets/Resources/Gifts/PortalRush.wav',wav)


// A separate ascending three-note signal, played only when a portal materializes.
samples.fill(0)
for(const [i,n] of [79,83,90].entries()){
 const w=tau*440*2**((n-69)/12)
 voice(i*.115,.63,.36,t=>Math.exp(-6.4*t)*(Math.sin(w*t)+.21*Math.sin(2.01*w*t)+.11*Math.sin(2.99*w*t)))
 voice(i*.115+.045,.52,.066,t=>Math.exp(-7*t)*Math.sin(w*1.005*t))
}
const cue=Buffer.from(wav.subarray(0,44+2*Math.round(.89*rate)))
cue.writeUInt32LE(cue.length-8,4);cue.writeUInt32LE(cue.length-44,40)
for(let i=0;i<(cue.length-44)/2;i++)cue.writeInt16LE(Math.round(31000*Math.tanh(samples[i]*1.6)),44+2*i)
fs.writeFileSync('Game/Assets/Resources/Gifts/DoorChime.wav',cue)
