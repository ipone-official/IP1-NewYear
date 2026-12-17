<template>
  <div class="stage" @dblclick="full">
    <div class="board">
      <!-- ซ้าย: ยอดเข้างาน -->
      <aside class="side">
        <Sparkles :count="36" />
        <div class="brand">
          <img :src="logo" alt="I.P. One" class="logo">
          <div class="brand-text">
            <div class="brand-sm">I.P. One · Happy New Year</div>
            <div class="brand-ev">{{ event?.eventName || '' }}</div>
          </div>
        </div>

        <div class="tally">
          <div class="tally-label">เข้างานแล้ว</div>
          <div class="ring">
            <svg viewBox="0 0 100 100" aria-hidden="true">
              <circle cx="50" cy="50" r="44" class="track" />
              <circle cx="50" cy="50" r="44" class="arc" :style="{ strokeDashoffset: C - C * rate }" />
            </svg>
            <div class="ring-mid">
              <div class="num tabular" :class="{ bump }">{{ fmtNum(stat.checkedIn) }}</div>
              <div class="of tabular">จาก {{ fmtNum(stat.eligible) }} คน</div>
            </div>
          </div>
          <div class="facts">
            <div><b class="tabular">{{ Math.round(rate * 100) }}%</b><span>มาแล้ว</span></div>
            <div><b class="tabular">{{ fmtNum(Math.max(0, stat.eligible - stat.checkedIn)) }}</b><span>ยังไม่มา</span></div>
          </div>
        </div>

        <div v-if="topDepts.length" class="depts">
          <div v-for="d in topDepts" :key="d.department" class="dept">
            <span class="dn">{{ d.department }}</span>
            <span class="db"><i :style="{ width: pct(d.checkedIn, d.eligible) + '%' }" /></span>
            <span class="dv tabular">{{ d.checkedIn }}/{{ d.eligible }}</span>
          </div>
        </div>

        <div class="clock tabular">{{ clock }}</div>
      </aside>

      <!-- ขวา: คนที่เพิ่งมาถึง -->
      <main class="main">
        <div class="head">
          <h1>ยินดีต้อนรับ</h1>
          <span class="live"><i />อัปเดตสด</span>
        </div>

        <Transition name="spot" mode="out-in">
          <section v-if="latest" :key="key(latest)" class="spot">
            <span class="spot-av" :style="tone(latest)">{{ initial(latest.fullName) }}</span>
            <div class="spot-who">
              <div class="spot-nm">{{ latest.fullName }}</div>
              <div class="spot-code tabular">{{ codeDept(latest.empCode, latest.department) }}</div>
            </div>
            <div class="spot-t">
              <span>มาถึงเมื่อ</span>
              <b class="tabular">{{ fmtTime(latest.checkinAt) }}</b>
            </div>
          </section>
          <section v-else class="spot empty">
            <v-icon>mdi-party-popper</v-icon>
            <div>
              <div class="spot-nm">รอต้อนรับแขกคนแรก</div>
              <div class="spot-code">สแกน QR ที่ตู้เช็คอิน หรือยื่นบัตรให้เจ้าหน้าที่</div>
            </div>
          </section>
        </Transition>

        <TransitionGroup v-show="latest" name="tile" tag="ol" class="grid">
          <li v-for="r in others" :key="key(r)" class="tile">
            <span class="av" :style="tone(r)">{{ initial(r.fullName) }}</span>
            <span class="who">
              <span class="nm">{{ r.fullName }}</span>
              <span class="code tabular">{{ codeDept(r.empCode, r.department) }}</span>
            </span>
            <span class="t tabular">{{ fmtTime(r.checkinAt) }}</span>
          </li>
        </TransitionGroup>
      </main>
    </div>
  </div>
</template>

