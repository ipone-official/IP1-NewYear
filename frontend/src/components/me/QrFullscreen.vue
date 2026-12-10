<template>
  <Teleport to="body">
    <transition name="qrfs">
      <div v-if="modelValue" class="qrfs" role="dialog" aria-modal="true" aria-label="QR ประจำตัวแบบเต็มจอ" @click="close">
        <div class="inner" @click.stop>
          <div class="who">
            <div class="name">{{ name }}</div>
            <div class="sub">{{ sub }}</div>
          </div>
          <div class="code"><QrImage :value="value" :size="360" :dark="qrDark" /></div>
          <div v-if="barcode" class="bc">
            <Barcode128 :value="barcode" :height="100" />
            <div class="bc-num">{{ barcode }}</div>
          </div>
          <div class="hint">
            <v-icon size="16">{{ wake.supported ? 'mdi-cellphone-lock' : 'mdi-brightness-7' }}</v-icon>
            {{ wake.supported ? 'จอจะไม่ดับระหว่างเปิดหน้านี้' : 'เพิ่มความสว่างหน้าจอจะสแกนง่ายขึ้น' }}
          </div>
        </div>
        <button class="close" type="button" @click.stop="close"><v-icon>mdi-close</v-icon> ปิด</button>
      </div>
    </transition>
  </Teleport>
</template>

<script setup>
// QR เต็มจอบนพื้นขาว ให้สแกนง่ายที่สุด และไม่ให้จอดับระหว่างรอคิว
import { computed, onBeforeUnmount, watch } from 'vue'
import Barcode128 from '@/components/common/Barcode128.vue'
import QrImage from '@/components/common/QrImage.vue'
import { qrDark } from '@/theme'
import { useWakeLock } from '@/composables/useWakeLock'

const props = defineProps({ modelValue: Boolean, value: String, barcode: String, name: String, sub: String })
const emit = defineEmits(['update:modelValue'])
const close = () => emit('update:modelValue', false)

const wake = useWakeLock(computed(() => props.modelValue))
const onKey = e => { if (e.key === 'Escape') close() }
watch(() => props.modelValue, v => (v ? window.addEventListener('keydown', onKey) : window.removeEventListener('keydown', onKey)))
onBeforeUnmount(() => window.removeEventListener('keydown', onKey))
</script>

<style scoped>
.qrfs { position: fixed; inset: 0; z-index: 3500; display: flex; flex-direction: column; align-items: center; justify-content: center;
  padding: max(24px, env(safe-area-inset-top)) 20px max(24px, env(safe-area-inset-bottom)); background: #fff; }
.inner { display: flex; flex-direction: column; align-items: center; gap: 22px; width: 100%; max-width: 440px; text-align: center; }
.name { font-size: 24px; font-weight: 800; line-height: 1.25; color: var(--ny-ink); word-break: break-word; }
.sub { margin-top: 2px; font-size: 14px; color: var(--ny-muted); }
.code { padding: 14px; border-radius: 24px; box-shadow: inset 0 0 0 1px #e3ecf8; line-height: 0; }
.code :deep(img) { width: min(82vw, 46vh, 400px) !important; height: auto !important; }
.bc { width: min(88vw, 440px); }
.bc-num { margin-top: 4px; font-size: 14px; letter-spacing: .16em; color: var(--ny-muted); font-variant-numeric: tabular-nums; }
.hint { display: inline-flex; align-items: center; gap: 6px; font-size: 13.5px; color: var(--ny-muted); }
.close { position: absolute; bottom: max(24px, env(safe-area-inset-bottom)); display: inline-flex; align-items: center; gap: 4px;
  height: 46px; padding: 0 24px; border-radius: 999px; background: rgba(30, 90, 170, .08); color: var(--ny-ink); font-weight: 700; font-size: 15px; }
.qrfs-enter-active { transition: opacity .25s ease; }
.qrfs-enter-active .inner { transition: transform .45s var(--ease-spring); }
.qrfs-leave-active { transition: opacity .15s ease; }
.qrfs-enter-from, .qrfs-leave-to { opacity: 0; }
.qrfs-enter-from .inner { transform: scale(.9); }
</style>
