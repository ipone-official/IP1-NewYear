<template>
  <div class="stage" @dblclick="full">
    <div class="poster">
      <Sparkles :count="40" />

      <header class="hero">
        <div class="brand">
          <img :src="logo" alt="I.P. One" class="logo">
          <div class="brand-text">
            <div class="brand-sm">I.P. One · Happy New Year</div>
            <div class="brand-ev">{{ event?.eventName || '' }}</div>
          </div>
          <div class="clock tabular">{{ clock }}</div>
        </div>
        <h1 class="title">จุดรับของขวัญ</h1>
        <div class="count">
          <div class="count-text">รับของแล้ว <b class="tabular">{{ fmtNum(stat.giftClaimed) }}</b> จาก {{ fmtNum(stat.giftTotal) }} ชิ้นที่สุ่มได้</div>
          <div class="count-bar"><div :style="{ width: pctClaimed + '%' }" /></div>
        </div>
      </header>

      <div class="body">
        <section class="card scan">
          <div class="box" aria-hidden="true">
            <v-icon class="box-gift">mdi-gift-open-outline</v-icon>
            <span class="beam" />
          </div>
          <div class="card-body">
            <div class="card-title">ยื่นบัตรให้เครื่องสแกน</div>
            <div class="card-sub">QR หรือบาร์โค้ดในมือถือ หรือบาร์โค้ดที่ปริ้นมา ระบบจะบอกว่าได้ของชิ้นไหน แล้วบันทึกว่ารับแล้วให้เอง</div>
            <div class="ready" :class="{ busy, off: !focused }" @click="focusPage">
              <i />{{ busy ? 'กำลังตรวจ...' : focused ? 'เครื่องสแกนพร้อม' : 'แตะหน้าจอ 1 ครั้ง ให้เครื่องสแกนพร้อม' }}
            </div>
          </div>
        </section>

        <div class="tip"><v-icon>mdi-information-outline</v-icon><span>ยังไม่ได้กดลุ้นของขวัญในมือถือ ก็สแกนรับได้เลย ระบบสุ่มให้ตอนสแกน</span></div>

        <section class="recent">
          <div class="recent-head"><v-icon>mdi-gift-outline</v-icon>เพิ่งรับของ</div>
          <TransitionGroup name="row" tag="ol" class="rows">
            <li v-for="r in recent" :key="r.key" class="row">
              <span class="av">{{ initial(r.fullName) }}</span>
              <span class="who">
                <span class="nm">{{ r.fullName }}</span>
                <span class="code tabular">{{ r.empCode }}</span>
              </span>
              <span class="prize">{{ r.prizeName }}</span>
              <span class="t tabular">{{ fmtTime(r.at) }}</span>
            </li>
          </TransitionGroup>
          <div v-if="!recent.length" class="empty">
            <v-icon>mdi-gift-outline</v-icon>
            <span>ยังไม่มีคนรับของ</span>
          </div>
        </section>

        <div class="help">สแกนไม่ผ่าน หรือมีปัญหา แจ้งเจ้าหน้าที่ข้างจุดแจกของ</div>
      </div>

      <!-- ผลสแกน: ชื่อ + ของที่ต้องหยิบให้ ตัวใหญ่ให้เจ้าหน้าที่เห็นชัด -->
      <Transition name="pop">
        <div v-if="result" class="result" :class="result.kind" @click="closeResult">
          <div class="result-card" @click.stop>
            <v-icon class="r-icon">{{ icons[result.kind] }}</v-icon>
            <div class="r-title">{{ result.title }}</div>
            <div v-if="result.name" class="r-name">{{ result.name }}</div>
            <div v-if="result.items?.length" class="r-items">
              <div v-for="d in result.items" :key="d.drawId" class="r-item">
                <v-icon>{{ d.prizeType === 'GIFT' ? 'mdi-gift' : 'mdi-trophy' }}</v-icon>{{ d.prizeName }}
              </div>
            </div>
            <div v-if="result.text" class="r-text">{{ result.text }}</div>
            <div v-if="result.others?.length" class="r-others">
              <div class="r-others-head">ยังมีรางวัลค้างรับ ให้ของแล้วแตะปุ่ม</div>
              <button v-for="d in result.others" :key="d.drawId" type="button" class="r-claim" :disabled="busy" @click="claimOther(d)">
                <v-icon>mdi-trophy-outline</v-icon><span>{{ d.prizeName }}</span><b>ให้ของแล้ว</b>
              </button>
            </div>
            <button type="button" class="r-close" @click="closeResult">ปิด</button>
          </div>
        </div>
      </Transition>
    </div>
  </div>
