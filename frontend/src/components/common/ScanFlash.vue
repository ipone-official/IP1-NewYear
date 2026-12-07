<template>
  <Teleport to="body">
    <transition name="flash">
      <div v-if="shown" :key="tick" class="scan-flash" :class="shown.kind" role="status" aria-live="assertive">
        <div class="card">
          <div class="icon"><v-icon size="64">{{ icons[shown.kind] }}</v-icon></div>
          <div class="title">{{ shown.title }}</div>
          <div v-if="shown.name" class="name">{{ shown.name }}</div>
          <div v-if="shown.extra || shown.message" class="extra">{{ shown.extra || shown.message }}</div>
        </div>
      </div>
    </transition>
  </Teleport>
</template>

<script setup>
// ผลการสแกนแบบเต็มจอชั่วครู่ (เขียว/เหลือง/แดง) เจ้าหน้าที่เห็นได้ทันทีโดยไม่ต้องก้มอ่าน
// แตะผ่านได้ ไม่บังการทำงาน หายเองใน ~1.4 วินาที (ผิดพลาดค้างนานกว่า)
import { ref, watch, onBeforeUnmount } from 'vue'
import { haptic } from '@/utils/haptics'

const props = defineProps({ result: Object })
const shown = ref(null)
const tick = ref(0)
const icons = { ok: 'mdi-check-bold', warn: 'mdi-alert', error: 'mdi-close-thick' }
let t = null

watch(() => props.result, r => {
  if (!r) return
  clearTimeout(t)
  shown.value = r
  tick.value++
  haptic[r.kind]?.()
  t = setTimeout(() => { shown.value = null }, r.kind === 'error' ? 2200 : r.kind === 'warn' ? 1800 : 1300)
})
onBeforeUnmount(() => clearTimeout(t))
</script>

<style scoped>
.scan-flash { position: fixed; inset: 0; z-index: 3200; display: grid; place-items: center; padding: 24px; pointer-events: none; }
.scan-flash.ok { background: rgba(22, 163, 74, .9); }
.scan-flash.warn { background: rgba(234, 160, 11, .92); }
.scan-flash.error { background: rgba(220, 38, 38, .9); }
.card { display: flex; flex-direction: column; align-items: center; text-align: center; color: #fff; max-width: 560px; }
.icon { width: 112px; height: 112px; display: grid; place-items: center; border-radius: 50%; background: rgba(255, 255, 255, .22);
  box-shadow: 0 0 0 14px rgba(255, 255, 255, .1); animation: icon-in .5s var(--ease-spring); }
.title { margin-top: 26px; font-size: clamp(26px, 5vw, 40px); font-weight: 800; line-height: 1.25; }
.name { margin-top: 6px; font-size: clamp(22px, 4vw, 32px); font-weight: 700; }
.extra { margin-top: 10px; font-size: 18px; opacity: .92; }
@keyframes icon-in { from { transform: scale(.4); opacity: 0; } }
.flash-enter-active { transition: opacity .16s ease; }
.flash-leave-active { transition: opacity .35s ease; }
.flash-enter-from, .flash-leave-to { opacity: 0; }
@media (prefers-reduced-motion: reduce) { .icon { animation: none; } }
</style>
