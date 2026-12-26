// The lucky wheel. The prize is settled the moment a turn is spent; the wheel only shows it, however hard it was thrown.
(() => {
  // No two of a kind side by side.
  const prizes = [
    {kind:'gem',n:50,weight:16},{kind:'card',stars:1,weight:18},{kind:'gem',n:100,weight:9},{kind:'energy',n:10,weight:16},{kind:'card',stars:2,weight:12},
    {kind:'gem',n:150,weight:5},{kind:'item',tier:1,n:2,weight:14},{kind:'card',stars:3,weight:4},{kind:'gem',n:250,weight:2},{kind:'item',tier:2,n:1,weight:8}]
  // An item's tile tells only its tier; which one it is, any of that tier alike, shows when it is won. No tier the stages do not drop yet.
  const items = {
    1:[['bone','Xương Gặm'],['ball','Bóng Tennis'],['slipper','Dép Bị Gặm'],['','Bát Ăn'],['','Bánh Xương'],['','Chuông Nhỏ'],['','Dây Dắt'],['','Cành Cây']],
    2:[['frisbee','Đĩa Bay'],['boots','Ủng Đi Mưa'],['','Kính Bơi'],['','Còi'],['','Đèn Pin'],['','La Bàn'],['','Xúc Xích'],['','Mũ Lưỡi Trai']]}
  const cards = {1:['bone_slinger','Cún Liệng Xương'],2:['wizard_pup','Cún Phù Thủy'],3:['ground_slam','Cún Nện Đất']}
  const names = {gem:'Kim cương',energy:'Năng lượng'}
  const AdTurns = 5, Slot = 360/prizes.length, Bulbs = prizes.length*2, Face = 202, Seat = 150, Line = '#291831'
  const page = document.querySelector('.wheel'), round = page.querySelector('.round'), won = page.querySelector('.won')
  const button = page.querySelector('.spin'), force = document.querySelector('nav select'), purse = {gem:85,energy:48}
  const number = n => n.toLocaleString('vi-VN')
  const put = (id,n) => page.querySelector(`.cur img[src="icons/${id}.svg"]`).parentElement.querySelector('.v').textContent = id==='energy' ? n+'/60' : number(n)
  let used = 0, angle = 0, busy = false, hold = null, knock = 0, tilt = 0, lean = 0, last = 0, swing = 0

  // ---- drawn once: after that only the disc turns, the tiles ride and the bone is knocked
  const at = (deg,r) => [r*Math.sin(deg*Math.PI/180),-r*Math.cos(deg*Math.PI/180)]
  const ring = (n,draw) => Array.from({length:n},(_,i) => draw(i)).join('')
  const [under,over] = round.querySelectorAll('svg')
  under.innerHTML = `
    <defs><linearGradient id="shine" x2="0" y2="1"><stop stop-color="#fff" stop-opacity=".38"/><stop offset=".5" stop-color="#fff" stop-opacity="0"/></linearGradient></defs>
    <circle r="231" cy="7" fill="${Line}"/>
    <circle r="229" fill="#3f8ff0" stroke="${Line}" stroke-width="5"/><circle r="226" fill="url(#shine)"/>
    <g class="turning"><circle r="${Face}" fill="#fff3d0"/>
      ${ring(prizes.length/2,i => `<path d="M0 0L${at((2*i-.5)*Slot,Face)}A${Face} ${Face} 0 0 1 ${at((2*i+.5)*Slot,Face)}Z" fill="#ffd587"/>`)}
      ${ring(prizes.length,i => `<path d="M0 0L${at((i+.5)*Slot,Face)}" stroke="#d99a4c" stroke-width="3"/>`)}
      ${ring(Bulbs,i => `<circle class="bulb" r="6.5" transform="translate(${at((i+.5)*360/Bulbs,215.5)})" stroke="${Line}" stroke-width="3"/>`)}
    </g>
    <circle r="${Face}" fill="none" stroke="${Line}" stroke-width="5"/>`
  over.innerHTML = `<circle class="dark" r="${Face}" fill="#241630"/>
    <g class="bone"><path d="M-7 -218C-7 -224 -8 -226 -13 -226A10.5 10.5 0 1 1 0 -238A10.5 10.5 0 1 1 13 -226C8 -226 7 -224 7 -218L7 -202C7 -196 8 -194 13 -194A10.5 10.5 0 1 1 0 -182A10.5 10.5 0 1 1 -13 -194C-8 -194 -7 -196 -7 -202Z" fill="#fff8e4" stroke="${Line}" stroke-width="5" stroke-linejoin="round"/></g>`
  const turning = under.querySelector('.turning'), bone = over.querySelector('.bone'), bulbs = [...under.querySelectorAll('.bulb')]
  const gifts = page.querySelector('.gifts')
  gifts.innerHTML = prizes.map(p => `<div class="prize ${p.kind} tier${p.tier || 0}">${p.kind==='item' ? '<b>?</b>' : `<img src="icons/${p.kind==='card' ? 'menu-cards' : p.kind}.svg" alt="">`}${
    p.kind==='card' ? `<span class="stars">${'<img src="icons/prize-star.svg" alt="">'.repeat(p.stars)}</span>` : p.n>1 ? `<span>${number(p.n)}</span>` : ''}</div>`).join('')
  const tiles = [...gifts.children]

  const mod = a => (a%360+360)%360
  function turnTo(next) {
    const step = 360/Bulbs, passed = Math.floor(next/step+.5)-Math.floor(angle/step+.5)
    if (passed) knock = -Math.sign(passed)*Math.min(24,10+Math.abs(next-angle)*2)
    angle = next
  }
  // Every frame: the tiles hang from their seats, so they lag behind as the wheel gathers speed and swing on as it stops.
  requestAnimationFrame(function frame(now) {
    const dt = Math.min(.05,(now-(frame.was ?? now))/1000) || .016
    frame.was = now
    const pace = (angle-last)/dt
    last = angle
    const want = Math.max(-16,Math.min(16,pace*.03))
    lean += ((want-tilt)*120-lean*9)*dt
    tilt += lean*dt
    turning.setAttribute('transform',`rotate(${angle})`)
    tiles.forEach((tile,i) => { const [x,y] = at(i*Slot+angle,Seat); tile.style.transform = `translate(${x}px,${y}px) rotate(${tilt.toFixed(2)}deg)` })
    swing = knock || swing*.8
    knock = 0
    bone.setAttribute('transform',`translate(0 -240) rotate(${swing.toFixed(2)}) scale(.8) translate(0 232)`)
    const beat = page.classList.contains('showing') ? Math.floor(now/140) : Math.floor(now/900)
    bulbs.forEach((b,i) => b.classList.toggle('lit',(i+beat)%2===0))
    requestAnimationFrame(frame)
  })

  // ---- the button: free first, then the turns for an ad, then when they come back
  const left = () => 1+AdTurns-used
  function dress() {
    button.className = 'spin'+(busy ? ' down' : !left() ? ' none' : used ? '' : ' free')
    button.disabled = busy || !left()
    if (busy) return
    if (!used) button.innerHTML = 'Quay<small>miễn phí</small>'
    else if (left()) button.innerHTML = `Quay<small><i class="video"></i>${left()}/${AdTurns}</small>`
    else {
      const now = new Date(), s = Math.floor((new Date(now.getFullYear(),now.getMonth(),now.getDate()+1)-now)/1000)
      button.innerHTML = '<small>Làm mới sau</small>'+[s/3600,s/60%60,s%60].map(n => String(Math.floor(n)).padStart(2,'0')).join(':')
    }
  }
  setInterval(() => { if (!left() && !busy) dress() },1000)

  const wait = ms => new Promise(done => setTimeout(done,ms))
  const during = (ms,step) => new Promise(done => { const start = performance.now(); requestAnimationFrame(function go(now) { const p = Math.min(1,Math.max(0,(now-start)/ms)); step(p); p<1 ? requestAnimationFrame(go) : done() }) })
  async function ask() {
    if (busy || !left()) return
    busy = true
    dress()
    if (used) {
      const advert = document.createElement('div')
      advert.className = 'abs advert'
      advert.textContent = 'Quảng cáo mẫu'
      page.append(advert)
      await wait(1200)
      advert.remove()
    }
    // Pressed, it draws back a little before it goes.
    const from = angle
    await during(300,p => turnTo(from-9*Math.sin(p*Math.PI/2)))
    await spin(1)
  }

  async function spin(way) {
    busy = true
    dress()
    let roll = Math.random()*prizes.reduce((sum,p) => sum+p.weight,0)
    const index = force.value==='' ? prizes.findIndex(p => (roll -= p.weight)<0) : +force.value
    used++
    // It runs down a little off the tile's middle, then settles there: which one it is, is never in doubt.
    const off = (Math.random()-.5)*.44*Slot, from = angle, far = way*(4*360+mod(way*(-index*Slot+off-from)))
    await during(4800,p => turnTo(from+far*(1-(1-p)**3.1)))
    await during(320,p => turnTo(from+far-off*(1-(1-p)**2)))
    await wait(120)
    await show(prizes[index],tiles[index])
    busy = false
    dress()
  }

  // The tile comes down to the middle, stays to be seen (a tap hurries it), and goes to where it is kept.
  async function show(prize,from) {
    const card = cards[prize.stars], [icon,item] = prize.tier ? items[prize.tier][Math.floor(Math.random()*items[prize.tier].length)] : [prize.kind]
    const picture = card ? 'img/'+card[0]+'.png' : icon && 'icons/'+icon+'.svg'
    won.innerHTML = `<div class="rays"></div><div class="prize ${card ? 'shard' : prize.kind} tier${prize.tier || 0}">${picture ? `<img src="${picture}" alt="">` : `<em>${item}</em>`}${prize.n>1 ? `<span>${number(prize.n)}</span>` : ''}</div><strong>${card ? 'Mảnh '+card[1] : picture ? item || names[prize.kind] : ''}</strong>`
    won.hidden = false
    from.style.visibility = 'hidden'
    page.classList.add('showing')
    const tile = won.querySelector('.prize')
    tile.animate([{transform:`translateY(${-Seat+17}px) scale(.53)`},{transform:`translateY(${-Seat-12}px) scale(.62)`,offset:.3},{transform:'scale(1.1)',offset:.8},{transform:'scale(1)'}],{duration:560,easing:'ease-out'})
    won.querySelector('strong').animate([{opacity:0},{opacity:0,offset:.7},{opacity:1}],640)
    await Promise.race([wait(1900),new Promise(done => setTimeout(() => page.addEventListener('pointerdown',done,{once:true}),450))])
    // Cards and items are kept behind the menu.
    const kept = names[prize.kind], to = kept ? page.querySelector(`.cur img[src="icons/${prize.kind}.svg"]`) : page.querySelector('.b.menu')
    const flying = kept ? 6 : 1
    for (let i=0;i<flying;i++) flyPrize(page,card ? 'menu-cards' : icon || 'menu-bag',tile,to,{delay:i*70,size:kept ? 42 : 66})
    won.hidden = true
    from.style.visibility = ''
    page.classList.remove('showing')
    await wait(520)
    if (!kept) return
    const was = purse[prize.kind]
    purse[prize.kind] += prize.n
    for (let i=1;i<=flying;i++) { put(prize.kind,Math.round(was+prize.n*i/flying)); await wait(70) }
  }

  // ---- thrown by hand: with the free turn it follows the finger and a throw spins it; without one it only gives a little and comes back
  const bearing = e => { const r = round.getBoundingClientRect(); return Math.atan2(e.clientX-r.left-r.width/2,r.top+r.height/2-e.clientY)*180/Math.PI }
  round.onpointerdown = e => {
    if (busy || e.target.closest('.spin')) return
    round.setPointerCapture(e.pointerId)
    hold = {last:bearing(e),from:angle,pull:0,speed:0,time:e.timeStamp}
  }
  round.onpointermove = e => {
    if (!hold) return
    const now = bearing(e), step = mod(now-hold.last+180)-180, dt = Math.max(1,e.timeStamp-hold.time)
    hold.speed = hold.speed*.6+step/dt*1000*.4
    hold.last = now
    hold.time = e.timeStamp
    hold.pull += step
    turnTo(hold.from+(used ? 11*Math.tanh(hold.pull/50) : hold.pull))
  }
  round.onpointerup = round.onpointercancel = e => {
    if (!hold) return
    const {from,speed} = hold, idle = e.timeStamp-hold.time>90
    hold = null
    if (!used && !idle && Math.abs(speed)>140) { spin(Math.sign(speed)); return }
    // Let go gently it comes to rest with a tile at the top.
    const now = angle, rest = used ? from : Math.round(angle/Slot)*Slot
    during(260,p => { if (!hold && !busy) turnTo(now+(rest-now)*(1-(1-p)**2)) })
  }

  button.onclick = ask
  page.querySelector('.cornerback').onclick = () => goPage('back')
  force.innerHTML = '<option value="">Trúng ngẫu nhiên</option>'+prizes.map((p,i) => `<option value="${i}">${p.kind==='card' ? 'Mảnh '+p.stars+' sao' : p.tier ? 'Đồ bậc '+p.tier : p.n+' '+names[p.kind]}</option>`).join('')
  document.querySelector('nav').onclick = e => { if (e.target.dataset.used && !busy) { used = +e.target.dataset.used; dress() } }
  dress()
})()
