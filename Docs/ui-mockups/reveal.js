(() => {
  const scenes = document.body.dataset.scenes.split(' ')
  const labels = {
    unlock:['Mở khóa','Unlock'],promote:['Lên màu','Promote'],rank:['Lên sao','Rank up'],
    victory:['Chiến thắng','Victory'],defeat:['Thất bại','Defeat']
  }
  const query = new URLSearchParams(location.search)
  let scene = scenes.includes(query.get('scene')) ? query.get('scene') : scenes[0]
  let english = false
  let stars = 3
  let first = true
  let energy = 48
  const maximum = 71
  let cost = 6
  const tips = {
    gear:['Lắp đồ','Equip'],
    level:['Nâng cấp','Level up'],
    rank:['Nâng sao','Rank up'],
    promote:['Thăng bậc','Promote']
  }
  let tip = 'gear'
  const text = (vi,en) => english ? en : vi
  const icon = (id,alt='') => `<img src="icons/${id}.svg" alt="${alt}">`
  const portrait = (id,name,grade,color) => `
    <div class="portrait" style="--grade:${color}">
      <img src="img/${id}.png" alt="${name}"><span>${grade}</span>
    </div>`
  const starRow = count => `<div class="prize-stars" role="img" aria-label="${count} ${text('sao','stars')}">${Array.from({length:3},(_,index)=>
    `<span class="star-slot" style="--n:${index}">
      <img alt="" src="icons/prize-star.svg" class="star-base">
      ${index<count?'<img alt="" src="icons/prize-star.svg" class="earned">':''}
    </span>`).join('')}</div>`
  const rankDots = count => `<div class="rank-dots" aria-label="${count} ${text('sao','stars')}">${Array.from({length:count},(_,index) =>
    `<i class="earned" style="--n:${index}"></i>`).join('')}</div>`
  const banner = title => `<div class="ribbon"><i></i><h1>${title}</h1><i></i></div>`
  const stageId = () => cost===10 ? '2-9' : '2-6'
  const next = () => `<button class="continue">${text('Chạm để tiếp tục','Tap to continue')}</button>`
  const prizes = rewards => `<div class="prizes">${rewards.map(([id,amount])=>
    `<div class="prize ${id==='bone'?'item':id}">${id==='xp'?'<strong>XP</strong>':icon(id)}<span>${amount}</span></div>`).join('')}</div>`
  // next: a first win opened a stage, and the way on leads to it on the map. Any other win leads to the map too, by the map button.
  const resultActions = (won,next) => `
    <button class="energy-pill" aria-label="${text('Nạp năng lượng','Refill energy')}">${icon('energy')}<span class="energy-value"></span><b>+</b></button>
    <div class="result-actions">
    <button class="b blue home">${text('Về đảo','Home')}</button>
    ${won&&!next?`<button class="b blue to-map">${text('Bản đồ','Map')}</button>`:''}
    <button class="b ${next?'blue':'green'} replay">${text('Đánh lại','Replay')}
      <span>${icon('energy',text('Năng lượng','Energy'))}${cost}</span></button>
    ${next?`<button class="b green next">${text('Màn tiếp','Next')}${icon('arrow-right')}</button>`:''}
    </div>`
  function refreshEnergy() {
    stage.querySelector('.energy-value').textContent = energy+'/'+maximum
    stage.classList.toggle('short',energy<cost)
  }
  function popup(html) {
    const modal = document.createElement('dialog')
    modal.innerHTML = html
    stage.append(modal)
    modal.addEventListener('close',() => modal.remove())
    modal.addEventListener('click',event => {
      if (event.target === modal || event.target.closest('.close-result')) modal.close()
    })
    modal.showModal()
    return modal
  }
  function openRefill() {
    window.openEnergyPopup(stage, {energy,maximum,english}, value => {
      energy = value
      refreshEnergy()
      settings.lastElementChild.setAttribute('aria-pressed',String(energy<cost))
    })
  }
  function openTip() {
    const modal = popup(`<iframe title="${text('Thẻ chi tiết','Card details')}" width="960" height="540"
      src="card-detail.html?skin=${document.documentElement.dataset.skin}&tip=${tip}&lang=${english?'en':'vi'}&energy=${energy}&maximum=${maximum}"></iframe>`)
    modal.className = 'tip-popup'
  }
  window.addEventListener('message',event => {
    const modal = stage.querySelector('.tip-popup')
    if (modal && event.source === modal.querySelector('iframe').contentWindow && event.data?.closeTip) modal.close()
  })
  function content() {
    if (scene==='unlock') {
      const name = text('Tù Trưởng','Chieftain')
      return `${banner(text('Thẻ mới!','New card!'))}
        <div class="showcase">${portrait('admiral_chief',name,'W','#f8f7ed')}</div>
        <div class="identity"><small>${text('Đô đốc','Admiral')}</small><h2>${name}</h2>${rankDots(2)}</div>${next()}`
    }
    if (scene==='promote') {
      const name = text('Cún Nện Đất','Ground Pounder')
      return `${banner(text('Thăng bậc!','Promoted!'))}
        <div class="showcase">
          <div class="portrait">
            <img src="img/ground_slam.png" alt="${name}">
            <span>B</span><span class="old-grade" aria-hidden="true">G1</span>
          </div>
        </div>
        <div class="identity"><h2>${name}</h2>
        <small>${text('Xanh lá +1 → Xanh dương','Green +1 → Blue')}</small></div>${next()}`
    }
    if (scene==='rank') {
      const name = text('Cún Phang Xương','Bone Basher')
      return `${banner(text('Nâng sao!','Rank up!'))}
        <div class="showcase">${portrait('bone_basher',name,'B1','#55baff')}</div>
        <div class="identity">${rankDots(4)}<h2>${name}</h2></div>${next()}`
    }
    if (scene==='victory') return `
      ${starRow(stars)}${banner(text('Chiến thắng!','Victory!'))}
      <div class="stage-name">${stageId()}${first?text(' · Thắng lần đầu',' · First win'):''}</div>
      ${prizes(first?[['coin',500],['gem',30],['xp',100],['bone',1]]:[['coin',100],['xp',20],['bone',1]])}
      ${resultActions(true,first)}`
    const boss = cost===10
    return `${boss ? icon('adrift')+banner(text('Thất bại','Defeat'))+`<div class="stage-name">${stageId()}</div>`
      : '<img class="lost-admiral" src="img/stand-chief.png" alt="">'}
      ${prizes([['coin',30],['xp',30]])}
      <aside><img src="img/bone_basher.png" alt="">
        <strong>${text('Cún Phang Xương','Bone Basher')}</strong>
        <button class="b blue tip-action">${text(...tips[tip])}</button></aside>${resultActions(false)}`
  }
  document.body.innerHTML = '<nav></nav><main class="stage"></main><footer></footer>'
  const stage = document.querySelector('main')
  const nav = document.querySelector('nav')
  const settings = document.querySelector('footer')
  function control(parent,name,action,active) {
    const button = document.createElement('button')
    button.textContent = name
    if (active !== undefined) button.setAttribute('aria-pressed',String(active))
    button.onclick = action
    parent.append(button)
  }
  function play() {
    document.documentElement.lang = english ? 'en' : 'vi'
    nav.replaceChildren()
    for (const mode of scenes) control(nav,text(...labels[mode]),() => {scene=mode;play()},mode===scene)
    control(nav,text('Phát lại','Replay'),play)
    control(nav,english?'Tiếng Việt':'English',() => {english=!english;play()})
    settings.replaceChildren()
    if (scene==='victory') {
      for (const count of [1,2,3]) control(settings,count+text(' sao',count===1?' star':' stars'),() => {stars=count;play()},stars===count)
      control(settings,text('Thắng lần đầu','First win'),()=>{first=true;play()},first)
      control(settings,text('Thắng lại','Repeat win'),()=>{first=false;play()},!first)
    } else if (scene==='defeat') {
      for (const [key,label] of Object.entries(tips)) control(settings,text(...label),()=>{tip=key;play()},key===tip)
    }
    if (scene==='victory' || scene==='defeat') {
      control(settings,text('Màn thường','Normal'),()=>{cost=6;play()},cost===6)
      control(settings,text('Màn trùm','Boss'),()=>{cost=10;play()},cost===10)
      control(settings,text('Thiếu năng lượng','Low energy'),()=>{energy=energy<cost?48:3;play()},energy<cost)
    }
    stage.className = 'stage '+(scene==='unlock'?'new-card':scene)+(scene==='defeat'&&cost===6?' retreat':'')
    const sparks = Array.from({length:48},(_,index) =>
      `<i style="left:${(index*71)%99}%;top:${(index*37)%97}%;--delay:-${index%19/7}s;--size:${4+index%4*3}px"></i>`).join('')
    stage.innerHTML = `<div class="rays"></div><div class="sparks">${sparks}</div>${content()}`
    if (scene==='victory' || scene==='defeat') refreshEnergy()
    stage.setAttribute('aria-label',text(...labels[scene]))
  }
  function close(page,query='') {
    if (parent!==window) parent.postMessage({page,query},'*')
    else location.href = page+'.html?skin='+(document.documentElement.dataset.skin || 'c')+query
  }
  stage.onclick = event => {
    if (event.target.closest('.tip-action')) openTip()
    else if (event.target.closest('.energy-pill')) openRefill()
    else if (event.target.closest('.replay')) {
      if (energy<cost) return openRefill()
      scene = 'victory'
      energy -= cost
      first = false
      play()
    }
    else if (event.target.closest('.next')) close('stage-map','&new='+(cost===10?'chapter':'stage'))
    else if (event.target.closest('.to-map')) close('stage-map')
    else if (event.target.closest('.home')) close('lobby')
    else if (stage.querySelector('.continue')) close(scene==='unlock'?'deck':'card-detail')
  }
  play()
})()
