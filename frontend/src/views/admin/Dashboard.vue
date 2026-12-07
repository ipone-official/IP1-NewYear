<template>
  <div>
    <!-- ตั๋วงาน: ฝั่งซ้ายข้อมูลงาน ฝั่งขวาต้นขั้วบอกวันจัดงาน -->
    <section class="pass mb-6">
      <div class="pass-main">
        <div class="d-flex flex-wrap align-center ga-2">
          <v-chip size="small" color="primary" variant="tonal">{{ siteText[ev.current?.site] || '-' }}</v-chip>
          <span class="live" :class="{ on: live }"><i />{{ live ? 'อัปเดตสด' : 'กำลังเชื่อมต่อ' }}</span>
        </div>
        <h1 class="pass-title">{{ ev.current?.eventName || 'ยังไม่มีงาน' }}</h1>
        <div v-if="ev.current?.venue" class="pass-venue"><v-icon size="18">mdi-map-marker-outline</v-icon>{{ ev.current.venue }}</div>
        <div class="d-flex flex-wrap ga-2 mt-5">
          <v-btn variant="flat" color="primary" prepend-icon="mdi-monitor" :href="`${base}screen/${id}/live`" target="_blank">จอยอดคนเข้างาน</v-btn>
          <v-btn variant="tonal" color="primary" prepend-icon="mdi-qrcode" :href="`${base}screen/${id}/qr`" target="_blank">จอ QR เช็คอิน</v-btn>
          <v-btn variant="flat" color="sun" prepend-icon="mdi-dice-multiple" :href="`${base}screen/${id}/draw`" target="_blank">จอสุ่มรางวัล</v-btn>
        </div>
      </div>
      <div class="pass-stub">
        <template v-if="date">
          <div class="stub-week">วัน{{ date.weekday }}</div>
          <div class="stub-day tabular">{{ date.day }}</div>
          <div class="stub-month">{{ date.month }} {{ date.year }}</div>
          <div class="stub-left">{{ date.daysLeft > 0 ? `อีก ${date.daysLeft} วัน` : date.daysLeft === 0 ? 'วันนี้' : 'จัดไปแล้ว' }}</div>
        </template>
        <template v-else>
          <v-icon size="34">mdi-calendar-question-outline</v-icon>
          <div class="stub-month mt-2">ยังไม่กำหนดวัน</div>
          <router-link to="/admin/events" class="stub-link">ตั้งวันจัดงาน</router-link>
        </template>
      </div>
    </section>

    <v-alert v-if="ev.current?.status !== 'OPEN'" type="info" variant="tonal" class="mb-4">
      งานนี้ยัง{{ ev.current?.status === 'CLOSED' ? 'ปิดแล้ว' : 'ไม่เปิด' }} เช็คอินและสุ่มรางวัลจะใช้ได้เมื่อเปลี่ยนสถานะเป็น "เปิดลงทะเบียน" ที่เมนู <router-link to="/admin/events">งาน</router-link>
    </v-alert>

    <AppLoader v-if="!data" class="my-12" text="กำลังโหลดภาพรวม" />
    <v-row v-if="data" class="ny-stagger">
      <v-col cols="12" sm="6" lg="3"><StatCard label="เข้างานแล้ว" icon="mdi-account-check-outline" tone="blue" :value="s.checkedIn" :total="s.eligible" :hint="`ยังไม่มา ${fmtNum(s.eligible - s.checkedIn)} คน`" /></v-col>
      <v-col cols="12" sm="6" lg="3"><StatCard label="ของขวัญชุด A/B รับแล้ว" icon="mdi-gift-outline" tone="sky" :value="s.giftClaimed" :total="s.giftTotal" /></v-col>
      <v-col cols="12" sm="6" lg="3"><StatCard label="รางวัลจับฉลาก/ใหญ่ รับแล้ว" icon="mdi-trophy-outline" tone="gold" :value="s.prizeClaimed" :total="s.prizeWon" /></v-col>
      <v-col cols="12" sm="6" lg="3"><StatCard label="อัตราเข้างาน" icon="mdi-chart-donut" tone="green" :value="pct(s.checkedIn, s.eligible)" suffix="%" hint="ของผู้มีสิทธิ์ทั้งหมด" /></v-col>
    </v-row>

    <v-row v-if="data" class="mt-1">
      <v-col cols="12" lg="7">
        <v-card class="pa-4">
          <div class="d-flex align-center mb-3">
            <div class="text-subtitle-1 font-weight-bold">แยกตามแผนก</div>
            <v-spacer />
            <v-text-field v-model="deptQ" density="compact" placeholder="ค้นแผนก" prepend-inner-icon="mdi-magnify" style="max-width:220px" />
          </div>
          <div style="max-height:480px;overflow:auto">
            <div v-for="d in depts" :key="d.department" class="py-2 dept-row">
              <div class="d-flex text-body-2">
                <span class="text-truncate">{{ d.department }}</span>
                <v-spacer />
                <span class="tabular font-weight-medium">{{ d.checkedIn }} / {{ d.eligible }}</span>
              </div>
              <v-progress-linear :model-value="pct(d.checkedIn, d.eligible)" height="6" rounded color="primary" bg-color="blue-lighten-5" class="mt-1" />
            </div>
          </div>
        </v-card>
      </v-col>
      <v-col cols="12" lg="5">
        <v-card class="pa-4">
          <div class="text-subtitle-1 font-weight-bold mb-2">เข้างานล่าสุด</div>
          <v-list density="compact" class="pa-0">
            <v-list-item v-for="r in data.recent" :key="r.empCode + r.checkinAt" :title="r.fullName" :subtitle="r.department">
              <template #append>
                <div class="text-right">
                  <div class="text-body-2 tabular">{{ fmtTime(r.checkinAt) }}</div>
                  <div class="text-caption text-medium-emphasis">{{ methodText[r.method] }}</div>
                </div>
              </template>
            </v-list-item>
            <div v-if="!data.recent.length" class="text-body-2 text-medium-emphasis pa-2">ยังไม่มีคนเช็คอิน</div>
          </v-list>
        </v-card>
      </v-col>
    </v-row>
  </div>
