// The PICO splash and the in-game loading screen use the same 1024 px artwork.
import {createCanvas, loadImage} from '@napi-rs/canvas'
import fs from 'node:fs'
import {lang,folder} from './SteamVR/i18n.mjs'

const page = createCanvas(1024, 1024)
const ctx = page.getContext('2d')
function gradient(g, ...colors) {
  colors.forEach((color, i) => g.addColorStop(i / (colors.length - 1), color))
  return g
}
function circle(x, y, r, color) {
  ctx.beginPath()
  ctx.arc(x, y, r, 0, 2 * Math.PI)
  ctx.fillStyle = color
  ctx.fill()
}
function star(x, y, r, color) {
  ctx.save()
  ctx.translate(x, y)
  ctx.scale(r, r)
  ctx.beginPath()
  ctx.moveTo(0, -1)
  for (let i = 0; i < 4; ++i) {
    ctx.bezierCurveTo(.11, -.22, .22, -.11, 1, 0)
    ctx.rotate(Math.PI / 2)
  }
  ctx.fillStyle = color
  ctx.fill()
  ctx.restore()
}

// The outer edge is solid so that clamping the image fills both eyes seamlessly.
ctx.fillStyle = gradient(ctx.createRadialGradient(512, 350, 20, 512, 495, 488),
  '#7759e5', '#45218e', '#211144', '#0e0920', '#090615')
ctx.fillRect(0, 0, 1024, 1024)
for (const s of [-1, 1]) {
  const x = n => 512 + s * n
  star(x(230), 352 - s * 47, 15, '#ffde70')
  star(x(285), 498 + s * 11, 10, '#ff99bc')
  star(x(204), 661 - s * 12, 8, '#71f0e5')
  star(x(129), 170 + s * 18, 7, '#ac99ff')
  for (const [dx, y, r] of [[157, 224, 4], [295, 405, 5], [227, 476, 3],
      [301, 594, 3], [243, 603, 4], [162, 735, 3], [75, 144, 3]]) {
    circle(x(dx), y + s * 21, r, '#9d87ee')
  }
}
for (const layer of ['fg2', 'fg3']) {
  const img = await loadImage('Game/Launcher/icon_' + layer + '.png')
  ctx.drawImage(img, 307, 121, 410, 410)
}

ctx.textAlign = 'center'
ctx.textBaseline = 'middle'
ctx.lineJoin = 'round'
const title=lang==='en'?'PIG POP!':lang==='ja'?'ピグポップ':'弹猪猪'
const step=lang==='en'?72:lang==='ja'?101:137
ctx.font = lang==='en'?'bold 95px Arial':lang==='ja'?'bold 94px "Yu Gothic"':'bold 126px "Microsoft YaHei"'
for (const [i, glyph] of [...title].entries()) {
  const offset=i-(title.length-1)/2
  ctx.save()
  ctx.translate(512 + offset * step, Math.abs(offset)<1 ? 567 : 574)
  ctx.rotate(offset * .09 * 3/title.length)
  for (const [dy, width, color] of [[8, 20, '#240d49'], [6, 10, '#c45526'], [0, 6, '#ffcd43']]) {
    ctx.lineWidth = width
    ctx.strokeStyle = color
    ctx.strokeText(glyph, 0, dy)
  }
  ctx.fillStyle = gradient(ctx.createLinearGradient(0, -60, 0, 55), '#fffbd1', '#ffec79', '#ffbd2c')
  ctx.fillText(glyph, 0, 0)
  ctx.restore()
}
ctx.font = 'bold 36px Arial'
ctx.fillStyle = '#fff4dc'
ctx.fillText(lang==='en'?'V R   A R C A D E':'P I G   P O P !', 512, 684)
for (const s of [-1, 1]) star(512 + (lang==='en'?168:144) * s, 684, 12, '#ffda54')

ctx.font = lang==='ja'?'bold 39px "Yu Gothic"':'bold 39px "Microsoft YaHei"'
ctx.fillStyle = '#e7ddff'
if(lang){
  const info={
    zh:['正在等待头显追踪','请确认头显已连接。若仍未启动，将 SteamVR 设为 OpenXR 运行时后重启游戏。'],
    ja:['ヘッドセットの追跡を待っています','接続を確認し、SteamVR を OpenXR ランタイムに設定してゲームを再起動してください。'],
    en:['Waiting for headset tracking','Check your headset. If needed, set SteamVR as the OpenXR runtime and restart the game.']
  }[lang]
  const previous=ctx.getImageData(0,720,1024,125)
  ctx.save()
  ctx.fillText(info[0],512,758,820)
  ctx.font=lang==='ja'?'bold 23px "Yu Gothic"':'bold 23px "Microsoft YaHei"'
  ctx.fillText(info[1],512,811,910)
  fs.writeFileSync(folder+'Waiting.png',page.toBuffer('image/png'))
  ctx.restore()
  ctx.putImageData(previous,0,720)
}
ctx.fillText(lang==='en'?'Loading':lang==='ja'?'読み込み中':'正在加载', 512, 787)
// Loading.shader offsets only these three marbles, which are 48 px apart.
for (const [i, color] of ['#ff679f', '#ffc638', '#50e6da'].entries()) {
  const x = 464 + 48 * i
  circle(x, 858, 12, gradient(ctx.createRadialGradient(x - 4, 853, 1, x - 4, 853, 18),
    '#fffbea', color, color))
}
fs.writeFileSync((folder||'Game/Assets/Resources/')+'Loading.png', page.toBuffer('image/png'))
