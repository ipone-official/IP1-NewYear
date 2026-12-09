<template>
  <div>
    <PageHead title="สแกนเช็คอิน" sub="สแกน QR ประจำตัวจากมือถือพนักงาน หรือค้นชื่อสำหรับคนที่ไม่มีมือถือ" />
    <v-alert v-if="ev.current?.status !== 'OPEN'" type="warning" variant="tonal" density="compact" class="mb-4">งานนี้ยังไม่เปิดลงทะเบียน</v-alert>

    <v-row dense>
      <v-col cols="12" md="6">
        <section class="ny-panel">
          <v-btn-toggle v-model="mode" mandatory color="primary" variant="outlined" divided density="compact" class="mb-3 modes">
            <v-btn value="scan" prepend-icon="mdi-camera">สแกนกล้อง</v-btn>
            <v-btn value="search" prepend-icon="mdi-account-search">ค้นชื่อ</v-btn>
          </v-btn-toggle>
          <QrScanner v-if="mode === 'scan'" :paused="busy" @scan="onScan" />
          <template v-else>
            <EmployeeSearch :event-id="ev.eventId" :site="ev.current?.site" @select="onManual" />
            <div class="text-caption text-medium-emphasis mt-2">เลือกชื่อแล้วระบบจะเช็คอินให้ทันที</div>
          </template>
        </section>
      </v-col>
      <v-col cols="12" md="6">
        <ScanResult :result="result" placeholder="ผลการสแกนจะแสดงที่นี่" />
        <ScanFlash :result="result" />
        <section v-if="history.length" class="ny-panel mt-3">
          <div class="ny-panel-title"><v-icon size="18" color="primary">mdi-history</v-icon>สแกนล่าสุดจากเครื่องนี้</div>
          <ol class="ny-rows">
            <li v-for="(h, i) in history" :key="i" class="ny-row" :class="`ny-st-${kindColor[h.kind]}`">
              <span class="ny-who"><span class="ny-nm">{{ h.name || h.message }}</span><span class="ny-meta">{{ h.title }}</span></span>
              <span class="ny-meta tabular pr-2">{{ h.time }}</span>
            </li>
          </ol>
        </section>
      </v-col>
    </v-row>
  </div>
</template>

<script setup>
import { ref } from 'vue'
import { useEventStore } from '@/stores/event'
import { checkinService } from '@/services/api'
import { fmtTime, codeDept } from '@/utils/format'
import { beep } from '@/utils/beep'
import QrScanner from '@/components/common/QrScanner.vue'
import ScanResult from '@/components/common/ScanResult.vue'
import ScanFlash from '@/components/common/ScanFlash.vue'
import EmployeeSearch from '@/components/common/EmployeeSearch.vue'
import PageHead from '@/components/common/PageHead.vue'

const ev = useEventStore()
const mode = ref('scan')
const busy = ref(false)
const result = ref(null)
const history = ref([])
const kindColor = { ok: 'success', warn: 'warning', error: 'error' }

function show(r) {
  result.value = r
  beep(r.kind)
  history.value = [{ ...r, time: fmtTime(new Date()) }, ...history.value].slice(0, 8)
}

const giftLine = r => r.giftName ? `ของขวัญ: ${r.giftName}` : r.giftRight ? 'ได้สิทธิ์ลุ้นของขวัญ ให้กดลุ้นในมือถือ (ไม่มีมือถือ: สแกนที่จุดแจกของ ระบบสุ่มให้)' : ''

async function run(call) {
  busy.value = true
  try {
    const r = (await call()).data
    show(r.alreadyCheckedIn
      ? { kind: 'warn', title: `เช็คอินไปแล้วเมื่อ ${fmtTime(r.checkinAt)} น.`, name: r.fullName, sub: codeDept(r.empCode, r.department), extra: giftLine(r) }
      : { kind: 'ok', title: 'เช็คอินสำเร็จ', name: r.fullName, sub: codeDept(r.empCode, r.department), extra: giftLine(r) })
  } catch (e) {
    show({ kind: 'error', title: 'เช็คอินไม่ได้', message: e.message })
  } finally { busy.value = false }
}

const onScan = code => run(() => checkinService.scan(ev.eventId, code))
const onManual = emp => run(() => checkinService.manual(ev.eventId, emp.empCode))
</script>

<style scoped>
.modes { width: 100%; }
.modes .v-btn { flex: 1; }
</style>
