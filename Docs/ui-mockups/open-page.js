// A full-screen page opening: it stands at 110% and settles to its size. Closing has no effect of its own.
// The header and the screen's own buttons (screen-buttons.css) are the screen's, not the page's: they stay still, and the page passes under them.
function openPage(stage) {
  if (matchMedia('(prefers-reduced-motion:reduce)').matches) return
  const From = 1.1, Time = 250
  const box = stage.getBoundingClientRect(), unit = box.width/stage.offsetWidth
  for (const part of stage.children) {
    if (part.matches('.cornerback,.b.menu,.quick-nav')) continue
    if (part.matches('header')) {
      part.animate([{zIndex:4},{zIndex:4}],Time)
      continue
    }
    const own = part.getBoundingClientRect()
    // Every part grows about the middle of the page, not about its own.
    const x = (own.x+own.width/2-box.x-box.width/2)/unit*(From-1), y = (own.y+own.height/2-box.y-box.height/2)/unit*(From-1)
    part.animate([{scale:From,translate:`${x}px ${y}px`},{scale:1,translate:'0px 0px'}],{duration:Time,easing:'cubic-bezier(.165,.84,.44,1)'})
  }
  // The guide arrow may stand over the header, so it comes once the page has settled.
  for (const arrow of stage.querySelectorAll('.bob')) arrow.animate([{opacity:0},{opacity:1}],{delay:Time,duration:120,fill:'backwards'})
}
