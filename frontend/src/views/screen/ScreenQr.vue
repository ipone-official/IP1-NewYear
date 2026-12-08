<template>
  <ScreenFrame :title="event?.eventName || ''">
    <div class="d-flex align-center justify-center flex-grow-1 ga-16 px-10">
      <div class="qr-card">
        <!-- จอหน้างาน: URL ยาว + สแกนจากไกล จึงไม่ใส่โลโก้ (QR จะแน่นเกินไป) -->
        <QrImage :value="qr.url" :size="460" :dark="qrDark" :logo="false" />
        <div class="d-flex align-center ga-3 mt-5"><div class="timer flex-grow-1"><div :style="{ width: (left / total) * 100 + '%' }" /></div><span class="tabular text-body-2" style="color:var(--ny-muted)">{{ left }} วิ</span></div>
      </div>
      <div style="max-width:520px">
        <div class="ny-eyebrow ny-accent mb-3">ลงทะเบียนเข้างาน</div><div class="headline">สแกนเพื่อ<br /><span class="ny-accent">เช็คอิน</span></div>
        <div class="steps mt-8">
          <div><b>1</b>เปิดกล้องมือถือ แล้วสแกน QR นี้</div>
          <div><b>2</b>เข้าสู่ระบบด้วยบัญชี AD หรือลิงก์จากอีเมล</div>
          <div><b>3</b>เช็คอินเสร็จ รับของขวัญที่จุดแจกได้เลย</div>
        </div>
        <div class="count mt-10">เข้างานแล้ว <b class="ny-accent tabular">{{ fmtNum(stat.checkedIn) }}</b> <span style="opacity:.6">/ {{ fmtNum(stat.eligible) }} คน</span></div>
        <div class="text-body-2 mt-2" style="opacity:.6">ไม่มีมือถือ? แจ้งเจ้าหน้าที่ให้เช็คอินด้วยชื่อ</div>
      </div>
    </div>
  </ScreenFrame>
</template>

<script setup>
import { ref, onMounted, onBeforeUnmount } from 'vue'
import { useRoute } from 'vue-router'
import { eventService } from '@/services/api'
import { useRealtime } from '@/composables/useRealtime'
import { fmtNum } from '@/utils/format'
import ScreenFrame from '@/components/common/ScreenFrame.vue'
import QrImage from '@/components/common/QrImage.vue'
import { qrDark } from '@/theme'

const eventId = Number(useRoute().params.eventId)
const event = ref(null)
const qr = ref({ url: '' })
const left = ref(30)
const total = ref(30)
const stat = ref({ checkedIn: 0, eligible: 0 })
let tick = null

async function refresh() {
  try {
    qr.value = (await eventService.qr(eventId)).data
    left.value = total.value = qr.value.expiresIn
  } catch { left.value = 3 } // ลองใหม่เร็ว ๆ ถ้าเน็ตสะดุด
}

onMounted(async () => {
  event.value = (await eventService.get(eventId)).data
  stat.value = (await eventService.dashboard(eventId)).data.stat
  await refresh()
  tick = setInterval(() => { if (--left.value <= 0) refresh() }, 1000)
})
onBeforeUnmount(() => clearInterval(tick))
useRealtime(eventId, m => { if (m.data?.stat) stat.value = m.data.stat })
</script>

<style scoped>
.qr-card { background: #fff; padding: 30px; border-radius: 32px; box-shadow: 0 0 0 10px rgba(255, 200, 61, .3), 0 40px 100px -30px rgba(30, 90, 170, .45); }
.timer { height: 8px; border-radius: 99px; background: var(--ny-ice); overflow: hidden; }
.timer > div { height: 100%; background: linear-gradient(90deg, var(--ny-primary), var(--ny-sky)); border-radius: 99px; transition: width 1s linear; }
.headline { font-family: var(--ny-font-head); font-size: clamp(56px, 5.5vw, 92px); font-weight: 700; line-height: 1.05; }
.steps > div { display: flex; align-items: center; gap: 16px; font-size: 22px; margin-bottom: 14px; opacity: .92; }
.steps b { width: 40px; height: 40px; flex: none; border-radius: 12px; display: grid; place-items: center; background: var(--ny-sun); color: var(--ny-ink); font-size: 20px; box-shadow: 0 6px 14px -6px rgba(217, 154, 0, .6); }
.count { font-size: 22px; }
.count b { font-family: var(--ny-font-head); font-size: 44px; }
</style>
