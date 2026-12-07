<template>
  <v-snackbar v-model="state.show" :timeout="state.timeout" location="top" color="transparent" elevation="0"
    content-class="ny-toast-wrap" :min-width="0">
    <div class="ny-toast" :class="state.color">
      <div class="ico"><v-icon size="20">{{ icon }}</v-icon></div>
      <div class="body">
        <div class="ttl">{{ title }}</div>
        <div class="txt">{{ state.text }}</div>
      </div>
      <v-btn icon="mdi-close" size="small" variant="text" density="comfortable" class="close" @click="state.show = false" />
    </div>
  </v-snackbar>
</template>

<script setup>
import { computed } from 'vue'
import { useToast } from '@/composables/useToast'
const { state } = useToast()
const icon = computed(() => ({ success: 'mdi-check-bold', error: 'mdi-alert-circle-outline', info: 'mdi-information-variant' }[state.color] || 'mdi-bell-outline'))
const title = computed(() => ({ success: 'สำเร็จ', error: 'ทำรายการไม่ได้', info: 'แจ้งเตือน' }[state.color] || 'แจ้งเตือน'))
</script>

<style>
.ny-toast-wrap { box-shadow: none !important; padding: 0 !important; background: transparent !important; }
.ny-toast-wrap .v-snackbar__content { padding: 0 !important; }
</style>

<style scoped>
.ny-toast {
  display: flex; align-items: center; gap: 12px;
  min-width: 300px; max-width: min(520px, 92vw);
  padding: 12px 8px 12px 12px;
  border-radius: 16px;
  color: var(--ny-ink);
  background: rgba(255, 255, 255, .72);
  -webkit-backdrop-filter: blur(26px) saturate(180%);
  border: 1px solid var(--glass-edge);
  box-shadow: 0 18px 40px -16px rgba(30, 90, 170, .4);
  backdrop-filter: blur(26px) saturate(180%);
  animation: ny-toast-in .5s var(--ease-spring);
}
@keyframes ny-toast-in { from { transform: translateY(-16px) scale(.94); opacity: 0; } }
.ico { width: 36px; height: 36px; border-radius: 12px; display: grid; place-items: center; flex: none; color: #fff; }
.success .ico { background: linear-gradient(145deg, #22c55e, #15803d); box-shadow: 0 6px 16px -6px rgba(34, 197, 94, .8); }
.error .ico { background: linear-gradient(145deg, #f87171, #dc2626); box-shadow: 0 6px 16px -6px rgba(248, 113, 113, .8); }
.info .ico { background: linear-gradient(145deg, #5cc0ff, #1e7be6); box-shadow: 0 6px 16px -6px rgba(56, 189, 248, .8); }
.body { flex: 1; min-width: 0; }
.ttl { font-weight: 700; font-size: 14px; line-height: 1.3; }
.txt { font-size: 13.5px; line-height: 1.5; color: var(--ny-muted); word-break: break-word; }
.close { color: var(--ny-muted); flex: none; }
</style>
