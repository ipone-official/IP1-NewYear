<template>
  <div class="stage" @dblclick="full">
    <div class="poster">
      <Sparkles :count="40" />

      <!-- หัวโปสเตอร์ -->
      <header class="hero">
        <div class="brand">
          <img :src="logo" alt="I.P. One" class="logo">
          <div class="brand-text">
            <div class="brand-sm">I.P. One · Happy New Year</div>
            <div class="brand-ev">{{ event?.eventName || '' }}</div>
          </div>
          <div class="clock tabular">{{ clock }}</div>
        </div>
        <h1 class="title">เช็คอินเข้างาน</h1>
        <div class="count">
          <div class="count-text">เข้างานแล้ว <b class="tabular">{{ fmtNum(stat.checkedIn) }}</b> จาก {{ fmtNum(stat.eligible) }} คน</div>
          <div class="count-bar"><div :style="{ width: pctIn() + '%' }" /></div>
        </div>
      </header>

      <div class="body">
        <!-- มีบัตรในมือถือ: ยื่นให้เครื่องสแกน -->
        <section class="card scan">
          <div class="phone" aria-hidden="true">
            <div class="phone-screen">
              <v-icon class="phone-qr">mdi-qrcode</v-icon>
              <span class="beam" />
            </div>
          </div>
          <div class="card-body">
            <div class="card-title">มีบัตรในมือถือแล้ว</div>
            <div class="card-sub">เปิดบัตรจากอีเมลหรือ SMS แล้วยื่น QR หรือบาร์โค้ดให้เครื่องสแกน</div>
            <div class="ready" :class="{ busy, off: !focused }" @click="focusPage">
              <i />{{ busy ? 'กำลังเช็คอิน...' : focused ? 'เครื่องสแกนพร้อม' : 'แตะหน้าจอ 1 ครั้ง ให้เครื่องสแกนพร้อม' }}
            </div>
          </div>
        </section>

        <div class="or"><span>หรือ</span></div>

        <!-- ไม่ได้รับบัตร: สแกน QR ด้วยกล้องมือถือ -->
        <section class="card qr">
          <div class="card-body">
            <div class="card-title">ไม่ได้รับอีเมลหรือ SMS</div>
            <div class="card-sub">สแกนด้วยกล้องมือถือ แล้วเข้าระบบด้วยรหัสพนักงาน กับเลขบัตรประชาชนหรือเบอร์โทร</div>
          </div>
          <div class="qr-box">
            <QrImage :value="qr.url" :size="400" :dark="qrDark" />
            <div class="timer"><div :style="{ width: (left / total) * 100 + '%' }" /></div>
          </div>
        </section>

        <div class="gift"><v-icon>mdi-gift-outline</v-icon><span>เช็คอินแล้ว กดลุ้นของขวัญในมือถือ แล้วไปรับที่จุดแจกของ</span></div>

        <section class="recent">
          <div class="recent-head"><v-icon>mdi-account-check-outline</v-icon>เพิ่งเช็คอิน</div>
          <TransitionGroup name="row" tag="ol" class="rows">
            <li v-for="r in recent" :key="r.empCode + r.checkinAt" class="row">
              <span class="av">{{ initial(r.fullName) }}</span>
              <span class="who">
                <span class="nm">{{ r.fullName }}</span>
                <span class="code tabular">{{ codeDept(r.empCode, r.department) }}</span>
              </span>
              <span class="t tabular">{{ fmtTime(r.checkinAt) }}</span>
            </li>
          </TransitionGroup>
          <div v-if="!recent.length" class="empty">
            <v-icon>mdi-account-clock-outline</v-icon>
            <span>ยังไม่มีคนเช็คอิน เป็นคนแรกเลย</span>
          </div>
        </section>

        <div class="help">ไม่มีมือถือ หรือเช็คอินไม่ได้ แจ้งเจ้าหน้าที่ข้างตู้</div>
      </div>

      <Transition name="pop">
        <div v-if="result" class="result" :class="result.kind" @click="result = null">
          <div class="result-card">
            <v-icon class="r-icon">{{ result.kind === 'ok' ? 'mdi-check-circle' : result.kind === 'warn' ? 'mdi-information' : 'mdi-alert-circle' }}</v-icon>
            <div class="r-title">{{ result.title }}</div>
            <div v-if="result.name" class="r-name">{{ result.name }}</div>
            <div v-if="result.text" class="r-text">{{ result.text }}</div>
          </div>
        </div>
      </Transition>
    </div>
  </div>
