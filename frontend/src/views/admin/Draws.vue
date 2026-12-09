<template>
  <div>
    <div class="d-flex flex-wrap align-end ga-3 mb-4">
      <div>
        <h1 class="text-h5 font-weight-bold mb-1">รายชื่อผู้ได้รางวัล</h1>
        <div class="text-body-2 text-medium-emphasis">ผลสุ่มและผลที่บันทึกจากนอกระบบ กด "ให้ของแล้ว" เมื่อมอบรางวัลที่เคาน์เตอร์</div>
      </div>
      <v-spacer />
      <v-btn v-if="auth.isAdmin" color="primary" variant="tonal" size="small" prepend-icon="mdi-file-excel-outline" @click="exportCsv">Export Excel</v-btn>
    </div>

    <section class="ny-panel filters mb-3">
      <v-text-field v-model="f.keyword" label="ค้นชื่อหรือรหัส" prepend-inner-icon="mdi-magnify" clearable hide-details density="compact" class="kw" />
      <v-btn-toggle v-model="f.status" mandatory color="primary" variant="outlined" divided density="compact">
        <v-btn v-for="s in statusTabs" :key="s.value" :value="s.value">{{ s.title }}</v-btn>
      </v-btn-toggle>
      <v-chip-group v-model="f.prizeType" selected-class="type-on" class="types">
        <v-chip v-for="o in prizeTypeOptions" :key="o.value" :value="o.value" size="small" variant="outlined" filter>{{ o.title }}</v-chip>
      </v-chip-group>
    </section>

    <section class="ny-panel ny-clip">
      <v-data-table-server
        v-model:page="page" v-model:items-per-page="pageSize" :headers="headers" :items="items" :items-length="total"
        :loading="loading" density="comfortable" items-per-page-text="ต่อหน้า" no-data-text="ไม่พบผู้ได้รางวัลตามที่กรอง" loading-text="กำลังโหลด..."
        class="tbl" @update:options="load">
        <template #item.prizeName="{ item }">
          <div class="d-flex align-center ga-3 py-1" :class="tone[item.prizeType]">
            <span class="ny-tile"><v-icon size="18">{{ icon[item.prizeType] }}</v-icon></span>
            <div class="ny-who">
              <span class="ny-nm">{{ item.prizeName }}</span>
              <span class="ny-meta">{{ prizeTypeText[item.prizeType] }}</span>
            </div>
          </div>
        </template>
        <template #item.fullName="{ item }">
          <div class="ny-who" :class="{ voided: item.status === 'VOID' }">
            <span class="ny-nm">{{ item.fullName }}</span>
            <span class="ny-meta">{{ codeDept(item.empCode, item.department) }}</span>
          </div>
        </template>
        <template #item.status="{ item }">
          <span class="ny-pill" :class="`ny-st-${stColor[item.status]}`">{{ drawStatusText[item.status] }}</span>
          <div v-if="item.status === 'CLAIMED'" class="ny-meta mt-1">{{ fmtTime(item.claimedAt) }} · {{ item.claimedBy }}</div>
          <div v-if="item.status === 'VOID'" class="ny-meta mt-1">{{ item.voidReason }}</div>
        </template>
        <template #item.drawnAt="{ value }"><span class="ny-meta tabular">{{ fmtDateTime(value) }}</span></template>
        <template #item.actions="{ item }">
          <div v-if="item.status === 'WON'" class="d-flex justify-end ga-1">
            <v-btn size="small" color="success" variant="flat" prepend-icon="mdi-gift-open-outline" @click="claim(item)">ให้ของแล้ว</v-btn>
            <v-btn v-if="auth.isAdmin" size="small" variant="text" color="error" @click="voidItem(item)">ยกเลิก</v-btn>
          </div>
        </template>
      </v-data-table-server>
    </section>
  </div>
</template>

