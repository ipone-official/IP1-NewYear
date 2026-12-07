<template>
  <div>
    <h1 class="text-h5 font-weight-bold mb-1">จุดแจกของรางวัล</h1>
    <div class="text-body-2 text-medium-emphasis mb-4">
      สแกน QR รับของ (ในหน้ารางวัลของพนักงาน) ระบบบันทึกว่ารับแล้วทันที · หรือสแกน QR ประจำตัว/ค้นชื่อ เพื่อดูรางวัลที่ยังไม่รับ
    </div>
    <v-row>
      <v-col cols="12" md="6">
        <v-btn-toggle v-model="mode" mandatory color="primary" variant="outlined" divided class="mb-3">
          <v-btn value="scan" prepend-icon="mdi-camera">สแกนกล้อง</v-btn>
          <v-btn value="search" prepend-icon="mdi-account-search">ค้นชื่อ</v-btn>
        </v-btn-toggle>
        <QrScanner v-if="mode === 'scan'" :paused="busy" @scan="onScan" />
        <v-card v-else class="pa-4">
          <EmployeeSearch :event-id="ev.eventId" @select="e => onScan(e.empCode)" />
        </v-card>
      </v-col>
      <v-col cols="12" md="6">
        <ScanResult :result="result" placeholder="ผลการรับของจะแสดงที่นี่" />
        <ScanFlash :result="result" />
        <v-card v-if="pending" class="mt-4 pa-4">
          <div class="text-subtitle-1 font-weight-bold mb-2">รางวัลที่ยังไม่รับของ {{ pendingName }}</div>
          <div v-if="!pending.length" class="text-body-2 text-medium-emphasis">ไม่มีรางวัลค้างรับ</div>
          <v-list density="comfortable" class="pa-0">
            <v-list-item v-for="d in pending" :key="d.drawId" :title="d.prizeName" :subtitle="prizeTypeText[d.prizeType]">
              <template #append>
                <v-btn color="success" :loading="busy" @click="claim(d)">ให้ของแล้ว</v-btn>
              </template>
            </v-list-item>
          </v-list>
        </v-card>
      </v-col>
    </v-row>
  </div>
</template>

<script setup>
import { ref } from 'vue'
import { useEventStore } from '@/stores/event'
import { drawService } from '@/services/api'
import { prizeTypeText } from '@/messages/th'
import { beep } from '@/utils/beep'
import QrScanner from '@/components/common/QrScanner.vue'
import ScanResult from '@/components/common/ScanResult.vue'
import ScanFlash from '@/components/common/ScanFlash.vue'
import EmployeeSearch from '@/components/common/EmployeeSearch.vue'

const ev = useEventStore()
const mode = ref('scan')
const busy = ref(false)
const result = ref(null)
const pending = ref(null)
const pendingName = ref('')

function ok(d) {
  result.value = { kind: 'ok', title: 'บันทึกรับของแล้ว', name: d.fullName, sub: `${d.empCode} · ${d.department || ''}`, extra: d.prizeName }
  beep('ok')
}

async function onScan(code) {
  busy.value = true
  try {
    const r = (await drawService.claimScan(ev.eventId, code)).data
    if (r.claimed) { ok(r.claimed); pending.value = null }
    else {
      pending.value = r.pending
      pendingName.value = r.pending[0]?.fullName || r.empCode
      result.value = r.pending.length
        ? { kind: 'warn', title: 'เลือกรางวัลที่จะให้', name: pendingName.value, sub: `ค้างรับ ${r.pending.length} รายการ` }
        : { kind: 'error', title: 'ไม่มีรางวัลค้างรับ', message: r.empCode }
      beep(r.pending.length ? 'warn' : 'error')
    }
  } catch (e) {
    result.value = { kind: 'error', title: 'รับของไม่ได้', message: e.message }
    beep('error')
  } finally { busy.value = false }
}

async function claim(d) {
  busy.value = true
  try {
    ok((await drawService.claim(ev.eventId, d.drawId)).data)
    pending.value = pending.value.filter(x => x.drawId !== d.drawId)
  } catch (e) {
    result.value = { kind: 'error', title: 'รับของไม่ได้', message: e.message }
    beep('error')
  } finally { busy.value = false }
}
</script>
