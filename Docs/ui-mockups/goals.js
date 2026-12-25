(() => {
  const daily = document.documentElement.dataset.page === 'quests'
  const quests = [
    ['sea-chart','Đăng nhập','Log in',1,1,100,0],
    ['menu-chest','Mở 1 rương','Open 1 chest',1,1,0,5],
    ['menu-wheel','Quay vòng quay 1 lần','Spin the wheel',1,1,100,0],
    ['battle','Tham gia 3 trận','Play 3 battles',2,3,180,0],
    ['menu-trophy','Thắng 1 trận','Win 1 battle',1,1,200,5],
    ['goal-cat','Hạ 30 mèo','Defeat 30 cats',24,30,150,0],
    ['menu-cards','Dùng 20 thẻ','Play 20 cards',18,20,100,0],
    ['battle','Hoàn thành 2 trận với đô đốc','Finish 2 battles with an admiral',2,2,150,0]
  ]
  const gems = [5,10,20,30,50,80,100,150,200,300,500,800,1000,1500,2000,2500,3000,4000,5000,6000]
  const groups = [
    {name:['Hành trình','Journey'], goals:[
      ['menu-trophy','Đạt cấp người chơi {n}','Reach player level {n}',12,[5,10,15,20,25,30,40,50,60,80,100],1],
      ['sea-chart','Vượt {n} màn','Clear {n} stages',12,[5,10,15,20,25,30,35,40,45,50,55,60,65,70,75,80,85,90,95,100]],
      ['sea-chart','Đăng nhập {n} ngày','Log in on {n} days',11,[3,7,14,30,60,100,200,365]],
      ['menu-quest','Xong {n} nhiệm vụ ngày','Complete {n} daily quests',57,[10,30,60,100,300,500,1000]],
      ['menu-wheel','Quay vòng quay {n} lần','Spin the wheel {n} times',13,[5,10,25,50,100,200]],
      ['menu-chest','Mở {n} rương','Open {n} chests',26,[5,20,50,100,200,500]]
    ]},
    {name:['Bộ sưu tập','Collection'], goals:[
      ['menu-cards','Sở hữu {n} thẻ khác nhau','Own {n} distinct cards',14,[5,10,20,25],1],
      ['menu-trophy','Sở hữu {n} đô đốc','Own {n} admirals',2,[1,2,3]],
      ['menu-cards','Sở hữu {n} thẻ lính','Own {n} troop cards',6,[3,5,8,10]],
      ['menu-cards','Sở hữu {n} thẻ phép','Own {n} spell cards',4,[2,4,6,8]],
      ['menu-chest','Thu thập {n} loại đồ','Collect {n} item types',12,[5,10,15,20,25,30]],
      ['coin','Kiếm {n} xu','Earn {n} coins',8700,[1000,5000,10000,50000,100000,500000]]
    ]},
    {name:['Chiến đấu','Battles'], goals:[
      ['goal-cat','Hạ {n} mèo','Defeat {n} cats',537,[10,50,100,500,1000,5000,10000,50000,100000,500000,1000000,5000000,10000000],1],
      ['battle','Tham gia {n} trận','Play {n} battles',66,[5,20,50,100,200,500,1000]],
      ['menu-trophy','Thắng {n} trận','Win {n} battles',42,[10,50,100,500,1000,5000]],
      ['menu-cards','Dùng {n} thẻ','Play {n} cards',623,[50,100,500,1000,5000,10000]],
      ['battle','Thắng liên tiếp {n} trận','Win {n} battles in a row',4,[3,5,10,15,20]],
      ['menu-trophy','Thắng với {n} đô đốc','Win with {n} admirals',1,[1,2,3]]
    ]},
    {name:['Nâng cấp','Upgrades'], goals:[
      ['menu-cards','Nâng cấp thẻ {n} lần','Upgrade cards {n} times',22,[5,20,50,100,200],1],
      ['menu-trophy','Nâng sao {n} lần','Rank up {n} times',7,[1,5,10,25,50,100]],
      ['menu-chest','Chế tạo {n} món đồ','Craft {n} items',19,[5,10,20,50,100,200]],
      ['menu-cards','Thăng bậc thẻ {n} lần','Promote cards {n} times',4,[1,5,10,25,50]],
      ['menu-cards','Có {n} thẻ đạt cấp 5','Get {n} cards to level 5',3,[1,3,5,10,15,20]],
      ['menu-cards','Có {n} thẻ đạt cấp 10','Get {n} cards to level 10',0,[1,3,5,10,15,20]]
    ]}
  ]
  const achievements = groups.flatMap(group => group.goals)
  let category = null
  const seed = () => ({
    coins:1250,gems:85,claimed:[0,2],
    tiers:achievements.map(([, , ,progress,targets,unclaimed=0]) =>
      targets.filter(target => progress >= target).length - unclaimed)
  })
  let state = seed()
  let english = false
  const label = (vi,en) => english ? en : vi
  const number = value => value.toLocaleString(label('vi-VN','en-US'))
  const image = (icon,alt='') => `<img src="icons/${icon}.svg" alt="${alt}">`
  const titleIcon = daily ? 'menu-quest' : 'menu-trophy'
  document.body.innerHTML = `
    <h2>${document.title}<button class="detail-language">English</button><button class="reset-demo">Đặt lại demo</button></h2>
    <main class="stage">
      <header><h1>${image(titleIcon)}<span></span></h1>
        <div class="pill">${image('energy')}48/60</div>
        <div class="pill">${image('coin')}<span id="coins"></span></div>
        <div class="pill">${image('gem')}<span id="gems"></span></div>
        <button class="b menu" aria-label="Menu"><i></i><i></i><i></i></button>
      </header>
      <div class="summary"><strong></strong><div></div><span></span></div>
      ${daily?'':'<nav class="categories"></nav>'}
      <section class="${daily?'dailies':'milestones'}"></section>
      <button class="cornerback">${image('back')}</button>
    </main>`
  const find = selector => document.querySelector(selector)
  enableDragScroll(find('section'))
  const ready = (goal,index) => goal[3] >= (daily ? goal[4] : goal[4][state.tiers[index]])
  const finished = (goal,index) => daily ? state.claimed.includes(index) : state.tiers[index] >= goal[4].length
  const prizes = (coins,diamonds) => [
    coins ? image('coin',label('Xu','Coins'))+number(coins) : '',
    diamonds ? image('gem',label('Ngọc','Gems'))+number(diamonds) : ''
  ].join('')
  function claim(index,row) {
    const goal = (daily ? quests : achievements)[index]
    if (finished(goal,index) || !ready(goal,index)) return
    const coins = daily ? goal[5] : 0
    const diamonds = daily ? goal[6] : gems[state.tiers[index]]
    if (daily) state.claimed.push(index)
    else state.tiers[index]++
    state.coins += coins
    state.gems += diamonds
    // From the row to the count; the row is drawn again as it is claimed, so its pictures are read first.
    const from = [...row.querySelectorAll('.loot img')].map(img => { const r = img.getBoundingClientRect(); return {x:r.x+r.width/2,y:r.y+r.height/2} })
    render()
    document.dispatchEvent(new CustomEvent('goals-updated',{detail:state}))
    if (coins) for (let i=0;i<5;i++) flyPrize(find('.stage'),'coin',from[0],find('#coins').parentElement,{delay:60*i})
    if (diamonds) flyPrize(find('.stage'),'gem',from.at(-1),find('#gems').parentElement,{delay:coins?70:0})
  }
  function countdown() {
    const now = new Date()
    const seconds = 86400 - now.getHours()*3600 - now.getMinutes()*60 - now.getSeconds()
    const clock = [Math.floor(seconds/3600),Math.floor(seconds/60)%60,seconds%60].map(value => String(value).padStart(2,'0')).join(':')
    find('.summary span').textContent = label('Làm mới sau ','Resets in ')+clock
  }
  function render() {
    const goals = daily ? quests : achievements
    document.documentElement.lang = english ? 'en' : 'vi'
    find('h1 span').textContent = daily ? label('Nhiệm vụ ngày','Daily quests') : label('Thành tựu','Achievements')
    find('.cornerback').ariaLabel = label('Quay lại','Back')
    find('#coins').textContent = number(state.coins)
    find('#gems').textContent = number(state.gems)
    if (daily) {
      const completed = quests.filter(quest => quest[3] >= quest[4]).length
      find('.summary strong').textContent = label('Hoàn thành ','Completed ')+completed+'/'+quests.length
      countdown()
    } else {
      find('.summary strong').textContent = label('Thành tích trọn đời','Lifetime records')
      const available = achievements.filter(ready).length
      find('.summary span').textContent = available ? label('Có thể nhận ','Ready to claim ')+available : label('Đã nhận hết thưởng','All rewards claimed')
      const tabs = find('.categories')
      tabs.replaceChildren()
      for (const group of [null,...groups]) {
        const tab = document.createElement('button')
        tab.textContent = group ? label(...group.name) : label('Tất cả','All')
        tab.setAttribute('aria-pressed',String(group === category))
        if (group && achievements.some((goal,index) => group.goals.includes(goal) && ready(goal,index))) tab.className = 'notice'
        tab.onclick = () => {
          category = group
          find('section').scrollTop = 0
          render()
        }
        tabs.append(tab)
      }
    }
    const list = find('section')
    list.replaceChildren()
    goals.forEach((goal,index) => {
      if (!daily && category && !category.goals.includes(goal)) return
      const done = finished(goal,index)
      const active = !done && ready(goal,index)
      const tier = state.tiers[index]
      if (!daily && done) return
      const target = daily ? goal[4] : goal[4][tier]
      const progress = Math.min(goal[3],target)
      const title = label(goal[1],goal[2]).replace('{n}',number(target))
      const row = document.createElement('article')
      row.className = done ? 'received' : active ? 'ready' : 'pending'
      row.innerHTML = `
        <div class="emblem">${image(goal[0])}${daily || !tier?'':`<span>${tier}</span>`}</div>
        <div class="objective">
          <h3>${title}</h3>
          <div class="meter"><div style="width:${100*progress/target}%"></div><span>${number(progress)} / ${number(target)}</span></div>
        </div>
        <div class="loot">${done?'':prizes(daily?goal[5]:0,daily?goal[6]:gems[tier])}</div>
        ${active?`<button class="b claim" aria-label="${label('Nhận','Claim')} · ${title}">${label('Nhận','Claim')}</button>`:
          done?`<div class="check">✓ ${label('Đã nhận','Claimed')}</div>`:''}`
      row.querySelector('button')?.addEventListener('click',() => claim(index,row))
      list.append(row)
    })
    state.quests = quests.some((quest,index) => quest[3]>=quest[4] && !state.claimed.includes(index))
    state.achievements = achievements.some((goal,index) => goal[3]>=goal[4][state.tiers[index]])
  }
  find('.detail-language').onclick = event => {
    english = !english
    event.target.textContent = label('English','Tiếng Việt')
    render()
  }
  find('.reset-demo').onclick = () => {
    state = seed()
    find('section').scrollTop = 0
    render()
    document.dispatchEvent(new CustomEvent('goals-updated',{detail:state}))
  }
  window.addEventListener('message',event => {
    if (event.source !== parent || !event.data?.goals) return
    state = event.data.goals
    render()
  })
  render()
  if (daily) setInterval(countdown,1000)
})()
