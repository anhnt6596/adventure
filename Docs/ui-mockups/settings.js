// The settings popup (the lobby's avatar opens it) and the pause popup (combat). One list of settings feeds both.
// settings.lobby(stage) and settings.pause(stage, {first, resume, leave, again}) put one up; settings.english(bool) sets the language shown.
const settings = (() => {
  const sheet = document.createElement('link')
  sheet.rel = 'stylesheet'
  sheet.href = 'settings.css'
  document.head.append(sheet)
  const state = Object.assign({music:true,sounds:true,camera:false,high:true,english:false},JSON.parse(localStorage.demoSettings||'{}'))
  const text = (vi,en) => state.english ? en : vi
  const make = (tag,cls,parent,words) => {
    const e = document.createElement(tag)
    if (cls) e.className = cls
    if (words!=null) e.textContent = words
    parent?.append(e)
    return e
  }
  const changed = () => {
    localStorage.demoSettings = JSON.stringify(state)
    document.dispatchEvent(new CustomEvent('settings-changed',{detail:{...state}}))
  }
  function row(parent,icon,name,control) {
    const r = make('div','set-row',parent)
    make('img','',r).src = 'icons/set-'+icon+'.svg'
    r.firstChild.alt = ''
    make('span','',r,name)
    control.setAttribute('aria-label',name)
    r.append(control)
  }
  function toggle(key) {
    const b = make('button','switch')
    b.type = 'button'
    b.setAttribute('role','switch')
    make('i','',b)
    const word = make('b','',b)
    const show = () => { b.setAttribute('aria-checked',state[key]); word.textContent = state[key] ? text('Bật','On') : text('Tắt','Off') }
    b.onclick = () => { state[key] = !state[key]; show(); changed() }
    show()
    return b
  }
  function pick(key,options,after) {
    const box = make('div','pick')
    box.setAttribute('role','radiogroup')
    const show = () => [...box.children].forEach((b,i) => b.setAttribute('aria-checked',options[i][0]===state[key]))
    for (const [value,label] of options) {
      const b = make('button','',box,label)
      b.type = 'button'
      b.setAttribute('role','radio')
      b.onclick = () => { state[key] = value; show(); changed(); after?.() }
    }
    show()
    return box
  }
  function open(stage,title,width,close) {
    stage.querySelector(':scope>.set-dim')?.remove()
    const dim = make('div','set-dim',stage)
    const pop = make('div','pop',dim)
    pop.style.setProperty('--w',width+'px')
    pop.setAttribute('role','dialog')
    pop.setAttribute('aria-label',title)
    make('div','titlebar',pop,title)
    if (close) {
      const x = make('button','xbtn',pop,'X')
      x.type = 'button'
      x.setAttribute('aria-label',text('Đóng','Close'))
      x.onclick = () => { dim.remove(); close() }
    }
    return {dim,body:make('div','inner',pop)}
  }
  function button(parent,label,cls,click) {
    const b = make('button','btn '+cls,parent,label)
    b.type = 'button'
    b.onclick = click
  }
  const camera = () => text('Camera theo chiêu','Camera follows skills')
  const quality = () => pick('high',[[true,text('Cao','High')],[false,text('Thấp','Low')]])

  function lobby(stage,close = () => {}) {
    const {body} = open(stage,text('Cài đặt','Settings'),640,close)
    const two = make('div','set-two',body)
    const me = make('div','set-me',two)
    make('div','',make('div','rim',me))
    make('div','nm',me,'CÚN VÀNG')
    make('div','lv',me,'LV 12')
    const xp = make('div','xp',me)
    make('i','',xp)
    make('span','',xp,'1240/2000')
    const rows = make('div','set-rows',two)
    row(rows,'music',text('Nhạc','Music'),toggle('music'))
    row(rows,'sound',text('Hiệu ứng','Sound effects'),toggle('sounds'))
    row(rows,'camera',camera(),toggle('camera'))
    row(rows,'graphics',text('Đồ họa','Graphics'),quality())
    row(rows,'language',text('Ngôn ngữ','Language'),pick('english',[[false,'Tiếng Việt'],[true,'English']],() => lobby(stage,close)))
  }
  function pause(stage,{first = false,resume,leave,again}) {   // titled by where the player is
    const {dim,body} = open(stage,first ? text('Cài đặt','Settings') : text('Bến Cá · Màn 5','Fish Pier · Stage 5'),510,resume)
    const rows = make('div','set-rows',body)
    const pair = make('div','set-pair',rows)
    row(pair,'music',text('Nhạc','Music'),toggle('music'))
    row(pair,'sound',text('Hiệu ứng','Sounds'),toggle('sounds'))
    row(rows,'camera',camera(),toggle('camera'))
    row(rows,'graphics',text('Đồ họa','Graphics'),quality())
    if (first) return   // the game's first battle is neither left nor begun again
    const acts = make('div','set-acts',body)
    button(acts,text('Rời trận','Leave'),'blue',() => ask(stage,{resume,leave,again}))
    button(acts,text('Chơi lại','Restart'),'',() => { dim.remove(); again() })
  }
  // Leaving is asked once more; staying goes back to the pause.
  function ask(stage,on) {
    const {dim,body} = open(stage,text('Rời trận?','Leave the battle?'),440)
    make('p','set-note',body,text('Bỏ giữa chừng thì không có quà. Năng lượng vẫn còn nguyên.','Leave now and you get nothing. No energy is spent.'))
    const acts = make('div','set-acts',body)
    button(acts,text('Rời trận','Leave'),'blue',() => { dim.remove(); on.leave() })
    button(acts,text('Ở lại','Stay'),'',() => pause(stage,on))
  }
  return {lobby,pause,english(value) { state.english = value },get isEnglish() { return state.english }}
})()
