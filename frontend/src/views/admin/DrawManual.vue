<template>
  <div>
    <div class="d-flex flex-wrap align-center ga-2 mb-4">
      <div>
        <h1 class="text-h5 font-weight-bold">บันทึกผลจับฉลากนอกระบบ</h1>
        <div class="text-body-2 text-medium-emphasis">ผู้บริหารจับรางวัลเอง แล้วนำรายชื่อมาบันทึกที่นี่ ผู้ได้รางวัลจะเห็นในหน้า "ของฉัน" และขึ้นจอใหญ่ทันที</div>
      </div>
      <v-spacer />
      <v-btn color="secondary" variant="tonal" prepend-icon="mdi-printer-outline" :href="`${base}print/${ev.eventId}/checkin`" target="_blank">พิมพ์รายชื่อคนที่เช็คอิน</v-btn>
    </div>
    <v-alert v-if="ev.current?.status === 'DRAFT'" type="warning" variant="tonal" class="mb-4">งานนี้ยังไม่เปิด จึงยังบันทึกผู้ได้รางวัลไม่ได้</v-alert>

    <v-row>
      <v-col cols="12" md="5">
        <v-card class="pa-4 mb-4">
          <div class="text-subtitle-1 font-weight-bold mb-3">เลือกรางวัล</div>
          <v-list density="comfortable" class="pa-0" mandatory>
            <v-list-item v-for="p in prizes" :key="p.prizeId" :active="prizeId === p.prizeId" color="primary" rounded="lg"
              :disabled="p.remaining <= 0" @click="prizeId = p.prizeId">
              <template #prepend><v-icon>{{ p.prizeType === 'GRAND' ? 'mdi-trophy' : 'mdi-ticket-confirmation-outline' }}</v-icon></template>
              <v-list-item-title>{{ p.prizeName }}</v-list-item-title>
              <v-list-item-subtitle>{{ prizeTypeText[p.prizeType] }} · เหลือ {{ p.remaining }} / {{ p.qty }}</v-list-item-subtitle>
            </v-list-item>
          </v-list>
          <div v-if="!prizes.length" class="text-body-2 text-medium-emphasis">ยังไม่มีรางวัลใหญ่/จับฉลาก ไปเพิ่มที่ <router-link to="/admin/prizes">ตั้งค่ารางวัล</router-link></div>
        </v-card>

        <v-card class="pa-4">
          <div class="text-subtitle-1 font-weight-bold mb-3">ใส่รายชื่อผู้ได้รางวัล</div>
          <v-btn-toggle v-model="mode" mandatory color="primary" variant="outlined" divided density="comfortable" class="mb-3">
            <v-btn value="search" prepend-icon="mdi-account-search">ค้นชื่อ</v-btn>
            <v-btn value="scan" prepend-icon="mdi-qrcode-scan">สแกน QR</v-btn>
            <v-btn value="paste" prepend-icon="mdi-format-list-numbered">วางหลายคน</v-btn>
          </v-btn-toggle>
          <EmployeeSearch v-if="mode === 'search'" :event-id="ev.eventId" @select="e => add([e.empCode])" />
          <QrScanner v-else-if="mode === 'scan'" :paused="checking" @scan="c => add([c])" />
          <template v-else>
            <v-textarea v-model="pasted" rows="5" auto-grow label="รหัสพนักงาน บรรทัดละคน (หรือคั่นด้วยเว้นวรรค / จุลภาค)" placeholder="003796&#10;000481" />
            <v-btn color="primary" variant="tonal" block :disabled="!pasted.trim()" @click="addPasted">เพิ่มเข้ารายชื่อ</v-btn>
          </template>
        </v-card>
      </v-col>

      <v-col cols="12" md="7">
        <v-card class="pa-4">
          <div class="d-flex align-center mb-2">
            <div class="text-subtitle-1 font-weight-bold">ตรวจรายชื่อก่อนบันทึก <span v-if="selected">· {{ selected.prizeName }}</span></div>
            <v-spacer />
            <v-btn v-if="rows.length" variant="text" size="small" @click="clearAll">ล้างทั้งหมด</v-btn>
          </div>

          <div v-if="!rows.length && !checking" class="text-body-2 text-medium-emphasis pa-6 text-center">
            ค้นชื่อ สแกน QR บนบัตร/มือถือ หรือวางรหัสพนักงานทางซ้าย ระบบจะตรวจสิทธิ์ให้ก่อนบันทึก
          </div>
          <v-progress-linear v-if="checking" indeterminate color="primary" class="mb-2" />

          <v-list density="comfortable" class="pa-0">
            <v-list-item v-for="(r, i) in rows" :key="`${r.code}-${i}`">
              <template #prepend><v-avatar :color="issue(r).color" variant="tonal" size="32" class="tabular">{{ i + 1 }}</v-avatar></template>
              <v-list-item-title class="font-weight-medium">{{ r.fullName || r.code }}</v-list-item-title>
              <v-list-item-subtitle>{{ r.empCode || r.code }} · {{ r.department || '-' }}</v-list-item-subtitle>
              <template #append>
                <v-chip size="small" :color="issue(r).color" variant="tonal" class="mr-1">{{ issue(r).text }}</v-chip>
                <v-btn icon="mdi-close" size="small" variant="text" title="เอาออก" @click="remove(i)" />
              </template>
            </v-list-item>
          </v-list>

          <template v-if="rows.length">
            <v-divider class="my-3" />
            <div class="text-body-2 mb-3">
              {{ rows.length }} คน
              <span v-if="selected"> · รางวัลนี้เหลือ {{ selected.remaining }}</span>
              <span v-if="blocking" class="text-error"> · บันทึกไม่ได้ {{ blocking }} คน (เอาออกก่อน)</span>
              <span v-else-if="over" class="text-error"> · เกินจำนวนรางวัลที่เหลือ</span>
              <span v-else-if="warnings" class="text-warning"> · ต้องยืนยัน {{ warnings }} คน</span>
            </div>
            <v-btn size="x-large" color="primary" block prepend-icon="mdi-content-save-check" :loading="saving"
              :disabled="!canSave" @click="save">บันทึกผู้ได้รางวัล {{ rows.length }} คน</v-btn>
          </template>
        </v-card>

        <v-card v-if="saved.length" class="pa-4 mt-4">
          <div class="text-subtitle-1 font-weight-bold mb-2">บันทึกล่าสุด · {{ saved[0].prizeName }}</div>
          <v-list density="compact" class="pa-0">
            <v-list-item v-for="w in saved" :key="w.drawId" :title="w.fullName" :subtitle="`${w.empCode} · ${w.department || '-'}`">
              <template #append><v-chip size="small" color="warning" variant="tonal">รอรับ</v-chip></template>
            </v-list-item>
          </v-list>
          <div class="text-body-2 text-medium-emphasis mt-2">บันทึกผิดคน ยกเลิกได้ที่ <router-link to="/admin/draws">รายชื่อผู้ได้รางวัล</router-link></div>
        </v-card>
      </v-col>
    </v-row>
  </div>