</template>

<script setup>
import { ref, onMounted, onBeforeUnmount } from 'vue'
import { useRoute } from 'vue-router'
import { eventService, checkinService } from '@/services/api'
import { useRealtime } from '@/composables/useRealtime'
import { fmtNum, fmtTime, codeDept } from '@/utils/format'
import { beep } from '@/utils/beep'
import Sparkles from '@/components/common/Sparkles.vue'
import logo from '@/assets/logo-ipone-white.png'
import QrImage from '@/components/common/QrImage.vue'
import { qrDark } from '@/theme'

const eventId = Number(useRoute().params.eventId)
const event = ref(null)
const qr = ref({ url: '' })
const left = ref(30)
const total = ref(30)
const stat = ref({ checkedIn: 0, eligible: 0 })
const recent = ref([])
const busy = ref(false)
const result = ref(null)
let tick = null
let hide = null
let wakeLock = null
let clockTimer = null

const clock = ref('')
const tickClock = () => { clock.value = new Date().toLocaleTimeString('th-TH', { hour: '2-digit', minute: '2-digit' }) }
const pctIn = () => (stat.value.eligible ? Math.min(100, (stat.value.checkedIn / stat.value.eligible) * 100) : 0)
const full = () => (document.fullscreenElement ? document.exitFullscreen() : document.documentElement.requestFullscreen())

async function refreshQr() {
  try {
    qr.value = (await eventService.qr(eventId)).data
    left.value = total.value = qr.value.expiresIn
  } catch { left.value = 3 }
}

async function loadBoard() {
  const d = (await eventService.dashboard(eventId)).data
  stat.value = d.stat
  recent.value = d.recent.slice(0, 8)
}

function show(r) {
  result.value = r
  beep(r.kind)
  clearTimeout(hide)
  hide = setTimeout(() => { result.value = null }, r.kind === 'error' ? 5000 : 3500)
}

// เครื่องสแกนแบบ USB พิมพ์เหมือนคีย์บอร์ดแล้วกด Enter: เก็บตัวอักษรที่มาติดกันเร็ว ๆ
// ปิดท้ายด้วย Enter หรือ Tab ก็ได้ ถ้าเครื่องไม่ส่งอะไรปิดท้าย จะส่งเองเมื่อหยุดพิมพ์ 0.25 วินาที
let buf = ''
let lastKey = 0
let lastCode = ''
let lastAt = 0
let idle = null
function flush() {
  clearTimeout(idle)
  const code = buf.trim()
  buf = ''
  if (code.length >= 8) submit(code)
}
function onKey(e) {
  if (e.ctrlKey || e.altKey || e.metaKey) return
  const now = Date.now()
  if (now - lastKey > 500) buf = ''
  lastKey = now
  if (e.key === 'Enter' || e.key === 'Tab') {
    e.preventDefault()   // กัน Tab ย้ายโฟกัสออกจากหน้า
    flush()
  } else if (e.key.length === 1) {
    buf += usKey(e)
    clearTimeout(idle)
    idle = setTimeout(flush, 250)
  }
}

// เครื่องสแกนพิมพ์ใส่หน้าต่างที่โฟกัสอยู่เท่านั้น ถ้าไปแตะแถบที่อยู่ของ browser หรือโปรแกรมอื่น หน้านี้จะไม่ได้รับ
const focused = ref(true)
const onFocus = () => { focused.value = true }
const onBlur = () => { focused.value = false }
function focusPage() { window.focus(); document.activeElement?.blur?.(); focused.value = document.hasFocus() }
const initial = n => (n || '?').trim().replace(/^(นาย|นางสาว|นาง|น\.ส\.|Mr\.?|Mrs\.?|Ms\.?|Miss)\s*/i, '').replace(/^[เแโใไ]/, '').charAt(0).toUpperCase()

// เครื่องสแกนส่ง "ปุ่ม" ตามแป้นอังกฤษ ถ้าเครื่องตู้ตั้งภาษาไทยไว้ e.key จะกลายเป็นอักษรไทย
// จึงแปลงจากตำแหน่งปุ่ม (e.code) กลับเป็นตัวอักษรแป้น US
const US = { Minus: '-_', Equal: '=+', BracketLeft: '[{', BracketRight: ']}', Backslash: '\\|', Semicolon: ';:', Quote: '\'"',
  Comma: ',<', Period: '.>', Slash: '/?', Backquote: '`~', Space: '  ' }
