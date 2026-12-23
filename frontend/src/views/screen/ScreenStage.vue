<template>
  <ScreenFrame :title="event?.eventName || ''">
    <div class="stage" :class="{ lift: awake && phase === 'ready' }" @mousemove="wake">
      <div v-if="practice" class="practice"><v-icon size="20">mdi-school-outline</v-icon>โหมดซ้อม ไม่บันทึกผล</div>

      <!-- พร้อมสุ่ม -->
      <template v-if="phase === 'ready'">
        <template v-if="prize">
          <div class="lead">{{ prizeTypeText[prize.prizeType] }}</div>
          <div class="prize-title">{{ prize.prizeName }}</div>
          <div class="sub">{{ count > 1 ? `สุ่มครั้งนี้ ${count} คน · ` : '' }}เหลือ {{ fmtNum(prize.remaining) }} รางวัล</div>
          <div v-if="blocked" class="notice">{{ blocked }}</div>
          <div v-else class="cta"><span class="btn3d" />กดปุ่มเพื่อเริ่มสุ่ม</div>
        </template>
        <div v-else-if="loaded" class="prize-title">{{ prizes.length ? 'สุ่มครบทุกรางวัลแล้ว' : 'ยังไม่ได้ตั้งรางวัล' }}</div>
        <div v-if="notice" class="notice">{{ notice }}</div>
      </template>

      <!-- กำลังหมุน: กดอีกครั้งเพื่อหยุด -->
      <template v-else-if="phase === 'spin' || phase === 'stopping'">
        <div class="lead ny-prize">{{ prize?.prizeName }}</div>
        <div class="spin-box">
          <div v-fit class="spin-name">{{ spinName.fullName }}</div>
          <div class="spin-dept">{{ codeDept(spinName.empCode, spinName.department) }}</div>
        </div>
        <div class="cta" :class="{ hide: phase === 'stopping' }"><span class="btn3d red" />กดอีกครั้งเพื่อหยุด</div>
      </template>

      <!-- ผล -->
      <template v-else>
        <Confetti :key="revealNo" />
        <div class="lead">ผู้โชคดี</div>
        <div class="prize-title ny-prize mb-8">{{ result.prizeName }}</div>
        <WinnerGrid :key="revealNo" :winners="result.winners" :voided="voided">
          <template v-if="!practice" #action="{ winner }">
            <button v-if="!voided.has(winner.drawId)" type="button" tabindex="-1" class="absent" :class="{ show: awake || confirmId === winner.drawId, sure: confirmId === winner.drawId }"
              :disabled="voiding" @click="absent(winner)">{{ confirmId === winner.drawId ? 'คลิกอีกครั้งเพื่อยกเลิกผล' : 'ไม่อยู่ในงาน' }}</button>
          </template>
        </WinnerGrid>
        <div v-if="notice" class="notice">{{ notice }}</div>
        <div class="next">{{ voided.size ? `กดปุ่มเพื่อสุ่มแทน ${voided.size} คน` : 'กดปุ่มเพื่อไปต่อ' }}</div>
      </template>

      <button v-if="!focused && !(awake && phase === 'ready')" type="button" tabindex="-1" class="unfocused"><v-icon size="22">mdi-gesture-tap</v-icon>แตะหน้าจอ 1 ครั้ง ปุ่มถึงจะทำงาน</button>

      <!-- แผงคนคุมจอ: ขึ้นเมื่อขยับเมาส์ คลิกเดียวเลือกได้เลย -->
      <div v-if="phase === 'ready'" class="panel" :class="{ show: awake }">
        <div class="row">
          <span class="row-label">รางวัล</span>
          <div class="opts">
            <button v-for="p in available" :key="p.prizeId" type="button" tabindex="-1" class="opt" :class="{ on: p.prizeId === prizeId }" :aria-pressed="p.prizeId === prizeId" @click="pickPrize(p.prizeId)">
              {{ p.prizeName }}<small>เหลือ {{ fmtNum(p.remaining) }}</small>
            </button>
          </div>
        </div>
        <div v-if="maxCount > 1" class="row">
          <span class="row-label">สุ่มครั้งละ</span>
          <div class="opts">
            <button v-for="n in countOptions" :key="n" type="button" tabindex="-1" class="opt num" :class="{ on: n === count }" :aria-pressed="n === count" @click="setCount(n)">{{ n === maxCount ? `ทั้งหมด (${n})` : `${n} คน` }}</button>
          </div>
        </div>
        <button type="button" tabindex="-1" class="practice-link" @click="togglePractice">{{ practice ? 'ออกจากโหมดซ้อม' : 'ลองซ้อมก่อน (ไม่บันทึกผล)' }}</button>
      </div>
    </div>
  </ScreenFrame>
