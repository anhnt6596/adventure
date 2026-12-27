(() => {
  if (!document.documentElement.dataset.skin) return
  const prices = [10,50,100]
  const dailyAds = 3
  const adReward = 30
  const newDay = () => ({day:new Date().toDateString(),ads:dailyAds,bought:0})
  let daily = newDay()
  let balance = 85
  let closeCurrent
  const icon = id => `<img src="icons/${id}.svg" alt="">`
  const bolt = icon('energy')
  const gem = icon('gem')
  window.openEnergyPopup = (stage,{energy,maximum,english=false,gems=balance},update) => {
    closeCurrent?.()
    balance = gems
    const text = (vi,en) => english ? en : vi
    const layer = document.createElement('div')
    layer.className = 'refill-overlay'
    const previous = document.activeElement
    const background = [...stage.children].filter(child => !child.inert)
    for (const child of background) child.inert = true
    const close = () => {
      for (const child of background) child.inert = false
      layer.remove()
      closeCurrent = null
      previous?.focus({preventScroll:true})
    }
    closeCurrent = close
    stage.append(layer)
    const find = selector => layer.querySelector(selector)
    layer.innerHTML = `
      <div class="refill-box" role="dialog" aria-modal="true" aria-labelledby="refill-title">
        <div class="refill-heading" id="refill-title">${text('Nạp năng lượng','Refill energy')}</div>
        <button class="sheet-close" aria-label="${text('Đóng','Close')}"></button>
        <div class="refill-content">
          <div class="refill-wallet" aria-live="polite">
            <div>${bolt}<span class="refill-energy"></span></div>
            <div><span class="refill-next">${text('+1 sau 3:24','+1 in 3:24')}</span></div>
          </div>
          <div class="refill-options">
            <div class="refill-option">
              <div class="refill-art">${bolt}</div>
              <div class="refill-reward">+${adReward} ${text('năng lượng','energy')}</div>
              <div class="refill-note"></div>
              <button class="refill-ad"><svg viewBox="0 0 32 26" aria-hidden="true"><rect x="2" y="2" width="28" height="22" rx="5" fill="white" stroke="#235637" stroke-width="2.5"/><path fill="#217642" d="M12 7v12l10-6Z"/></svg><span></span></button>
            </div>
            <div class="refill-option">
              <div class="refill-art">${bolt.repeat(3)}</div>
              <div class="refill-reward">${text('Nạp đầy','Full refill')}</div>
              <div class="refill-prices"></div>
              <button class="refill-buy">${gem}<span></span></button>
            </div>
          </div>
          <div class="refill-status" role="status"></div>
        </div>
      </div>`
    function updateDay() {
      if (daily.day !== new Date().toDateString()) daily = newDay()
    }
    const tier = () => Math.min(daily.bought,prices.length-1)
    function render() {
      updateDay()
      const full = energy >= maximum
      const price = prices[tier()]
      find('.refill-energy').textContent = energy+' / '+maximum
      find('.refill-next').style.visibility = full ? 'hidden' : ''
      find('.refill-note').textContent = text('Hôm nay còn '+daily.ads+'/'+dailyAds+' lượt',daily.ads+'/'+dailyAds+' left today')
      find('.refill-prices').innerHTML = prices.map((amount,index) =>
        `<span class="${index===tier()?'current':''}">${amount}</span>`).join('<i></i>')
      find('.refill-ad span').textContent = daily.ads ? text('Xem quảng cáo','Watch ad') : text('Hết lượt','No ads left')
      find('.refill-ad').disabled = full || !daily.ads
      find('.refill-buy span').textContent = price
      find('.refill-buy').disabled = full || balance < price
      find('.refill-status').textContent = full ? text('Năng lượng đã đầy','Energy full')
        : balance < price ? text('Thiếu '+(price-balance)+' kim cương', 'Need '+(price-balance)+' more gems')
        : text('Lượt xem và giá nạp đặt lại lúc 0 giờ','Ad views and prices reset at midnight')
      update(energy,balance)
    }
    find('.sheet-close').onclick = close
    layer.onclick = event => { if (event.target===layer) close() }
    layer.onkeydown = event => {
      if (event.key==='Escape') close()
      if (event.key==='Tab') {
        const buttons = [...layer.querySelectorAll('button:enabled')]
        const next = buttons.indexOf(document.activeElement)+(event.shiftKey?-1:1)
        buttons[(next+buttons.length)%buttons.length].focus()
        event.preventDefault()
      }
    }
    find('.refill-ad').onclick = () => {
      updateDay()
      if (!daily.ads || energy >= maximum) return
      daily.ads--
      energy += adReward
      render()
    }
    find('.refill-buy').onclick = () => {
      updateDay()
      const price = prices[tier()]
      if (balance < price || energy >= maximum) return
      balance -= price
      daily.bought++
      energy = maximum
      render()
    }
    render()
    find('.sheet-close').focus({preventScroll:true})
  }
  function init() {
    if (document.body.classList.contains('energy-preview')) {
      const stage = document.querySelector('.stage')
      const state = {energy:12,maximum:71,gems:185,english:false}
      function open() {
        window.openEnergyPopup(stage,state,(energy,gems) => {
          state.energy = energy
          state.gems = gems
          stage.querySelector('.energy-reopen span').textContent = energy+'/'+state.maximum
        })
      }
      stage.querySelector('.energy-reopen').onclick = open
      document.querySelector('nav').onclick = event => {
        const action = event.target.dataset.state
        if (!action) return
        if (action==='language') {
          state.english = !state.english
          document.documentElement.lang = state.english ? 'en' : 'vi'
          event.target.textContent = state.english ? 'Tiếng Việt' : 'English'
          const labels = state.english ? ['Open popup','Spend 40 ⚡','Low gems','New day'] : ['Mở popup','Dùng 40 ⚡','Thiếu kim cương','Ngày mới']
          labels.forEach((label,index) => document.querySelector('nav').children[index].textContent = label)
          document.querySelector('p').textContent = state.english
            ? 'Ads are simulated. Spend 40 energy to try another refill.'
            : 'Bản thử mô phỏng xem quảng cáo. Dùng 40 năng lượng để thử lần nạp tiếp theo.'
        }
        if (action==='spend') state.energy = Math.max(0,state.energy-40)
        if (action==='low') Object.assign(state,{gems:5,energy:3})
        if (action==='reset') {
          daily = newDay()
          Object.assign(state,{gems:185,energy:12})
        }
        open()
      }
      open()
      return
    }
    for (const trigger of document.querySelectorAll('.cur .pill:has(img[src="icons/energy.svg"]) .plus')) {
      const stage = trigger.closest('.stage')
      const value = trigger.parentElement.querySelector('.v')
      const gems = stage.querySelector('.cur .pill:has(img[src="icons/gem.svg"]) .v')
      if (!value || !gems) continue
      trigger.onclick = () => {
        const [energy,maximum] = value.textContent.split('/').map(Number)
        window.openEnergyPopup(stage,{energy,maximum,gems:Number(gems.textContent),english:stage.lang==='en'},(held,left) => {
          value.textContent = held+'/'+maximum
          gems.textContent = left
        })
      }
    }
  }
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded',init)
  else init()
})()
