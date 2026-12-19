// Convert Quaternius' Animated Cute Fish Pack (CC0) to single-material reef meshes.
// https://quaternius.com/packs/cutefish.html
// Run node reef-fish.mjs [source-directory] to regenerate, then node spaces.mjs.
// Files are read from disk, no network access in game or build.
import fs from 'node:fs'
import * as T from 'three'
import {GLTFLoader} from 'three/addons/loaders/GLTFLoader.js'
import {GLTFExporter} from 'three/addons/exporters/GLTFExporter.js'
import {mergeGeometries} from 'three/addons/utils/BufferGeometryUtils.js'
import validator from 'gltf-validator'
globalThis.FileReader=class{async readAsArrayBuffer(b){this.result=await b.arrayBuffer();this.onloadend()}}
const root=process.argv[2]||'.local/ReefSource'
const source='https://raw.githubusercontent.com/trebeljahr/quaternius-showcase/e47a86cdc6a7c57ea8c8e515602953da2e24c50e/public/glb/cute_fish_pack/'
const palettes={
 Clownfish:[0xff6218,0x251c36,0x0c1233,0xfffadd],
 RoyalGramma:[0xffbf24,0xe149ff,0x151234,0x7c1fbb],
 BlueTang:[0x0c1f56,0xffcf27,0x09112d,0x158aff],
 ButterflyFish:[0x341c37,0xffc417,0xfff7df,0x19102b],
 MandarinFish:[0xff651c,0x15f7de,0x2148d4,0x0f1135],
 YellowTang:[0x131023,0xffe424,0xffa41a]
}
const group=new T.Group(),mat=new T.MeshBasicMaterial({vertexColors:true,side:T.DoubleSide})
for(const [name,palette] of Object.entries(palettes)){
 const file=root+'/'+name+'.glb'
 if(!fs.existsSync(file))throw Error('Supply '+source+name+'.glb')
 const raw=fs.readFileSync(file)
 const asset=await new GLTFLoader().parseAsync(raw.buffer.slice(raw.byteOffset,raw.byteOffset+raw.byteLength),'')
 const parts=[]
 asset.scene.traverse(m=>{if(m.isMesh)parts.push(m.geometry)})
 if(parts.length!==palette.length)throw Error('unexpected materials: '+name)
 // The bind pose looks along -Y with Z up. glTFast mirrors X on import.
 const bounds=new T.Box3()
 for(const g of parts){g.computeBoundingBox();bounds.union(g.boundingBox)}
 const {min,max}=bounds,length=max.y-min.y,scale=32/length
 const origin=min.y+.425*length,mid=(max.z+min.z)*.5
 const assembled=[]
 function bake(g,c){
  const p=g.attributes.position,n=g.attributes.normal
  for(const key of Object.keys(g.attributes))if(key!=='position'&&key!=='normal')g.deleteAttribute(key)
  const colors=[],uv=[]
  for(let i=0;i<p.count;i++){
   const t=(p.getX(i)/32+.425)
   const top=n.getY(i),side=Math.abs(n.getZ(i))
   const light=.64+.29*top+.14*side-.11*n.getX(i)
   const col=new T.Color(c).multiplyScalar(light)
   const sheen=Math.pow(Math.max(0,top*.83+side*.51),8)*.09
   col.addScalar(sheen)
   colors.push(Math.min(1,col.r),Math.min(1,col.g),Math.min(1,col.b))
   uv.push(4+Math.max(0,Math.min(1,t)),0)
  }
  g.setAttribute('color',new T.Float32BufferAttribute(colors,3))
  g.setAttribute('uv',new T.Float32BufferAttribute(uv,2))
  g.deleteAttribute('normal')
  assembled.push(g)
 }
 parts.forEach((g,i)=>{
  // Cyclic permutation keeps winding and the contours of the model.
  g.applyMatrix4(new T.Matrix4().set(0,scale,0,-origin*scale,0,0,scale,-mid*scale,scale,0,0,0,0,0,0,1))
  bake(g,palette[i])
  if(parts[i].attributes.position.count===262){
   g.computeBoundingBox()
   const box=g.boundingBox,eye=box.getCenter(new T.Vector3()),r=box.getSize(new T.Vector3()).x*.5
   for(const s of [-1,1]){
    const spot=new T.SphereGeometry(r*.32,7,5)
    spot.translate(eye.x-r*.28,eye.y+r*.36,s*(box.max.z-.08*r))
    bake(spot,0xffffff)
   }
  }
 })
 const mesh=new T.Mesh(mergeGeometries(assembled),mat);mesh.name=name;group.add(mesh)
 console.log(name,mesh.geometry.index.count/3,'triangles')
}
const out=new Uint8Array(await new GLTFExporter().parseAsync(group,{binary:true}))
const report=await validator.validateBytes(out)
if(report.issues.numErrors)throw Error(JSON.stringify(report.issues.messages.filter(m=>!m.severity).slice(0,3)))
fs.writeFileSync('Game/Assets/Resources/ReefShoal.glb',out)
console.log(out.length,'bytes, errors',report.issues.numErrors)
