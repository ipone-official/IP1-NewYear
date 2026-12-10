<template>
  <div v-if="me">
    <section class="hero">
      <div class="event-pill"><i />{{ p.eventName || 'ยังไม่มีงานสำหรับฝั่งของคุณ' }}</div>
      <div v-if="p.eventDate || p.venue" class="meta mt-2">
        <span v-if="p.eventDate"><v-icon size="15">mdi-calendar-blank-outline</v-icon>{{ fmtDate(p.eventDate) }}</span>
        <span v-if="p.venue"><v-icon size="15">mdi-map-marker-outline</v-icon>{{ p.venue }}</span>
      </div>
      <div class="hello mt-5">สวัสดี</div>
      <h1 class="name">{{ p.fullName }}</h1>
      <div class="sub">{{ codeDept(p.empCode, p.department) }}</div>
    </section>

    <div class="px-4 body">
      <div class="pass">
        <div class="pass-top">
          <div class="pass-head">
            <span class="kind"><v-icon size="16">mdi-ticket-confirmation-outline</v-icon>บัตรเข้างาน</span>
            <transition name="status" mode="out-in">
              <span v-if="p.checkinAt" key="ok" class="status ok" :class="{ pop: justIn }"><v-icon size="15">mdi-check-circle</v-icon>เช็คอินแล้ว {{ fmtTime(p.checkinAt) }} น.</span>
              <span v-else key="wait" class="status wait"><v-icon size="15">mdi-clock-outline</v-icon>ยังไม่ได้เช็คอิน</span>
            </transition>
          </div>
          <button class="qr-wrap" type="button" aria-label="แสดง QR เต็มจอ" @click="openFull">
            <QrImage :value="me.personalQr" :size="232" :dark="qrDark" />
            <span class="zoom"><v-icon size="16">mdi-arrow-expand</v-icon></span>
          </button>
          <div class="qr-title">QR ประจำตัว</div>
          <button v-if="me.personalBarcode" class="bc-wrap" type="button" aria-label="แสดงบาร์โค้ดเต็มจอ" @click="openFull">
            <Barcode128 :value="me.personalBarcode" :height="72" />
            <span class="bc-num">{{ me.personalBarcode }}</span>
          </button>
          <div class="qr-hint">สแกน QR หรือบาร์โค้ด ที่ตู้เช็คอินหรือเจ้าหน้าที่ที่ทางเข้า<br>แตะเพื่อแสดงเต็มจอ</div>
          <div v-if="offline" class="offline"><v-icon size="15">mdi-wifi-off</v-icon>ไม่มีสัญญาณ แสดงบัตรที่บันทึกไว้ในเครื่อง</div>
        </div>
        <div class="pass-bottom">
          <v-alert v-if="blocked" type="warning" variant="tonal" density="compact" class="text-left">{{ blocked }}</v-alert>
          <v-btn v-else-if="!p.checkinAt && p.eventStatus === 'OPEN'" color="primary" block size="large"
            prepend-icon="mdi-qrcode-scan" @click="scanOpen = true">สแกน QR หน้างานเพื่อเช็คอินเอง</v-btn>
          <div v-else-if="p.checkinAt" class="foot-note">
            <v-icon size="18" color="sun-dark">mdi-party-popper</v-icon> ขอให้สนุกกับงานนะ
          </div>
          <div v-else class="foot-note">เปิดลงทะเบียนในวันงาน</div>
        </div>
      </div>

      <GiftSpin v-if="p.giftRight && p.eventId" :event-id="p.eventId" @start="markSpin" @done="onSpun" />

      <div v-if="current.length" class="mt-7">
        <div class="section-title">รางวัลของคุณในงานนี้</div>
        <div class="d-flex flex-column ga-3">
          <PrizeTicket v-for="d in current" :key="d.drawId" :item="d" />
        </div>
      </div>
      <div v-else-if="p.checkinAt && !p.giftRight" class="empty mt-7">
        <v-icon color="primary" size="28">mdi-ticket-confirmation-outline</v-icon>
        <div class="text-body-2 mt-2">ยังไม่มีรางวัล ติดตามการจับฉลากบนเวทีได้เลย</div>
      </div>

      <v-btn v-if="p.eventId" class="mt-4 mb-6" block variant="outlined" color="primary" prepend-icon="mdi-trophy-outline" :to="`/winners/${p.eventId}`">ดูประกาศผลรางวัลทั้งหมด</v-btn>
    </div>

    <v-dialog v-model="scanOpen" max-width="440">
      <v-card class="pa-4">
        <div class="d-flex align-center mb-3">
          <div class="text-subtitle-1 font-weight-bold">สแกน QR บนจอหน้างาน</div>
          <v-spacer /><v-btn icon="mdi-close" variant="text" @click="scanOpen = false" />
        </div>
        <QrScanner v-if="scanOpen" :paused="busy" @scan="selfCheckin" />
      </v-card>
    </v-dialog>

    <QrFullscreen v-model="full" :value="me.personalQr" :barcode="me.personalBarcode" :name="p.fullName" :sub="codeDept(p.empCode, p.department)" />

    <Teleport to="body"><div v-if="fx" class="fx"><Confetti :key="fx" /></div></Teleport>

    <v-dialog v-model="celebrate.show" max-width="380">
      <v-card class="ny-hero ny-pattern pa-8 text-center" rounded="xl">
        <div class="burst mx-auto"><v-icon size="44" color="navy">mdi-trophy</v-icon></div>
        <div class="ny-eyebrow ny-accent mt-5">ยินดีด้วย</div>
        <div class="text-body-1 mt-2">คุณได้รับ</div>
        <div class="text-h5 font-weight-bold ny-prize mt-1">{{ celebrate.prize }}</div>
        <v-btn class="mt-6" color="primary" variant="flat" @click="celebrate.show = false">ดู QR รับของ</v-btn>
      </v-card>
    </v-dialog>
  </div>
  <!-- โครงบัตรระหว่างโหลดครั้งแรก (ครั้งต่อไปใช้บัตรที่บันทึกไว้ในเครื่องทันที) -->
  <div v-else class="skel" aria-busy="true" aria-label="กำลังโหลดบัตร">
    <div class="hero">
      <i class="sk pill" /><i class="sk line s mt-6" /><i class="sk line l mt-2" /><i class="sk line m mt-2" />
    </div>
    <div class="px-4 body">
      <div class="sk-pass"><i class="sk qr" /><i class="sk line m mt-5" /><i class="sk line l mt-2" /></div>
    </div>
  </div>
