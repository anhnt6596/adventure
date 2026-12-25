// The map's drawing: a stamp for each chapter, and a ship's wheel whose eight handles are the chapter's
// stages and whose hub is its boss. All of it is SVG, on a 960 x 481 board.
const stageWheel = (() => {
  const Line = '#352640'
  // One symbol a chapter, drawn in a 64 box round 0,0.
  const symbols = [
    `<path d="M-26 0Q-8-20 14-3L26-14V14L14 3Q-8 20-26 0Z" fill="#ffb553"/><circle cx="-13" cy="-3" r="2.500" fill="${Line}" stroke="none"/><path d="M-3-9Q3 0-3 9" fill="none"/>`,
    `<path d="M8-25A25 25 0 1 0 25 9A20 20 0 0 1 8-25Z" fill="#ffe06a"/>`,
    `<path d="M-28 20-9-20 3 2 11-10 28 20Z" fill="#d98a4e"/><path d="M-9-20-16-5-9-9-3-5Z" fill="#fff4dc"/>`,
    `<path d="M-3 24Q2 4-1-8L5-8Q8 6 6 24Z" fill="#b3713e"/><path d="M2-8Q-10-24-25-9Q-12-12 2-8Q-9-4-14 9Q0 4 2-8Q12 2 22 6Q20-9 2-8Q14-20 25-13Q15-28 2-8Z" fill="#58c65a"/>`,
    `<path d="M-24 22V-4L-16-18-6-8V22ZM-6 22V-14L6-26 16-12V22ZM16 22V2L22-4 27 4V22Z" fill="#9aa6b5"/>`,
    `<path d="M-8 2H8L11 24H-11Z" fill="#fff0d2"/><path d="M-27 4Q-24-24 0-24T27 4Q0 11-27 4Z" fill="#f0564a"/><g fill="#fff0d2" stroke="none"><circle cx="-11" cy="-7" r="4.500"/><circle cx="4" cy="-14" r="5"/><circle cx="15" cy="-3" r="4"/></g>`,
    `<path d="M-17 17A12 12 0 0 1-19-6 14 14 0 0 1 6-13 11 11 0 0 1 20-3 10.500 10.500 0 0 1 17 17Z" fill="#eef6ff"/>`,
    `<path d="M0 20Q-30 20-28-3-14-3-8 6-12-14 0-25 12-14 8 6 14-3 28-3 30 20 0 20Z" fill="#ff9cc0"/><path d="M-8 6Q-8 15 0 20 8 15 8 6" fill="none"/>`,
    `<path d="M0-26 24-13V13L0 26-24 13V-13Z" fill="#7fd36a"/><path d="M-24-13 0 0 24-13V13L0 26-24 13Z" fill="#c58a52"/><path d="M0 0V26" fill="none"/>`,
    `<path d="M-8 24-24 4-12-10-4 2 0-26 14-14 13 2 22-4 26 8 12 24Z" fill="#7fe3f0"/><path d="M0-26 3 2-8 24M13 2 3 24" fill="none"/>`,
    `<path d="M0-26Q18-4 18 7A18 18 0 0 1-18 7Q-18-1-11-9-8-3-5-3-7-15 0-26Z" fill="#ff8a3c"/><path d="M0 24A9 9 0 0 1-9 14Q-8 8 0 1 8 8 9 14A9 9 0 0 1 0 24Z" fill="#ffe06a" stroke="none"/>`,
    `<path d="M-27 17-29-13-13 0 0-22 13 0 29-13 27 17Z" fill="#ffd23a"/><path d="M-26 9H26" fill="none"/>`
  ]
  const colors = ['#4aa8f0','#8a6be0','#f0a040','#3fbf8a','#6f8fb8','#e86a9a','#5cb8e8','#4faf6a','#c98a4a','#5a7fd8','#c8503f','#7a4a9e']
  const symbol = (c,x,y,k=1) => `<g transform="translate(${x} ${y}) scale(${k})" stroke="${Line}" stroke-width="3.500" stroke-linejoin="round">${symbols[c]||''}</g>`
  const image = (src,x,y,s) => `<image href="icons/${src}.svg" x="${x-s/2}" y="${y-s/2}" width="${s}" height="${s}"/>`
  const starRow = (n,x,y,s=17) => [0,1,2].map(i => `<g ${i<n?'':'style="filter:brightness(.35) saturate(.4)" opacity=".7"'}>${image('star',x+(i-1)*s,y,s)}</g>`).join('')
  const arrow = (x,y) => `<image class="bob" href="icons/guide-arrow.svg" x="${x-25}" y="${y-58}" width="50" height="58"/>`
  // Behind the wheel, the ship's bow as on a poster: beams spreading from the wheel, the sea, the rail and the deck.
  // half: how far it is drawn to each side; top, foot: from where to where. The game's screens are wider and taller than the board.
  function deck(cx,half=300,top=0,foot=481) {
    const bow = (half/300)**2*12, far = half+400
    const beams = Array.from({length:12},(_,k) => { const at = d => { const a = (k*30+d)*Math.PI/180; return `${(cx+far*Math.cos(a)).toFixed()} ${(240+far*Math.sin(a)).toFixed()}` }
      return `M${cx} 240L${at(-7.5)}L${at(7.5)}Z` }).join('')
    // Seen by whoever steers: a rail ahead, bowed a little, below the horizon, and a strip of floor at its foot. The wheel is near, so its post goes on down out of view.
    const from = y => `M${cx-half} ${y+bow}Q${cx} ${y-bow} ${cx+half} ${y+bow}V${foot}H${cx-half}Z`
    // The rail: a bar along the same bow, and posts standing under it, a dark side to each as on the wheel.
    const bar = (y,wide,color) => `<path d="M${cx-half} ${y+bow}Q${cx} ${y-bow} ${cx+half} ${y+bow}" fill="none" stroke="${color}" stroke-width="${wide}"/>`
    // Each post stands square to the bow of the deck where it is, its foot along the floor and its head along the rail.
    const post = x => { const y = 458+12*(x/300)**2, lean = Math.atan(24*x/90000)*180/Math.PI
      return `<g transform="translate(${cx+x} ${y.toFixed(1)}) rotate(${lean.toFixed(2)})"><path d="M-14 0H22L62 40H26Z" fill="#c9946c"/><path d="M-14-80H14V0H-14Z" fill="#d2956a"/><path d="M14-80H22V0H14Z" fill="#ad7050"/></g>` }
    const swell = (y,shift,color) => { const from = cx-half-178+shift, n = Math.ceil((2*half+356)/89)
      return `<path d="M${from} ${y}q45-16 89 0${'t89 0'.repeat(n)}V${foot}H${from}Z" fill="${color}"/>` }
    const posts = [108,206,304,402].filter(x => x<half).flatMap(x => [-x,x]).sort((a,b) => a-b)
    return `<rect x="${cx-half}" y="${top}" width="${2*half}" height="${foot-top}" fill="#5ec4ee"/><path d="${beams}" fill="#74cff3"/>
      ${swell(326,151,'#37a5d8')}${swell(353,107,'#2b93c8')}
      <path d="${from(451)}" fill="#dfab80"/>${posts.map(post).join('')}
      ${bar(389,10,'#ad7050')}${bar(381,16,'#d2956a')}${bar(374,7,'#f3c797')}
      <path d="M${cx-38} 250H${cx+38}L${cx+58} 481V${foot}H${cx-58}V481Z" fill="#b57653"/><path d="M${cx+20} 250H${cx+38}L${cx+58} 481V${foot}H${cx+31}V481Z" fill="#965b44"/>
      <clipPath id="post"><path d="M${cx-38} 250H${cx+38}L${cx+58} 481V${foot}H${cx-58}V481Z"/></clipPath><g clip-path="url(#post)" fill="none" stroke="#6b3a35" opacity=".3"><circle cx="${cx+10}" cy="258" r="71" fill="#6b3a35" stroke="none"/><circle cx="${cx+10}" cy="258" r="163" stroke-width="34"/></g>`
  }
  // Coasts inked on the chart: where, how far across, the seed of the shape. Fine lines only, like the compass.
  const chance = seed => { const v = Math.sin(seed*127.1)*43758.5453; return v-Math.floor(v) }
  const coast = (x,y,size,seed) => {
    const N = 90, waves = [2,3,5,7,11,17].map((f,n) => [f,chance(seed*9+n)*6.28,[.2,.13,.08,.05,.03,.018][n]])
    const line = grow => 'M'+Array.from({length:N},(_,k) => {
      const a = k*2*Math.PI/N, r = size*(1+waves.reduce((sum,[f,turn,tall]) => sum+Math.sin(a*f+turn)*tall/(1+grow*f/40),0))+grow
      return (x+r*1.2*Math.cos(a)).toFixed(1)+' '+(y+r*.85*Math.sin(a)).toFixed(1)
    }).join('L')+'Z'
    return `<path d="${line(0)}" stroke-width="1.600"/><path d="${line(5)}" stroke-width=".8" opacity=".7"/><path d="${line(11)}" stroke-width=".7" opacity=".45"/><path d="${line(18)}" stroke-width=".6" opacity=".25"/>`
  }
  const peak = (x,y,k) => `<path transform="translate(${x} ${y}) scale(${k})" d="M-11 8L0-9 11 8M0-9L2-2-1 2 3 8M5 0L7 8" stroke-width="1.200"/>`
  const palm = (x,y) => `<path transform="translate(${x} ${y})" d="M0 10Q2 2-1-5M-1-5Q-8-9-11-3M-1-5Q-5-12-10-11M-1-5Q4-12 9-9M-1-5Q6-7 9 0" stroke-width="1.200"/>`
  // The chart over the left, for the chapter stamps.
  function ground() {
    return `<clipPath id="view"><rect width="960" height="481"/></clipPath>
      <radialGradient id="aged"><stop offset=".4" stop-color="#fdf0d0"/><stop offset="1" stop-color="#f5dcab"/></radialGradient>
      <g clip-path="url(#view)">${deck(X)}<rect width="371" height="481" fill="${Line}" opacity=".2"/><rect x="-4" y="-4" width="370" height="489" fill="url(#aged)"/>
        <path d="M365 0V481" stroke="#5f3a20" stroke-width="2.600"/><path d="M353 0V481" stroke="#8a5228" stroke-width="1.800" opacity=".85"/></g>`
  }
  const X = 664, Y = 240, Notch = 45, Ring = stageData.Boss-1, Ink = Line
  // A chapter's stamp round 0,0. c past the symbols, or hidden: a faded "?" with a lock, for the next chapter.
  const stamp = (c,hidden) => `<g ${hidden?'opacity=".55" style="filter:saturate(.25)"':''}><circle cy="3" r="44" fill="${Ink}"/><circle r="44" fill="${colors[c]}" stroke="${Ink}" stroke-width="4"/>
    <circle r="36" fill="none" stroke="#fff1cf" stroke-width="2" stroke-dasharray="4 4"/>
    ${hidden?`<text y="18" font-size="50" fill="#fff1cf" stroke="${Line}" stroke-width="5" paint-order="stroke" stroke-linejoin="round">?</text>${image('lock',33,32,32)}`:symbol(c,0,0,1.02)}</g>`
  const stampIcon = c => `<svg class="stamp" viewBox="-48 -48 96 98">${stamp(c)}</svg>`
  const bossIcon = () => `<svg class="stamp" viewBox="-48 -48 96 98"><circle cy="3" r="44" fill="${Ink}"/><circle r="44" fill="#f4bd4a" stroke="${Line}" stroke-width="3"/><circle r="37" fill="#d9503f" stroke="${Line}" stroke-width="3"/>${image('goal-cat',0,0,54)}</svg>`
  // The chapters lie down the sheet from side to side; the sheet scrolls.
  const Step = 142, stampAt = c => [c%2 ? 256 : 100,72+c*Step]
  const tall = count => Math.max(481,60+count*Step)
  // What is drawn on the sheet: the course from each chapter to the next, faint past those open, small coasts in the
  // room beside it, and a compass at its foot. count: chapters shown, the "?" too.
  const isles = (from,to) => Array.from({length:to-from},(_,k) => {
    const c = from+k, [x,y] = stampAt(c), left = x<178
    return coast(left?340:4,y+(left?8:-12),36,c+3)+coast(178,y+72,19,c+21)+(c%2?palm(178,y+71):peak(178,y+72,.9))
  }).join('')
  const around = (n,from,to) => Array.from({length:n},(_,k) => { const a = k*2*Math.PI/n, x = Math.sin(a), y = -Math.cos(a)
    return `M${(from*x).toFixed(1)} ${(from*y).toFixed(1)}L${(to*x).toFixed(1)} ${(to*y).toFixed(1)}` }).join('')
  const point = (turn,long,half) => `<g transform="rotate(${turn})"><path d="M0 ${-long}L${half} ${-half}L0 0Z" fill="#8a5228"/><path d="M0 ${-long}L${-half} ${-half}L0 0Z" fill="#fbe8bd" stroke="#8a5228"/></g>`
  const compass = `<g fill="none" stroke="#8a5228"><circle r="98" stroke-width="1.500"/><circle r="90" stroke-width=".8"/><circle r="52" stroke-width=".8"/><path d="${around(72,90,98)}" stroke-width=".8"/></g>
      ${[45,135,225,315].map(a => point(a,62,9)).join('')}${[0,90,180,270].map(a => point(a,88,12)).join('')}`
  function sheet(count,open) {
    const legs = Array.from({length:count-1},(_,c) => {
      const [x,y] = stampAt(c), [u,v] = stampAt(c+1)
      return `<path d="M${x} ${y}H${u+(u>x?-60:60)}Q${u} ${y} ${u} ${y+60}V${v-60}" opacity="${c+1<open?.9:.4}"/>`
    }).join('')
    const cx = count%2 ? 280 : 74, cy = tall(count)-35
    return `<clipPath id="margin"><rect width="349" height="${tall(count)}"/></clipPath><g clip-path="url(#margin)" fill="none" stroke="#8a5228" stroke-linejoin="round" stroke-linecap="round" opacity=".5">${isles(0,count)}</g><g transform="translate(${cx} ${cy}) scale(.55)" opacity=".5">${compass}</g>
      <g fill="none" stroke="#a8673a" stroke-width="5" stroke-linecap="round" stroke-dasharray="12 13">${legs}</g>`
  }
  function chapterStamp(c,{hidden,picked,sum}) {
    const [x,y] = stampAt(c)
    return `<g data-chapter="${c}" transform="translate(${x} ${y}) scale(1.25)"><g class="stamped">${picked?`<circle r="50" fill="#ffcb4d" stroke="${Ink}" stroke-width="3"/>`:''}${stamp(c,hidden)}
      ${hidden?'':`<text class="name ink" style="font-size:15px" x="11" y="65">${sum}/${stageData.Boss*3}</text>${image('star',-27,59,19)}`}</g></g>`
  }
  // The stages sit on the rim, which shows between them: how far out, how large they and the boss are.
  const Out = 163, Knob = 35, Hub = 64
  // A disc of the wheel: its colour, a shade along its foot, and a pale ring.
  // The sun stands up on the left: faces are one light colour, the thickness shows dark down on the right.
  // The thin line round a stage, by the colour of its ring: a touch darker than the stage's side.
  const line = {'#fff4da':'#b1adb6','#a9afca':'#747a9b','#dc9a92':'#cb8a83'}
  const disc = (r,color,ring) => `<circle r="${r}" fill="${ring}"/><circle r="${r-4}" fill="${color}"/><circle r="${r+.8}" fill="none" stroke="${line[ring]}" stroke-width="1.600"/>`
  // is: won, now or shut.
  const knob = (c,s,is,won) => `${disc(Knob,is==='won'?colors[c]:is==='now'?'#ffcf3f':'#7f86a6',is==='shut'?'#a9afca':'#fff4da')}
    <text class="no" style="font-size:21px;stroke-width:4;stroke-opacity:.6" y="2" ${is==='shut'?'opacity=".8"':''}>${c+1}-${s+1}</text>${is==='shut'?image('lock',0,17,18):starRow(won,0,15,15)}`
  const hub = (c,is,won) => `${disc(Hub-1,is==='shut'?'#b9565a':'#e8503f',is==='shut'?'#dc9a92':'#fff4da')}${image('goal-cat',0,-18,57)}
    <text class="no" style="font-size:20px;stroke-width:4;stroke-opacity:.6" y="28">${c+1}-${stageData.Boss}</text>${is==='shut'?image('lock',0,42,19):starRow(won,0,40,16)}`
  // A spoke from the boss to the rim, and the handle standing out beyond its stage.
  const Spoke = `<path d="M-11 ${-Hub}V${-Out}H11V${-Hub}Z"/><path transform="translate(0 ${-Out-Knob})" d="M-8 8L-13-15A13 13 0 0 1 13-15L8 8Z"/>`
  const each = draw => Array.from({length:Ring},(_,s) => draw(s)).join('')
  const ring = (radius,width,color) => `<circle r="${radius}" fill="none" stroke="${color}" stroke-width="${width}"/>`
  // The wheel's thickness: wood and stages laid together, layer by layer from the far one to the near, so that at each crook
  // the two sides meet at the very point where the stage meets the wood. A stage's side is its ring's colour, darker.
  const Deep = 12, wood = color => `<g fill="${color}">${each(() => `<g class="spoke">${Spoke}</g>`)}${ring(Out,34,color)}<circle r="${Hub+7}"/></g>`
  const side = is => is==='shut' ? '#7d83a4' : '#bcb8c0'
  // looks[s]: how each stage of chapter c stands; won[s]: its stars. turn() then sets which one is at the top.
  const wheel = (c,looks,won) => `<g transform="translate(${X} ${Y})">
    ${Array.from({length:Deep},(_,k) => 1-k/Deep).map(t => `<g transform="translate(${(4*t).toFixed(2)} ${(6*t).toFixed(2)})">${wood('#e0954a')}${each(s => `<circle class="edge" r="${Knob}" fill="${side(looks[s])}"/>`)}</g>`).join('')}${wood('#ffc566')}
    ${each(s => `<g class="knob" data-stage="${s}">${knob(c,s,looks[s],won[s])}</g>`)}
    <g data-stage="${Ring}">${hub(c,looks[Ring],won[Ring])}</g></g>`
  // Puts stage top (a fraction, on the way between two) at the top; the handles turn with the wheel, their words stay upright.
  function turn(board,top) {
    const at = (s,half=0) => (s+half-top)*Notch
    board.querySelectorAll('.spoke').forEach((g,s) => g.setAttribute('transform',`rotate(${at(s)})`))
    for (const kind of ['.edge','.knob']) board.querySelectorAll(kind).forEach((g,s) => {
      const a = (at(s)-90)*Math.PI/180
      g.setAttribute('transform',`translate(${Out*Math.cos(a)} ${Out*Math.sin(a)})`)
    })
  }
  const stageArrow = s => s===Ring ? arrow(X,Y-Hub+8) : arrow(X,Y-Out-Knob+6)
  const chapterArrow = c => { const [x,y] = stampAt(c); return arrow(x,y-52) }
  // What the game takes as pictures (Tools/Mockup/ui_icons.mjs).
  const art = {symbols,symbol,colors,isles,compass,deck,stampAt}
  return {art,Ring,Step,tall,sheet,ground,chapterStamp,stampIcon,bossIcon,wheel,knob,side,hub,turn,stageArrow,chapterArrow}
})()