const SHIFT_DIGIT = ')!@#$%^&*('
function usKey(e) {
  if (/^[\x20-\x7e]$/.test(e.key)) return e.key
  const c = e.code || ''
  if (c.startsWith('Key')) return e.shiftKey ? c.slice(3) : c.slice(3).toLowerCase()
  if (c.startsWith('Digit')) return e.shiftKey ? SHIFT_DIGIT[+c.slice(5)] : c.slice(5)
  if (c.startsWith('Numpad') && /\d$/.test(c)) return c.slice(-1)
  return US[c] ? US[c][e.shiftKey ? 1 : 0] : e.key
}

async function submit(code) {
  if (busy.value) return
  if (code === lastCode && Date.now() - lastAt < 4000) return   // สแกนซ้ำติดกัน
  lastCode = code; lastAt = Date.now()
  busy.value = true
  try {
    const r = (await checkinService.scan(eventId, code, true)).data
    if (r.alreadyCheckedIn) show({ kind: 'warn', title: `เช็คอินไว้แล้วเมื่อ ${fmtTime(r.checkinAt)} น.`, name: r.fullName, text: r.giftRight ? 'ยังไม่ได้ลุ้นของขวัญ เปิดมือถือแล้วกดลุ้นได้เลย' : '' })
    else show({ kind: 'ok', title: 'เช็คอินสำเร็จ ยินดีต้อนรับ', name: r.fullName, text: r.giftRight ? 'เปิดมือถือ แล้วกดลุ้นของขวัญได้เลย' : '' })
  } catch (e) {
    show({ kind: 'error', title: 'เช็คอินไม่ได้', text: `${e.message || 'ลองสแกนใหม่อีกครั้ง'} · ติดต่อเจ้าหน้าที่` })
  } finally { busy.value = false }
}

// ไม่ให้หน้าจอตู้ดับเอง
async function keepAwake() {
  try { wakeLock = await navigator.wakeLock?.request('screen') } catch { /* ไม่รองรับ */ }
}
const onVisible = () => { if (document.visibilityState === 'visible') keepAwake() }

onMounted(async () => {
  window.addEventListener('keydown', onKey, true)
  window.addEventListener('focus', onFocus)
  window.addEventListener('blur', onBlur)
  focused.value = document.hasFocus()
  document.addEventListener('visibilitychange', onVisible)
  keepAwake()
  document.documentElement.style.overflow = 'hidden'   // ซ่อนแถบเลื่อนของหน้า
  tickClock(); clockTimer = setInterval(tickClock, 10000)
  event.value = (await eventService.get(eventId)).data
  await Promise.all([loadBoard(), refreshQr()])
  tick = setInterval(() => { if (--left.value <= 0) refreshQr() }, 1000)
})
onBeforeUnmount(() => {
  window.removeEventListener('keydown', onKey, true)
  window.removeEventListener('focus', onFocus)
  window.removeEventListener('blur', onBlur)
  clearTimeout(idle)
  document.removeEventListener('visibilitychange', onVisible)
  document.documentElement.style.overflow = ''
  clearInterval(tick); clearInterval(clockTimer); clearTimeout(hide)
  wakeLock?.release?.()
})

useRealtime(eventId, m => {
  if (m.type === 'checkin') {
    stat.value = m.data.stat
    recent.value = [m.data, ...recent.value.filter(x => x.empCode !== m.data.empCode)].slice(0, 8)
  } else if (m.type === 'checkinCancel' || m.type === 'reconnected') loadBoard().catch(() => {})
})
</script>

<style scoped>
/* ตู้เป็นจอแนวตั้ง 1080x1920: ทั้งหน้าเป็นโปสเตอร์สัดส่วน 9:16 ขนาดทุกอย่างอิงความกว้างโปสเตอร์ (cqw)
   จึงหน้าตาเหมือนกันทุกขนาดจอ บนจอแนวนอนจะแสดงเป็นโปสเตอร์กลางจอ (1cqw = 10.8px บนตู้จริง) */