</template>

<script setup>
// บันทึกผู้ได้รางวัลที่จับฉลากกันเองนอกระบบ (เช่น รางวัลใหญ่ที่ผู้บริหารจับ)
import { ref, computed, watch, onMounted } from 'vue'
import { useEventStore } from '@/stores/event'
import { prizeService, drawService } from '@/services/api'
import { swal } from '@/composables/useSwal'
import { useToast } from '@/composables/useToast'
import { prizeTypeText } from '@/messages/th'
import QrScanner from '@/components/common/QrScanner.vue'
import EmployeeSearch from '@/components/common/EmployeeSearch.vue'

const base = import.meta.env.BASE_URL
const ev = useEventStore()
const toast = useToast()
const prizes = ref([])
const prizeId = ref(null)
const mode = ref('search')
const pasted = ref('')
const codes = ref([])
const rows = ref([])
const checking = ref(false)
const saving = ref(false)
const saved = ref([])

const ISSUES = {
  OK: { text: 'พร้อมบันทึก', color: 'success' },
  NOT_FOUND: { text: 'ไม่พบรหัสนี้', color: 'error', block: true },
  DUPLICATE: { text: 'ใส่ซ้ำ', color: 'error', block: true },
  ALREADY_WON: { text: 'ได้รางวัลประเภทนี้ไปแล้ว', color: 'error', block: true },
  INACTIVE: { text: 'ปิดใช้งาน/พ้นสภาพ', color: 'warning' },
  NOT_CHECKED_IN: { text: 'ยังไม่เช็คอิน', color: 'warning' },
  OTHER_SITE: { text: 'ไม่ได้อยู่ฝั่งงานนี้', color: 'warning' },
  VOIDED: { text: 'เคยถูกยกเลิกผลเพราะไม่อยู่', color: 'warning' }
}
const issue = r => ISSUES[r.issue] || { text: r.issue, color: 'grey' }

