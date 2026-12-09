<template>
  <section class="spin" :class="state">
    <div class="box-wrap" aria-hidden="true">
      <div class="box">
        <div class="lid"><i class="ribbon-v" /><i class="bow" /></div>
        <div class="body"><i class="ribbon-v" /></div>
      </div>
      <div v-if="state === 'open'" class="rays" />
    </div>

    <template v-if="state === 'open'">
      <div class="label">คุณได้รับ</div>
      <div class="gift">{{ giftName }}</div>
      <div class="hint">เลื่อนลงไปดู QR รับของ แล้วยื่นให้เจ้าหน้าที่ที่จุดแจกของ</div>
    </template>
    <template v-else>
      <div class="title">คุณได้สิทธิ์ลุ้นของขวัญ 1 ชุด</div>
      <div class="hint">กดเปิดกล่องเพื่อสุ่มว่าได้ชุดไหน สุ่มได้ครั้งเดียว</div>
      <v-btn class="mt-4" color="sun" size="x-large" block rounded="lg" :loading="state === 'shaking'" :disabled="state === 'shaking'"
        prepend-icon="mdi-gift-open-outline" @click="spin">เปิดกล่องลุ้นของขวัญ</v-btn>
    </template>
  </section>
</template>

<script setup>
import { ref } from 'vue'
import { meService } from '@/services/api'
import { useToast } from '@/composables/useToast'
import { haptic } from '@/utils/haptics'

const props = defineProps({ eventId: { type: Number, required: true } })
const emit = defineEmits(['start', 'done'])
const toast = useToast()
const state = ref('idle')   // idle -> shaking -> open
const giftName = ref('')

const wait = ms => new Promise(r => setTimeout(r, ms))

async function spin() {
  haptic.tap()
  emit('start')
  state.value = 'shaking'
  try {
    // ลุ้นอย่างน้อย 1.8 วินาที แม้ API จะตอบเร็ว
    const [r] = await Promise.all([meService.giftSpin(props.eventId), wait(1800)])
    giftName.value = r.data.giftName
    state.value = 'open'
    haptic.win()
    emit('done', r.data)
  } catch (e) {
    state.value = 'idle'
    haptic.error()
    toast.error(e)
  }
}
</script>

<style scoped>
.spin { position: relative; margin-top: 22px; padding: 26px 22px 22px; border-radius: 26px; text-align: center; overflow: hidden;
  background: radial-gradient(220px 140px at 50% 0%, rgba(255, 200, 61, .35), transparent 70%), #fff;
  box-shadow: 0 18px 30px -18px rgba(30, 90, 170, .3), inset 0 0 0 2px #ffe7a3; }
.title { margin-top: 14px; font-family: var(--ny-font-head); font-size: 20px; font-weight: 700; color: var(--ny-ink); }
.hint { margin-top: 4px; font-size: 13.5px; line-height: 1.55; color: var(--ny-muted); }
.label { margin-top: 14px; font-size: 14px; color: var(--ny-muted); }
.gift { font-family: var(--ny-font-head); font-size: 28px; font-weight: 800; line-height: 1.2; color: var(--ny-navy); word-break: break-word;
  animation: reveal .6s var(--ease-spring, cubic-bezier(.2, 1.4, .4, 1)) both; }

/* กล่องของขวัญวาดด้วย CSS */
.box-wrap { position: relative; width: 120px; height: 112px; margin: 0 auto; }
.box { position: absolute; inset: 0; }
.body { position: absolute; left: 10px; right: 10px; bottom: 0; height: 70px; border-radius: 10px;
  background: linear-gradient(160deg, #3b97f2, var(--ny-primary)); box-shadow: 0 12px 20px -10px rgba(30, 123, 230, .8); }
.lid { position: absolute; left: 2px; right: 2px; top: 22px; height: 26px; border-radius: 8px; z-index: 1;
  background: linear-gradient(160deg, #5aa9f6, #2b86e8); transform-origin: 10% 100%; }
.ribbon-v { position: absolute; left: 50%; top: 0; bottom: 0; width: 16px; transform: translateX(-50%); background: var(--ny-sun); }
.bow { position: absolute; left: 50%; top: -20px; width: 46px; height: 24px; transform: translateX(-50%);
  background: radial-gradient(circle at 25% 60%, var(--ny-sun) 0 11px, transparent 12px), radial-gradient(circle at 75% 60%, var(--ny-sun) 0 11px, transparent 12px); }

.shaking .box { animation: shake .45s ease-in-out infinite; }
.open .lid { animation: lid-off .55s ease-out forwards; }
.rays { position: absolute; left: 50%; top: 40%; width: 260px; height: 260px; transform: translate(-50%, -50%); z-index: -1; border-radius: 50%;
  background: repeating-conic-gradient(rgba(255, 200, 61, .35) 0 12deg, transparent 12deg 30deg); animation: rays 6s linear infinite; }

@keyframes shake { 0%, 100% { transform: rotate(0); } 25% { transform: rotate(-9deg) translateY(-3px); } 75% { transform: rotate(9deg) translateY(-3px); } }
@keyframes lid-off { to { transform: translate(-18px, -36px) rotate(-28deg); opacity: .0; } }
@keyframes rays { to { transform: translate(-50%, -50%) rotate(360deg); } }
@keyframes reveal { from { transform: scale(.6); opacity: 0; } }
@media (prefers-reduced-motion: reduce) { .shaking .box, .rays { animation: none; } }
</style>
