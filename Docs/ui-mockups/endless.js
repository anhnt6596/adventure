// Truy Quét: a ring of ten rounds for every chapter finished, on the chapter's own island, in its own light. One wide button a ring, its chapter's map scene
// standing still in the middle, its buttons at the right. Every ring has its own turns a day; one cleared to the top can be skipped. ?turns=1 starts in the demo's second turn state.
(() => {
  const {chapters,items} = stageData
  const root = document.querySelector('main')
  const nav = document.querySelector('nav')
  const Rounds = 10
  const icon = id => `<img src="icons/${id}.svg" alt="">`
  const toast = message => showToast(root,message)
  const wallet = {gems:185}

  // best: rounds cleared so far; shut: its chapter not finished yet.
  const rings = [
    {c:0,best:10},
    {c:1,best:6},
    {c:2,best:0},
    {c:3,shut:true}
  ]
  for (const ring of rings) ring.turns = {free:2,ads:2}
  const turnStates = {'Còn lượt':{free:2,ads:2},'Hết lượt, còn QC':{free:0,ads:2},'Hết hẳn':{free:0,ads:0}}

  const shards = ['bone_slinger','reel_pup','wizard_pup','bone_basher']
  const drawn = ['bone','ball','slipper','bowl','frisbee','boots']
  // A round's prizes: the full ones the first time it is cleared, one shard or one item once it has been.
  function prizesOf(ring,r) {
    const shard = n => `<div class="prize shard"><img src="img/${shards[(ring.c+r)%shards.length]}.png" alt="">${n>1?`<span>${n}</span>`:''}</div>`
    const item = n => itemTile(drawn[(ring.c*3+r)%drawn.length],n>1?n:'')
    if (r<ring.best) return r%2 ? item(1) : shard(1)
    return `<div class="prize gem">${icon('gem')}<span>${10+5*r}</span></div>${shard(1+Math.floor(r/4))}${item(1+Math.floor(r/6))}`
  }

  // The chapter's map scene, still: sky, clouds, islands and sea, without the rail and the wheel. Each its own ids, so that one board's light is not another's.
  let made = 0
  function scene(c) {
    const k = ++made
    const art = stageWheel.art.deck(664,700,0,481).replace(/id="([\w-]+)"/g,`id="$1-${k}"`).replace(/url\(#([\w-]+)\)/g,`url(#$1-${k})`)
    return `<div class="view"><svg data-light="${c}" viewBox="-36 40 1400 330" preserveAspectRatio="xMidYMax slice" aria-hidden="true">${art}</svg></div>`
  }

  const name = c => chapters[c][0]

  // The buttons say what a tap does and the ring's turns left: free, after an ad, or when turns come again. A ring cleared to the top has Skip beside Battle,
  // which takes a turn the same way and gives the prizes at once.
  // The energy popup's ad mark: a play triangle on a white screen.
  const adIcon = '<svg class="ad" viewBox="0 0 32 26" aria-hidden="true"><rect x="2" y="2" width="28" height="22" rx="5" fill="white" stroke="#203665" stroke-width="2.5"/><path fill="#2a62c0" d="M12 7v12l10-6Z"/></svg>'
  function actions(ring) {
    const {free,ads} = ring.turns, done = ring.best>=Rounds
    if (!free && !ads) return `<button class="b dull wait">Làm mới sau 05:12:33</button>`
    const kind = free ? '' : 'blue', ad = free ? '' : adIcon, left = `${free || ads}/2`
    return `${done ? `<button class="b blue skip" data-skip>${ad}Bỏ qua</button>` : ''}<button class="b ${kind} fight" data-fight>${ad}Đánh ${left}</button>`
  }
  function spend(ring) {
    if (ring.turns.free) ring.turns.free--
    else if (ring.turns.ads) { ring.turns.ads--; toast('Xem quảng cáo xong') }
    else { toast('Hết lượt hôm nay'); return false }
    return true
  }

  function ringRow(ring,i) {
    const {c} = ring
    const crest = `<div class="crest"><div>${stageWheel.stampIcon(c)}<div class="crest-text">
      <h3>${name(c)}</h3>${ring.shut?'':`<span class="count ${ring.best>=Rounds?'all':''}">${ring.best}/${Rounds}</span>`}
      </div></div></div>`
    const side = ring.shut
      ? `<div class="loot"><div>${icon('lock')}<b>Xong chương ${c+1}<br>để mở</b></div></div>`
      : `<div class="loot ${ring.best>=Rounds?'done':''}"><div>${ring.best>=Rounds ? '<span class="seal">Hoàn thành</span>' : `<div class="row"><b>Next</b>${prizesOf(ring,ring.best)}</div>`}
        <div class="acts">${actions(ring)}</div></div></div>`
    return `<div class="hunt ${ring.shut?'shut':''}" data-ring="${i}" style="--c:${stageWheel.art.colors[c]}">${crest}${scene(c)}${side}</div>`
  }

  function draw() {
    const scrolled = root.querySelector('.hunts')?.scrollTop || 0
    root.innerHTML = `<div class="hunts">${rings.map(ringRow).join('')}</div>
      <button class="cornerback" aria-label="Quay lại">${icon('back')}</button>
      <header><h1>Truy Quét</h1><div class="map-wallet"><button>${icon('gem')}${wallet.gems}<b>+</b></button></div>
        <button class="b blue menu" aria-label="Menu"><i></i><i></i><i></i></button></header>`
    for (const board of root.querySelectorAll('[data-light]')) stageWheel.light(board,+board.dataset.light)
    const list = root.querySelector('.hunts')
    list.scrollTop = scrolled
    enableDragScroll(list)
  }

  // What a skip gives, all at once: as much as winning the ten rounds again.
  function skipped(ring) {
    const {layer,close} = openSheet(root,{
      name:'loot-sheet',title:'Bỏ qua',
      body:`<div class="sheet-body"><div class="prizes">
        <div class="prize shard"><img src="img/${shards[ring.c%shards.length]}.png" alt=""><span>5</span></div>
        ${itemTile(drawn[ring.c*3%drawn.length],3)}${itemTile(drawn[(ring.c*3+1)%drawn.length],2)}</div>
        <button class="b">OK</button></div>`
    })
    layer.querySelector('.b').onclick = event => { event.stopPropagation(); close() }
  }

  root.addEventListener('click',event => {
    const row = event.target.closest('[data-ring]')
    if (!row) return
    const ring = rings[+row.dataset.ring]
    if (ring.shut) return toast(`Xong chương ${ring.c+1} để mở vòng này`)
    const skip = event.target.closest('[data-skip]')
    if (event.target.closest('.wait')) return toast('Hết lượt hôm nay')
    if (!skip && !event.target.closest('[data-fight]')) return
    if (!spend(ring)) return
    draw()
    if (skip) skipped(ring)
    else toast(`Vào trận: ${name(ring.c)}, từ round 1`)
  })

  // The demo's own buttons, above the screen.
  nav.innerHTML = Object.keys(turnStates).map(label => `<button data-turns="${label}">${label}</button>`).join('')
  nav.addEventListener('click',event => {
    const pick = event.target.closest('[data-turns]')
    if (!pick) return
    for (const ring of rings) Object.assign(ring.turns,turnStates[pick.dataset.turns])
    nav.querySelectorAll('button').forEach(b => b.setAttribute('aria-pressed',b===pick))
    draw()
  })
  nav.querySelector('button').setAttribute('aria-pressed','true')

  draw()
  openPage(root)
  const query = new URLSearchParams(location.search)
  if (query.get('turns')) nav.querySelectorAll('button')[+query.get('turns')]?.click()
})()
