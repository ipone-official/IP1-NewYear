<template>
  <div>
    <h1 class="text-h5 font-weight-bold mb-1">สแกนเช็คอิน</h1>
    <div class="text-body-2 text-medium-emphasis mb-4">สแกน QR ประจำตัวจากมือถือพนักงาน หรือค้นชื่อสำหรับคนที่ไม่มีมือถือ</div>
    <v-alert v-if="ev.current?.status !== 'OPEN'" type="warning" variant="tonal" class="mb-4">งานนี้ยังไม่เปิดลงทะเบียน</v-alert>

    <v-row>
      <v-col cols="12" md="6">
        <v-btn-toggle v-model="mode" mandatory color="primary" variant="outlined" divided class="mb-3">
          <v-btn value="scan" prepend-icon="mdi-camera">สแกนกล้อง</v-btn>
          <v-btn value="search" prepend-icon="mdi-account-search">ค้นชื่อ</v-btn>
        </v-btn-toggle>
        <QrScanner v-if="mode === 'scan'" :paused="busy" @scan="onScan" />
        <v-card v-else class="pa-4">
          <EmployeeSearch :event-id="ev.eventId" :site="ev.current?.site" @select="onManual" />
          <div class="text-caption text-medium-emphasis mt-2">เลือกชื่อแล้วระบบจะเช็คอินให้ทันที</div>
        </v-card>
      </v-col>
      <v-col cols="12" md="6">
        <ScanResult :result="result" placeholder="ผลการสแกนจะแสดงที่นี่" />
        <ScanFlash :result="result" />
        <v-card v-if="history.length" class="mt-4 pa-2">
          <div class="text-caption px-2 pt-1">สแกนล่าสุดจากเครื่องนี้</div>
          <v-list density="compact">
            <v-list-item v-for="(h, i) in history" :key="i" :title="h.name || h.message" :subtitle="h.time">
              <template #prepend><v-icon :color="{ ok: 'success', warn: 'warning', error: 'error' }[h.kind]" size="18">mdi-circle</v-icon></template>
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
import { checkinService } from '@/services/api'
import { fmtTime } from '@/utils/format'
import { beep } from '@/utils/beep'
import QrScanner from '@/components/common/QrScanner.vue'
import ScanResult from '@/components/common/ScanResult.vue'
import ScanFlash from '@/components/common/ScanFlash.vue'
import EmployeeSearch from '@/components/common/EmployeeSearch.vue'

const ev = useEventStore()
const mode = ref('scan')
const busy = ref(false)
const result = ref(null)
const history = ref([])

function show(r) {
  result.value = r
  beep(r.kind)
  history.value = [{ ...r, time: fmtTime(new Date()) }, ...history.value].slice(0, 8)
}

async function run(call) {
  busy.value = true
  try {
    const r = (await call()).data
    show(r.alreadyCheckedIn
      ? { kind: 'warn', title: `เช็คอินไปแล้วเมื่อ ${fmtTime(r.checkinAt)} น.`, name: r.fullName, sub: `${r.empCode} · ${r.department || ''}`, extra: r.giftName ? `ของขวัญ: ${r.giftName}` : '' }
      : { kind: 'ok', title: 'เช็คอินสำเร็จ', name: r.fullName, sub: `${r.empCode} · ${r.department || ''}`, extra: r.giftName ? `ของขวัญ: ${r.giftName}` : '' })
  } catch (e) {
    show({ kind: 'error', title: 'เช็คอินไม่ได้', message: e.message })
  } finally { busy.value = false }
}

const onScan = code => run(() => checkinService.scan(ev.eventId, code))
const onManual = emp => run(() => checkinService.manual(ev.eventId, emp.empCode))
</script>
