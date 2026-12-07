<template>
  <div class="scanner">
    <div :id="elId" class="scanner-view" />
    <div v-if="error" class="pa-4 text-center text-body-2">
      <v-icon color="error" class="mb-2">mdi-camera-off</v-icon>
      <div>{{ error }}</div>
      <v-btn class="mt-3" size="small" variant="tonal" @click="start">ลองเปิดกล้องอีกครั้ง</v-btn>
    </div>
  </div>
</template>

<script setup>
import { onMounted, onBeforeUnmount, ref } from 'vue'
import { Html5Qrcode } from 'html5-qrcode'

// สแกน QR ด้วยกล้องหลัง ส่ง event "scan" (กันอ่านซ้ำค่าเดิมภายใน 3 วินาที)
const emit = defineEmits(['scan'])
const props = defineProps({ paused: { type: Boolean, default: false } })
const elId = `qr-${Math.random().toString(36).slice(2)}`
const error = ref('')
let qr = null
let last = { text: '', at: 0 }

async function start() {
  error.value = ''
  if (!window.isSecureContext) {
    error.value = 'เปิดกล้องได้เฉพาะเว็บที่เป็น HTTPS (หรือ localhost) เท่านั้น'
    return
  }
  try {
    qr = qr || new Html5Qrcode(elId, { verbose: false })
    await qr.start(
      { facingMode: 'environment' },
      { fps: 10, qrbox: (w, h) => { const s = Math.floor(Math.min(w, h) * 0.7); return { width: s, height: s } } },
      text => {
        const now = Date.now()
        if (props.paused || (text === last.text && now - last.at < 3000)) return
        last = { text, at: now }
        navigator.vibrate?.(60)
        emit('scan', text)
      },
      () => {}
    )
  } catch (e) {
    error.value = 'เปิดกล้องไม่ได้ กรุณาอนุญาตการใช้กล้องในเบราว์เซอร์'
  }
}

onMounted(start)
onBeforeUnmount(async () => {
  try { if (qr?.isScanning) await qr.stop(); qr?.clear() } catch { /* ignore */ }
})
</script>

<style scoped>
.scanner { background: var(--ny-navy); border-radius: 20px; overflow: hidden; color: #e2e8f0; min-height: 280px; box-shadow: var(--ny-shadow); }
.scanner-view :deep(video) { width: 100% !important; display: block; }
</style>
