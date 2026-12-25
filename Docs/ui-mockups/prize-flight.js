// A prize's picture hops up from where it was won and flies to where it is kept, which gives a little jump.
// from, to: a point {x,y} or an element, on the page.
window.flyPrize = (stage,icon,from,to,{delay=0,size=40}={}) => {
  const box = stage.getBoundingClientRect(), unit = box.width/stage.offsetWidth
  const at = thing => {
    const r = thing.getBoundingClientRect?.() ?? {left:thing.x,top:thing.y,width:0,height:0}
    return [(r.left+r.width/2-box.left)/unit,(r.top+r.height/2-box.top)/unit]
  }
  const [x,y] = at(from), [tx,ty] = at(to), image = document.createElement('img')
  image.src = 'icons/'+icon+'.svg'
  image.alt = ''
  image.className = 'prize-flight'
  image.style.cssText = `position:absolute;z-index:60;pointer-events:none;width:${size}px;height:${size}px;left:${x-size/2}px;top:${y-size/2}px`
  stage.append(image)
  image.animate([{transform:'scale(1)'},{transform:'translateY(-18px) scale(1.35)',offset:.23},
    {transform:`translate(${tx-x}px,${ty-y}px) scale(.6)`}],{duration:520,delay,easing:'ease-in-out',fill:'backwards'}).onfinish = () => {
    image.remove()
    to.animate?.([{transform:'scale(1)'},{transform:'scale(1.23)'},{transform:'scale(1)'}],240)
  }
}