</template>

<script setup>
// เวทีจับรางวัล: คุมด้วยปุ่ม Enter ปุ่มเดียว  กด = เริ่มหมุน, กด = หยุดและเปิดผล, กด = ไปรางวัลต่อไป
// คนคุมจอใช้ลูกศรซ้าย/ขวาเลือกรางวัล ขึ้น/ลงปรับจำนวนคน หรือขยับเมาส์แล้วคลิกเลือกในแผงด้านล่าง
import { ref, computed, onMounted, onBeforeUnmount } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { eventService, prizeService, drawService } from '@/services/api'
import { useRealtime } from '@/composables/useRealtime'
import { useEnterButton } from '@/composables/useEnterButton'
import { useWakeLock } from '@/composables/useWakeLock'
import { fmtNum, codeDept } from '@/utils/format'
import { vFit } from '@/utils/fit'
import { prizeTypeText, msg } from '@/messages/th'
import ScreenFrame from '@/components/common/ScreenFrame.vue'
import Confetti from '@/components/common/Confetti.vue'
import WinnerGrid from '@/components/common/WinnerGrid.vue'

const MIN_SPIN = 1200     // กดรัว: ต้องหมุนอย่างน้อยเท่านี้ก่อนหยุดได้
const MIN_RESULT = 2500   // กดรัว: ผลต้องค้างบนจออย่างน้อยเท่านี้

const route = useRoute()
const router = useRouter()
const eventId = Number(route.params.eventId)
const practice = computed(() => route.query.practice === '1')

const event = ref(null)
const prizes = ref([])
const pool = ref([])
const loaded = ref(false)
const prizeId = ref(null)
const count = ref(1)
const phase = ref('ready')   // ready -> spin -> stopping -> result
const spinName = ref({})
const result = ref({ prizeName: '', winners: [] })
const voided = ref(new Set())
const revealNo = ref(0)
const notice = ref('')
const awake = ref(false)
const confirmId = ref(null)
const voiding = ref(false)
let phaseAt = 0
let normalCount = null       // จำนวนเดิมก่อนสุ่มแทนคนที่ไม่อยู่
let spinTimer = null
let awakeTimer = null
let confirmTimer = null
useWakeLock(ref(true))

const prize = computed(() => prizes.value.find(p => p.prizeId === prizeId.value))
const available = computed(() => prizes.value.filter(p => p.remaining > 0))
const maxCount = computed(() => Math.max(1, Math.min(500, prize.value?.remaining || 1)))
// จำนวนที่ใช้บ่อย + ทั้งหมดที่เหลือ + ค่าที่ปรับเองด้วยลูกศร
const countOptions = computed(() => [...new Set([1, 2, 3, 5, 10, count.value, maxCount.value])].filter(n => n <= maxCount.value).sort((a, b) => a - b))
const blocked = computed(() => {
  if (practice.value || !event.value) return ''
  if (event.value.status !== 'OPEN') return 'งานนี้ยังไม่เปิด จึงยังสุ่มไม่ได้'
  return pool.value.length ? '' : 'ยังไม่มีคนเช็คอิน จึงยังสุ่มไม่ได้'
})