.stage { position: fixed; inset: 0; display: grid; place-items: center; overflow: hidden;
  background: radial-gradient(circle at 50% 30%, #dcebfb, #b9d3ef 70%);
  user-select: none; -webkit-user-select: none; -webkit-touch-callout: none; touch-action: manipulation; }
.poster { position: relative; width: min(100vw, 100vh * 9 / 16); aspect-ratio: 9 / 16; overflow: hidden;
  container-type: size; display: flex; flex-direction: column; background: linear-gradient(#f3f8ff, #e6f0fc);
  box-shadow: 0 40px 120px -40px rgba(23, 74, 140, .6); }
@media (min-aspect-ratio: 10/16) { .poster { border-radius: 2.4cqw; } }

/* หัว */
.hero { position: relative; z-index: 1; padding: 3cqw 6cqw 8.5cqw; color: #fff;
  background: radial-gradient(120% 90% at 85% 0%, rgba(76, 180, 245, .55), transparent 60%),
              linear-gradient(160deg, var(--ny-navy-2), var(--ny-navy) 70%);
  border-radius: 0 0 7cqw 7cqw; }
.brand { display: flex; align-items: center; gap: 2.6cqw; }
.logo { height: 6cqw; width: auto; }
.brand-text { flex: 1; min-width: 0; }
.brand-sm { font-size: 2.3cqw; color: var(--ny-sun); font-weight: 600; letter-spacing: .02em; }
.brand-ev { font-size: 3.2cqw; font-weight: 700; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.clock { font-family: var(--ny-font-head); font-size: 4.6cqw; font-weight: 700; }
.title { margin: 2.2cqw 0 0; font-family: var(--ny-font-head); font-size: 8cqw; font-weight: 800; line-height: 1.05; letter-spacing: -.01em; }
.count { margin-top: 1.6cqw; }
.count-text { font-size: 3cqw; color: rgba(255, 255, 255, .85); }
.count-text b { font-family: var(--ny-font-head); font-size: 1.4em; color: var(--ny-sun); margin: 0 .15em; }
.count-bar { height: 1cqw; margin-top: 1.2cqw; border-radius: 99px; background: rgba(255, 255, 255, .2); overflow: hidden; }
.count-bar > div { height: 100%; border-radius: 99px; background: var(--ny-sun); transition: width .6s ease; }

/* เนื้อหา */
.body { position: relative; z-index: 2; flex: 1; min-height: 0; display: flex; flex-direction: column; gap: 2cqw; padding: 0 5cqw 2.6cqw; margin-top: -6cqw; }
.card { display: grid; align-items: center; gap: 4cqw; padding: 3.4cqw 4.6cqw; border-radius: 4.4cqw; background: #fff;
  box-shadow: 0 2.4cqw 6cqw -3cqw rgba(23, 74, 140, .35); }
.card-title { font-family: var(--ny-font-head); font-size: 5.4cqw; font-weight: 800; line-height: 1.15; color: var(--ny-ink); }
.card-sub { margin-top: 1.2cqw; font-size: 3.2cqw; line-height: 1.5; color: var(--ny-muted); }

.card.scan { grid-template-columns: auto 1fr; }
.phone { width: 11cqw; aspect-ratio: 9 / 16; border-radius: 2.4cqw; padding: 1cqw; background: var(--ny-ink); box-shadow: 0 1.4cqw 3cqw -1cqw rgba(0, 0, 0, .35); }
.phone-screen { position: relative; height: 100%; border-radius: 2cqw; background: #fff; display: grid; place-items: center; overflow: hidden; }
.phone-qr { font-size: 8.5cqw !important; color: var(--ny-navy); }
.beam { position: absolute; left: 6%; right: 6%; height: .7cqw; top: 20%; border-radius: 99px; background: #ef4444;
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

.or { display: flex; align-items: center; gap: 3cqw; color: var(--ny-navy); font-size: 2.8cqw; margin: -.6cqw 0; font-weight: 700; padding: 0 4cqw; }
.or::before, .or::after { content: ''; flex: 1; height: 1px; background: rgba(23, 74, 140, .18); }

.card.qr { grid-template-columns: 1fr auto; }
.qr-box { padding: 2.2cqw; border-radius: 3.6cqw; background: #fff; box-shadow: 0 0 0 1.4cqw var(--ny-sun-soft), inset 0 0 0 1px var(--ny-line); }
.qr-box :deep(canvas), .qr-box :deep(img), .qr-box :deep(svg) { width: 27cqw !important; height: auto !important; display: block; }
.timer { height: .9cqw; margin-top: 1.8cqw; border-radius: 99px; background: var(--ny-ice); overflow: hidden; }
.timer > div { height: 100%; background: linear-gradient(90deg, var(--ny-primary), var(--ny-sky)); transition: width 1s linear; }

.gift { display: flex; align-items: center; justify-content: center; gap: 2cqw; padding: 2.2cqw 3cqw; border-radius: 3.6cqw; background: var(--ny-sun-soft);
  color: #7a5200; font-size: 2.9cqw; font-weight: 700; line-height: 1.35; }
.gift .v-icon { font-size: 4.6cqw !important; color: var(--ny-sun-dark); }

.recent { flex: 1; min-height: 0; display: flex; flex-direction: column; padding: 2.8cqw 4.6cqw 1.4cqw; border-radius: 4.4cqw; background: #fff;
  box-shadow: 0 2.4cqw 6cqw -3cqw rgba(23, 74, 140, .35); }
.recent-head { display: flex; align-items: center; gap: 1.4cqw; font-size: 3.4cqw; font-weight: 800; color: var(--ny-navy); margin-bottom: 1.2cqw; }
.recent-head .v-icon { font-size: 4.4cqw !important; color: #16a34a; }
.rows { list-style: none; padding: 0; margin: 0; flex: 1; min-height: 0; overflow: hidden; display: flex; flex-direction: column; gap: 1cqw;
  -webkit-mask-image: linear-gradient(#000 72%, transparent); mask-image: linear-gradient(#000 72%, transparent); }
.row { flex: none; display: flex; align-items: center; gap: 2.4cqw; padding: 1.1cqw 2.4cqw 1.1cqw 1.4cqw; border-radius: 2.6cqw; background: var(--ny-ice); }
.av { flex: none; width: 6cqw; height: 6cqw; border-radius: 50%; display: grid; place-items: center;
  background: linear-gradient(150deg, var(--ny-sky), var(--ny-primary)); color: #fff; font-size: 3cqw; font-weight: 800; }
.who { flex: 1; min-width: 0; display: flex; align-items: baseline; gap: 2cqw; line-height: 1.3; }
.who .nm { flex: 0 1 auto; min-width: 0; font-size: 3.5cqw; font-weight: 700; color: var(--ny-ink); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.who .code { flex: none; font-size: 2.8cqw; color: var(--ny-muted); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.row .t { flex: none; font-size: 3.1cqw; font-weight: 700; color: var(--ny-navy); }
.row:first-child { background: var(--ny-sun-soft); box-shadow: inset 0 0 0 .3cqw rgba(255, 200, 61, .8); }
.row:first-child .av { background: linear-gradient(150deg, #ffd766, var(--ny-sun-dark)); color: #5a3d00; }
.empty { flex: 1; display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 1.4cqw; color: var(--ny-muted); font-size: 3.2cqw; }
.empty .v-icon { font-size: 8cqw !important; color: var(--ny-sky-soft); }
.row-enter-active { transition: transform .45s ease, opacity .45s ease; }
.row-enter-from { transform: translateY(-2cqw); opacity: 0; }
.row-leave-active { display: none; }
.row-move { transition: transform .45s ease; }
.help { text-align: center; font-size: 2.7cqw; color: var(--ny-muted); }

/* ผลสแกน */
.result { position: absolute; inset: 0; z-index: 20; display: grid; place-items: center; background: rgba(10, 40, 80, .4); backdrop-filter: blur(4px); }
.result-card { width: 84cqw; padding: 8cqw 6cqw; border-radius: 6cqw; text-align: center; background: #fff; }
.r-icon { font-size: 22cqw !important; }
.result.ok .r-icon { color: #16a34a; }
.result.warn .r-icon { color: var(--ny-primary); }
.result.error .r-icon { color: #e5484d; }
.result.ok .result-card { box-shadow: 0 0 0 2cqw rgba(34, 197, 94, .3); }
.result.warn .result-card { box-shadow: 0 0 0 2cqw rgba(30, 123, 230, .25); }
.result.error .result-card { box-shadow: 0 0 0 2cqw rgba(229, 72, 77, .3); }
.r-title { margin-top: 2cqw; font-size: 5cqw; font-weight: 700; color: var(--ny-muted); }
.r-name { margin-top: 1.4cqw; font-family: var(--ny-font-head); font-size: 8.6cqw; font-weight: 800; line-height: 1.15; color: var(--ny-ink); word-break: break-word; }
.r-text { margin-top: 2.6cqw; font-size: 4.2cqw; font-weight: 600; color: var(--ny-navy); }
.pop-enter-active { transition: opacity .2s ease; }
.pop-enter-active .result-card { transition: transform .35s cubic-bezier(.2, 1.4, .4, 1); }
.pop-enter-from { opacity: 0; }
.pop-enter-from .result-card { transform: scale(.85); }
.pop-leave-active { transition: opacity .2s ease; }
.pop-leave-to { opacity: 0; }

@media (prefers-reduced-motion: reduce) { .beam, .ready i { animation: none; } }
</style>