</template>

<script setup>
// ตู้จุดรับของขวัญ (จอแนวตั้ง 9:16 แบบเดียวกับตู้เช็คอิน) ต่อเครื่องสแกน USB
// สแกนบัตร: ถ้ายังไม่ได้สุ่มของขวัญ ระบบสุ่มให้ แล้วบันทึกรับของขวัญ (ชุด A/B) ทันที
// รางวัลประเภทอื่นที่ค้างรับ (จับฉลาก/รางวัลใหญ่) ไม่บันทึกเอง ให้เจ้าหน้าที่แตะยืนยันตอนให้ของจริง
import { ref, computed, onMounted, onBeforeUnmount } from 'vue'
import { useRoute } from 'vue-router'
import { eventService, drawService } from '@/services/api'
import { useRealtime } from '@/composables/useRealtime'
import { useScannerInput } from '@/composables/useScannerInput'
import { fmtNum, fmtTime, initial } from '@/utils/format'
import { beep } from '@/utils/beep'
import Sparkles from '@/components/common/Sparkles.vue'
import logo from '@/assets/logo-ipone-white.png'

const eventId = Number(useRoute().params.eventId)
const event = ref(null)
const stat = ref({ giftClaimed: 0, giftTotal: 0 })
const recent = ref([])
const busy = ref(false)
const result = ref(null)
const icons = { ok: 'mdi-gift', warn: 'mdi-information', error: 'mdi-alert-circle' }
let hide = null
let wakeLock = null
let clockTimer = null

const clock = ref('')
const tickClock = () => { clock.value = new Date().toLocaleTimeString('th-TH', { hour: '2-digit', minute: '2-digit' }) }
const pctClaimed = computed(() => (stat.value.giftTotal ? Math.min(100, (stat.value.giftClaimed / stat.value.giftTotal) * 100) : 0))
const full = () => (document.fullscreenElement ? document.exitFullscreen() : document.documentElement.requestFullscreen())

async function loadBoard() {
  stat.value = (await eventService.dashboard(eventId)).data.stat
}

function show(r) {
  result.value = r
  beep(r.kind)
  clearTimeout(hide)
  // มีรางวัลค้างรับให้แตะยืนยัน: ไม่ปิดเอง
  if (!r.others?.length) hide = setTimeout(() => { result.value = null }, r.kind === 'ok' ? 6000 : 5000)
}
function closeResult() { clearTimeout(hide); result.value = null }

function addRecent(d) {
  const key = `${d.drawId}`
  recent.value = [{ key, fullName: d.fullName, empCode: d.empCode, prizeName: d.prizeName, at: d.claimedAt || new Date().toISOString() },
    ...recent.value.filter(x => x.key !== key)].slice(0, 8)
}

