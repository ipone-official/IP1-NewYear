<template>
  <div class="screen ny-hero ny-pattern" @dblclick="full">
    <Sparkles :count="60" />
    <div class="glow" />
    <header class="d-flex align-center px-10 pt-8">
      <div class="ny-mark" style="width:60px;height:60px;border-radius:18px"><v-icon size="32">mdi-qrcode</v-icon></div>
      <div class="ml-4">
        <div class="ny-eyebrow ny-accent">I.P. One · Happy New Year</div>
        <div class="text-h5 font-weight-bold">{{ title }}</div>
      </div>
      <v-spacer />
      <div class="text-right">
        <div class="clock tabular">{{ clock }}</div>
        <div class="text-caption" style="color:var(--ny-muted)">ดับเบิลคลิกเพื่อเต็มจอ</div>
      </div>
    </header>
    <main class="content"><slot /></main>
  </div>
</template>

<script setup>
import { ref, onMounted, onBeforeUnmount } from 'vue'
import Sparkles from './Sparkles.vue'
defineProps({ title: String })
const clock = ref('')
let t = null
const tick = () => { clock.value = new Date().toLocaleTimeString('th-TH', { hour: '2-digit', minute: '2-digit' }) }
// จอใหญ่ไม่ต้องมีแถบเลื่อนของหน้าเว็บ
onMounted(() => { tick(); t = setInterval(tick, 10000); document.documentElement.style.overflow = 'hidden' })
onBeforeUnmount(() => { clearInterval(t); document.documentElement.style.overflow = '' })
const full = () => (document.fullscreenElement ? document.exitFullscreen() : document.documentElement.requestFullscreen())
</script>

<style scoped>
.screen { position: fixed; inset: 0; overflow: hidden; display: flex; flex-direction: column; user-select: none; }
.glow { position: absolute; left: 50%; top: 55%; width: 70vw; height: 70vw; transform: translate(-50%, -50%); border-radius: 50%;
  background: radial-gradient(circle, rgba(255, 255, 255, .9), rgba(207, 234, 255, .35) 45%, transparent 65%); pointer-events: none; }
header, .content { position: relative; z-index: 1; }
.content { flex: 1; display: flex; flex-direction: column; min-height: 0; }
.clock { font-family: var(--ny-font-head); font-size: 32px; font-weight: 700; color: var(--ny-navy); }
</style>
