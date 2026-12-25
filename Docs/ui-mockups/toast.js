// Words that jump up in the middle of a screen and go by themselves; one at a time. Every page says such a thing with showToast.
document.head.insertAdjacentHTML('beforeend','<link rel="stylesheet" href="toast.css">')
window.showToast = (stage,content) => {
  stage.querySelector('.toast')?.remove()
  stage.insertAdjacentHTML('beforeend',`<div class="toast" role="status">${content}</div>`)
  const note = stage.lastElementChild
  note.onanimationend = () => note.remove()
}
