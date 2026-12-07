import { onBeforeUnmount, watch } from 'vue'

// ไม่ให้จอดับระหว่างที่ active เป็น true (เช่น เปิด QR เต็มจอรอคิว)
// เบราว์เซอร์คืน lock เองเมื่อสลับแอป จึงขอใหม่ตอนกลับมาที่หน้านี้
export function useWakeLock(active) {
  let lock = null
  const supported = typeof navigator !== 'undefined' && 'wakeLock' in navigator

  async function acquire() {
    if (!supported || lock || document.visibilityState !== 'visible') return
    try {
      lock = await navigator.wakeLock.request('screen')
      lock.addEventListener('release', () => { lock = null })
    } catch { lock = null }
  }
  async function release() {
    const l = lock
    lock = null
    try { await l?.release() } catch { /* ปล่อยไปแล้ว */ }
  }
  const onVisible = () => { if (active.value && document.visibilityState === 'visible') acquire() }

  document.addEventListener('visibilitychange', onVisible)
  watch(active, v => (v ? acquire() : release()), { immediate: true })
  onBeforeUnmount(() => { document.removeEventListener('visibilitychange', onVisible); release() })
  return { supported }
}