</template>

<script setup>
import { ref, computed, reactive, onMounted } from 'vue'
import { meService } from '@/services/api'
import { useRealtime } from '@/composables/useRealtime'
import { useToast } from '@/composables/useToast'
import { useAuthStore } from '@/stores/auth'
import { fmtDate, fmtTime, codeDept } from '@/utils/format'
import { haptic } from '@/utils/haptics'
import { msg } from '@/messages/th'
import Barcode128 from '@/components/common/Barcode128.vue'
import QrImage from '@/components/common/QrImage.vue'
import QrScanner from '@/components/common/QrScanner.vue'
import PrizeTicket from '@/components/common/PrizeTicket.vue'
import Confetti from '@/components/common/Confetti.vue'
import QrFullscreen from '@/components/me/QrFullscreen.vue'
import GiftSpin from '@/components/me/GiftSpin.vue'
import { qrDark } from '@/theme'

const toast = useToast()
const auth = useAuthStore()
const scanOpen = ref(false)
const busy = ref(false)
const full = ref(false)
const offline = ref(false)
const justIn = ref(false)
const fx = ref(0)
const celebrate = reactive({ show: false, prize: '' })

// บัตรที่บันทึกไว้ในเครื่อง: เปิดหน้าได้ทันที และยังใช้ได้ถ้าเน็ตหน้างานล่ม (QR ประจำตัวไม่เปลี่ยน)
const CACHE = 'ny_me_cache'
function readCache() {
  try {
    const c = JSON.parse(localStorage.getItem(CACHE) || 'null')
    return c && c.user === auth.user?.userName ? c.data : null
  } catch { return null }
}
const me = ref(readCache())

