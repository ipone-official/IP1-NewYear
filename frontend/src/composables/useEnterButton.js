// ปุ่มกด USB ที่ส่งปุ่ม Enter (หรือ Space) เหมือนแป้นพิมพ์ สำหรับหน้าจอที่คุมด้วยปุ่มเดียว
// - กดค้างนับเป็นครั้งเดียว
// - Enter ที่ตามหลังตัวอักษรทันทีคือเครื่องสแกนบัตร ไม่ใช่ปุ่ม: ไม่นับ
import { ref, onMounted, onBeforeUnmount } from 'vue'

/**
 * @param {() => void} onPress กดปุ่ม 1 ครั้ง
 * @param {Record<string, () => void>} keys ปุ่มลัดอื่นสำหรับคนคุมจอ เช่น { ArrowLeft: fn }
 */
export function useEnterButton(onPress, keys = {}) {
  const focused = ref(true)
  let typedAt = 0

  function onKey(e) {
    if (e.ctrlKey || e.altKey || e.metaKey) return
    if (e.key === 'Enter' || e.code === 'Space') {
      // กันไม่ให้ไปกดปุ่มบนจอที่เพิ่งคลิกไว้ด้วยเมาส์
      e.preventDefault()
      e.stopPropagation()
      if (!e.repeat && Date.now() - typedAt > 300) onPress()
    } else if (keys[e.key]) {
      e.preventDefault()
      keys[e.key]()
    } else if (e.key.length === 1) typedAt = Date.now()
  }
  // เบราว์เซอร์สั่งคลิกปุ่มที่โฟกัสตอนปล่อย Space
  const onKeyUp = e => { if (e.code === 'Space') e.preventDefault() }
  const onFocus = () => { focused.value = true }
  const onBlur = () => { focused.value = false }

  onMounted(() => {
    window.addEventListener('keydown', onKey, true)
    window.addEventListener('keyup', onKeyUp, true)
    window.addEventListener('focus', onFocus)
    window.addEventListener('blur', onBlur)
    focused.value = document.hasFocus()
  })
  onBeforeUnmount(() => {
    window.removeEventListener('keydown', onKey, true)
    window.removeEventListener('keyup', onKeyUp, true)
    window.removeEventListener('focus', onFocus)
    window.removeEventListener('blur', onBlur)
  })
  return { focused }
}
