// สั่นมือถือ (Android รองรับ, iPhone ไม่รองรับ จะข้ามไปเงียบ ๆ)
export const haptic = {
  tap: () => vibrate(15),
  ok: () => vibrate([30, 40, 30]),
  warn: () => vibrate([60, 60, 60]),
  error: () => vibrate([120, 60, 120]),
  win: () => vibrate([60, 40, 60, 40, 160])
}

function vibrate(pattern) {
  try { navigator.vibrate?.(pattern) } catch { /* บางเบราว์เซอร์ห้ามสั่นถ้ายังไม่เคยแตะหน้าจอ */ }
}