<script setup>
import { ref, reactive, watch } from 'vue'
import { useEventStore } from '@/stores/event'
import { useAuthStore } from '@/stores/auth'
import { drawService, adminService } from '@/services/api'
import { useRealtime } from '@/composables/useRealtime'
import { swal } from '@/composables/useSwal'
import { useToast } from '@/composables/useToast'
import { prizeTypeText, prizeTypeOptions, drawStatusText, msg } from '@/messages/th'
import { fmtTime, fmtDateTime, codeDept } from '@/utils/format'

const ev = useEventStore()
const auth = useAuthStore()
const toast = useToast()
const f = reactive({ keyword: '', prizeType: null, status: 'ACTIVE' })
const statusTabs = [{ title: 'ทั้งหมด', value: 'ACTIVE' }, ...Object.entries(drawStatusText).map(([value, title]) => ({ value, title }))]
const stColor = { WON: 'warning', CLAIMED: 'success', VOID: 'grey' }
const tone = { GIFT: 'tone-sky', LUCKY: 'tone-mint', GRAND: 'tone-gold' }
const icon = { GIFT: 'mdi-gift-outline', LUCKY: 'mdi-ticket-confirmation-outline', GRAND: 'mdi-trophy' }
const items = ref([])
const total = ref(0)
const page = ref(1)
const pageSize = ref(25)
const loading = ref(false)
const headers = [
  { title: 'รางวัล', key: 'prizeName', sortable: false },
  { title: 'ผู้ได้รับ', key: 'fullName', sortable: false },
  { title: 'สถานะ', key: 'status', sortable: false },
  { title: 'เวลาสุ่ม', key: 'drawnAt', sortable: false },
  { title: '', key: 'actions', sortable: false, align: 'end' }
]

async function load() {
  loading.value = true
  try {
    const r = (await drawService.list(ev.eventId, { ...f, page: page.value, pageSize: pageSize.value })).data
    items.value = r.items
    total.value = r.total
  } catch (e) { toast.error(e) } finally { loading.value = false }
}

let t = null
watch(f, () => { clearTimeout(t); t = setTimeout(() => { page.value = 1; load() }, 400) })
useRealtime(ev.eventId, m => { if (['draw', 'claim', 'drawVoid', 'checkin', 'gift', 'spin'].includes(m.type)) { clearTimeout(t); t = setTimeout(load, 600) } })

async function claim(d) {
  try { await drawService.claim(ev.eventId, d.drawId); toast.ok(`${d.fullName} รับ ${d.prizeName} แล้ว`); load() } catch (e) { toast.error(e) }
}

async function voidItem(d) {
  const reason = await swal.prompt({ title: 'ยกเลิกผลรางวัล?', text: msg.confirmVoid, detail: `${d.fullName} - ${d.prizeName}`,
    label: 'เหตุผล', value: 'ไม่อยู่ในงาน', confirmText: 'ยกเลิกผล', cancelText: 'ไม่ยกเลิก', danger: true })
  if (!reason) return
  try { await drawService.void(ev.eventId, d.drawId, reason); toast.ok('ยกเลิกผลแล้ว'); load() } catch (e) { toast.error(e) }
}

const exportCsv = () => adminService.download(`/api/events/${ev.eventId}/export/draws`, `prizes-${ev.current?.eventCode}.xlsx`)
</script>

<style scoped>
.filters { display: flex; flex-wrap: wrap; align-items: center; gap: 10px 14px; }
.kw { flex: 1 1 220px; max-width: 320px; }
.types { padding: 0; }
.types :deep(.type-on) { background: var(--ny-primary); color: #fff; border-color: var(--ny-primary); }
.tbl :deep(th) { font-size: 12.5px; font-weight: 700 !important; color: var(--ny-muted) !important; background: #f7fbff !important; }
.tbl :deep(tbody tr:hover) { background: #f7fbff; }
.voided .ny-nm { text-decoration: line-through; color: var(--ny-muted); }
</style>