function setPhase(p) { phase.value = p; phaseAt = Date.now() }

async function loadMeta() {
  const [p, n] = await Promise.all([prizeService.list(eventId), drawService.pool(eventId)])
  prizes.value = p.data.filter(x => x.prizeType !== 'GIFT')
  pool.value = n.data
  // รางวัลที่เลือกอยู่หมดแล้ว: เลื่อนไปรางวัลถัดไปที่ยังเหลือ (ระหว่างหมุน/โชว์ผลยังไม่เปลี่ยน)
  if (phase.value === 'ready' && !(prize.value?.remaining > 0)) prizeId.value = prizes.value.find(x => x.remaining > 0)?.prizeId ?? null
  count.value = phase.value === 'ready' ? Math.min(count.value, maxCount.value) : count.value
  loaded.value = true
}
const refresh = () => loadMeta().catch(e => { notice.value = e.message })

function pickPrize(id) {
  if (phase.value !== 'ready') return
  prizeId.value = id
  notice.value = ''
  setCount(normalCount ?? count.value)
}
function movePrize(d) {
  const list = available.value
  if (!list.length) return
  const i = list.findIndex(p => p.prizeId === prizeId.value)
  pickPrize(list[(i + d + list.length) % list.length].prizeId)
}
function setCount(n) {
  if (phase.value !== 'ready') return
  normalCount = null
  count.value = Math.min(Math.max(1, n), maxCount.value)
}
function togglePractice() { notice.value = ''; router.replace({ query: practice.value ? {} : { practice: '1' } }) }

// ===== ปุ่ม =====
function press() {
  const held = Date.now() - phaseAt
  if (phase.value === 'ready') { if (prize.value && !blocked.value) start() }
  else if (phase.value === 'spin') { if (held > MIN_SPIN) stop() }
  else if (phase.value === 'result') { if (held > MIN_RESULT && !voiding.value) next() }
}

const names = () => (pool.value.length ? pool.value : practiceNames(20))
const practiceNames = n => Array.from({ length: n }, (_, i) => ({ empCode: String(i + 1).padStart(6, '0'), fullName: `ผู้โชคดี ทดสอบ ${i + 1}` }))
function flip() {
  const list = names()
  spinName.value = list[Math.floor(Math.random() * list.length)]
}

function start() {
  notice.value = ''
  setPhase('spin')
  clearInterval(spinTimer)
  flip()
  spinTimer = setInterval(flip, 60)
}

// สุ่มจริงที่ server ตอนกดหยุด: ก่อนหน้านี้ยังไม่มีผลถูกบันทึก ปิดหน้าได้ไม่เสียรางวัล
async function stop() {
  setPhase('stopping')
  let winners
  try {
    winners = practice.value ? practiceDraw() : (await drawService.draw(eventId, { prizeId: prizeId.value, count: count.value })).data
  } catch (e) {
    clearInterval(spinTimer)
    // เน็ตหลุดหลังส่งคำสั่ง: server อาจบันทึกผลไปแล้ว ห้ามชวนให้กดซ้ำทันที
    notice.value = e.message === msg.networkError ? 'เชื่อมต่อระบบไม่ได้ เช็คหน้าผลจับรางวัลก่อนกดใหม่ เพราะผลอาจบันทึกไปแล้ว' : e.message
    setPhase('ready')
    refresh()
    return
  }
  clearInterval(spinTimer)
  result.value = { prizeName: winners[0]?.prizeName || prize.value?.prizeName, winners }
  voided.value = new Set()
  confirmId.value = null
  // ค่อย ๆ ช้าลงราว 3 วินาที แล้วเปิดผล
  let delay = 60
  const slow = () => {
    flip()
    delay *= 1.12
    if (delay < 420) spinTimer = setTimeout(slow, delay)
    else { revealNo.value++; setPhase('result'); refresh() }
  }
  slow()
}
function practiceDraw() {
  const list = [...names()].sort(() => Math.random() - 0.5)
  return list.slice(0, count.value).map((n, i) => ({ ...n, drawId: `p${i}`, prizeName: prize.value.prizeName }))
}