<script setup>
// จอใหญ่แสดงคนเข้างาน (16:9) ขนาดทุกอย่างอิงความกว้างจอ (cqw) จึงหน้าตาเหมือนกันทุกขนาดจอ
// บนจอ 1920x1080: 1cqw = 19.2px  ดับเบิลคลิกเพื่อเต็มจอ
import { ref, computed, onMounted, onBeforeUnmount } from 'vue'
import { useRoute } from 'vue-router'
import { eventService } from '@/services/api'
import { useRealtime } from '@/composables/useRealtime'
import { fmtNum, fmtTime, pct, codeDept, initial } from '@/utils/format'
import Sparkles from '@/components/common/Sparkles.vue'
import logo from '@/assets/logo-ipone-white.png'

const SHOW = 11   // คนล่าสุด 1 + ตาราง 10
const C = 2 * Math.PI * 44

const eventId = Number(useRoute().params.eventId)
const event = ref(null)
const stat = ref({ checkedIn: 0, eligible: 0 })
const depts = ref([])
const recent = ref([])
const bump = ref(false)

const rate = computed(() => (stat.value.eligible ? Math.min(1, stat.value.checkedIn / stat.value.eligible) : 0))
const latest = computed(() => recent.value[0])
const others = computed(() => recent.value.slice(1))
// ถ้า HR ไม่ได้ใส่แผนก (มีแต่ "ไม่ระบุแผนก") ไม่ต้องแสดงแถบรายแผนก
const topDepts = computed(() => depts.value.some(d => d.department !== '(ไม่ระบุแผนก)')
  ? [...depts.value].sort((a, b) => b.eligible - a.eligible).slice(0, 4) : [])

const key = r => r.empCode + r.checkinAt
// สีวงกลมตามรหัสพนักงาน ให้แต่ละคนต่างกัน
const TONES = [['#dbeafe', '#1d4ed8'], ['#dcf3fb', '#0369a1'], ['#fef3c7', '#92400e'], ['#dcfce7', '#166534'], ['#fde4e4', '#b42318'], ['#ede9fe', '#5b21b6']]
const tone = r => {
  const [bg, fg] = TONES[[...(r.empCode || '')].reduce((a, c) => a + c.charCodeAt(0), 0) % TONES.length]
  return { background: bg, color: fg }
}

async function load() {
  const d = (await eventService.dashboard(eventId)).data
  stat.value = d.stat
  depts.value = d.departments
  recent.value = d.recent.slice(0, SHOW)
}

let t = null, b = null
useRealtime(eventId, m => {
  if (m.type === 'checkin') {
    stat.value = m.data.stat
    recent.value = [m.data, ...recent.value.filter(x => x.empCode !== m.data.empCode)].slice(0, SHOW)
    const d = depts.value.find(x => x.department === (m.data.department || '(ไม่ระบุแผนก)'))
    if (d) d.checkedIn++
    bump.value = false; requestAnimationFrame(() => { bump.value = true; clearTimeout(b); b = setTimeout(() => (bump.value = false), 700) })
  } else { clearTimeout(t); t = setTimeout(load, 500) }
})

const clock = ref('')
let ct = null
const tick = () => { clock.value = new Date().toLocaleTimeString('th-TH', { hour: '2-digit', minute: '2-digit' }) }
const full = () => (document.fullscreenElement ? document.exitFullscreen() : document.documentElement.requestFullscreen())

onMounted(async () => {
  document.documentElement.style.overflow = 'hidden'
  tick(); ct = setInterval(tick, 10000)
  event.value = (await eventService.get(eventId)).data
  await load()
})
onBeforeUnmount(() => { document.documentElement.style.overflow = ''; clearInterval(ct); clearTimeout(t); clearTimeout(b) })
</script>

