import { onBeforeUnmount, watch, unref, isRef } from 'vue'
import { joinEvent, leaveEvent, onUpdate } from '@/services/realtime'

// ใช้ในหน้า: useRealtime(eventIdRef, msg => { ... }) เข้ากลุ่มงาน และออกเองเมื่อปิดหน้า
export function useRealtime(eventId, handler) {
  let current = null
  const off = onUpdate(handler)
  const sw = async id => {
    if (current) await leaveEvent(current)
    current = id || null
    if (current) await joinEvent(current)
  }
  if (isRef(eventId)) watch(eventId, sw, { immediate: true })
  else sw(unref(eventId))
  onBeforeUnmount(() => {
    off()
    if (current) leaveEvent(current)
  })
}
