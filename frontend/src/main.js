import { createApp } from 'vue'
import { createPinia } from 'pinia'
import App from './App.vue'
import router from './router'
import vuetify from './plugins/vuetify'
import './theme/global.css'
import './theme/glass.css'
import './theme/panels.css'

// หลังขึ้นเวอร์ชันใหม่ เครื่องที่เปิดหน้าเก่าค้างไว้ (หรือ cache ของแอป) จะหาไฟล์หน้าจอเดิมไม่เจอ
// ไม่งั้นกดเข้าสู่ระบบหรือเปลี่ยนหน้าแล้วค้างเฉย ๆ: โหลดหน้าใหม่ไปยังหน้าที่จะไป (ครั้งเดียวต่อ 30 วินาที กันวนไม่จบ)
function reloadTo(path) {
  const last = +sessionStorage.getItem('ny_reload') || 0
  if (Date.now() - last < 30000) return false
  sessionStorage.setItem('ny_reload', String(Date.now()))
  if (path) location.assign(router.resolve(path).href)
  else location.reload()
  return true
}
const isChunkError = e => /dynamically imported module|Importing a module script failed|error loading dynamically|Failed to fetch|MIME type/i.test(e?.message || '')
window.addEventListener('vite:preloadError', e => { if (reloadTo()) e.preventDefault() })
router.onError((e, to) => { if (isChunkError(e)) reloadTo(to?.fullPath) })

// มีเวอร์ชันใหม่: service worker โหลดไฟล์ใหม่เสร็จแล้วเข้ามาแทนตัวเก่า แต่หน้าที่เปิดอยู่ยังเป็นของเก่า
// - เพิ่งเปิดหน้า ยังไม่มีใครแตะ/พิมพ์/สแกน: โหลดใหม่ทันที
// - ใช้งานอยู่ (กำลังกรอก กำลังจับรางวัล): ไม่ขัดจังหวะ รอไปโหลดใหม่ตอนเปลี่ยนหน้า
if (navigator.serviceWorker?.controller) {
  let touched = false
  let updated = false
  for (const ev of ['pointerdown', 'keydown']) window.addEventListener(ev, () => { touched = true }, { once: true, capture: true })
  navigator.serviceWorker.addEventListener('controllerchange', () => { updated = true; if (!touched) reloadTo() })
  router.beforeEach((to, from) => {
    if (!updated || to.path === from.path) return true
    location.replace(router.resolve(to.fullPath).href)
    return false
  })
}

createApp(App).use(createPinia()).use(router).use(vuetify).mount('#app')
