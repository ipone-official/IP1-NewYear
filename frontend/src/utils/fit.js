// v-fit: ย่อตัวอักษรให้ชื่ออยู่บรรทัดเดียวพอดีกล่อง ถ้าย่อถึง 22px แล้วยังไม่พอ ให้ขึ้นบรรทัดใหม่แทน
function fit(el) {
  el.style.fontSize = ''
  el.style.whiteSpace = ''
  let size = parseFloat(getComputedStyle(el).fontSize)
  while (el.scrollWidth > el.clientWidth && size > 22) {
    size -= 2
    el.style.fontSize = size + 'px'
  }
  if (el.scrollWidth > el.clientWidth) el.style.whiteSpace = 'normal'
}
export const vFit = {
  mounted(el) { requestAnimationFrame(() => fit(el)); el._ro = new ResizeObserver(() => fit(el)); el._ro.observe(el.parentElement) },
  updated(el) { fit(el) },
  unmounted(el) { el._ro?.disconnect() }
}
