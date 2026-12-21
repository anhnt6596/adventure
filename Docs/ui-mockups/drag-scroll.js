function enableDragScroll(list,axis='vertical') {
  const horizontal = axis==='horizontal'
  const position = horizontal?'scrollLeft':'scrollTop'
  const coordinate = horizontal?'clientX':'clientY'
  const limit = ()=>horizontal ? list.scrollWidth-list.clientWidth : list.scrollHeight-list.clientHeight
  let drag = null
  let frame
  const stop = () => cancelAnimationFrame(frame)
  document.addEventListener('pointerdown',stop,true)
  list.addEventListener('wheel',stop,{passive:true})
  if (horizontal) list.addEventListener('wheel',event=>{
    if (event.ctrlKey || event.shiftKey || Math.abs(event.deltaX)>=Math.abs(event.deltaY) || limit()<=0) return
    event.preventDefault()
    const unit = event.deltaMode===1?16:event.deltaMode===2?list.clientWidth:1
    list.scrollLeft += event.deltaY*unit
  },{passive:false})
  list.addEventListener('dragstart',event => event.preventDefault())
  list.addEventListener('pointerdown',event => {
    if (event.pointerType !== 'mouse' || event.button !== 0 || limit()<=0) return
    const bounds = list.getBoundingClientRect()
    if (horizontal ? event.clientY>=bounds.top+list.clientHeight : event.clientX>=bounds.left+list.clientWidth) return
    drag = {id:event.pointerId,start:event[coordinate],origin:list[position],last:event[coordinate],time:event.timeStamp,speed:0}
  })
  window.addEventListener('pointermove',event => {
    if (event.pointerId !== drag?.id) return
    if (!(event.buttons & 1)) return endDrag(event)
    const offset = drag.start - event[coordinate]
    if (!list.hasPointerCapture(event.pointerId)) {
      if (Math.abs(offset) < 6) return
      list.setPointerCapture(event.pointerId)
      list.classList.add('dragging')
    }
    list[position] = drag.origin + offset
    drag.speed = (drag.last - event[coordinate]) / Math.max(8,event.timeStamp - drag.time)
    drag.last = event[coordinate]
    drag.time = event.timeStamp
  })
  function endDrag(event) {
    if (event.pointerId !== drag?.id) return
    const {speed,time} = drag
    drag = null
    list.classList.remove('dragging')
    if (event.type !== 'pointerup' || event.timeStamp - time > 80 || !speed) return
    let velocity = Math.max(-2.5,Math.min(2.5,speed))
    let last = performance.now()
    function glide(now) {
      const elapsed = Math.min(40,Math.max(1,now-last))
      last = now
      list[position] += velocity * elapsed
      velocity *= Math.exp(-elapsed/180)
      if (Math.abs(velocity) > .04 && list[position] > 0 && list[position] < limit())
        frame = requestAnimationFrame(glide)
    }
    frame = requestAnimationFrame(glide)
  }
  window.addEventListener('pointerup',endDrag)
  window.addEventListener('pointercancel',endDrag)
}
