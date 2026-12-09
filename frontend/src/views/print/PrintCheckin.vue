<template>
  <div class="print-page">
    <div class="toolbar no-print">
      <div class="d-flex flex-wrap align-center ga-3">
        <div>
          <div class="text-h6 font-weight-bold">พิมพ์รายชื่อคนที่เช็คอินแล้ว</div>
          <div class="text-body-2 text-medium-emphasis">ใช้ให้ผู้บริหารจับฉลากนอกระบบ แล้วนำผลไปบันทึกที่หน้า "บันทึกผลจับนอกระบบ"</div>
        </div>
        <v-spacer />
        <v-btn-toggle v-model="layout" mandatory color="primary" variant="outlined" divided density="comfortable">
          <v-btn value="table" prepend-icon="mdi-table">รายชื่อ</v-btn>
          <v-btn value="slips" prepend-icon="mdi-content-cut">ใบฉลาก (ตัดใส่กล่อง)</v-btn>
        </v-btn-toggle>
        <v-checkbox v-model="excludeGrand" hide-details density="compact" label="ไม่รวมคนที่ได้รางวัลใหญ่แล้ว" />
        <v-btn color="primary" prepend-icon="mdi-printer" :disabled="loading || !list.length" @click="print">พิมพ์</v-btn>
      </div>
    </div>

    <div v-if="loading" class="pa-10 text-center text-medium-emphasis no-print">กำลังโหลดรายชื่อ…</div>
    <div v-else-if="error" class="pa-10 text-center text-error no-print">{{ error }}</div>

    <template v-else>
      <header class="sheet-head">
        <div class="ttl">{{ event?.eventName }}</div>
        <div class="sub">รายชื่อคนที่เช็คอินแล้ว {{ list.length.toLocaleString('th-TH') }} คน<span v-if="excludeGrand && skipped"> (ไม่รวมผู้ได้รางวัลใหญ่แล้ว {{ skipped }} คน)</span> · พิมพ์เมื่อ {{ printedAt }}</div>
      </header>

      <table v-if="layout === 'table'" class="tbl">
        <thead><tr><th class="n">#</th><th class="c">รหัส</th><th>ชื่อ-นามสกุล</th><th v-if="hasDept">แผนก</th><th class="t">เช็คอิน</th></tr></thead>
        <tbody>
          <tr v-for="(e, i) in list" :key="e.empCode">
            <td class="n">{{ i + 1 }}</td><td class="c">{{ e.empCode }}</td><td>{{ e.fullName }}</td><td v-if="hasDept">{{ e.department || '-' }}</td><td class="t">{{ fmtTime(e.checkinAt) }}</td>
          </tr>
        </tbody>
      </table>

      <div v-else class="slips">
        <div v-for="e in list" :key="e.empCode" class="slip">
          <div class="nm">{{ e.fullName }}</div>
          <div class="cd">{{ e.empCode }}</div>
        </div>
      </div>

      <div v-if="!list.length" class="pa-10 text-center text-medium-emphasis">ยังไม่มีคนเช็คอิน</div>
    </template>
  </div>
</template>

<script setup>
// หน้าพิมพ์รายชื่อ/ใบฉลากจากคนที่เช็คอินแล้ว (เปิดจากหน้า "บันทึกผลจับนอกระบบ")
import { ref, computed, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { eventService, employeeService, drawService } from '@/services/api'
import { fmtTime, fmtDateTime } from '@/utils/format'

const route = useRoute()
const eventId = Number(route.params.eventId)
const event = ref(null)
const people = ref([])
const grandWinners = ref(new Set())
const layout = ref('table')
const excludeGrand = ref(true)
const loading = ref(true)
const error = ref('')
const printedAt = fmtDateTime(new Date())

const list = computed(() => (excludeGrand.value ? people.value.filter(p => !grandWinners.value.has(p.empCode)) : people.value))
const hasDept = computed(() => people.value.some(p => p.department))
const skipped = computed(() => people.value.length - list.value.length)

function print() { window.print() }

onMounted(async () => {
  try {
    const [ev, emp, grand] = await Promise.all([
      eventService.get(eventId),
      employeeService.list({ eventId, checkedIn: true, pageSize: 5000 }),
      drawService.list(eventId, { prizeType: 'GRAND', status: 'ACTIVE', pageSize: 5000 })
    ])
    event.value = ev.data
    people.value = emp.data.items
      .filter(e => e.checkinAt)
      .sort((a, b) => (a.department || '').localeCompare(b.department || '', 'th') || a.fullName.localeCompare(b.fullName, 'th'))
    grandWinners.value = new Set(grand.data.items.map(d => d.empCode))
    document.title = `รายชื่อเช็คอิน - ${ev.data.eventName}`
  } catch (e) {
    error.value = e?.message || 'โหลดรายชื่อไม่ได้'
  } finally { loading.value = false }
})
</script>

<style scoped>
.print-page { background: #fff; min-height: 100vh; color: #1b2a41; padding: 0 0 32px; }
.toolbar { position: sticky; top: 0; z-index: 2; background: #f5f9ff; border-bottom: 1px solid #dce8f7; padding: 14px 24px; }
.sheet-head { padding: 20px 24px 10px; }
.ttl { font-size: 20px; font-weight: 700; }
.sub { font-size: 13px; color: #5b6b85; }
.tbl { width: calc(100% - 48px); margin: 0 24px; border-collapse: collapse; font-size: 13.5px; }
.tbl th, .tbl td { border-bottom: 1px solid #e3eaf4; padding: 6px 8px; text-align: left; }
.tbl th { background: #eef5ff; font-weight: 700; }
.tbl .n { width: 44px; text-align: right; color: #7a8aa3; }
.tbl .c { width: 80px; font-variant-numeric: tabular-nums; }
.tbl .t { width: 70px; font-variant-numeric: tabular-nums; }
.tbl tr { break-inside: avoid; }
/* ใบฉลาก 4 คอลัมน์ เฉพาะชื่อกับรหัส ประหยัดกระดาษ (~68 ใบ/หน้า A4) ตัดตามเส้นประ */
.slips { display: grid; grid-template-columns: repeat(4, 1fr); margin: 0 24px; border-top: 1px dashed #9fb2cc; border-left: 1px dashed #9fb2cc; }
.slip { border-right: 1px dashed #9fb2cc; border-bottom: 1px dashed #9fb2cc; padding: 3px 6px; height: 16mm; overflow: hidden; text-align: center;
  display: flex; flex-direction: column; justify-content: center; break-inside: avoid; }
.slip .nm { font-size: 12.5px; font-weight: 700; line-height: 1.4; padding-top: 1px; overflow: hidden; display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; }
.slip .cd { font-size: 12px; font-variant-numeric: tabular-nums; }
@media print {
  @page { size: A4; margin: 10mm; }
  .no-print { display: none !important; }
  .print-page { padding: 0; }
  .sheet-head { padding: 0 0 8px; }
  .tbl, .slips { width: 100%; margin: 0; }
  .tbl th { -webkit-print-color-adjust: exact; print-color-adjust: exact; }
}
</style>