const p = computed(() => me.value?.profile || {})
const eventId = computed(() => p.value.eventId || null)
const current = computed(() => (me.value?.draws || []).filter(d => d.eventId === p.value.eventId))
const blocked = computed(() => {
  if (!p.value.isActive) return 'ชื่อของคุณไม่ได้อยู่ในรายชื่อผู้เข้าร่วมงาน กรุณาติดต่อเจ้าหน้าที่'
  if (!p.value.site || p.value.site === 'NONE') return 'ยังไม่ได้กำหนดว่าคุณไปงานไหน กรุณาติดต่อเจ้าหน้าที่'
  return ''
})

async function load() {
  try {
    const data = (await meService.get()).data
    me.value = data
    offline.value = false
    localStorage.setItem(CACHE, JSON.stringify({ user: auth.user?.userName, data }))
  } catch (e) {
    if (me.value && e?.message === msg.networkError) offline.value = true
    else throw e
  }
}

// เปิดกล่องแล้ว: โปรยพลุ ค้างผลไว้ให้อ่านสักครู่ แล้วโหลดใหม่ให้เห็นบัตรรับของพร้อม QR
let spinAt = 0
const markSpin = () => { spinAt = Date.now() }
function onSpun() {
  fx.value++
  setTimeout(() => { fx.value = 0 }, 5200)
  setTimeout(() => load().catch(() => {}), 2600)
}

function openFull() { haptic.tap(); full.value = true }

// ตอนถูกสแกนเช็คอิน: สั่น + ป้ายเด้งเป็นสีเขียว + พลุ
function celebrateCheckin() {
  full.value = false
  justIn.value = true
  fx.value++
  haptic.ok()
  setTimeout(() => { justIn.value = false }, 1600)
  setTimeout(() => { fx.value = 0 }, 5200)
}

async function selfCheckin(text) {
  busy.value = true
  try {
    const r = (await meService.selfCheckin(text)).data
    scanOpen.value = false
    await load()
    if (r.alreadyCheckedIn) toast.ok('คุณเช็คอินไว้แล้ว')
    else celebrateCheckin()
  } catch (e) { haptic.error(); toast.error(e) } finally { busy.value = false }
}

useRealtime(eventId, async m => {
  const mine = p.value.empCode
  if (m.type === 'draw' && m.data.winners?.some(w => w.empCode === mine)) {
    await load()
    full.value = false
    Object.assign(celebrate, { show: true, prize: m.data.prizeName })
    fx.value++
    haptic.win()
    setTimeout(() => { fx.value = 0 }, 5200)
  } else if (m.type === 'checkin' && m.data.empCode === mine) {
    const was = !!p.value.checkinAt
    await load()
    if (!was && p.value.checkinAt) celebrateCheckin()
  } else if (m.type === 'spin' && m.data.empCode === mine && Date.now() - spinAt < 8000) {
    // กดลุ้นจากเครื่องนี้เอง: รอให้แอนิเมชันเปิดกล่องจบก่อน (onSpun โหลดให้)
  } else if (['claim', 'drawVoid', 'checkinCancel', 'spin'].includes(m.type) && m.data.empCode === mine) {
    await load()
  } else if (m.type === 'gift' || m.type === 'reconnected') {
    await load()
  }
})

onMounted(() => load().catch(e => toast.error(e)))
</script>