<style scoped>
.stage { position: fixed; inset: 0; display: grid; place-items: center; overflow: hidden; user-select: none;
  background: radial-gradient(circle at 70% 30%, #e3effc, #c3d9f1 75%); }
.board { position: relative; width: min(100vw, 100vh * 16 / 9); aspect-ratio: 16 / 9; overflow: hidden; container-type: size;
  display: grid; grid-template-columns: 33cqw 1fr; background: linear-gradient(#f4f9ff, #e8f1fc); }

/* ซ้าย */
.side { position: relative; display: flex; flex-direction: column; padding: 2.6cqw 2.8cqw 2.2cqw; color: #fff; overflow: hidden;
  background: radial-gradient(110% 70% at 90% 0%, rgba(76, 180, 245, .5), transparent 60%),
              linear-gradient(165deg, var(--ny-navy-2), var(--ny-navy) 75%); }
.side > * { position: relative; z-index: 1; }
.brand { display: flex; align-items: center; gap: 1.2cqw; }
.logo { height: 3cqw; width: auto; }
.brand-text { min-width: 0; }
.brand-sm { font-size: 1.05cqw; color: var(--ny-sun); font-weight: 600; }
.brand-ev { font-size: 1.45cqw; font-weight: 700; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; padding-block: .3em; margin-block: -.3em; }

.tally { flex: 1; display: flex; flex-direction: column; align-items: center; justify-content: center; min-height: 0; }
.tally-label { font-family: var(--ny-font-head); font-size: 2.4cqw; font-weight: 800; letter-spacing: .01em; }
.ring { position: relative; width: 21cqw; margin-top: 1.4cqw; }
.ring svg { display: block; width: 100%; transform: rotate(-90deg); }
.track { fill: none; stroke: rgba(255, 255, 255, .14); stroke-width: 7; }
.arc { fill: none; stroke: var(--ny-sun); stroke-width: 7; stroke-linecap: round; stroke-dasharray: 276.46; transition: stroke-dashoffset 1s ease;
  filter: drop-shadow(0 0 .6cqw rgba(255, 200, 60, .55)); }
.ring-mid { position: absolute; inset: 0; display: flex; flex-direction: column; align-items: center; justify-content: center; }
.num { font-family: var(--ny-font-head); font-size: 6.6cqw; font-weight: 800; line-height: 1; }
.num.bump { animation: bump .7s var(--ease-spring, ease); }
@keyframes bump { 30% { transform: scale(1.12); color: var(--ny-sun); } }
.of { margin-top: .5cqw; font-size: 1.35cqw; color: rgba(255, 255, 255, .8); }
.facts { display: flex; gap: 1cqw; margin-top: 1.8cqw; width: 100%; }
.facts > div { flex: 1; padding: .9cqw 1cqw; border-radius: 1.2cqw; background: rgba(255, 255, 255, .1); text-align: center; }
.facts b { display: block; font-family: var(--ny-font-head); font-size: 2.2cqw; line-height: 1.1; color: var(--ny-sun); }
.facts span { font-size: 1.05cqw; color: rgba(255, 255, 255, .8); }

.depts { display: flex; flex-direction: column; gap: .7cqw; margin-top: 1.4cqw; }
.dept { display: grid; grid-template-columns: 9cqw 1fr 4.6cqw; align-items: center; gap: .8cqw; font-size: 1.05cqw; }
.dn { white-space: nowrap; overflow: hidden; text-overflow: ellipsis; color: rgba(255, 255, 255, .85); padding-block: .3em; margin-block: -.3em; }
.db { height: .55cqw; border-radius: 99px; background: rgba(255, 255, 255, .14); overflow: hidden; }
.db i { display: block; height: 100%; border-radius: 99px; background: var(--ny-sky); transition: width .8s ease; }
.dv { text-align: right; color: rgba(255, 255, 255, .85); }
.clock { margin-top: 1.4cqw; font-family: var(--ny-font-head); font-size: 2cqw; font-weight: 700; color: rgba(255, 255, 255, .9); }

/* ขวา */
.main { display: flex; flex-direction: column; gap: 1.4cqw; padding: 2.4cqw 2.8cqw 2.2cqw; min-height: 0; }
.head { display: flex; align-items: center; }
.head h1 { flex: 1; margin: 0; font-family: var(--ny-font-head); font-size: 2.6cqw; font-weight: 800; color: var(--ny-navy); line-height: 1.1; }
.live { display: inline-flex; align-items: center; gap: .7cqw; padding: .5cqw 1.2cqw; border-radius: 99px; background: #e3f7ea; color: #15803d;
  font-size: 1.05cqw; font-weight: 700; }
.live i { width: .8cqw; height: .8cqw; border-radius: 50%; background: #22c55e; animation: pulse 1.6s ease-out infinite; }
@keyframes pulse { 0% { box-shadow: 0 0 0 0 rgba(34, 197, 94, .5); } 100% { box-shadow: 0 0 0 .8cqw rgba(34, 197, 94, 0); } }

.spot { display: flex; align-items: center; gap: 2cqw; padding: 1.8cqw 2.4cqw; border-radius: 2cqw; background: #fff;
  box-shadow: 0 1.2cqw 3cqw -1.6cqw rgba(23, 74, 140, .4), inset .5cqw 0 0 var(--ny-sun); }
.spot-av { flex: none; width: 8.4cqw; height: 8.4cqw; border-radius: 50%; display: grid; place-items: center;
  font-family: var(--ny-font-head); font-size: 3.8cqw; font-weight: 800; box-shadow: 0 0 0 .5cqw var(--ny-sun-soft); }
.spot-who { flex: 1; min-width: 0; }
.spot-nm { font-family: var(--ny-font-head); font-size: 3.6cqw; font-weight: 800; color: var(--ny-ink); line-height: 1.15;
  white-space: nowrap; overflow: hidden; text-overflow: ellipsis; padding-block: .3em; margin-block: -.3em; }
.spot-code { margin-top: .3cqw; font-size: 1.5cqw; color: var(--ny-muted); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; padding-block: .3em; margin-block: -.3em; }
.spot-t { flex: none; text-align: right; }
.spot-t span { display: block; font-size: 1.05cqw; color: var(--ny-muted); }
.spot-t b { font-family: var(--ny-font-head); font-size: 2.4cqw; color: var(--ny-navy); }
.spot.empty { flex: 1; flex-direction: column; justify-content: center; text-align: center; gap: 1.4cqw; box-shadow: 0 1.2cqw 3cqw -1.6cqw rgba(23, 74, 140, .4); }
.spot.empty .v-icon { font-size: 9cqw !important; color: var(--ny-sun-dark); }
.spot.empty .spot-nm { font-size: 4cqw; }
.spot.empty .spot-code { font-size: 1.8cqw; white-space: normal; }
.spot-enter-active { transition: opacity .35s ease, transform .55s var(--ease-spring, ease); }
.spot-leave-active { transition: opacity .2s ease, transform .2s ease; }
.spot-enter-from { opacity: 0; transform: translateY(-1.2cqw) scale(.97); }
.spot-leave-to { opacity: 0; transform: translateY(1cqw); }

.grid { flex: 1; min-height: 0; display: grid; grid-template-columns: 1fr 1fr; grid-template-rows: repeat(5, 1fr); grid-auto-flow: column;
  gap: .9cqw 1.4cqw; margin: 0; padding: 0; list-style: none; }
.tile { display: flex; align-items: center; gap: 1.1cqw; min-width: 0; padding: 0 1.4cqw; border-radius: 1.3cqw; background: rgba(255, 255, 255, .8);
  box-shadow: inset 0 0 0 1px rgba(30, 90, 170, .08); }
.av { flex: none; width: 3.3cqw; height: 3.3cqw; border-radius: 50%; display: grid; place-items: center; font-family: var(--ny-font-head);
  font-size: 1.5cqw; font-weight: 800; }
.who { flex: 1; min-width: 0; display: flex; flex-direction: column; line-height: 1.25; }
.nm { font-size: 1.45cqw; font-weight: 700; color: var(--ny-ink); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; padding-block: .3em; margin-block: -.3em; }
.code { font-size: 1.05cqw; color: var(--ny-muted); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; padding-block: .3em; margin-block: -.3em; }
.tile .t { flex: none; font-size: 1.3cqw; font-weight: 700; color: var(--ny-navy); }
.tile-move { transition: transform .5s ease; }
.tile-enter-active { transition: opacity .4s ease .15s; }
.tile-enter-from { opacity: 0; }
.tile-leave-active { display: none; }

@media (prefers-reduced-motion: reduce) {
  .spot-enter-active, .tile-move, .tile-enter-active, .num.bump, .live i { transition: none; animation: none; }
}
</style>