function next() {
  notice.value = ''
  setPhase('ready')
  if (voided.value.size) {
    normalCount ??= count.value
    count.value = voided.value.size
  } else if (normalCount) {
    count.value = normalCount
    normalCount = null
  }
  refresh()
}

// ===== คนถูกรางวัลไม่อยู่: คลิก 2 ครั้งด้วยเมาส์ (ปุ่ม Enter กดแทนไม่ได้) =====
async function absent(w) {
  clearTimeout(confirmTimer)
  if (confirmId.value !== w.drawId) {
    confirmId.value = w.drawId
    confirmTimer = setTimeout(() => { confirmId.value = null }, 4000)
    return
  }
  confirmId.value = null
  voiding.value = true
  notice.value = ''
  try {
    await drawService.void(eventId, w.drawId, 'ไม่อยู่ในงาน')
    voided.value = new Set([...voided.value, w.drawId])
  } catch (e) { notice.value = e.message } finally { voiding.value = false }
}

function wake() {
  awake.value = true
  clearTimeout(awakeTimer)
  awakeTimer = setTimeout(() => { awake.value = false }, 4000)
}

const { focused } = useEnterButton(press, {
  ArrowLeft: () => movePrize(-1), ArrowRight: () => movePrize(1), ArrowUp: () => setCount(count.value + 1), ArrowDown: () => setCount(count.value - 1)
})

useRealtime(eventId, m => {
  if (m.type === 'drawVoid' && result.value.winners.some(w => w.drawId === m.data.drawId)) voided.value = new Set([...voided.value, m.data.drawId])
  if (phase.value === 'ready' && ['draw', 'drawVoid', 'prize', 'checkin', 'reconnected'].includes(m.type)) refresh()
})

onMounted(async () => {
  try { event.value = (await eventService.get(eventId)).data } catch (e) { notice.value = e.message }
  refresh()
})
onBeforeUnmount(() => { clearInterval(spinTimer); clearTimeout(awakeTimer); clearTimeout(confirmTimer) })
</script>

