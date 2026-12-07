<template>
  <ScreenFrame :title="event?.eventName || ''">
    <div class="d-flex flex-column flex-grow-1 align-center justify-center px-10 pb-10" style="min-height:0">
      <!-- รอสุ่ม -->
      <template v-if="phase === 'idle'">
        <div class="ny-eyebrow ny-accent">รางวัลต่อไป</div>
        <div class="prize-title mt-2">{{ nextPrize?.prizeName || 'รอการสุ่มรางวัล' }}</div>
        <div v-if="nextPrize" class="text-h5 mt-3" style="opacity:.8">เหลือ {{ nextPrize.remaining }} รางวัล</div>
        <div class="text-h6 mt-12" style="opacity:.55">ผู้มีสิทธิ์ลุ้น {{ fmtNum(pool.length >= 120 ? stat.checkedIn : pool.length) }} คน</div>
      </template>

      <!-- กำลังหมุน -->
      <template v-else-if="phase === 'spin'">
        <div class="ny-eyebrow ny-prize mb-5" style="font-size:18px">{{ result.prizeName }}</div>
        <div class="spin-box">
          <div class="spin-name">{{ spinName.fullName }}</div>
          <div class="text-h5" style="opacity:.7">{{ spinName.department }}</div>
        </div>
      </template>

      <!-- ผล -->
      <template v-else>
        <Confetti :key="result.prizeName + result.winners.length + revealNo" />
        <div class="ny-eyebrow ny-accent">ผู้โชคดี</div>
        <div class="prize-title ny-prize mb-8">{{ result.prizeName }}</div>
        <div class="winners" :class="{ single: result.winners.length === 1, many: result.winners.length > 12 }">
          <div v-for="(w, i) in result.winners" :key="w.drawId" class="winner" :class="{ void: voided.has(w.drawId) }" :style="{ animationDelay: i * 0.08 + 's' }">
            <div class="name">{{ w.fullName }}</div>
            <div class="dept">{{ w.empCode }} · {{ w.department }}</div>
          </div>
        </div>
      </template>
    </div>
  </ScreenFrame>
</template>

<script setup>
import { ref, computed, onMounted, onBeforeUnmount } from 'vue'
import { useRoute } from 'vue-router'
import { eventService, prizeService, drawService } from '@/services/api'
import { useRealtime } from '@/composables/useRealtime'
import { fmtNum } from '@/utils/format'
import ScreenFrame from '@/components/common/ScreenFrame.vue'
import Confetti from '@/components/common/Confetti.vue'

const eventId = Number(useRoute().params.eventId)
const event = ref(null)
const prizes = ref([])
const pool = ref([])
const stat = ref({ checkedIn: 0 })
const phase = ref('idle')
const result = ref({ prizeName: '', winners: [] })
const spinName = ref({})
const voided = ref(new Set())
const revealNo = ref(0)
const queue = []
let spinTimer = null
let busy = false

const nextPrize = computed(() => prizes.value.find(p => p.prizeType !== 'GIFT' && p.remaining > 0))

async function loadMeta() {
  prizes.value = (await prizeService.list(eventId)).data
  pool.value = (await drawService.pool(eventId)).data
  stat.value = (await eventService.dashboard(eventId)).data.stat
}

// หมุนรายชื่อเร็ว ๆ แล้วค่อย ๆ ช้าลง ~4 วินาที ก่อนเปิดผล (ผลจริงมาจาก server แล้ว)
function play(data) {
  busy = true
  result.value = { prizeName: data.prizeName, winners: data.winners }
  voided.value = new Set()
  phase.value = 'spin'
  const names = pool.value.length ? pool.value : data.winners
  let delay = 50
  const step = () => {
    spinName.value = names[Math.floor(Math.random() * names.length)]
    delay *= 1.07
    if (delay < 420) spinTimer = setTimeout(step, delay)
    else {
      revealNo.value++
      phase.value = 'result'
      busy = false
      loadMeta()
      if (queue.length) setTimeout(() => play(queue.shift()), 6000)
    }
  }
  step()
}

useRealtime(eventId, m => {
  if (m.type === 'draw') busy ? queue.push(m.data) : play(m.data)
  else if (m.type === 'drawVoid') voided.value = new Set([...voided.value, m.data.drawId])
  else if (m.type === 'prize' || m.type === 'checkin') { if (phase.value !== 'spin') loadMeta() }
})

onMounted(async () => {
  event.value = (await eventService.get(eventId)).data
  await loadMeta()
})
onBeforeUnmount(() => clearTimeout(spinTimer))
</script>

<style scoped>
.prize-title { font-family: var(--ny-font-head); font-size: clamp(48px, 6vw, 96px); font-weight: 700; text-align: center; line-height: 1.1; color: var(--ny-navy); text-shadow: 0 0 40px rgba(255, 200, 61, .45); }
.spin-box { background: rgba(255,255,255,.85); border: 2px solid rgba(255, 200, 61, .6); color: var(--ny-navy); backdrop-filter: blur(10px); border-radius: 36px; padding: 56px 80px; text-align: center; min-width: 60vw; box-shadow: 0 0 0 10px rgba(255, 200, 61, .14), 0 30px 80px -30px rgba(30, 90, 170, .45); }
.spin-name { font-family: var(--ny-font-head); font-size: clamp(56px, 7vw, 120px); font-weight: 700; line-height: 1.15; }
.winners { display: grid; grid-template-columns: repeat(auto-fit, minmax(300px, 1fr)); gap: 18px; width: 100%; max-width: 1600px; }
.winners.many { max-height: 62vh; overflow-y: auto; padding: 4px; }
.winners.single { grid-template-columns: 1fr; max-width: 900px; }
.winners.single .name { font-size: clamp(56px, 6vw, 110px); }
.winner { position: relative; z-index: 3; background: #fff; color: var(--ny-navy); border-radius: 22px; padding: 20px 26px; border-top: 5px solid var(--ny-champagne); box-shadow: 0 24px 50px -24px rgba(30, 90, 170, .45); border-left: 1px solid var(--ny-line); border-right: 1px solid var(--ny-line); border-bottom: 1px solid var(--ny-line); animation: pop .5s both; }
.winner.void { opacity: .35; text-decoration: line-through; }
.name { font-family: var(--ny-font-head); font-size: 30px; font-weight: 700; line-height: 1.2; }
.dept { font-size: 16px; color: var(--ny-muted); }
@keyframes pop { from { transform: scale(.85); } to { transform: none; } }
</style>
