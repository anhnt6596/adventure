const $=q=>document.querySelector(q), stage=$('.stage'), rotor=$('#rotor'), popup=$('#popup')
let vi=new URLSearchParams(location.search).get('lang')!=='en'
const t=(en,vn)=>vi?vn:en, icon=name=>`icons/${name}.svg`
const rewards=[
 ['coin',50,22,'#ffc134'],['gem',5,18,'#41c5ff'],['basic',1,14,'#c77c44'],['coin',150,14,'#ff9423'],
 ['shard',2,12,'#547afa'],['gem',20,8,'#1299ce'],['great',1,6,'#ffcf45'],['shard',3,6,'#ad57ef']
].map(([kind,n,weight,color])=>({kind,n,weight,color,src:icon(kind==='shard'?'menu-cards':kind==='great'||kind==='basic'?'menu-chest':kind)}))
// CommonPool at player level 12. Negative chestLevel entries cannot roll.
const pools={2:[['wizard','Violet Mage','Pháp Sư Tím'],['armorup','Armor Up','Tăng Giáp'],['gust','Gust','Gió Lốc'],['artillery','Artillery','Pháo Kích']],3:[['guardian','Ground Pounder','Cún Nện Đất']]}
const nameOf=r=>({
 coin:r.n+t(' Dog Coins',' xu Chó'),gem:r.n+t(' gems',' ngọc'),basic:t('Basic Chest','Rương cơ bản'),great:t('Great Chest','Rương lớn'),
 shard:t(`1 random ${r.n}★ shard`,`1 mảnh thẻ ${r.n}★`)
})[r.kind]
const repeat=(n,fn)=>Array.from({length:n},(_,i)=>fn(i)).join('')
const pick=a=>a[Math.floor(Math.random()*a.length)]
$('#harbor').innerHTML=`
<defs><linearGradient id="sea" x2="0" y2="1"><stop stop-color="#1dacc5"/><stop offset="1" stop-color="#102758"/></linearGradient></defs>
${repeat(65,i=>`<path transform="translate(${i*137%955} ${i*i*31%320}) scale(${.2+i%4*.14})" fill="#fff6af" d="M0-9 2-2 8 0 2 2 0 9 -2 2 -8 0 -2-2Z"/>`)}
<path d="M0 338L90 303 190 336 390 280 550 320 637 336 870 324 960 275V370H0Z" fill="#20567b"/>
<path fill="url(#sea)" d="M0 340H960V540H0Z"/>
${repeat(42,i=>`<rect x="${(i*149)%960}" y="${344+i*i*11%105}" width="${17+i%6*9}" height="3" rx="2" fill="#affffb55"/>`)}
<path d="M0 447H960V540H0Z" fill="#592b30"/>
${repeat(13,i=>`<path d="M${80*i} 452 h77 l${(i-6)*6} 90h-82Z" fill="${i%2?'#aa5b36':'#92472c'}" stroke="#532939" stroke-width="3"/>`)}
${[0,960].map(x=>`<g transform="translate(${x} 0) scale(${x?-1:1} 1)">
<path d="M0 0Q123 154 273 0" fill="none" stroke="#382238" stroke-width="5"/>
${repeat(9,i=>`<g transform="translate(${i*27} ${i*27*(1-i/10)*1.14}) rotate(${i*10-45})"><path d="M0 0H26L13 37Z" fill="${['#ff5954','#ffc647','#36d5c4'][i%3]}" stroke="#402139" stroke-width="2"/></g>`)}
</g>`).join('')}`
$('#paints').innerHTML=[['gold','#fff4a4','#ffbf25','#cf6216'],['red','#ff7971','#ff354d','#ba163d'],['wood','#bf6731','#773024','#492030'],...rewards.map((r,i)=>['p'+i,'#fff5bb',r.color,r.color])].map(([id,a,b,c])=>`<linearGradient id="${id}" x2="0" y2="1"><stop stop-color="${a}"/><stop offset=".4" stop-color="${b}"/><stop offset="1" stop-color="${c}"/></linearGradient>`).join('')
const disc=(r,paint,stroke='#452033',w=4)=>`<circle r="${r}" fill="${paint}" stroke="${stroke}" stroke-width="${w}"/>`
rotor.innerHTML=repeat(8,i=>`<g transform="rotate(${i*45})"><path d="M-11 -210L-14 -239Q-13 -251 0 -248Q13 -251 14 -239L11 -210" fill="url(#wood)" stroke="#402036" stroke-width="4"/><rect x="-15" y="-240" width="30" height="9" rx="3" fill="url(#gold)"/></g>`)+
disc(228,'url(#gold)')+disc(220,'url(#wood)')+disc(198,'#ffcf56')+
repeat(32,i=>`<g transform="rotate(${i*11.25}) translate(0 -209)">${disc(8,'url(#gold)','#4b2030',2)}<circle class="bulb" style="animation-delay:-${i%2}s" r="5" fill="#fffdbf"/></g>`)+
rewards.map((r,i)=>`<g class="slice" data-index="${i}" transform="rotate(${i*45+22.5})">
<path d="M0 0L-73.48 -177.39A192 192 0 0 1 73.48 -177.39Z" fill="url(#p${i})" stroke="#693045" stroke-width="3"/>
<image href="${r.src}" class="${r.kind}" x="-32" y="-174" width="64" height="64"/>
${r.kind==='shard'?repeat(r.n,j=>`<image href="${icon('prize-star')}" x="${(j-r.n/2)*20}" y="-120" width="20" height="20"/>`):''}
<text y="-77">${r.kind==='shard'?'×1':r.n===1?'×1':r.n}</text></g>`).join('')
$('#hub').innerHTML=disc(61,'url(#wood)')+disc(53,'url(#gold)')+disc(42,'#263758','#b35824',3)+
`<g fill="#ffdf62"><path d="M-20 13 Q0 -22 20 13 Q29 32 0 24 Q-29 32 -20 13Z"/>
${repeat(4,i=>`<ellipse transform="rotate(${i*38-57})" cy="-24" rx="6" ry="9"/>`)}</g>`
let angle,used,day,phase,prize,card,frame,wallet
const mod=x=>(x%360+360)%360
function rotate(a){
 angle=mod(a)
 rotor.setAttribute('transform',`rotate(${angle})`)
 $('#wheel').dataset.angle=angle
 const index=Math.floor(mod(-angle)/45)%8
 if(+$('#wheel').dataset.active!==index && phase==='spinning' && !$('#fast').checked)
   $('#pointer').animate([{transform:'rotate(-15deg)'},{transform:'rotate(0)'}],{duration:115})
 $('#wheel').dataset.active=index
}
function mode(next){
 phase=stage.dataset.state=next
 $('#overlay').hidden=!['ad','won'].includes(next)
 $('#spin').disabled=next!=='ready'||used>=6
 $('#back').disabled=next!=='ready'
 render()
}
function render(){
 document.documentElement.lang=vi?'vi':'en'
 document.title=$('h1').textContent=t('Lucky Wheel','Vòng quay may mắn')
 $('#lang').textContent=t('Tiếng Việt','English')
 $('#reset').textContent=t('Reset','Đặt lại')
 $('#last').textContent=t('Last ad','QC cuối')
 $('#empty').textContent=t('Exhausted','Hết lượt')
 $('nav span').textContent=t('Fast spin','Quay nhanh')
 const old=$('#force').value
 $('#force').innerHTML=`<option value="">${t('Random','Ngẫu nhiên')}</option>`+rewards.map((r,i)=>`<option value="${i}">${i+1}. ${nameOf(r)}</option>`).join('')
 $('#force').value=old
 $('#force').ariaLabel=t('Test prize','Thử phần thưởng')
 $('#back').ariaLabel=t('Back','Quay lại')
 for(const id of ['coins','gems','chests']) $('#'+id).textContent=wallet[id].toLocaleString(vi?'vi-VN':'en-US')
 $('#clock').hidden=used<6||phase!=='ready'
 const video='<i class="video" aria-hidden="true"></i>'
 $('#spin').innerHTML=phase==='spinning'?t('Spinning…','Đang quay…')
   :used===0?t('Spin free','Quay miễn phí')
   :video+t('Watch ad','Xem QC')+'<span class="remaining">'+(6-used)+'/5</span>'
 $('#spin').classList.toggle('invite',!used)
 const close=`<button class="b blue" id="close">${t('Close','Đóng')}</button>`
 if(phase==='ad')popup.innerHTML=`<h2>${t('Rewarded ad','Quảng cáo')}</h2>${video}<p>${t('Simulated ad. Finish to spin once.','Quảng cáo mô phỏng. Xem hết để quay một lần.')}</p><button id="watch" class="b">${t('Finish ad','Xem hết')}</button>${close}`
 if(phase==='won'){
   const r=rewards[prize]
   const art=({guardian:'img/ground_slam.png',wizard:'img/wizard_pup.png'})[card?.[0]]||(card?'../../Assets/_Project/Resources/CardPortraits/'+card[0]+'.png':r.src)
   popup.innerHTML=`<h2>${t('You won!','Bạn nhận được!')}</h2><div id="loot"><img class="${r.kind}" src="${art}" alt=""></div><p>${card?t('1 shard · '+card[1],'1 mảnh · '+card[2]):nameOf(r)}</p><button id="claim" class="b">${t('Claim','Nhận')}</button>`
 }
 if($('#close'))$('#close').onclick=()=>mode('ready')
 if($('#watch'))$('#watch').onclick=spin
 if($('#claim'))$('#claim').onclick=()=>{burst(480,298);mode('ready')}
 tick()
}
function burst(x,y){
 for(let i=0;i<48;i++){
   const chip=document.createElement('i')
   chip.style.cssText=`left:${x}px;top:${y}px;background:${pick(['#ffdf43','#4efeee','#ff669a','#fff'])};width:8px;height:13px`
   $('#fx').append(chip)
   const dx=(Math.random()-.5)*720,dy=-Math.random()*270
   chip.animate([{transform:'none'},{transform:`translate(${dx*.65}px,${dy}px) rotate(240deg)`,opacity:1,offset:.45},{transform:`translate(${dx}px,300px) rotate(780deg)`,opacity:0}],{duration:700+Math.random()*650,easing:'ease-out'}).onfinish=()=>chip.remove()
 }
}
function spin(){
 if(used>=6||phase!==(used?'ad':'ready'))return
 let roll=Math.random()*100
 prize=$('#force').value===''?rewards.findIndex(r=>(roll-=r.weight)<0):Number($('#force').value)
 const r=rewards[prize]
 card=r.kind==='shard'?pick(pools[r.n]):null
 used++
 if(card) wallet.shards[card[0]]=(wallet.shards[card[0]]||0)+1
 else if(r.kind==='coin') wallet.coins+=r.n
 else if(r.kind==='gem') wallet.gems+=r.n
 else {wallet.chests++;wallet.stored.push(r.kind)}
 $('.slice.active')?.classList.remove('active')
 const from=angle,distance=1800+mod(-(prize+.5+(Math.random()-.5)*.7)*45-from)
 const start=performance.now(),duration=$('#fast').checked?240:3200
 mode('spinning')
 function turn(now){
   const p=Math.min(1,Math.max(0,(now-start)/duration))
   rotate(from+distance*(1-(1-p)**3))
   if(p<1){frame=requestAnimationFrame(turn);return}
   $(`.slice[data-index="${prize}"]`).classList.add('active')
   popup.dataset.prize=prize
   mode('won')
   burst(268,170)
 }
 frame=requestAnimationFrame(turn)
}
function tick(){
 const now=new Date(),tomorrow=new Date(now.getFullYear(),now.getMonth(),now.getDate()+1)
 if(day!==now.toDateString()&&phase==='ready'){day=now.toDateString();used=0;mode('ready');return}
 const s=Math.ceil((tomorrow-now)/1000)
 $('#clock').textContent=t('New spins in ','Lượt mới sau ')+[Math.floor(s/3600),Math.floor(s/60)%60,s%60].map(n=>String(n).padStart(2,'0')).join(':')
}
function reset(count){
 cancelAnimationFrame(frame)
 used=count;day=new Date().toDateString()
 wallet={coins:1250,gems:85,chests:0,stored:[],shards:{}}
 $('#fx').replaceChildren()
 $('.slice.active')?.classList.remove('active')
 delete popup.dataset.prize
 $('#force').value=''
 mode('ready');rotate(-22.5)
}
$('#spin').onclick=()=>used?mode('ad'):spin()
$('#lang').onclick=()=>{vi=!vi;render()}
$('#reset').onclick=()=>reset(0)
$('#last').onclick=()=>reset(5)
$('#empty').onclick=()=>reset(6)
$('#back').onclick=()=>{if(parent!==window)parent.postMessage({page:'back'},'*');else location.href='lobby.html?skin=c'}
document.onkeydown=e=>{if(e.key==='Escape'&&phase==='ad')mode('ready')}
reset(0)
setInterval(tick,1000)