const selected = computed(() => prizes.value.find(p => p.prizeId === prizeId.value))
const blocking = computed(() => rows.value.filter(r => r.isBlocking).length)
const warnings = computed(() => rows.value.filter(r => !r.isBlocking && r.issue !== 'OK').length)
const over = computed(() => !!selected.value && rows.value.length > selected.value.remaining)
const canSave = computed(() => !!selected.value && rows.value.length > 0 && !blocking.value && !over.value && !checking.value && ev.current?.status !== 'DRAFT')

async function loadPrizes() {
  if (!ev.eventId) return
  // รางวัลใหญ่ขึ้นก่อน
  prizes.value = (await prizeService.list(ev.eventId)).data
    .filter(p => p.prizeType !== 'GIFT')
    .sort((a, b) => (a.prizeType === b.prizeType ? 0 : a.prizeType === 'GRAND' ? -1 : 1))
  if (!selected.value) prizeId.value = prizes.value.find(p => p.remaining > 0)?.prizeId ?? null
}

function add(list) {
  const clean = list.map(c => String(c || '').trim()).filter(Boolean)
  if (!clean.length) return
  codes.value = [...codes.value, ...clean]
  check()
}
function addPasted() {
  add(pasted.value.split(/[\s,;]+/))
  pasted.value = ''
}
function remove(i) {
  codes.value = rows.value.filter((_, j) => j !== i).map(r => r.code)
  check()
}
function clearAll() { codes.value = []; rows.value = [] }

let seq = 0
async function check() {
  if (!codes.value.length || !prizeId.value) { rows.value = []; return }
  const my = ++seq
  checking.value = true
  try {
    const res = (await drawService.manualCheck(ev.eventId, { prizeId: prizeId.value, codes: codes.value })).data
    if (my !== seq) return
    rows.value = res
    codes.value = res.map(r => r.code) // QR ถูกแปลงเป็นรหัสพนักงานแล้ว
  } catch (e) { toast.error(e) } finally { if (my === seq) checking.value = false }
}

async function save() {
  let force = false
  if (warnings.value) {
    const list = rows.value.filter(r => !r.isBlocking && r.issue !== 'OK').map(r => `${r.fullName} (${issue(r).text})`).join('\n')
    const ok = await swal.confirm({ title: `ยืนยันบันทึก ${rows.value.length} คน?`, text: 'มีรายชื่อที่ควรตรวจอีกครั้ง', detail: list,
      confirmText: 'ยืนยัน บันทึกเลย', cancelText: 'กลับไปแก้' })
    if (!ok) return
    force = true
  }
  saving.value = true
  try {
    saved.value = (await drawService.manualSave(ev.eventId, { prizeId: prizeId.value, codes: codes.value, force })).data
    toast.ok(`บันทึกผู้ได้รางวัล ${saved.value.length} คนแล้ว`)
    clearAll()
    await loadPrizes()
  } catch (e) { toast.error(e); check() } finally { saving.value = false }
}

watch(prizeId, () => check())
watch(() => ev.eventId, () => { prizeId.value = null; clearAll(); saved.value = []; loadPrizes().catch(e => toast.error(e)) })
onMounted(() => loadPrizes().catch(e => toast.error(e)))
</script>
