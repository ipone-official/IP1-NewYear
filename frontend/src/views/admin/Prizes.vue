<template>
  <div>
    <h1 class="text-h5 font-weight-bold mb-1">ตั้งค่ารางวัล</h1>
    <div class="text-body-2 text-medium-emphasis mb-4">{{ ev.current?.eventName }}</div>

    <v-card v-for="t in types" :key="t.value" class="pa-4 mb-4">
      <div class="d-flex flex-wrap align-center ga-2 mb-1">
        <div class="text-subtitle-1 font-weight-bold">{{ t.title }}</div>
        <v-spacer />
        <v-btn v-if="t.value === 'GIFT'" variant="text" prepend-icon="mdi-account-arrow-right" :loading="busy" @click="backfill">แจกให้คนที่เช็คอินแล้วแต่ยังไม่ได้</v-btn>
        <v-btn color="primary" variant="tonal" prepend-icon="mdi-plus" @click="openNew(t.value)">เพิ่ม</v-btn>
      </div>
      <div class="text-caption text-medium-emphasis mb-3">{{ t.hint }}</div>
      <v-table density="comfortable">
        <thead><tr><th>ชื่อรางวัล</th><th class="text-right">จำนวน</th><th class="text-right">ได้ไปแล้ว</th><th class="text-right">รับแล้ว</th><th class="text-right">เหลือ</th><th /></tr></thead>
        <tbody>
          <tr v-for="p in prizes.filter(x => x.prizeType === t.value)" :key="p.prizeId">
            <td class="font-weight-medium">{{ p.prizeName }}</td>
            <td class="text-right tabular">{{ p.qty }}</td>
            <td class="text-right tabular">{{ p.won }}</td>
            <td class="text-right tabular">{{ p.claimed }}</td>
            <td class="text-right tabular">{{ p.remaining }}</td>
            <td class="text-right">
              <v-btn icon="mdi-pencil" size="small" variant="text" @click="openEdit(p)" />
              <v-btn icon="mdi-delete-outline" size="small" variant="text" color="error" :disabled="p.won > 0" @click="remove(p)" />
            </td>
          </tr>
          <tr v-if="!prizes.some(x => x.prizeType === t.value)"><td colspan="6" class="text-medium-emphasis">ยังไม่มี</td></tr>
        </tbody>
      </v-table>
    </v-card>

    <v-dialog v-model="dlg.show" max-width="420">
      <v-card class="pa-5">
        <div class="text-h6 mb-4">{{ dlg.prizeId ? 'แก้ไขรางวัล' : 'เพิ่มรางวัล' }} · {{ prizeTypeText[dlg.prizeType] }}</div>
        <v-text-field v-model="dlg.prizeName" label="ชื่อรางวัล" class="mb-3" :placeholder="dlg.prizeType === 'GIFT' ? 'เช่น ชุด A' : 'เช่น บัตรกำนัล 1,000 บาท'" />
        <div class="d-flex ga-3">
          <v-text-field v-model.number="dlg.qty" type="number" min="1" label="จำนวน" />
          <v-text-field v-model.number="dlg.sortOrder" type="number" label="ลำดับ" />
        </div>
        <div class="d-flex justify-end ga-2 mt-5">
          <v-btn variant="text" @click="dlg.show = false">ยกเลิก</v-btn>
          <v-btn color="primary" :disabled="!dlg.prizeName || dlg.qty < 1" :loading="busy" @click="save">บันทึก</v-btn>
        </div>
      </v-card>
    </v-dialog>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { useEventStore } from '@/stores/event'
import { prizeService, drawService } from '@/services/api'
import { swal } from '@/composables/useSwal'
import { useToast } from '@/composables/useToast'
import { prizeTypeText, msg } from '@/messages/th'

const ev = useEventStore()
const toast = useToast()
const prizes = ref([])
const busy = ref(false)
const dlg = reactive({ show: false, prizeId: null, prizeType: 'GIFT', prizeName: '', qty: 1, sortOrder: 0 })
const types = [
  { value: 'GIFT', title: 'ของขวัญชุด A / B', hint: 'แจกให้ทุกคนที่เช็คอิน คนละ 1 ชุด ระบบสุ่มชุดให้ตอนเช็คอิน (ถ่วงตามจำนวนที่เหลือของแต่ละชุด)' },
  { value: 'LUCKY', title: 'รางวัลจับฉลาก', hint: 'สุ่มบนเวทีจากคนที่เช็คอิน 1 คนถูกได้ครั้งเดียวต่องาน' },
  { value: 'GRAND', title: 'รางวัลใหญ่', hint: 'สุ่มแยก ถูกได้แม้เคยถูกจับฉลากแล้ว' }
]

const load = async () => { prizes.value = (await prizeService.list(ev.eventId)).data }
const openNew = type => Object.assign(dlg, { show: true, prizeId: null, prizeType: type, prizeName: '', qty: 1, sortOrder: prizes.value.filter(p => p.prizeType === type).length + 1 })
const openEdit = p => Object.assign(dlg, { show: true, ...p })

async function save() {
  busy.value = true
  try {
    const body = { prizeType: dlg.prizeType, prizeName: dlg.prizeName, qty: dlg.qty, sortOrder: dlg.sortOrder || 0, eventId: ev.eventId }
    if (dlg.prizeId) await prizeService.update(ev.eventId, dlg.prizeId, body)
    else await prizeService.create(ev.eventId, body)
    dlg.show = false
    toast.ok(msg.saved)
    await load()
  } catch (e) { toast.error(e) } finally { busy.value = false }
}

async function remove(p) {
  if (!await swal.confirm({ title: 'ลบของรางวัลนี้?', detail: p.prizeName, confirmText: 'ลบ', cancelText: 'ไม่ลบ', danger: true })) return
  try { await prizeService.remove(ev.eventId, p.prizeId); await load() } catch (e) { toast.error(e) }
}

async function backfill() {
  busy.value = true
  try {
    const r = (await drawService.giftBackfill(ev.eventId)).data
    toast.ok(`แจกเพิ่ม ${r.assigned} คน${r.notAssigned ? ` · ของไม่พอ ${r.notAssigned} คน` : ''}`)
    await load()
  } catch (e) { toast.error(e) } finally { busy.value = false }
}

onMounted(() => load().catch(e => toast.error(e)))
</script>
