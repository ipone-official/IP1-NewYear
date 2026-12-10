<template>
  <ScreenFrame :title="event?.eventName || ''">
    <div class="d-flex flex-grow-1 px-10 pb-10 pt-6 ga-10" style="min-height:0">
      <section class="d-flex flex-column justify-center" style="flex: 1.1">
        <div class="ny-eyebrow ny-accent">เข้างานแล้ว</div>
        <div class="big tabular">{{ fmtNum(stat.checkedIn) }}</div>
        <div class="text-h4 tabular" style="opacity:.8">จาก {{ fmtNum(stat.eligible) }} คน · {{ pct(stat.checkedIn, stat.eligible) }}%</div>
        <div class="bar mt-8"><div class="fill" :style="{ width: pct(stat.checkedIn, stat.eligible) + '%' }" /></div>

        <div class="mt-10 d-flex flex-column ga-3">
          <div v-for="d in topDepts" :key="d.department" class="d-flex align-center ga-4">
            <div class="text-h6 text-truncate" style="width: 280px">{{ d.department }}</div>
            <div class="bar small flex-grow-1"><div class="fill" :style="{ width: pct(d.checkedIn, d.eligible) + '%' }" /></div>
            <div class="text-h6 tabular" style="width: 110px; text-align:right">{{ d.checkedIn }}/{{ d.eligible }}</div>
          </div>
        </div>
      </section>
      <section class="feed" style="flex: .9">
        <div class="d-flex align-center mb-4"><div class="ny-eyebrow ny-accent">เพิ่งมาถึง</div><v-spacer /><span class="dot" /></div>
        <div>
          <div v-for="r in recent" :key="r.empCode + r.checkinAt" class="feed-item">
            <div class="text-h5 font-weight-bold text-truncate">{{ r.fullName }}</div>
            <div class="d-flex text-body-1" style="opacity:.75">
              <span class="text-truncate">{{ codeDept(r.empCode, r.department) }}</span><v-spacer /><span class="tabular">{{ fmtTime(r.checkinAt) }}</span>
            </div>
          </div>
        </div>
      </section>
    </div>
  </ScreenFrame>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { eventService } from '@/services/api'
import { useRealtime } from '@/composables/useRealtime'
import { fmtNum, fmtTime, pct, codeDept } from '@/utils/format'
import ScreenFrame from '@/components/common/ScreenFrame.vue'

const eventId = Number(useRoute().params.eventId)
const event = ref(null)
const stat = ref({ checkedIn: 0, eligible: 0 })
const depts = ref([])
const recent = ref([])
// ถ้า HR ไม่ได้ใส่แผนก (มีแต่ "ไม่ระบุแผนก") ไม่ต้องแสดงแถบรายแผนก
const topDepts = computed(() => depts.value.some(d => d.department !== '(ไม่ระบุแผนก)')
  ? [...depts.value].sort((a, b) => b.eligible - a.eligible).slice(0, 7) : [])

async function load() {
  const d = (await eventService.dashboard(eventId)).data
  stat.value = d.stat
  depts.value = d.departments
  recent.value = d.recent.slice(0, 8)
}

let t = null
useRealtime(eventId, m => {
  if (m.type === 'checkin') {
    stat.value = m.data.stat
    recent.value = [m.data, ...recent.value].slice(0, 8)
    const d = depts.value.find(x => x.department === (m.data.department || '(ไม่ระบุแผนก)'))
    if (d) d.checkedIn++
  } else { clearTimeout(t); t = setTimeout(load, 500) }
})

onMounted(async () => {
  event.value = (await eventService.get(eventId)).data
  await load()
})
</script>

<style scoped>
.big { font-family: var(--ny-font-head); font-size: clamp(120px, 16vw, 260px); font-weight: 700; line-height: 1; background: linear-gradient(180deg, var(--ny-primary) 35%, var(--ny-sky)); -webkit-background-clip: text; background-clip: text; color: transparent; }
.dot { width: 10px; height: 10px; border-radius: 50%; background: #4ade80; box-shadow: 0 0 0 6px rgba(74,222,128,.2); }
.bar { height: 22px; background: rgba(30, 123, 230, .1); border-radius: 99px; overflow: hidden; }
.bar.small { height: 12px; }
.fill { height: 100%; background: linear-gradient(90deg, var(--ny-primary), var(--ny-sky)); border-radius: 99px; transition: width .8s ease; box-shadow: 0 0 18px rgba(76, 180, 245, .45); }
.bar:not(.small) .fill { background: linear-gradient(90deg, var(--ny-primary), var(--ny-sky) 80%, var(--ny-sun)); }
.feed { background: rgba(255,255,255,.92); border: 1px solid var(--ny-line); box-shadow: 0 30px 70px -36px rgba(30, 90, 170, .45); border-radius: 28px; padding: 28px; overflow: hidden; }
.feed-item { padding: 14px 0; border-bottom: 1px solid rgba(30, 90, 170, .08); }
.feed-item:first-child { border-left: 4px solid var(--ny-sun); padding-left: 14px; margin-left: -18px; }
.feed-item { animation: slide-in .5s ease; }
@keyframes slide-in { from { transform: translateY(-20px); } }
</style>
