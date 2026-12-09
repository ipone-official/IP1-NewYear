<template>
  <div>
    <PageHead title="จุดแจกของรางวัล" sub="สแกน QR รับของจากหน้ารางวัลของพนักงาน ระบบจะบันทึกว่ารับแล้วทันที หรือสแกน QR ประจำตัว / ค้นชื่อ เพื่อดูรางวัลที่ยังไม่รับ" />

    <v-row dense>
      <v-col cols="12" md="6">
        <section class="ny-panel">
          <v-btn-toggle v-model="mode" mandatory color="primary" variant="outlined" divided density="compact" class="mb-3 modes">
            <v-btn value="scan" prepend-icon="mdi-camera">สแกนกล้อง</v-btn>
            <v-btn value="search" prepend-icon="mdi-account-search">ค้นชื่อ</v-btn>
          </v-btn-toggle>
          <QrScanner v-if="mode === 'scan'" :paused="busy" @scan="onScan" />
          <EmployeeSearch v-else :event-id="ev.eventId" @select="e => onScan(e.empCode)" />
        </section>
      </v-col>
      <v-col cols="12" md="6">
        <ScanResult :result="result" placeholder="ผลการรับของจะแสดงที่นี่" />
        <ScanFlash :result="result" />
        <section v-if="pending" class="ny-panel mt-3">
          <div class="ny-panel-title"><v-icon size="18" color="amber-darken-2">mdi-gift-outline</v-icon>รางวัลที่ยังไม่รับของ {{ pendingName }}</div>
          <div v-if="!pending.length" class="ny-empty">ไม่มีรางวัลค้างรับ</div>
          <ol class="ny-rows">
            <li v-for="d in pending" :key="d.drawId" class="ny-row ny-st-warning" :class="tone[d.prizeType]">
              <span class="ny-tile"><v-icon size="18">{{ icon[d.prizeType] }}</v-icon></span>
              <span class="ny-who"><span class="ny-nm">{{ d.prizeName }}</span><span class="ny-meta">{{ prizeTypeText[d.prizeType] }}</span></span>
              <v-btn color="success" variant="flat" size="small" prepend-icon="mdi-gift-open-outline" :loading="busy" @click="claim(d)">ให้ของแล้ว</v-btn>
            </li>
          </ol>
        </section>
      </v-col>
    </v-row>
  </div>
</template>

<script setup>
import { codeDept } from '@/utils/format'
import { ref } from 'vue'
import { useEventStore } from '@/stores/event'
import { drawService } from '@/services/api'
import { prizeTypeText } from '@/messages/th'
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
const pending = ref(null)
const pendingName = ref('')
const tone = { GIFT: 'tone-sky', LUCKY: 'tone-mint', GRAND: 'tone-gold' }
const icon = { GIFT: 'mdi-gift-outline', LUCKY: 'mdi-ticket-confirmation-outline', GRAND: 'mdi-trophy' }

function ok(d) {
  result.value = { kind: 'ok', title: 'บันทึกรับของแล้ว', name: d.fullName, sub: codeDept(d.empCode, d.department), extra: d.prizeName }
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

<style scoped>
.modes { width: 100%; }
.modes .v-btn { flex: 1; }
</style>