async function submit(code) {
  if (busy.value) return
  busy.value = true
  try {
    const r = (await drawService.claimScan(eventId, code)).data
    // สแกน QR รับรางวัลชิ้นเดียว (จากหน้ารางวัลในมือถือ): บันทึกรับแล้วจากฝั่ง API
    if (r.claimed) {
      addRecent(r.claimed)
      return show({ kind: 'ok', title: 'หยิบของให้', name: r.claimed.fullName, items: [r.claimed], text: 'บันทึกรับของแล้ว' })
    }
    const name = r.fullName || r.pending[0]?.fullName || r.received?.[0]?.fullName || r.empCode
    const gifts = r.pending.filter(d => d.prizeType === 'GIFT')
    const others = r.pending.filter(d => d.prizeType !== 'GIFT')
    const given = []
    for (const g of gifts) {
      const d = (await drawService.claim(eventId, g.drawId)).data
      given.push(d); addRecent(d)
    }
    if (given.length) show({ kind: 'ok', title: 'หยิบของให้', name, items: given, text: 'บันทึกรับของแล้ว', others })
    else if (others.length) show({ kind: 'warn', title: 'มีรางวัลค้างรับ', name, others })
    else if (r.received?.length) show({ kind: 'warn', title: `รับของไปแล้วเมื่อ ${fmtTime(r.received[0].claimedAt)} น.`, name, items: r.received, text: 'รับได้คนละครั้ง' })
    else if (r.note === 'NOT_IN') show({ kind: 'error', title: 'ยังไม่ได้เช็คอินเข้างาน', name, text: 'กรุณาเช็คอินที่ตู้เช็คอินก่อน แล้วกลับมารับของ' })
    else if (r.note === 'EMPTY') show({ kind: 'error', title: 'ของขวัญหมดแล้ว', name, text: 'ติดต่อเจ้าหน้าที่' })
    else show({ kind: 'error', title: 'ไม่มีของค้างรับ', name, text: 'ติดต่อเจ้าหน้าที่' })
  } catch (e) {
    show({ kind: 'error', title: 'รับของไม่ได้', text: `${e.message || 'ลองสแกนใหม่อีกครั้ง'} · ติดต่อเจ้าหน้าที่` })
  } finally { busy.value = false }
}

async function claimOther(d) {
  busy.value = true
  try {
    const c = (await drawService.claim(eventId, d.drawId)).data
    addRecent(c)
    const prev = result.value
    const others = prev.others.filter(x => x.drawId !== d.drawId)
    show({ ...prev, kind: 'ok', title: 'หยิบของให้', items: [...(prev.kind === 'ok' ? prev.items : []), c], text: 'บันทึกรับของแล้ว', others })
  } catch (e) {
    show({ kind: 'error', title: 'บันทึกไม่ได้', text: e.message })
  } finally { busy.value = false }
}

const { focused, focusPage } = useScannerInput(code => submit(code))

async function keepAwake() {
  try { wakeLock = await navigator.wakeLock?.request('screen') } catch { /* ไม่รองรับ */ }
}
const onVisible = () => { if (document.visibilityState === 'visible') keepAwake() }

onMounted(async () => {
  document.addEventListener('visibilitychange', onVisible)
  keepAwake()
  document.documentElement.style.overflow = 'hidden'
  tickClock(); clockTimer = setInterval(tickClock, 10000)
  event.value = (await eventService.get(eventId)).data
  await loadBoard()
})
onBeforeUnmount(() => {
  document.removeEventListener('visibilitychange', onVisible)
  document.documentElement.style.overflow = ''
  clearInterval(clockTimer); clearTimeout(hide)
  wakeLock?.release?.()
})

// รับของจากจุดอื่น (อีกเครื่อง/มือถือเจ้าหน้าที่) ก็ขึ้นในรายการด้วย
let t = null
useRealtime(eventId, m => {
  if (m.type === 'claim') addRecent(m.data)
  if (['claim', 'spin', 'gift', 'drawVoid', 'reconnected'].includes(m.type)) { clearTimeout(t); t = setTimeout(() => loadBoard().catch(() => {}), 400) }
})
</script>

