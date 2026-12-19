import fs from 'node:fs'
import {GlobalFonts} from '@napi-rs/canvas'

export const lang=process.argv[2]==='--steam'?process.argv[3]:null
export const folder=lang?'SteamWork/Assets/Resources/Steam/'+lang+'/':''
if(lang){
 if(!['zh','ja','en'].includes(lang))throw Error('Unknown language '+lang)
 for(const family of ['Yu Gothic','Microsoft YaHei','Arial'])
   if(!GlobalFonts.families.some(f=>f.family===family))throw Error('Missing font '+family)
 fs.mkdirSync(folder,{recursive:true})
}
// Original print | English | Japanese | optional controller-specific Simplified Chinese.
// A missing translation fails the desktop art build before a player can be packaged.
const phrases=new Map()
for(const row of [
'彩票商城|Shop|ショップ',
'游戏菜单|Menu|メニュー',
'弹珠皮肤|Marbles|ビー玉',
'机台皮肤|Cabinets|マシン',
'虚拟奖品|Prizes|景品',
'手部皮肤|Hands|ハンド',
'薄荷圣诞|Mint Swirl|ミント',
'极光海|Aurora|オーロラ',
'日耀金|Sun Gold|太陽の金',
'圣诞小镇|Snowtown|雪の町',
'可可猪杯|Pig Mug|ブタマグ',
'彗星一号|Comet 1|彗星１号',
'棉花兔|Bunny|綿うさぎ',
'西瓜冰沙|Melon Ice|氷スイカ',
'蜂蜜糖|Honey|はちみつ',
'银河漫游|Galaxy|銀河',
'发条小铁|Clockbot|ブリキ君',
'围巾企鹅|Penguin|ペンギン',
'星环摆件|Orbit|星の輪',
'扭蛋机|Gacha|ガチャ',
'糖果列车|Candy Rail|お菓子列車',
'金冠猪猪|King Pig|ブタ王',
'雪球|Snowball|雪玉',
'深海水族箱|Aquarium|深海水族館',
'撞鱼加珠，撞龟反弹，落洞后开箱|Fish +1, turtles bounce, loot after landing|魚で＋1、亀で反射、判定後に開封',
'海盗宝湾|Pirate Bay|海賊の入り江',
'猪蹄|Hooves|ひづめ',
'圣诞红手套|Santa Mitts|サンタ手袋',
'骷髅手|Skeleton|骨の手',
'骷髅球|Skull|ドクロ',
'已解锁|Owned|取得済',
'使用中|In use|使用中',
'已摆放|Placed|配置済',
'立即使用|Equip|装備する',
'恢复原款|Use default|元に戻す',
'取出摆放|Place prize|飾る',
'放回口袋|Put away|しまう',
'彩票不足|Need more tickets|チケット不足',
'解锁成功|Unlocked!|獲得！',
'开始体验|Play|はじめる',
'返回商城|Shop|ショップへ',
'返回菜单|Menu|メニューへ',
'下一页|Next|次へ',
'上一页|Prev|前へ',
'仅更换发射的大球|Changes the shooter marble|発射する玉の見た目を変更',
'击散雪人，每个掉 1 张彩票|Hit a snowman for a ticket|雪だるまを崩すとチケット１枚',
'捏住移动，松手固定|Hold trigger to move|トリガーでつかんで移動|按住扳机移动，松开固定',
'每赢 30 颗弹珠可得 1 张票|Win 30 marbles for 1 ticket|30玉獲得ごとにチケット１枚',
'兑换时会收取待领彩票|Includes unclaimed tickets|未回収のチケットも使います',
'捏住移动  ·  松手固定  ·  轻点互动|Hold trigger to move · Tap to play|トリガーで移動・軽く触れて遊ぶ|按住扳机移动 · 松开固定 · 轻碰互动',
'弹猪猪怎么玩|How to play|遊び方',
'投珠开局|Load|投入|投珠开局',
'看向投珠口，捏住连续投珠。投入 5 颗后点开始。|Aim at LOAD. Hold trigger for 5+ balls, then hit START.|投入口に向けてトリガーで５玉以上入れ、開始を押す。|指向投珠口，按住扳机投入至少 5 颗，再点开始。',
'拉杆发射|Shoot|発射',
'看向右下把手，捏住往回拉，松手发射。瞄准红灯！|Aim at the plunger. Hold trigger, pull back, release.|右下のレバーに向け、トリガーを引いたまま手を引き、離す。|指向右下拉杆，按住扳机往回拉，松开发射。',
'领取奖励|Collect|回収',
'等大球回来后，分别看向出珠盘和彩票，捏合领取。|After the shot, click the tray and tickets separately.|玉が戻ったら受け皿とチケットを別々に選んで回収。|大球回来后，用扳机分别点出珠盘和彩票领取。',
'翻开左手点「游戏菜单」，关掉 MR 进入机台主题空间。|Press A, X or the pad to refill, shop or recenter.|A・X・パッド押し込みで補充、ショップ、位置調整。|按 A、X 或触控板打开菜单，可补珠、购物或归位。',
'击中传送门可免费连射，奖励为底注 × 倍率 × 进球数。|Aim for red lights. Hit a portal for free shots. Hold both grips to move the cabinet.|赤いランプを狙おう。ゲートで無料連射。両側のグリップを握ると台を移動。|瞄准红灯，击中传送门可免费连射。双手靠近机台两侧，按住握把移动。',
'不再提示|Skip intro|次回非表示',
'我的弹珠|Marbles|持ち玉',
'我的彩票|Tickets|チケット',
'继续游戏|Resume|続ける',
'继续免费连射|Resume rush|連射に戻る',
'音乐|Music|音楽',
'音效|SFX|効果音',
'弹猪猪|Pig Pop!|ピグポップ',
'投满 5 颗，按开始后拉杆|Load 5+, hit Start, then pull|５玉以上→開始→引く',
'新手传送门|First portal|初ゲート',
'拉到约 75% 撞进光环|Pull to 75% for the ring|75%まで引いて輪を狙おう',
'免费连射|Free shots|無料連射',
'对准双灯，听音松手|Aim at both lights. Listen!|２つの光を狙い、音で離す',
'奖励结算|Results|結果',
'按开始键返回经典局|Hit Start to play again|開始で通常モードへ',
'免费连射 30 秒|30 seconds of free shots|30秒間の無料連射',
'松手锁靶  ·  无需投珠|Release to lock · Free|離してロック・投入不要',
'稍后自动返回|Returning soon|まもなく戻ります',
'击中光环开启免费连射|Hit a ring for free shots|輪を通すと無料連射',
'∞  无限发射|∞ Free shots|∞ 無料連射',
'无需投珠|No reload|投入不要',
'倒计时|Time left|残り時間',
'进球数|Hits|命中数',
'倍率|Mult.|倍率',
'本轮底注|Base|基本玉数',
'可得弹珠|Marble prize|獲得予定',
'奖励时长|Bonus time|ボーナス時間',
'对准双灯松手锁靶    ·    每进一球赢得 底注 × 倍率 颗弹珠|Release to lock the lights · Each hit wins base × multiplier|離して光を固定・命中ごとに基本玉数 × 倍率を獲得',
'传送门  ·  奖励结算|Portal results|ゲートの結果',
'底注 × 倍率|Base × multiplier|基本玉数 × 倍率',
'奖励弹珠|Marbles won|獲得玉数',
'自动返回经典局   ·   从出珠盘领取奖励|Classic mode resumes soon · Collect from the tray|まもなく通常モードへ・受け皿から回収',
'固定靶|Fixed|固定',
'移动靶|Moving|移動',
'极速靶|Rapid|高速',
'∞ 无限发射|∞ Free shots|∞ 無料連射',
'无需投珠  直接拉杆|Just pull to shoot|投入せずに発射',
'免费|Free|無料',
'捏开礼盒  +1 票|Open box  +1 ticket|開けると１枚|扳机开礼盒  +1 票',
'彩票 +1  已入袋|+1 ticket saved|チケット＋１',
'松手发射|Release!|離そう',
'再拉一点|Pull more|もっと引く',
'回收一点|Ease up|少し戻す',
'炮弹炸开金洞，进球即中奖|Land in the gold hole to win|大砲が開けた金の穴で大当たり',
'奖|★|賞',
'击中金洞与亮灯通道同奖|Gold holes pay like lights|金の穴も点灯レーンと同賞',
'双手一起换装，可随时恢复|Equips both hands · Reversible|両手に装着・いつでも戻せます',
'兑换码|Code|コード',
'清空|Clear|クリア',
'退一位|Delete|１字消す',
'确认兑换|Redeem|受け取る',
'兑换奖励|Redeem|コード入力',
'每个存档限领一次|Once per save|１回限り',
'输入 16 位数字兑换码|Enter your 16-digit code|16桁のコードを入力',
'兑换码无效，请核对后再试|Invalid code. Check the digits and try again.|無効なコードです。数字を確認してください',
'这个存档已经领过啦|Already claimed on this save|このセーブでは受け取り済みです',
'已经拥有这件物品，未使用兑换码|Already owned. Code left unused.|取得済みのためコードは未使用です',
'彩票余额已满，暂时无法兑换|Ticket limit reached. Spend some first.|チケットが上限に達しています',
'暂时无法读取兑换码，请重新进入游戏|Cannot read codes. Restart the game.|コードを読み込めません。再起動してください',
'已到账|Received|受取済み',
'圣 诞 快 乐|Merry Xmas|メリークリスマス',
'本局投珠|Loaded|投入数',
'基础彩票|Base tickets|基本チケット',
'上局投珠|Last load|前回の投入',
'上局获珠|Last win|前回の獲得',
'上局彩票|Last tickets|前回の券',
'持有|Balls|所持',
'待领取|Tray|未回収',
'已收彩票|Tickets|回収済',
'弹猪猪  ·  圣诞小镇|Pig Pop! · Snowtown|ピグポップ・雪の町',
'圣 诞 小 镇|Snowtown|雪の町',
'双手握住两侧  ·  移动机台|Grip both handles to move|両側を握って移動|双手靠近两侧 · 按握把移动',
'前后转向  /  上下升降  /  松手固定|Turn · Lift · Release to set|回転・高さ調整・離して固定',
'海 盗 宝 湾|Pirate Bay|海賊の入り江',
'弹猪猪  ·  海盗宝湾|Pig Pop! · Pirate Bay|ピグポップ・海賊の入り江',
'弹猪猪  ·  我的口袋|Pig Pop! · Wallet|ピグポップ・ポケット',
'总弹珠|Marbles|持ち玉',
'总彩票|Tickets|チケット',
'免费补珠 · 随 VIP 升级|Free VIP-tier refill|ランク別無料補充',
'1 张彩票  换  10 颗弹珠|1 ticket for 10 balls|１枚で10玉と交換',
'收票并兑换 1 张  +10 颗|Collect and trade 1 for 10|回収して１枚を10玉に交換',
'无彩票且不足 5 颗时可免费补珠|Free refill below 5 with no tickets|券なし・５玉未満で無料補充',
'翻左手补珠|Menu: refill|補充はメニュー|菜单补珠',
'弹猪猪   PIG POP!|PIG POP!|ピグポップ',
'弹 猪 猪|Pig Pop!|ピグポップ',
'弹猪猪   /   玩法|How to play|遊び方',
'满 5 颗可开始 · 可继续投|Load 5 or more balls|５玉以上で開始',
'按开始键  ·  拉杆发射|Start · Pull to shoot|開始・引いて発射',
'每赢 30 珠获 1 票 · VIP 提升上限|1 ticket per 30 won · VIP raises cap|30玉で１枚・VIPで上限UP',
'投 珠 口|LOAD|投入口',
'开始|Start|開始',
'▼   奖励出珠口   ▼|▼   Payout   ▼|▼   払出口   ▼',
'★   领取奖励   ★|★   Collect   ★|★   受け取る   ★',
'弹 猪 猪   ·   快乐加倍|Double the fun|楽しさ２倍',
'★    弹 猪 猪   出 票 口    ★|★   Tickets   ★|★ チケット出口 ★',
'好 运|Luck|幸運',
'兑 奖 票|Ticket|引換券',
'机台归位|Recenter|台を戻す',
'免费补珠|Free refill|無料補充',
'1 票换 10 珠|1 tkt → 10 balls|１枚 → 10玉',
'补珠需彩票|Need a ticket|券が必要',
'未命中|MISS|ミス'
]){
 const [zh,en,ja,pc]=row.split('|')
 if(!en||!ja||phrases.has(zh))throw Error(row)
 phrases.set(zh,{zh:pc||zh,en,ja})
}
export function translate(s){
 if(!lang||!/\p{Script=Han}/u.test(s))return s
 if(/^\d+ 张$/.test(s))return s.replace(' 张',{zh:' 张',en:'',ja:'枚'}[lang])
 const buy=/^用 (\d+) 张彩票兑换$/.exec(s)
 if(buy)return {zh:s,en:'Buy · '+buy[1]+' tickets',ja:buy[1]+'枚で交換'}[lang]
 if(!phrases.has(s))throw Error('Untranslated print: '+s)
 return phrases.get(s)[lang]
}
export function ink(q,label,x,y,size,weight,width,locale=lang){
 const face=locale==='ja'?'"Yu Gothic"':locale==='en'?'Arial':'"Microsoft YaHei"'
 const s=translate(label)
 q.font=weight+' '+size+'px '+face+', Arial'
 if(!lang){q.fillText(s,x,y);return}
 const measured=q.measureText(s).width
 const factor=Math.min(1,width/Math.max(.01,measured))
 q.save()
 q.translate(x,y)
 q.scale(factor,Math.max(.79,factor))
 q.fillText(s,0,0)
 q.restore()
}