</template>

<script setup>
const base = import.meta.env.BASE_URL
import { ref, computed, onMounted } from 'vue'
import { useEventStore } from '@/stores/event'
import { eventService } from '@/services/api'
import { useRealtime } from '@/composables/useRealtime'
import { fmtTime, fmtNum, pct, dateParts } from '@/utils/format'
import { methodText, siteText } from '@/messages/th'
import StatCard from '@/components/common/StatCard.vue'
import AppLoader from '@/components/common/AppLoader.vue'

const ev = useEventStore()
const id = ev.eventId
const data = ref(null)
const live = ref(false)
const deptQ = ref('')
const s = computed(() => data.value.stat)
const date = computed(() => dateParts(ev.current?.eventDate))
const depts = computed(() => (data.value?.departments || []).filter(d => !deptQ.value || d.department.toLowerCase().includes(deptQ.value.toLowerCase())))

let timer = null
const load = async () => { if (id) { data.value = (await eventService.dashboard(id)).data; live.value = true } }
// รวมหลายข้อความที่มาติดกันเป็นการโหลดครั้งเดียว
const reload = () => { clearTimeout(timer); timer = setTimeout(load, 400) }

useRealtime(id, m => {
  live.value = true
  if (m.type === 'checkin' && data.value) {
    data.value.stat = m.data.stat
    data.value.recent = [m.data, ...data.value.recent].slice(0, 15)
  }
  reload()
})
onMounted(load)
</script>

<style scoped>
.dept-row + .dept-row { border-top: 1px solid var(--ny-line); }
.pass { display: grid; grid-template-columns: 1fr 200px; border-radius: 26px; overflow: hidden; position: relative;
  filter: drop-shadow(0 14px 28px rgba(30, 90, 170, .08)); overflow: visible; }
.pass-main { padding: 26px 30px 26px; background: #fff; border: 1px solid rgba(30, 90, 170, .08); border-right: 0; border-radius: 26px 0 0 26px; }
.pass-title { font-size: clamp(26px, 3vw, 36px); line-height: 1.2; font-weight: 800; letter-spacing: -0.025em; color: var(--ny-ink); margin-top: 14px; }
.pass-venue { display: flex; align-items: center; gap: 6px; margin-top: 6px; color: var(--ny-muted); font-size: 15px; }
.pass-stub { position: relative; display: flex; flex-direction: column; align-items: center; justify-content: center; text-align: center; padding: 22px 16px;
  background: #fff6d9; color: #5c4100; border-radius: 0 26px 26px 0; border: 1px solid rgba(217, 154, 0, .18);
  border-left: 2px dashed rgba(217, 154, 0, .35); }
/* รอยเจาะครึ่งวงกลมบน-ล่างของรอยปรุ */
.pass-stub::before, .pass-stub::after { content: ""; position: absolute; left: -13px; width: 24px; height: 24px; border-radius: 50%; background: var(--ny-bg); }
.pass-stub::before { top: -12px; } .pass-stub::after { bottom: -12px; }
.stub-week { font-size: 14px; font-weight: 600; opacity: .8; }
.stub-day { font-size: 64px; font-weight: 800; line-height: 1; letter-spacing: -0.04em; margin: 2px 0; }
.stub-month { font-size: 15px; font-weight: 700; }
.stub-left { margin-top: 10px; font-size: 13px; font-weight: 700; padding: 3px 12px; border-radius: 99px; background: var(--ny-sun); color: #3d2a00; }
.stub-link { margin-top: 8px; font-size: 13px; font-weight: 700; color: #8a6200; }
@media (max-width: 700px) { .pass { grid-template-columns: 1fr; } .pass-stub { border-left: 0; border-top: 2px dashed rgba(61, 42, 0, .22); flex-direction: row; gap: 10px; flex-wrap: wrap; }
  .pass-stub::before, .pass-stub::after { display: none; } .stub-day { font-size: 40px; } }
.live { display: inline-flex; align-items: center; gap: 6px; font-size: 13px; font-weight: 600; color: var(--ny-muted); padding: 3px 12px; border-radius: 99px; background: #fff; border: 1px solid var(--ny-line); }
.live i { width: 8px; height: 8px; border-radius: 50%; background: #94a3b8; }
.live.on i { background: #4ade80; box-shadow: 0 0 0 4px rgba(74,222,128,.25); animation: pulse 1.6s infinite; }
@keyframes pulse { 50% { box-shadow: 0 0 0 7px rgba(74,222,128,0); } }
</style>
