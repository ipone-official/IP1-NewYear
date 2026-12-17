// เครื่องสแกนแบบ USB (keyboard wedge) สำหรับหน้าตู้: เครื่องพิมพ์ตัวอักษรเร็ว ๆ แล้วปิดท้ายด้วย Enter
// - ปิดท้ายด้วย Enter หรือ Tab ก็ได้ ถ้าเครื่องไม่ส่งอะไรปิดท้าย จะส่งเองเมื่อหยุดพิมพ์ 0.25 วินาที
// - ตัวอักษรห่างกันเกิน 0.5 วินาทีถือว่าคนพิมพ์เอง ไม่ใช่เครื่องสแกน
// - สแกนรหัสเดิมซ้ำภายใน 4 วินาทีจะไม่ส่งซ้ำ
// - เครื่องตู้ตั้งภาษาไทยไว้ก็ใช้ได้ (แปลงตำแหน่งปุ่มกลับเป็นแป้น US)
import { ref, onMounted, onBeforeUnmount } from 'vue'

const US = { Minus: '-_', Equal: '=+', BracketLeft: '[{', BracketRight: ']}', Backslash: '\\|', Semicolon: ';:', Quote: '\'"',
  Comma: ',<', Period: '.>', Slash: '/?', Backquote: '`~', Space: '  ' }
const SHIFT_DIGIT = ')!@#$%^&*('

// ใช้ตำแหน่งปุ่ม (e.code) ก่อนเสมอ: แป้นไทยบางปุ่มพิมพ์ออกมาเป็นตัวอังกฤษอื่น (ปุ่ม 2 = "/", ปุ่ม 3 = "-")
// ถ้าดู e.key จะได้ตัวผิดโดยไม่รู้ตัว ใช้ e.key เฉพาะปุ่มที่ไม่รู้จัก
export function usKey(e) {
  const c = e.code || ''
  if (/^Key[A-Z]$/.test(c)) return e.shiftKey ? c.slice(3) : c.slice(3).toLowerCase()
  if (/^Digit\d$/.test(c)) return e.shiftKey ? SHIFT_DIGIT[+c.slice(5)] : c.slice(5)
  if (/^Numpad\d$/.test(c)) return c.slice(-1)
  if (US[c]) return US[c][e.shiftKey ? 1 : 0]
  return e.key
}

/**
 * @param {(code: string) => void} onCode เรียกเมื่อได้รหัสครบ
 * @returns {{ focused: import('vue').Ref<boolean>, focusPage: () => void }}
 *   focused = หน้านี้รับการพิมพ์อยู่ไหม (ถ้าไปแตะแถบที่อยู่ของ browser เครื่องสแกนจะพิมพ์ไปที่นั่นแทน)
 */
export function useScannerInput(onCode, { minLength = 8 } = {}) {
  let buf = ''
  let lastKey = 0
  let lastCode = ''
  let lastAt = 0
  let idle = null

  function flush() {
    clearTimeout(idle)
    const code = buf.trim()
    buf = ''
    if (code.length < minLength) return
    if (code === lastCode && Date.now() - lastAt < 4000) return
    lastCode = code
    lastAt = Date.now()
    onCode(code)
  }

  function onKey(e) {
    if (e.ctrlKey || e.altKey || e.metaKey) return
    const now = Date.now()
    if (now - lastKey > 500) buf = ''
    lastKey = now
    if (e.key === 'Enter' || e.key === 'Tab') {
      e.preventDefault()   // กัน Tab ย้ายโฟกัสออกจากหน้า
      flush()
    } else if (e.key.length === 1) {
      buf += usKey(e)
      clearTimeout(idle)
      idle = setTimeout(flush, 250)
    }
  }

  const focused = ref(true)
  const onFocus = () => { focused.value = true }
  const onBlur = () => { focused.value = false }
  function focusPage() { window.focus(); document.activeElement?.blur?.(); focused.value = document.hasFocus() }

  onMounted(() => {
    window.addEventListener('keydown', onKey, true)
    window.addEventListener('focus', onFocus)
    window.addEventListener('blur', onBlur)
    focused.value = document.hasFocus()
  })
  onBeforeUnmount(() => {
    window.removeEventListener('keydown', onKey, true)
    window.removeEventListener('focus', onFocus)
    window.removeEventListener('blur', onBlur)
    clearTimeout(idle)
  })

  return { focused, focusPage }
}