<style scoped>
.stage { position: relative; flex: 1; min-height: 0; display: flex; flex-direction: column; align-items: center; justify-content: center; padding: 0 40px 72px; text-align: center; transition: padding .25s ease; }
/* แผงคนคุมจอเปิดอยู่: ยกข้อความขึ้นไม่ให้โดนบัง */
.stage.lift { padding-bottom: 230px; }
.stage.lift .cta { margin-top: 2vh; }
.lead { font-size: clamp(20px, 2vw, 34px); font-weight: 700; color: var(--ny-primary); margin-bottom: 8px; }
.lead.ny-prize { color: var(--ny-sun-dark); margin-bottom: 24px; }
.prize-title { font-family: var(--ny-font-head); font-size: clamp(48px, 7vw, 120px); font-weight: 700; line-height: 1.3; color: var(--ny-navy); }
.prize-title.ny-prize { font-size: clamp(36px, 4.4vw, 80px); color: var(--ny-sun-dark); }
.sub { font-size: clamp(18px, 1.9vw, 32px); color: var(--ny-muted); }
.spin-box { background: #fff; border: 3px solid var(--ny-sun); color: var(--ny-navy); border-radius: 36px; padding: 48px 72px; width: min(80vw, 1500px); box-shadow: 0 0 0 12px rgba(255, 200, 61, .18), 0 30px 80px -30px rgba(30, 90, 170, .45); }
.spin-name { white-space: nowrap; overflow: hidden; font-family: var(--ny-font-head); font-size: clamp(56px, 7vw, 120px); font-weight: 700; line-height: 1.2; padding-block: .3em; margin-block: -.3em -.08em; }
.spin-dept { font-size: clamp(18px, 1.6vw, 28px); color: var(--ny-muted); min-height: 1.6em; }

/* ปุ่มจำลอง: ยุบลงเป็นจังหวะ บอกว่าให้กดปุ่มจริงที่อยู่ตรงหน้า */
.cta { display: flex; align-items: center; gap: 22px; margin-top: 6vh; font-size: clamp(24px, 2.6vw, 44px); font-weight: 700; color: var(--ny-navy); }
.cta.hide { visibility: hidden; }
.btn3d { width: 1.9em; height: 1.35em; border-radius: 50%; background: var(--ny-sun); box-shadow: 0 .32em 0 var(--ny-sun-dark); animation: push 1.6s ease-in-out infinite; }
.btn3d.red { background: #f05252; box-shadow: 0 .32em 0 #b42318; animation-name: push-red; }
@keyframes push-red { 0%, 55%, 100% { transform: none; } 70% { transform: translateY(.22em); box-shadow: 0 .1em 0 #b42318; } }
@keyframes push { 0%, 55%, 100% { transform: none; } 70% { transform: translateY(.22em); box-shadow: 0 .1em 0 var(--ny-sun-dark); } }
.next { margin-top: 32px; font-size: 20px; color: var(--ny-muted); }
.notice { margin-top: 28px; padding: 12px 24px; border-radius: 14px; background: #fff4e5; color: #92400e; font-size: 22px; font-weight: 600; }

.practice { position: absolute; top: 12px; display: flex; align-items: center; gap: 8px; padding: 8px 20px; border-radius: 999px; background: #7c3aed; color: #fff; font-size: 18px; font-weight: 700; }
.unfocused { position: absolute; bottom: 88px; display: flex; align-items: center; gap: 10px; padding: 12px 26px; border-radius: 999px; background: #c2410c; color: #fff; font-size: 20px; font-weight: 700; z-index: 5; }
.absent { margin-top: 10px; padding: 6px 16px; border-radius: 999px; font-size: 15px; font-weight: 600; color: #b42318; background: #fef0ee; opacity: 0; transition: opacity .2s; }
.absent.show { opacity: 1; }
.absent.sure { background: #b42318; color: #fff; }
.panel { position: absolute; bottom: 20px; z-index: 4; max-width: min(1100px, 94%); display: flex; flex-direction: column; align-items: center; gap: 14px; padding: 18px 26px 12px; border-radius: 24px; background: #fff; border: 1px solid var(--ny-line); box-shadow: 0 24px 60px -28px rgba(30, 90, 170, .5); opacity: 0; pointer-events: none; transition: opacity .2s; }
.panel.show, .panel:hover { opacity: 1; pointer-events: auto; }
.row { width: 100%; display: flex; align-items: center; gap: 18px; }
.row-label { flex: none; width: 92px; text-align: left; font-size: 17px; font-weight: 600; color: var(--ny-muted); }
.opts { display: flex; flex-wrap: wrap; gap: 8px; max-height: 172px; overflow-y: auto; }
.opt { min-height: 52px; padding: 6px 20px; border-radius: 14px; border: 2px solid #dbe7f6; background: #fff; color: var(--ny-ink); font-size: 18px; font-weight: 700; line-height: 1.5; }
.opt small { margin-left: 10px; font-size: 14px; font-weight: 500; color: var(--ny-muted); }
.opt:hover { border-color: var(--ny-primary); }
.opt.on { background: var(--ny-primary); border-color: var(--ny-primary); color: #fff; }
.opt.on small { color: #fff; }
.practice-link { min-height: 36px; padding: 0 14px; background: none; border: 0; font-size: 15px; font-weight: 600; color: #6d28d9; }
.practice-link:hover { text-decoration: underline; }
@media (prefers-reduced-motion: reduce) { .btn3d { animation: none; } }
</style>
