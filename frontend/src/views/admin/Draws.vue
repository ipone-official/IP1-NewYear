<template>
  <div>
    <div class="d-flex flex-wrap align-center ga-2 mb-4">
      <h1 class="text-h5 font-weight-bold">รายชื่อผู้ได้รางวัล</h1>
      <v-spacer />
      <v-btn v-if="auth.isAdmin" variant="tonal" prepend-icon="mdi-file-excel-outline" @click="exportCsv">Export</v-btn>
    </div>
    <v-card class="pa-4 mb-4">
      <v-row dense>
        <v-col cols="12" sm="4"><v-text-field v-model="f.keyword" label="ค้นชื่อ/รหัส" prepend-inner-icon="mdi-magnify" clearable /></v-col>
        <v-col cols="6" sm="3"><v-select v-model="f.prizeType" :items="prizeTypeOptions" label="ประเภท" clearable /></v-col>
        <v-col cols="6" sm="3"><v-select v-model="f.status" :items="statusOptions" label="สถานะ" clearable /></v-col>
      </v-row>
    </v-card>
    <v-card>
      <v-data-table-server
        v-model:page="page" v-model:items-per-page="pageSize" :headers="headers" :items="items" :items-length="total"
        :loading="loading" density="comfortable" items-per-page-text="ต่อหน้า" no-data-text="ไม่มีข้อมูล" loading-text="กำลังโหลด..."
        @update:options="load">
        <template #item.prizeType="{ value }">{{ prizeTypeText[value] }}</template>
        <template #item.fullName="{ item }">
          <div class="font-weight-medium">{{ item.fullName }}</div>
          <div class="text-caption text-medium-emphasis">{{ item.empCode }} · {{ item.department }}</div>
        </template>
        <template #item.status="{ item }">
          <v-chip :color="drawStatusColor[item.status]" size="small">{{ drawStatusText[item.status] }}</v-chip>
          <div v-if="item.status === 'CLAIMED'" class="text-caption">{{ fmtTime(item.claimedAt) }} · {{ item.claimedBy }}</div>
          <div v-if="item.status === 'VOID'" class="text-caption">{{ item.voidReason }}</div>
        </template>
        <template #item.drawnAt="{ value }">{{ fmtDateTime(value) }}</template>
        <template #item.actions="{ item }">
          <template v-if="item.status === 'WON'">
            <v-btn size="small" color="success" variant="tonal" class="mr-1" @click="claim(item)">ให้ของแล้ว</v-btn>
            <v-btn v-if="auth.isAdmin" size="small" variant="text" color="error" @click="voidItem(item)">ยกเลิก</v-btn>
          </template>
        </template>
      </v-data-table-server>
    </v-card>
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
import { prizeTypeText, prizeTypeOptions, drawStatusText, drawStatusColor, msg } from '@/messages/th'
import { fmtTime, fmtDateTime } from '@/utils/format'

const ev = useEventStore()
const auth = useAuthStore()
const toast = useToast()
const f = reactive({ keyword: '', prizeType: null, status: 'ACTIVE' })
const statusOptions = [{ title: 'ทั้งหมดที่ไม่ยกเลิก', value: 'ACTIVE' }, ...Object.entries(drawStatusText).map(([value, title]) => ({ value, title }))]
const items = ref([])
const total = ref(0)
const page = ref(1)
const pageSize = ref(25)
const loading = ref(false)
const headers = [
  { title: 'ประเภท', key: 'prizeType', sortable: false },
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
useRealtime(ev.eventId, m => { if (['draw', 'claim', 'drawVoid', 'checkin', 'gift'].includes(m.type)) { clearTimeout(t); t = setTimeout(load, 600) } })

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
