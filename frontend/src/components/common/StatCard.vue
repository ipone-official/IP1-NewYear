<template>
  <v-card class="pa-5 stat" :class="`tone-${tone}`">
    <div class="d-flex align-start ga-3">
      <div class="label">{{ label }}</div>
      <v-spacer />
      <div v-if="icon" class="ico"><v-icon size="20">{{ icon }}</v-icon></div>
    </div>
    <div class="d-flex align-baseline ga-2 mt-2">
      <span class="num tabular">{{ fmtNum(shown) }}</span>
      <span v-if="suffix" class="text-h6 text-muted">{{ suffix }}</span>
      <span v-if="total != null" class="text-body-1 text-muted tabular">/ {{ fmtNum(total) }}</span>
    </div>
    <div v-if="total" class="track mt-3"><div class="fill" :style="{ width: pct(value, total) + '%' }" /></div>
    <div v-if="hint" class="text-caption text-muted mt-2">{{ hint }}</div>
  </v-card>
</template>

<script setup>
import { ref, watch } from 'vue'
import { fmtNum, pct } from '@/utils/format'
// tone: blue | sky | gold | green
const props = defineProps({ label: String, value: Number, total: Number, hint: String, icon: String, suffix: String, tone: { type: String, default: 'blue' } })

// ตัวเลขนับขึ้นแบบนุ่ม ๆ เมื่อค่าเปลี่ยน
const shown = ref(0)
let raf = 0
watch(() => props.value, (to) => {
  cancelAnimationFrame(raf)
  const from = shown.value, target = Number(to) || 0, start = performance.now(), dur = 700
  if (matchMedia('(prefers-reduced-motion: reduce)').matches) { shown.value = target; return }
  const tick = now => {
    const k = Math.min(1, (now - start) / dur), e = 1 - Math.pow(1 - k, 3)
    shown.value = Math.round(from + (target - from) * e)
    if (k < 1) raf = requestAnimationFrame(tick)
  }
  raf = requestAnimationFrame(tick)
}, { immediate: true })
</script>

<style scoped>
.stat { --c: var(--ny-primary); --soft: var(--ny-ice); }
.tone-sky { --c: #0284c7; --soft: #e0f2fe; }
.tone-gold { --c: #b7791f; --soft: #fff4dc; }
.tone-green { --c: #16a34a; --soft: #dcfce7; }
.label { font-size: 14px; font-weight: 600; color: var(--ny-muted); line-height: 1.4; padding-top: 4px; }
.ico { width: 38px; height: 38px; border-radius: 50%; flex: none; display: grid; place-items: center; background: var(--soft); color: var(--c); }
.num { font-family: var(--ny-font-head); font-size: 44px; font-weight: 800; line-height: 1; letter-spacing: -0.03em; color: var(--ny-ink); }
.stat { position: relative; overflow: hidden; }
.stat > * { position: relative; z-index: 1; }
.track { height: 6px; border-radius: 99px; background: var(--soft); overflow: hidden; }
.fill { height: 100%; border-radius: 99px; background: var(--c); transition: width .6s ease; }
</style>