<style scoped>
/* ส่วนหัว: แสงฟ้าจาง ๆ ไล่หายเข้าพื้นหลัง ไม่มีขอบกล่อง */
.hero { position: relative; padding: 30px 24px 84px; text-align: center;
  background:
    radial-gradient(260px 160px at 88% 0%, rgba(255, 200, 61, .28), transparent 70%),
    linear-gradient(180deg, #d9ebff 0%, #e8f3ff 55%, rgba(246, 249, 253, 0) 100%); }
.event-pill { display: inline-flex; align-items: center; gap: 8px; max-width: 100%; padding: 6px 14px; border-radius: 999px;
  background: rgba(255, 255, 255, .8); border: 1px solid rgba(30, 90, 170, .1); color: var(--ny-navy, #174a8c);
  font-size: 13.5px; font-weight: 700; box-shadow: 0 4px 12px -8px rgba(30, 90, 170, .5); }
.event-pill i { width: 8px; height: 8px; flex: none; border-radius: 50%; background: var(--ny-sun); box-shadow: 0 0 0 3px rgba(255, 200, 61, .3); }
.meta { display: flex; flex-wrap: wrap; justify-content: center; gap: 4px 14px; font-size: 13px; color: var(--ny-muted); }
.meta span { display: inline-flex; align-items: center; gap: 4px; }
.hello { font-size: 14px; color: var(--ny-muted); }
.name { font-size: 28px; font-weight: 800; line-height: 1.25; color: var(--ny-ink); word-break: break-word; }
.sub { margin-top: 2px; font-size: 13.5px; color: var(--ny-muted); }

.body { margin-top: -60px; position: relative; z-index: 2; }

/* บัตร: สองชิ้นต่อกัน รอยเจาะครึ่งวงกลมตัดทะลุด้วย mask จึงเข้ากับพื้นหลังทุกสี */
.pass { filter: drop-shadow(0 18px 30px rgba(30, 90, 170, .16)) drop-shadow(0 2px 4px rgba(30, 90, 170, .06)); }
.pass-top, .pass-bottom { background: #fff; }
.pass-top { padding: 16px 20px 22px; text-align: center; border-radius: 26px 26px 0 0;
  -webkit-mask: radial-gradient(circle 13px at 0 100%, #0000 97%, #000) left / 51% 100% no-repeat, radial-gradient(circle 13px at 100% 100%, #0000 97%, #000) right / 51% 100% no-repeat;
  mask: radial-gradient(circle 13px at 0 100%, #0000 97%, #000) left / 51% 100% no-repeat, radial-gradient(circle 13px at 100% 100%, #0000 97%, #000) right / 51% 100% no-repeat; }
.pass-bottom { position: relative; padding: 18px 20px 20px; border-radius: 0 0 26px 26px;
  -webkit-mask: radial-gradient(circle 13px at 0 0, #0000 97%, #000) left / 51% 100% no-repeat, radial-gradient(circle 13px at 100% 0, #0000 97%, #000) right / 51% 100% no-repeat;
  mask: radial-gradient(circle 13px at 0 0, #0000 97%, #000) left / 51% 100% no-repeat, radial-gradient(circle 13px at 100% 0, #0000 97%, #000) right / 51% 100% no-repeat; }
.pass-bottom::before { content: ""; position: absolute; top: 0; left: 22px; right: 22px; border-top: 2px dashed #dbe6f4; }

.pass-head { display: flex; align-items: center; justify-content: space-between; gap: 8px; margin-bottom: 18px; }
.kind { display: inline-flex; align-items: center; gap: 6px; font-size: 13px; font-weight: 700; color: var(--ny-muted); }
.status { display: inline-flex; align-items: center; gap: 5px; padding: 5px 11px; border-radius: 999px; font-size: 12.5px; font-weight: 700; white-space: nowrap; }
.status.ok { background: #e3f7ea; color: #15803d; }
.status.wait { background: var(--ny-ice); color: var(--ny-primary); }

.qr-wrap { position: relative; display: inline-block; padding: 14px; border-radius: 22px; background: #fff; cursor: zoom-in;
  box-shadow: inset 0 0 0 1px #e3ecf8, 0 0 0 8px #f1f7ff; line-height: 0; transition: transform .3s var(--ease-spring), box-shadow .2s; }
.qr-wrap:active { transform: scale(.97); }
.qr-wrap:focus-visible { outline: 3px solid rgba(30, 123, 230, .4); outline-offset: 10px; }
.zoom { position: absolute; right: -6px; bottom: -6px; width: 32px; height: 32px; display: grid; place-items: center; border-radius: 50%;
  background: var(--ny-primary); color: #fff; box-shadow: 0 6px 14px -6px rgba(30, 123, 230, .9), 0 0 0 3px #fff; }
.offline { display: inline-flex; align-items: center; gap: 6px; margin-top: 12px; padding: 6px 12px; border-radius: 999px;
  background: #fff4d6; color: #8a5a00; font-size: 12.5px; font-weight: 700; }

/* ป้ายสถานะ: เปลี่ยนแบบนุ่ม ๆ และเด้งตอนเพิ่งเช็คอิน */
.status-enter-active { transition: opacity .3s ease, transform .5s var(--ease-spring); }
.status-leave-active { transition: opacity .15s ease, transform .15s ease; }
.status-enter-from { opacity: 0; transform: scale(.7); }
.status-leave-to { opacity: 0; transform: scale(.9); }
.status.pop { animation: pop 1.4s var(--ease-spring); }
@keyframes pop { 0% { box-shadow: 0 0 0 0 rgba(34, 197, 94, .55); } 35% { transform: scale(1.12); } 100% { box-shadow: 0 0 0 16px rgba(34, 197, 94, 0); } }

.fx { position: fixed; inset: 0; z-index: 3400; pointer-events: none; }

/* โครงบัตรระหว่างโหลด */
.skel .hero { display: flex; flex-direction: column; align-items: center; }
.sk { display: block; border-radius: 10px; background: linear-gradient(90deg, #e6eef9 0%, #f4f8fe 40%, #e6eef9 80%); background-size: 300% 100%;
  animation: shimmer 1.3s ease-in-out infinite; }
.sk.pill { width: 210px; height: 30px; border-radius: 999px; }
.sk.line { height: 14px; }
.sk.line.s { width: 60px; } .sk.line.m { width: 150px; } .sk.line.l { width: 230px; height: 26px; }
.sk-pass { display: flex; flex-direction: column; align-items: center; padding: 64px 20px 32px; border-radius: 26px; background: #fff;
  box-shadow: 0 18px 30px -18px rgba(30, 90, 170, .25); }
.sk-pass .line.l { height: 14px; width: 200px; }
.sk.qr { width: min(260px, 66vw); aspect-ratio: 1; border-radius: 22px; }
@keyframes shimmer { from { background-position: 100% 0; } to { background-position: 0 0; } }
@media (prefers-reduced-motion: reduce) { .sk { animation: none; } .status.pop { animation: none; } }
.qr-wrap :deep(canvas), .qr-wrap :deep(img), .qr-wrap :deep(svg) { max-width: min(232px, 62vw); height: auto; }
.bc-wrap { display: block; width: min(340px, 86vw); margin: 12px auto 0; padding: 8px 10px 4px; border-radius: 14px; background: #fff;
  box-shadow: inset 0 0 0 1px #e3ecf8; cursor: zoom-in; }
.bc-wrap:focus-visible { outline: 3px solid rgba(30, 123, 230, .4); outline-offset: 4px; }
.bc-num { display: block; margin-top: 2px; font-size: 12px; letter-spacing: .12em; color: var(--ny-muted); font-variant-numeric: tabular-nums; }
.qr-title { margin-top: 18px; font-size: 16px; font-weight: 700; color: var(--ny-ink); }
.qr-hint { margin-top: 2px; font-size: 13px; line-height: 1.55; color: var(--ny-muted); }
.foot-note { display: flex; align-items: center; justify-content: center; gap: 8px; font-size: 14.5px; font-weight: 600; color: var(--ny-ink); }
.section-title { font-family: var(--ny-font-head); font-weight: 700; font-size: 17px; margin-bottom: 10px; }
.empty { text-align: center; padding: 22px; border-radius: 18px; background: var(--ny-ice); color: var(--ny-muted); }
.burst { width: 88px; height: 88px; border-radius: 50%; display: grid; place-items: center; position: relative; z-index: 1;
  background: radial-gradient(circle, #fff7d6 0%, var(--ny-sun) 70%); box-shadow: 0 0 0 10px rgba(255, 200, 61, .2), 0 0 40px rgba(255, 200, 61, .55); }
</style>