<style scoped>
/* จอแนวตั้ง 1080x1920 เหมือนตู้เช็คอิน: ขนาดทุกอย่างอิงความกว้างโปสเตอร์ (cqw) */
.stage { position: fixed; inset: 0; display: grid; place-items: center; overflow: hidden;
  background: radial-gradient(circle at 50% 30%, #fdf3d8, #f1d99a 75%);
  user-select: none; -webkit-user-select: none; -webkit-touch-callout: none; touch-action: manipulation; }
.poster { position: relative; width: min(100vw, 100vh * 9 / 16); aspect-ratio: 9 / 16; overflow: hidden;
  container-type: size; display: flex; flex-direction: column; background: linear-gradient(#fffaf0, #fdf1d6);
  box-shadow: 0 40px 120px -40px rgba(120, 80, 0, .5); }
@media (min-aspect-ratio: 10/16) { .poster { border-radius: 2.4cqw; } }

.hero { position: relative; z-index: 1; padding: 3cqw 6cqw 8.5cqw; color: #fff;
  background: radial-gradient(120% 90% at 85% 0%, rgba(255, 200, 61, .45), transparent 60%),
              linear-gradient(160deg, var(--ny-navy-2), var(--ny-navy) 70%);
  border-radius: 0 0 7cqw 7cqw; }
.brand { display: flex; align-items: center; gap: 2.6cqw; }
.logo { height: 6cqw; width: auto; }
.brand-text { flex: 1; min-width: 0; }
.brand-sm { font-size: 2.3cqw; color: var(--ny-sun); font-weight: 600; letter-spacing: .02em; }
.brand-ev { font-size: 3.2cqw; font-weight: 700; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; padding-block: .3em; margin-block: -.3em; }
.clock { font-family: var(--ny-font-head); font-size: 4.6cqw; font-weight: 700; }
.title { margin: 2.2cqw 0 0; font-family: var(--ny-font-head); font-size: 8cqw; font-weight: 800; line-height: 1.05; letter-spacing: -.01em; }
.count { margin-top: 1.6cqw; }
.count-text { font-size: 3cqw; color: rgba(255, 255, 255, .85); }
.count-text b { font-family: var(--ny-font-head); font-size: 1.4em; color: var(--ny-sun); margin: 0 .15em; }
.count-bar { height: 1cqw; margin-top: 1.2cqw; border-radius: 99px; background: rgba(255, 255, 255, .2); overflow: hidden; }
.count-bar > div { height: 100%; border-radius: 99px; background: var(--ny-sun); transition: width .6s ease; }

.body { position: relative; z-index: 2; flex: 1; min-height: 0; display: flex; flex-direction: column; gap: 2.2cqw; padding: 0 5cqw 2.6cqw; margin-top: -6cqw; }
.card { display: grid; grid-template-columns: auto 1fr; align-items: center; gap: 4cqw; padding: 3.6cqw 4.6cqw; border-radius: 4.4cqw; background: #fff;
  box-shadow: 0 2.4cqw 6cqw -3cqw rgba(120, 80, 0, .35); }
.card-title { font-family: var(--ny-font-head); font-size: 5.4cqw; font-weight: 800; line-height: 1.15; color: var(--ny-ink); }
.card-sub { margin-top: 1.2cqw; font-size: 3.1cqw; line-height: 1.5; color: var(--ny-muted); }
.box { position: relative; width: 17cqw; aspect-ratio: 1; border-radius: 4cqw; display: grid; place-items: center; overflow: hidden;
  background: linear-gradient(150deg, #ffe08a, var(--ny-sun-dark)); box-shadow: 0 1.4cqw 3cqw -1cqw rgba(160, 100, 0, .45); }
.box-gift { font-size: 10cqw !important; color: #fff; }
.beam { position: absolute; left: 8%; right: 8%; height: .7cqw; top: 20%; border-radius: 99px; background: #ef4444;
  box-shadow: 0 0 2cqw .6cqw rgba(239, 68, 68, .55); animation: sweep 2.2s ease-in-out infinite alternate; }
@keyframes sweep { to { top: 78%; } }
.ready { display: inline-flex; align-items: center; gap: 1.6cqw; margin-top: 2.4cqw; padding: 1.3cqw 3cqw; border-radius: 99px;
  background: #e3f7ea; color: #15803d; font-size: 3.1cqw; font-weight: 700; }
.ready i { width: 1.8cqw; height: 1.8cqw; border-radius: 50%; background: #22c55e; animation: pulse 1.6s ease-out infinite; }
@keyframes pulse { 0% { box-shadow: 0 0 0 0 rgba(34, 197, 94, .5); } 100% { box-shadow: 0 0 0 1.6cqw rgba(34, 197, 94, 0); } }
.ready.busy { background: var(--ny-ice); color: var(--ny-primary); }
.ready.busy i { background: var(--ny-primary); }
.ready.off { background: #fff1e6; color: #c2410c; }
.ready.off i { background: #f97316; animation: none; }

.tip { display: flex; align-items: center; gap: 2cqw; padding: 2cqw 3cqw; border-radius: 3.6cqw; background: rgba(255, 255, 255, .7);
  color: var(--ny-navy); font-size: 2.9cqw; font-weight: 600; line-height: 1.4; }
.tip .v-icon { font-size: 4.4cqw !important; color: var(--ny-primary); }

.recent { flex: 1; min-height: 0; display: flex; flex-direction: column; padding: 2.8cqw 4.6cqw 1.4cqw; border-radius: 4.4cqw; background: #fff;
  box-shadow: 0 2.4cqw 6cqw -3cqw rgba(120, 80, 0, .35); }
.recent-head { display: flex; align-items: center; gap: 1.4cqw; font-size: 3.4cqw; font-weight: 800; color: var(--ny-navy); margin-bottom: 1.2cqw; }
.recent-head .v-icon { font-size: 4.4cqw !important; color: var(--ny-sun-dark); }
.rows { list-style: none; padding: 0; margin: 0; flex: 1; min-height: 0; overflow: hidden; display: flex; flex-direction: column; gap: 1cqw;
  -webkit-mask-image: linear-gradient(#000 72%, transparent); mask-image: linear-gradient(#000 72%, transparent); }
.row { flex: none; display: flex; align-items: center; gap: 2.2cqw; padding: 1.1cqw 2.4cqw 1.1cqw 1.4cqw; border-radius: 2.6cqw; background: #fdf6e6; }
.av { flex: none; width: 6cqw; height: 6cqw; border-radius: 50%; display: grid; place-items: center;
  background: linear-gradient(150deg, var(--ny-sky), var(--ny-primary)); color: #fff; font-size: 3cqw; font-weight: 800; }
.who { flex: 1; min-width: 0; display: flex; flex-direction: column; line-height: 1.25; }
.who .nm { font-size: 3.3cqw; font-weight: 700; color: var(--ny-ink); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; padding-block: .3em; margin-block: -.3em; }
.who .code { font-size: 2.5cqw; color: var(--ny-muted); }
.prize { flex: none; max-width: 26cqw; padding: .6cqw 2cqw; border-radius: 99px; background: var(--ny-sun-soft); color: #7a5200;
  font-size: 2.7cqw; font-weight: 800; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; padding-block: .3em; margin-block: -.3em; }
.row .t { flex: none; font-size: 2.9cqw; font-weight: 700; color: var(--ny-navy); }
.row:first-child { background: var(--ny-sun-soft); box-shadow: inset 0 0 0 .3cqw rgba(255, 200, 61, .8); }
.row:first-child .prize { background: #fff; }
.empty { flex: 1; display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 1.4cqw; color: var(--ny-muted); font-size: 3.2cqw; }
.empty .v-icon { font-size: 8cqw !important; color: #f3d48a; }
.row-enter-active { transition: transform .45s ease, opacity .45s ease; }
.row-enter-from { transform: translateY(-2cqw); opacity: 0; }
.row-leave-active { display: none; }
.row-move { transition: transform .45s ease; }
.help { text-align: center; font-size: 2.7cqw; color: var(--ny-muted); }

/* ผลสแกน */
.result { position: absolute; inset: 0; z-index: 20; display: grid; place-items: center; background: rgba(10, 40, 80, .45); backdrop-filter: blur(4px); }
.result-card { width: 86cqw; padding: 6cqw 6cqw 4cqw; border-radius: 6cqw; text-align: center; background: #fff; }
.r-icon { font-size: 18cqw !important; }
.result.ok .r-icon { color: var(--ny-sun-dark); }
.result.warn .r-icon { color: var(--ny-primary); }
.result.error .r-icon { color: #e5484d; }
.result.ok .result-card { box-shadow: 0 0 0 2cqw rgba(255, 200, 61, .45); }
.result.warn .result-card { box-shadow: 0 0 0 2cqw rgba(30, 123, 230, .25); }
.result.error .result-card { box-shadow: 0 0 0 2cqw rgba(229, 72, 77, .3); }
.r-title { margin-top: 1.4cqw; font-size: 4.6cqw; font-weight: 700; color: var(--ny-muted); }
.r-name { margin-top: 1cqw; font-family: var(--ny-font-head); font-size: 7cqw; font-weight: 800; line-height: 1.15; color: var(--ny-ink); word-break: break-word; }
.r-items { display: flex; flex-direction: column; gap: 1.6cqw; margin-top: 3cqw; }
.r-item { display: flex; align-items: center; justify-content: center; gap: 2cqw; padding: 2.6cqw 3cqw; border-radius: 3.6cqw;
  background: var(--ny-sun-soft); color: #6b4700; font-family: var(--ny-font-head); font-size: 8cqw; font-weight: 800; line-height: 1.1; }
.r-item .v-icon { font-size: 8cqw !important; color: var(--ny-sun-dark); }
.result.warn .r-item { font-size: 5.4cqw; background: var(--ny-ice); color: var(--ny-navy); }
.result.warn .r-item .v-icon { font-size: 5.4cqw !important; color: var(--ny-primary); }
.r-text { margin-top: 2.4cqw; font-size: 3.8cqw; font-weight: 600; color: var(--ny-navy); }
.r-others { margin-top: 3.4cqw; padding-top: 3cqw; border-top: 1px dashed rgba(30, 90, 170, .2); display: flex; flex-direction: column; gap: 1.6cqw; }
.r-others-head { font-size: 3.2cqw; font-weight: 700; color: var(--ny-muted); }
.r-claim { display: flex; align-items: center; gap: 2cqw; padding: 2.4cqw 3cqw; border-radius: 3cqw; background: var(--ny-ice); color: var(--ny-ink);
  font-size: 3.8cqw; font-weight: 700; text-align: left; }
.r-claim span { flex: 1; min-width: 0; }
.r-claim b { flex: none; padding: 1cqw 2.6cqw; border-radius: 99px; background: #16a34a; color: #fff; font-size: 3.2cqw; }
.r-claim:disabled { opacity: .6; }
.r-claim .v-icon { font-size: 5cqw !important; color: var(--ny-primary); }
.r-close { margin-top: 3.4cqw; padding: 1.6cqw 6cqw; border-radius: 99px; background: rgba(30, 90, 170, .08); color: var(--ny-ink); font-size: 3.4cqw; font-weight: 700; }
.pop-enter-active { transition: opacity .2s ease; }
.pop-enter-active .result-card { transition: transform .35s cubic-bezier(.2, 1.4, .4, 1); }
.pop-enter-from { opacity: 0; }
.pop-enter-from .result-card { transform: scale(.85); }
.pop-leave-active { transition: opacity .2s ease; }
.pop-leave-to { opacity: 0; }

@media (prefers-reduced-motion: reduce) { .beam, .ready i { animation: none; } }
</style>
