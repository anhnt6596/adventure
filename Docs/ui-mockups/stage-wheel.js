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
  const arrow = (x,y,more='') => `<image class="bob" ${more} href="icons/guide-arrow.svg" x="${x-25}" y="${y-58}" width="50" height="58"/>`
  const X = 664, Y = 240, Notch = 45, Ring = stageData.Boss-1, Ink = Line
  // The scenes: the same shapes in another light. A colour in the drawing is var(--at-name,its colour by day); a scene gives only these,
  // and lookOf works out every colour from them:
  //   sky, sea   their own colour (the sea's: its farthest layer)
  //   light      what falls on things: white leaves them as by day
  //   glow, ray  round the sun or moon, and its beams
  //   moon       0 the sun with beams, 1 the moon with rings and its path on the water; stars, rain, snow 0 to 1. Rain hides sun and moon.
  //   low        1 the sun down near the sea, larger, its shadows longer and its path on the water; under: the clouds' lower side, where the light makes it wrong
  //   aurora     0 to 1, curtains of light, in a sky clear of clouds
  //   lava       1 the mountain a volcano: lava, smoke, sparks going up, heavy clouds
  //   smoke      the clouds' colour, where they are not the light's
  //   full       1 a full moon, shining much brighter, 0 a crescent
  //   sun        how strong the sun shows, where it is not simply there or not
  const scenes = {
    day:{sky:'#5ec4ee',sea:'#37a5d8',light:'#ffffff',glow:'#fff8d2',ray:'#f8ffff',moon:0,stars:0},
    night:{sky:'#2c4488',sea:'#2b5f9f',light:'#a8aef2',glow:'#ffeebb',ray:'#c9d2ff',moon:1,stars:1},
    rain:{sky:'#7f97ae',sea:'#4d7f9e',light:'#c0c4d3',glow:'#dfe8ee',ray:'#c2d0dc',moon:0,stars:0,rain:1},
    rainNight:{sky:'#33446b',sea:'#2a5577',light:'#97a5cf',glow:'#dfe8ee',ray:'#8fa3c8',moon:0,stars:0,rain:1},
    snow:{sky:'#93b7d2',sea:'#5a96b8',light:'#e2eaf7',glow:'#fdf4e2',ray:'#e6f0f8',moon:0,stars:0,snow:1,sun:.6},
    fullMoon:{sky:'#3c66bd',sea:'#3a7cc4',light:'#c9d1fd',glow:'#f1f3ff',ray:'#e6ecff',moon:1,full:1,stars:.75},
    snowNight:{sky:'#33498a',sea:'#2f6096',light:'#b7c1f2',glow:'#fff0c8',ray:'#cdd7ff',moon:1,stars:.6,snow:1},
    dusk:{sky:'#f59a6b',sea:'#7a6fb0',light:'#ffcfae',glow:'#ffe3a0',ray:'#ffd99a',under:'#ee9a8e',moon:0,stars:0,low:1},
    aurora:{sky:'#1d2d66',sea:'#1f5c7c',light:'#b0b6e4',glow:'#b8f7e0',ray:'#9fd8e8',moon:0,sun:0,stars:1,aurora:1},
    volcano:{sky:'#c2604c',sea:'#6a4468',light:'#e0a596',glow:'#ff9d4d',smoke:'#743f4b',ray:'#ffb48a',moon:0,sun:0,stars:0,lava:1}
  }
  const sceneOf = c => scenes[['day','night','rain','rainNight','snow','snowNight','fullMoon','day','dusk','aurora','volcano'][c]] || scenes.day   // chapter by chapter; by day where none is given
  const rgb = hex => [1,3,5].map(k => parseInt(hex.slice(k,k+2),16))
  const mix = (a,b,k) => a.map((v,n) => v+(b[n]-v)*k), times = (a,b) => a.map((v,n) => v*b[n]/255), White = [255,255,255]
  let byDay
  function lookOf(scene) {
    byDay ??= Object.fromEntries([...(deck(X)+wheel(0,Array(Ring+1).fill('won'),[])).matchAll(/var\(--at-([a-z-]+),(#\w+)\)/g)].map(([,name,hex]) => [name,hex.length===4 ? White : rgb(hex)]))
    const [sky,sea,light,glow,ray] = ['sky','sea','light','glow','ray'].map(part => rgb(scene[part]))
    // The dimmer the light, the more the air's own colour lies over things, most on what stands far off. White light leaves all as it is.
    const air = mix(sky,light,.6), dim = 1-(light[0]*.3+light[1]*.6+light[2]*.1)/255
    const lit = (color,by,thick) => mix(times(color,by),air,dim*thick)
    const near = mix(White,light,.65)    // the wheel and the fish keep more of their own colour: they are looked at
    const dark = sky[0]*.3+sky[1]*.6+sky[2]*.1<110
    const own = {sky,ray,'sea-far':sea,sea:times(sea,[199,227,236]),'sea-near':times(sea,[144,193,211]),glow,'glow-near':mix(glow,White,.3),
      'beam-near':mix(sky,ray,.8),beam:mix(sky,ray,.2),'beam-far':mix(sky,ray,.11),...(scene.smoke && {bank:rgb(scene.smoke),'bank-dark':times(rgb(scene.smoke),[205,205,205]),cloud:mix(rgb(scene.smoke),light,.3),'cloud-under':mix(rgb(scene.smoke),light,.08)}),...(scene.under && {'cloud-under':rgb(scene.under)}),gull:dark ? mix(sky,light,.65) : mix(sky,[83,95,133],.75)}
    const look = Object.fromEntries(Object.entries(byDay).map(([name,color]) => [name,own[name] ||
      (/^(wheel|fish)/.test(name) ? lit(color,near,0) : lit(color,light,/^(sand|green|trunk|leaf|rock|snow|foot)/.test(name) ? 1.1 : .75))]))
    const sun = scene.sun ?? 1-Math.max(scene.moon,scene.rain || 0)
    return {...look,moon:[scene.moon],sun:[sun],snowing:[scene.snow || 0],full:[scene.full || 0],low:[scene.low || 0],aurora:[scene.aurora || 0],clouds:[1-(scene.aurora || 0)],lava:[scene.lava || 0],'green-land':[1-(scene.lava || 0)],banks:[Math.max(scene.rain || 0,scene.lava || 0)],path:[Math.max(scene.moon,scene.low || 0,scene.lava || 0)],stars:[scene.stars],rain:[scene.rain || 0],cast:[Math.max(scene.moon,sun,.15)],calm:[1-Math.max(scene.rain || 0,scene.lava || 0)]}
  }
  function paint(board,look) {
    board.look = look
    for (const [name,v] of Object.entries(look)) board.style.setProperty('--at-'+name,v.length===1 ? v[0].toFixed(3) : `rgb(${v.map(Math.round)})`)
  }
  // Brings a board into a chapter's light, from the light it stands in now if it has one.
  function light(board,c) {
    const from = board.look, to = lookOf(sceneOf(c)), start = performance.now(), Time = 700
    if (!from) return paint(board,to)
    requestAnimationFrame(function step(now) {
      if (!board.isConnected) return
      const k = Math.min(1,Math.max(0,now-start)/Time), soft = k*k*(3-2*k)
      paint(board,Object.fromEntries(Object.entries(to).map(([name,v]) => [name,mix(from[name],v,soft)])))
      if (k<1) requestAnimationFrame(step)
    })
  }
  const chance = seed => { const v = Math.sin(seed*127.1)*43758.5453; return v-Math.floor(v) }
  // The wheel turns the ship: one turn of it, once about, and all comes back to its place. High up the eye takes in more of the way round:
  // the sun is in view two thirds of a turn, the islands at eye level half of it, and so go by faster; a cloud is between them, by its height.
  // Each is half the way round.
  const Sky = 450, Sea = 600, pace = half => 2*half/(stageData.Boss-1), halfAt = y => Sky+(Sea-Sky)*(y-72)/(318-72)   // how far a notch carries things
  // The sun crosses the sky all but level, from off one side to off the other in one turn of the wheel. on: how far along, 0 to 1.
  // Its beams spread from it and go along with it, brightest close by; all of its light fades as it leaves, so that it may come in again on the other side.
  const Corner = .733   // where the sun is when the wheel is first seen, in the upper right
  function sunAt(on,low=0) {
    const x = (2*on-1)*Sky, light = 1-Math.abs(x/Sky)**3
    return {x,light:light.toFixed(3),place:`translate(${(X+x).toFixed(1)} ${(72+18*(x/Sky)**2+112*low).toFixed(1)}) scale(${(1+.3*low).toFixed(3)})`,
      // A post's shadow on the deck, from its foot toward us and away from the sun. at: the post, from the middle.
      shadow:at => { const lean = (at-x)/6.5*(1+.8*low); return `M-14-4H22V0L${(22+lean).toFixed(1)} 40H${(lean-14).toFixed(1)}L-14 0Z` }}
  }
  const sun = (far,now) => { const beams = Array.from({length:12},(_,k) => { const at = d => { const a = (k*30+d)*Math.PI/180; return `${(far*Math.cos(a)).toFixed()} ${(far*Math.sin(a)).toFixed()}` }
      return `M0 0L${at(-7.5)}L${at(7.5)}Z` }).join('')
    return `<radialGradient id="beam" gradientUnits="userSpaceOnUse" cx="0" cy="0" r="620"><stop offset="0" stop-color="var(--at-beam-near,#d9f5ff)"/><stop offset=".6" stop-color="var(--at-beam,#7fd4f5)"/><stop offset="1" stop-color="var(--at-beam-far,#70ccf1)"/></radialGradient>
      <radialGradient id="glow"><stop offset="0" stop-color="var(--at-glow-near,#fffbe0)" stop-opacity=".95"/><stop offset=".25" stop-color="var(--at-glow,#fff8d2)" stop-opacity=".55"/><stop offset=".6" stop-color="var(--at-glow,#fff8d2)" stop-opacity=".16"/><stop offset="1" stop-color="var(--at-glow,#fff8d2)" stop-opacity="0"/></radialGradient>
      <g class="sun" transform="${now.place}"><g opacity="var(--at-moon,0)"><g class="moonlight" opacity="${now.light}" fill="var(--at-ray,#f8ffff)"><g class="rings">${[[62,.3],[100,.2],[152,.15],[220,.11],[308,.08]].map(([r,o]) => `<circle r="${r}" opacity="${o}"/>`).join('')}</g><circle r="430" fill="url(#glow)" opacity="var(--at-full,0)"/></g></g>
      <g opacity="var(--at-sun,1)"><g class="sunlight" opacity="${now.light}"><path d="${beams}" fill="url(#beam)"/><circle r="400" fill="url(#glow)"/></g></g>
      <g opacity="var(--at-sun,1)"><g fill="#ffb938">${Array.from({length:12},(_,k) => `<path transform="rotate(${k*30})" d="M-8-40L0-55L8-40Z"/>`).join('')}</g><circle r="36" fill="#ffcf3f"/><circle r="27" fill="#ffe07a"/></g><g opacity="var(--at-moon,0)"><circle r="40" fill="#5b6db4"/><path d="M14-37A40 40 0 1 0 37 14A31 31 0 1 1 14-37Z" fill="#ffe9a6"/><path d="M-37 14A40 40 0 0 0 37 14A31 31 0 0 1 -3 20A40 40 0 0 1 -37 14Z" fill="#f6d583"/></g><g opacity="var(--at-full,0)"><circle r="46" fill="#fff6d6"/><path d="M33-32A46 46 0 1 1 -40 23A46 46 0 0 0 33-32Z" fill="#fbe6a6"/><g fill="#f0d590"><circle cx="-15" cy="-14" r="10"/><circle cx="14" cy="10" r="13"/><circle cx="-14" cy="20" r="6"/><circle cx="17" cy="-21" r="5"/></g></g></g>` }
  // Clouds, and islands standing behind the farthest wave: flat shapes, pale with distance, each a light side and a darker one.
  const cloud = '<g opacity="var(--at-clouds,1)"><path d="M-62 16A17 17 0 0 1-50-14A25 25 0 0 1-6-27A29 29 0 0 1 41-11A15 15 0 0 1 60 16Z" fill="var(--at-cloud,#fff)"/><path d="M-62 16A17 17 0 0 1-66 3Q-30 12 4 3T66 1A15 15 0 0 1 60 16Z" fill="var(--at-cloud-under,#d3eefa)"/></g>'
  const leaf = 'M0 0Q-13-13-27-3Q-14-6 0 0Q-9-22-22-21Q-8-16 0 0Q4-21 18-22Q8-12 0 0Q14-12 27-1Q13-5 0 0Z'
  const islands = {
    palm:`<path d="M-78 22Q-52-3 0-5Q54-3 80 22Z" fill="var(--at-sand,#f3dfae)"/><path d="M-56 4Q-42-34-12-37Q20-36 36 3Q-10-5-56 4Z" fill="var(--at-green,#7ccb9c)"/><path d="M-12-37Q20-36 36 3L6-2Q8-24-12-37Z" fill="var(--at-green-dark,#59b18d)"/>
      <path d="M40 4Q46-22 38-44L43-45Q53-22 48 4Z" fill="var(--at-trunk,#b98a68)"/><path transform="translate(40 -44)" d="${leaf}" fill="var(--at-leaf,#4fa583)"/><g opacity="var(--at-snowing,0)" fill="var(--at-cap,#ffffff)"><path d="M-47-13Q-36-35-12-37Q20-36 28-12Q21-20 13-13Q5-22-4-14Q-14-24-24-13Q-35-21-47-13Z"/><path transform="translate(40 -46.500) scale(.86 .72)" d="${leaf}"/></g>`,
    peak:`<path d="M-72 22L-26-58L-8-33L12-49L70 22Z" fill="var(--at-rock,#9db9d6)"/><path d="M-26-58L-8-33L-14-8L-2 22H-30L-20-20ZM12-49L70 22H26L16-14Z" fill="var(--at-rock-dark,#7d9dc0)"/><path d="M-26-58L-38-37L-29-41L-23-34L-16-44Z" fill="var(--at-snow,#fff)"/><path d="M-84 22Q-58 2-30 9Q6-2 40 8Q66 4 86 22Z" fill="var(--at-foot,#6fc09a)"/><path opacity="var(--at-snowing,0)" fill="var(--at-cap,#ffffff)" d="M-26-58L-49-18L-39-25L-31-13L-21-27L-13-16L-8-33ZM12-49L1-40L6-28L14-36L21-22L30-27Z"/>`}
  // In the land of fire both are others: burnt rock with a bare tree, and a volcano, lava running down it. Black stone takes no colour from the light.
  const burnt = `<path d="M-82 22Q-62-10-32-12Q-10-32 14-15Q50-10 82 22Z" fill="#54333f"/><path d="M-6-24Q6-22 14-15Q50-10 82 22H22Q20-6-6-24Z" fill="#3f2531"/><path d="M-62 16L-44 5L-31 12L-17-3L-6 7L6 1M-31 12L-26 21M20 8L36 2L47 12L62 14" fill="none" stroke="#ff8433" stroke-width="3.200" stroke-linecap="round" stroke-linejoin="round"/><path d="M40 0Q45-22 38-46M42-16L58-32M41-28L25-43M39-40L49-57" fill="none" stroke="#2c1922" stroke-width="5" stroke-linecap="round"/>`
  const volcano = `<radialGradient id="crater"><stop offset="0" stop-color="#ffb14d" stop-opacity=".95"/><stop offset=".4" stop-color="#ff7a3a" stop-opacity=".45"/><stop offset="1" stop-color="#ff7a3a" stop-opacity="0"/></radialGradient>${'<circle class="puff" r="0" fill="#5d3743"/>'.repeat(7)}<circle class="crater" cx="1" cy="-74" r="92" fill="url(#crater)"/><path d="M-106 24Q-52 2-31-62L-20-72H22L33-61Q54 4 108 24Z" fill="#5b3745"/><path d="M22-72L33-61Q54 4 108 24H30Q36-8 17-34Z" fill="#412632"/><path d="M-9-70Q-11-50-5-40T-11-14Q-18 4-10 24H8Q-1 6 5-10T7-38Q3-52 7-70ZM12-69Q22-48 18-34T32-4L25-2Q12-22 13-36Q14-52 8-70Z" fill="#f2602c"/><path d="M-5-70Q-7-50-1-40T-6-14Q-12 4-5 24H3Q-5 6 1-12T3-38Q-1-52 3-70Z" fill="#ffc04a"/><path d="M-20-72Q1-60 22-72Q1-82-20-72Z" fill="#ffd467"/>`
  const orBurnt = (usual,other) => `<g opacity="var(--at-green-land,1)">${usual}</g><g opacity="var(--at-lava,0)">${other}</g>`
  // Where each is from the middle, how high (the high cloud hides the foot of the sun as it passes, the others go by below), how large, and how far the wind carries it in a second.
  const drifting = [
    {look:cloud,at:-218,y:123,size:.98,wind:5},{look:cloud,at:58,y:198,size:.6,wind:10},{look:cloud,at:262,y:232,size:.7,wind:18},
    {look:orBurnt(islands.palm,burnt),at:-256,y:318,size:.9},{look:orBurnt(islands.peak,volcano),at:238,y:318,size:.9}]
  // The night's stars, behind the clouds; they keep their places about the moon.
  const starry = Array.from({length:18},(_,k) => ({at:-430+k*50,y:[34,118,64,172,92,214,46,146,26][k%9],size:[.9,.55,.7,.45][k%4],half:Sky,
    look:'<path opacity="var(--at-stars,0)" d="M0-7L1.700-1.700L7 0L1.700 1.700L0 7L-1.700 1.700L-7 0L-1.700-1.700Z" fill="#fff3c4"/>'})).filter(({at,y}) => Math.hypot(at-210,y-75)>75)
  drifting.unshift(...starry)
  const driftAt = (cx,{at,y,size,wind=0,half=halfAt(y)},top,time=0) => { return `translate(${(cx+(((at+top*pace(half)+time*wind+half)%(2*half))+2*half)%(2*half)-half).toFixed(1)} ${y}) scale(${size})` }
  // The sea, far to near: how high, where its waves start, its colour, how fast beside the islands: the ship sails on, so the near ones pass a little quicker.
  // roll: how far its waves run by themselves in a second. Wave: from crest to crest.
  const Wave = 178, swells = [{y:326,at:151,color:'var(--at-sea-far,#37a5d8)',run:1,roll:9},{y:353,at:107,color:'var(--at-sea,#2b93c8)',run:1.1,roll:15},{y:408,at:40,color:'var(--at-sea-near,#1f7db3)',run:1.2,roll:23}]
  // The moon's path on the water, under it: flat strokes, wider toward us, each stretching and shrinking in its own time.
  const strokes = [[331,0,30],[340,5,44],[350,-7,34],[361,4,58],[400,-6,60],[411,8,86],[423,-9,66],[435,5,98],[447,-4,80]]
  const path = `<g opacity="var(--at-path,0)"><g class="moonpath" fill="var(--at-glow,#fff8d2)">${strokes.map(([y,x,wide],k) => `<g transform="translate(${x} ${y})"><rect class="stroke" x="${-wide/2}" y="-2" width="${wide}" height="4" rx="2" opacity="${(.75-.03*k).toFixed(2)}"/></g>`).join('')}</g></g>`
  // Rain: clouds hanging in along the top, streaks in three layers, and rings where drops land. All of it stands behind the wheel.
  const Slant = .2, Tile = 300, Bank = 260
  const bank = (y,color,side) => { const n = Array.from({length:2*side+1},() => [[96,30],[62,19],[102,36]].map(([w,h]) => `a${w/2} ${h} 0 0 0 ${w} 0`).join('')).join('')
    return `<path class="bank" d="M${-side*Bank} -40V${y}${n}V-40Z" fill="${color}"/>` }
  const banks = half => { const side = Math.ceil(half/Bank)+1; return `<g opacity="var(--at-banks,0)">${bank(50,'var(--at-bank-dark,#a9bccd)',side)}${bank(22,'var(--at-bank,#d3e0ea)',side)}</g>` }
  const falls = [{many:17,long:15,wide:1.3,o:.4,speed:430,run:.75},{many:10,long:26,wide:2,o:.45,speed:640,run:1},{many:5,long:40,wide:2.8,o:.45,speed:900,run:1.2},
    {snow:1,many:24,long:0,wide:3.2,o:.8,speed:24,run:.75},{snow:1,many:13,long:0,wide:5.5,o:.9,speed:40,run:1},{snow:1,many:5,long:0,wide:8.5,o:.9,speed:62,run:1.2},
    {ember:1,many:13,long:0,wide:2.8,o:.85,speed:-32,run:.9},{ember:1,many:6,long:0,wide:4.4,o:.95,speed:-55,run:1.2}]
  const fall = (k,half) => { const side = Math.ceil(half/Tile); const {many,long,wide,o,snow,ember} = falls[k], d = Array.from({length:many},(_,n) => { const x = chance(n*3+k*50+1)*Tile, y = chance(n*7+k*50+2)*Tile
      return Array.from({length:2*side+2},(_,i) => i-side-1).flatMap(i => [-1,0,1].map(j => `M${(x+i*Tile).toFixed(1)} ${(y+j*Tile).toFixed(1)}l${Slant*long} ${long}`)).join('') }).join('')
    return `<g opacity="var(--at-${ember ? 'lava' : snow ? 'snowing' : 'rain'},0)"><path class="fall" data-layer="${k}" transform="translate(${X} 0)" d="${d}" fill="none" stroke="${ember ? '#ffae45' : snow ? '#fff' : '#e6f0f7'}" stroke-width="${wide}" stroke-linecap="round" opacity="${o}"/></g>` }
  // Where drops land: on the water, where the rings go along with the layer of sea they are on, and on the deck, where they stay with the ship.
  const drops = (many,where) => `<g opacity="var(--at-rain,0)" fill="none" stroke="#e6f0f7" stroke-width="1.600">${Array.from({length:many},() => `<ellipse class="drop" data-where="${where}" rx="0" ry="0"/>`).join('')}</g>`
  const lands = {sea:[[336,349,0],[357,372,1],[412,444,2]],deck:[[461,478]]}   // from, to, which layer
  // Lightning, once in a while: the sky lights up behind clouds and islands, twice and softly, and a bolt stands at one side of the wheel.
  const flash = (cx,half,top,foot) => `<g opacity="var(--at-rain,0)"><rect class="flash" x="${cx-half}" y="${top}" width="${2*half}" height="${foot-top}" fill="#eef4ff" opacity="0"/><path class="bolt" d="M4 0L-20 104L-3 100L-26 186L-10 182L-34 292L16 160L-1 164L24 82L6 86L28 0Z" fill="#fffbe2" opacity="0"/></g>`
  // Aurora: two curtains of light hung in folds, made of upright rays side by side, each bright at its foot and fading upward. They go by with the sky.
  const Ray = 5, rays = 122
  const curtains = [{y:150,tall:135,k:4,o:.6,foot:'#6fd8ff',head:'#a06cf5'},{y:212,tall:185,k:0,o:.95,foot:'#74ffb8',head:'#5a86f0'}]
  const aurora = `<g opacity="var(--at-aurora,0)" shape-rendering="crispEdges">${curtains.map(({foot,head},n) => `<linearGradient id="ray${n}" x1="0" y1="1" x2="0" y2="0"><stop offset="0" stop-color="${foot}" stop-opacity="0"/><stop offset=".1" stop-color="${foot}" stop-opacity=".9"/><stop offset=".4" stop-color="${foot}" stop-opacity=".45"/><stop offset=".7" stop-color="${head}" stop-opacity=".25"/><stop offset="1" stop-color="${head}" stop-opacity="0"/></linearGradient><g class="curtain" fill="url(#ray${n})">${Array.from({length:rays},(_,i) => `<rect x="${X-304+i*Ray}" width="${Ray}" height="0"/>`).join('')}</g>`).join('')}</g>`
  function wave(board,time,about) {
    if (!board.look?.aurora?.[0]) return
    board.querySelectorAll('.curtain').forEach((g,n) => { const {y,tall,k,o} = curtains[n]
      for (let i=0; i<rays; i++) { const at = i*Ray-304-about*pace(Sky), ray = g.children[i]
        const foot = y+34*Math.sin(at/74+time*.2+k)+13*Math.sin(at/31-time*.33+2*k)
        const high = tall*(.7+.2*Math.sin(at/47-time*.4+k)+.1*Math.sin(at/11+time*.9))
        const bright = o*(.55+.3*Math.sin(at/61+time*.45+3*k)+.15*Math.sin(at/13-time*1.1+k))
        ray.setAttribute('y',(foot-high).toFixed(1)); ray.setAttribute('height',high.toFixed(1)); ray.setAttribute('opacity',Math.max(0,bright).toFixed(2)) } })
  }
  function strike(board,time,about) {
    let bolt = board.bolt
    if (!bolt || time-bolt.when>1) bolt = board.bolt = {when:time+(bolt ? between(8,18) : 3),at:(Math.random()<.5?-1:1)*between(215,265),way:Math.random()<.5?-1:1}
    const age = time-bolt.when
    if (age>=0) bolt.about ??= about
    const bright = age<0 ? 0 : age<.08 ? 1 : age<.17 ? .3 : age<.27 ? .85 : Math.max(0,.85*(1-(age-.27)/.55))
    const soft = Math.min(1,.4+board.look.sky[1]/250)   // a dark sky lights up less, or it would dazzle
    board.querySelectorAll('.flash').forEach((g,k) => g.setAttribute('opacity',(bright*(k ? .14 : .6)*soft).toFixed(3)))
    const line = board.querySelector('.bolt')
    line.setAttribute('opacity',age<.42 ? bright.toFixed(3) : 0)
    if (bright) line.setAttribute('transform',`translate(${(X+bolt.at+(about-bolt.about)*pace(Sea)).toFixed(1)} 36) scale(${bolt.way} 1)`)
  }
  function pour(board,time,about) {
    const {rain:[rain],snowing:[snow],lava:[lava]} = board.look || {rain:[0],snowing:[0],lava:[0]}
    const over = (v,size) => ((v%size)+size)%size
    // Snow comes down slowly, swaying, and sparks go up so; rain straight along its slant.
    if (rain || snow || lava) board.querySelectorAll('.fall').forEach((g,k) => { const {speed,run,long} = falls[g.dataset.layer], gone = time*speed, light = !long
      g.setAttribute('transform',`translate(${(X+over(Math.abs(gone)*(light ? .4 : Slant)+(light ? 12*Math.sin(time*.7+2*k) : 0)+about*run*pace(Sea),Tile)).toFixed(1)} ${over(gone,Tile).toFixed(1)})`) })
    if (rain || lava) board.querySelectorAll('.bank').forEach((g,k) => g.setAttribute('transform',`translate(${(X+over(k*90+time*(6+5*k)+about*pace(Sky),Bank)).toFixed(1)} 0)`))
    // The volcano's smoke, puff after puff, leaning with the wind; its glow breathes.
    if (lava) {
      board.querySelectorAll('.puff').forEach((g,k,all) => { const p = over(time/9+k/all.length,1)
        g.setAttribute('cx',(1+44*p*p+5*Math.sin(5*p+k)).toFixed(1)); g.setAttribute('cy',(-72-125*p).toFixed(1)); g.setAttribute('r',(9+26*p).toFixed(1)); g.setAttribute('opacity',(.85*Math.min(1,8*p)*(1-p*p)).toFixed(2)) })
      board.querySelector('.crater').setAttribute('opacity',(.8+.2*Math.sin(time*2.1)*Math.sin(time*.7)).toFixed(2))
    }
    if (!rain) return
    strike(board,time,about)
    board.querySelectorAll('.drop').forEach((g,k) => { const age = time/(.55+.3*chance(k+9))+chance(k)*5, turn = Math.floor(age), p = age-turn, bands = lands[g.dataset.where]
      const [from,to,layer] = bands[Math.floor(chance(turn*5+k)*bands.length)], size = 3+9*p
      const sea = swells[layer], gone = sea ? about*sea.run*pace(Sea)+time*sea.roll : 0
      g.setAttribute('cx',(X-330+over(660*chance(turn*13+k*7)+gone,660)).toFixed(1)); g.setAttribute('cy',(from+(to-from)*chance(turn*17+k*3)).toFixed(1))
      g.setAttribute('rx',size.toFixed(1)); g.setAttribute('ry',(size*.32).toFixed(1)); g.setAttribute('opacity',(.75*(1-p)).toFixed(2)) })
  }
  // Now and then a fish leaps from behind the middle wave, and a few gulls cross the sky: seldom, so that the wheel stays what one looks at.
  const fish = `<g class="fish" visibility="hidden"><path d="M-12 0L-25-9Q-20 0-25 9Z" fill="var(--at-fish-dark,#e8803a)"/><path d="M-17 0Q-3-13 16 0Q-3 13-17 0Z" fill="var(--at-fish,#ffa24f)"/><path d="M-17 0Q0 5 16 0Q-3 13-17 0Z" fill="var(--at-fish-belly,#ffd9a0)"/><path d="M-5-7Q-6-14-13-13Q-10-8-10-5Z" fill="var(--at-fish-dark,#e8803a)"/><circle cx="7" cy="-2" r="2" fill="#26304f"/></g>`
  const flock = [[0,0,1],[-34,14,.8],[-30,-17,.7]]   // each gull: where in the flock, how large
  const birds = `<g class="birds">${flock.map(() => '<path transform="translate(-999 0)" d="M-19-5Q-9-14 0-1Q9-14 19-5Q9-7 0 5Q-9-7-19-5Z" fill="var(--at-gull,#56789f)"/>').join('')}</g>`
  const between = (from,to) => from+Math.random()*(to-from)
  function visit(board,time,about) {
    const hide = part => part.setAttribute('visibility','hidden')
    const leap = board.leap ??= {when:3}, swimmer = board.querySelector('.fish')
    if (time>=leap.when) {
      if (leap.way===undefined) Object.assign(leap,{way:Math.random()<.5?-1:1,at:(Math.random()<.5?-1:1)*between(205,270),about})
      const p = (time-leap.when)/1.2, high = 66, wide = 80
      const x = leap.at+leap.way*(p-.5)*wide+(about-leap.about)*pace(Sea), y = 368-4*high*p*(1-p)
      if (p>1) { hide(swimmer); board.leap = {when:time+between(6,12)} }
      else {
        swimmer.setAttribute('visibility','visible')
        swimmer.setAttribute('transform',`translate(${(X+x).toFixed(1)} ${y.toFixed(1)}) scale(${leap.way} 1) rotate(${(Math.atan2(-4*high*(1-2*p),wide)*180/Math.PI).toFixed(1)})`)
      }
    }
    // The gulls are always somewhere round the ship, most of the time out of view: turned away from and back to, they are still there.
    const round = 900, on = 700-46*time+about*pace(halfAt(185)), lap = Math.floor((on+round)/(2*round))
    const x = on-lap*2*round, y = 160+50*chance(lap+5)
    board.querySelectorAll('.birds path').forEach((gull,k) => { const [dx,dy,size] = flock[k]
      const beat = Math.sin(time*7+k*1.7)*(.55+.45*Math.sin(time*1.1+k))   // beats its wings a while, then glides
      gull.setAttribute('transform',`translate(${(X+x-dx).toFixed(1)} ${(y+dy+4*Math.sin(time*1.3+k)).toFixed(1)}) scale(${size} ${(size*(.9+.3*beat)).toFixed(2)})`) })
  }
  // Behind the wheel, the ship's bow as on a poster: the sun and its beams, clouds, islands, the sea, the rail and the deck.
  // half: how far it is drawn to each side; top, foot: from where to where. The game's screens are wider and taller than the board.
  function deck(cx,half=300,top=0,foot=481) {
    const bow = (half/300)**2*12, now = sunAt(Corner)
    // Seen by whoever steers: a rail ahead, bowed a little, below the horizon, and a strip of floor at its foot. The wheel is near, so its post goes on down out of view.
    const from = y => `M${cx-half} ${y+bow}Q${cx} ${y-bow} ${cx+half} ${y+bow}V${foot}H${cx-half}Z`
    // The rail: a bar along the same bow, and posts standing under it, a dark side to each as on the wheel.
    const bar = (y,wide,color) => `<path d="M${cx-half} ${y+bow}Q${cx} ${y-bow} ${cx+half} ${y+bow}" fill="none" stroke="${color}" stroke-width="${wide}"/>`
    // Each post stands square to the bow of the deck where it is, its foot along the floor and its head along the rail.
    const post = x => { const y = 458+12*(x/300)**2, lean = Math.atan(24*x/90000)*180/Math.PI
      return `<g transform="translate(${cx+x} ${y.toFixed(1)}) rotate(${lean.toFixed(2)})"><path class="shade" data-at="${x}" d="${now.shadow(x)}" opacity="${now.light}" fill-opacity="var(--at-cast,1)" fill="var(--at-shade,#c08a63)"/><path d="M-14-80H16V0H-14Z" fill="var(--at-wood,#d2956a)"/><path d="M14-80H22V0H14Z" fill="var(--at-wood-dark,#ad7050)"/></g>` }
    const swell = ({y,at,color}) => { const from = cx-half-Wave, n = Math.ceil((2*half+356)/89)
      return `<path class="swell" transform="translate(${at})" d="M${from} ${y}q45-16 89 0${'t89 0'.repeat(n)}V${foot}H${from}Z" fill="${color}"/>` }
    const posts = [108,206,304,402,500,598].filter(x => x<half).flatMap(x => [-x,x]).sort((a,b) => a-b)
    return `<rect x="${cx-half}" y="${top}" width="${2*half}" height="${foot-top}" fill="var(--at-sky,#5ec4ee)"/>${sun(2*half+600,now)}${aurora}${flash(cx,half,top,foot)}${drifting.map(d => `<g class="drift" transform="${driftAt(cx,d,0)}">${d.look}</g>`).join('')}<g opacity="var(--at-calm,1)">${birds}</g>${banks(half)}${fall(0,half)}${fall(3,half)}
      ${swell(swells[0])}<g opacity="var(--at-green-land,1)">${fish}</g>${swells.slice(1).map(swell).join('')}${path}${drops(16,'sea')}${fall(1,half)}${fall(4,half)}${fall(6,half)}
      <path d="${from(451)}" fill="var(--at-floor,#dfab80)"/><g opacity="var(--at-snowing,0)">${bar(454,8,'var(--at-cap,#ffffff)')}</g>${posts.map(post).join('')}
      ${bar(389,10,'var(--at-wood-dark,#ad7050)')}${bar(381,16,'var(--at-wood,#d2956a)')}${bar(374,7,'var(--at-wood-lit,#f3c797)')}<g opacity="var(--at-snowing,0)">${bar(370,8,'var(--at-cap,#ffffff)')}<g fill="var(--at-cap,#ffffff)">${[-519,-433,-347,-262,-171,-94,88,152,247,331,416,505].filter(x => Math.abs(x)<half).map((x,k) => `<ellipse cx="${cx+x}" cy="${(368+bow*(x/half)**2).toFixed(1)}" rx="${[24,17,21][k%3]}" ry="${[6,5,7][k%3]}"/>`).join('')}</g></g>${drops(7,'deck')}
      <g class="mast"><path d="M${cx-38} 250H${cx+38}L${cx+58} 481V${foot}H${cx-58}V481Z" fill="var(--at-mast,#b57653)"/><path d="M${cx+20} 250H${cx+38}L${cx+58} 481V${foot}H${cx+31}V481Z" fill="var(--at-mast-dark,#965b44)"/>
      <clipPath id="post"><path d="M${cx-38} 250H${cx+38}L${cx+58} 481V${foot}H${cx-58}V481Z"/></clipPath><g clip-path="url(#post)" fill="none" stroke="#6b3a35" opacity=".3"><circle cx="${cx+10}" cy="258" r="71" fill="#6b3a35" stroke="none"/><circle cx="${cx+10}" cy="258" r="163" stroke-width="34"/></g></g>${fall(2,half)}${fall(5,half)}${fall(7,half)}<g opacity="var(--at-rain,0)"><rect class="flash" x="${cx-half}" y="${top}" width="${2*half}" height="${foot-top}" fill="#eef4ff" opacity="0"/></g>`
  }
  // Coasts inked on the chart: where, how far across, the seed of the shape. Fine lines only, like the compass.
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
  const disc = (r,color,ring) => `<circle r="${r}" fill="${ring}"/><circle r="${r-4}" fill="${color}"/><circle r="${r+.8}" fill="none" stroke="${line[ring] || '#b1adb6'}" stroke-width="1.600"/>`
  // is: won, now or shut. The one to play stands out by itself: larger, the won one's two colours the other way round, only its number on it.
  const Large = 1.2
  const knob = (c,s,is,won) => is==='now' ? `<g transform="scale(${Large})">${disc(Knob,'#fff4da',colors[c])}
    <text style="font-size:25px;fill:#3d2a2c" y="9">${c+1}-${s+1}</text></g>` : `${disc(Knob,is==='won'?colors[c]:'#7f86a6',is==='shut'?'#a9afca':'#fff4da')}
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
    ${Array.from({length:Deep},(_,k) => 1-k/Deep).map(t => `<g transform="translate(${(4*t).toFixed(2)} ${(6*t).toFixed(2)})">${wood('var(--at-wheel-dark,#e0954a)')}${each(s => `<circle class="edge" r="${Knob*(looks[s]==='now'?Large:1)}" fill="${side(looks[s])}"/>`)}</g>`).join('')}${wood('var(--at-wheel,#ffc566)')}
    ${each(s => `<g class="knob" data-stage="${s}">${knob(c,s,looks[s],won[s])}</g>`)}
    <g data-stage="${Ring}">${hub(c,looks[Ring],won[Ring])}</g></g>`
  // Clouds and waves: where the ship's turning puts them, and what wind and sea have carried them since on top of it.
  function blow(board) {
    const time = board.time || 0, about = board.top-board.dawn
    const sky = sunAt((((Corner+about/Ring)%1)+1)%1,board.look?.low?.[0]), set = (part,name,value) => board.querySelector(part).setAttribute(name,value)
    set('.sun','transform',sky.place)
    set('.sunlight','opacity',sky.light)
    set('.moonlight','opacity',sky.light)
    const fire = board.look?.lava?.[0]>.5   // the path on the water is the volcano's, where there is one
    set('.moonpath','opacity',fire ? 1 : sky.light)
    set('.moonpath','transform',fire ? driftAt(X,drifting[drifting.length-1],about).replace(/ [\d.]+\).*/,' 0)') : `translate(${(X+sky.x).toFixed(1)} 0)`)
    board.querySelectorAll('.shade').forEach(g => { g.setAttribute('d',sky.shadow(+g.dataset.at)); g.setAttribute('opacity',sky.light) })
    board.querySelectorAll('.drift').forEach((g,k) => g.setAttribute('transform',driftAt(X,drifting[k],about,time)))
    visit(board,time,about)
    pour(board,time,about)
    wave(board,time,about)
    board.querySelectorAll('.stroke').forEach((g,k) => g.setAttribute('transform',`scale(${((1+.7*Math.max(board.look?.full?.[0] || 0,board.look?.low?.[0] || 0))*(.78+.3*Math.sin(time*(1.3+.13*k)+2.3*k))).toFixed(3)} 1)`))
    board.querySelector('.rings').setAttribute('transform',`scale(${(1+.035*Math.sin(time*.9)).toFixed(4)})`)
    // Past a whole wave the sea starts over, unseen. Each layer heaves a little too, in its own time.
    board.querySelectorAll('.swell').forEach((g,k) => { const {at,run,roll} = swells[k]
      g.setAttribute('transform',`translate(${(((at+about*run*pace(Sea)+time*roll)%Wave+Wave)%Wave).toFixed(2)} ${((2.5+2.5*(board.look?.rain?.[0] || 0))*Math.sin(time*(1.1+.25*k)+2*k)).toFixed(2)})`) })
  }
  // The next chapter's board takes over the sky of the one before it, as it stood.
  function follow(board,before,top) {
    if (before?.dawn===undefined) return
    Object.assign(board,{look:before.look,bolt:before.bolt,time:before.time,leap:before.leap,dawn:top-(before.top-before.dawn)})
  }
  // Keeps them going for as long as the board is on the page.
  function sail(board) {
    if (matchMedia('(prefers-reduced-motion:reduce)').matches) return
    const start = performance.now()-1000*(board.time || 0)
    requestAnimationFrame(function step(now) {
      if (!board.isConnected) return
      board.time = Math.max(0,now-start)/1000
      blow(board)
      requestAnimationFrame(step)
    })
  }
  // Puts stage top (a fraction, on the way between two) at the top; the handles turn with the wheel, their words stay upright.
  function turn(board,top) {
    board.top = top
    board.dawn ??= top
    blow(board)
    const at = (s,half=0) => (s+half-top)*Notch
    board.querySelectorAll('.spoke').forEach((g,s) => g.setAttribute('transform',`rotate(${at(s)})`))
    for (const kind of ['.edge','.knob']) board.querySelectorAll(kind).forEach((g,s) => {
      const a = (at(s)-90)*Math.PI/180
      g.setAttribute('transform',`translate(${Out*Math.cos(a)} ${Out*Math.sin(a)})`)
    })
    // The arrow, when there is one, goes along over its own stage.
    const pointer = board.querySelector('[data-over]')
    if (pointer) {
      const a = (at(+pointer.dataset.over)-90)*Math.PI/180
      pointer.setAttribute('x',X+Out*Math.cos(a)-25)
      pointer.setAttribute('y',Y+Out*Math.sin(a)-Knob-59)
    }
  }
  // Where a pointer is about the wheel: its angle in notches, and whether it is on the band one can take hold of, from the boss's edge out to the handles' ends.
  function grip(board,event) {
    const p = new DOMPoint(event.clientX,event.clientY).matrixTransform(board.getScreenCTM().inverse()), x = p.x-X, y = p.y-Y
    const far = Math.hypot(x,y)
    return {at:Math.atan2(y,x)*180/Math.PI/Notch,held:far>Hub+7 && far<Out+Knob+30}
  }
  const stageArrow = s => s===Ring ? arrow(X,Y-Hub+8) : arrow(X,Y-Out-Knob*Large+6,`data-over="${s}"`)
  const chapterArrow = c => { const [x,y] = stampAt(c); return arrow(x,y-52) }
  // What the game takes as pictures (Tools/Mockup/ui_icons.mjs).
  const art = {symbols,symbol,colors,isles,compass,deck,wheel,stampAt,scenes,drifting,falls,curtains,swells,lands,flock}
  return {art,Ring,Step,tall,sheet,ground,chapterStamp,stampIcon,bossIcon,wheel,knob,Knob,Large,side,hub,turn,sail,follow,light,scenes,grip,stageArrow,chapterArrow}
})()
