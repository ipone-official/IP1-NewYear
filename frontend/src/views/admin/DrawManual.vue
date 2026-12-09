<template>
  <div>
    <div class="d-flex flex-wrap align-end ga-3 mb-4">
      <div>
        <h1 class="text-h5 font-weight-bold mb-1">บันทึกผลจับฉลากนอกระบบ</h1>
        <div class="text-body-2 text-medium-emphasis">ผู้บริหารจับรางวัลเอง แล้วนำรายชื่อมาบันทึกที่นี่ ผู้ได้รางวัลจะเห็นในหน้า "ของฉัน" และขึ้นจอใหญ่ทันที</div>
      </div>
      <v-spacer />
      <v-btn color="primary" variant="tonal" size="small" prepend-icon="mdi-printer-outline" :href="`${base}print/${ev.eventId}/checkin`" target="_blank">พิมพ์รายชื่อคนที่เช็คอิน</v-btn>
    </div>
    <v-alert v-if="ev.current?.status === 'DRAFT'" type="warning" variant="tonal" density="compact" class="mb-4">งานนี้ยังไม่เปิด จึงยังบันทึกผู้ได้รางวัลไม่ได้</v-alert>

    <v-row dense>
      <v-col cols="12" md="5">
        <section class="ny-panel mb-3">
          <div class="ny-step"><span class="ny-num">1</span>เลือกรางวัล</div>
          <div class="ny-prizes">
            <button v-for="p in prizes" :key="p.prizeId" type="button" class="ny-pz" :class="[`tone-${p.prizeType === 'GRAND' ? 'gold' : 'mint'}`, { on: prizeId === p.prizeId }]"
              :disabled="p.remaining <= 0" :aria-pressed="prizeId === p.prizeId" @click="prizeId = p.prizeId">
              <span class="ny-tile"><v-icon size="18">{{ p.prizeType === 'GRAND' ? 'mdi-trophy' : 'mdi-ticket-confirmation-outline' }}</v-icon></span>
              <span class="ny-pz-txt">
                <span class="ny-pz-name">{{ p.prizeName }}</span>
                <span class="ny-pz-sub">{{ prizeTypeText[p.prizeType] }} · {{ p.remaining > 0 ? `เหลือ ${p.remaining}/${p.qty}` : 'ครบแล้ว' }}</span>
              </span>
              <v-icon v-if="prizeId === p.prizeId" size="18" class="ny-pz-check">mdi-check-circle</v-icon>
            </button>
          </div>
          <div v-if="!prizes.length" class="ny-empty">ยังไม่มีรางวัลใหญ่/จับฉลาก ไปเพิ่มที่ <router-link to="/admin/prizes">ตั้งค่ารางวัล</router-link></div>
        </section>

        <section class="ny-panel">
          <div class="ny-step"><span class="ny-num">2</span>ใส่รายชื่อผู้ได้รางวัล</div>
          <v-btn-toggle v-model="mode" mandatory color="primary" variant="outlined" divided density="compact" class="mb-3 modes">
            <v-btn value="search" prepend-icon="mdi-account-search">ค้นชื่อ</v-btn>
            <v-btn value="scan" prepend-icon="mdi-qrcode-scan">สแกน QR</v-btn>
            <v-btn value="paste" prepend-icon="mdi-format-list-numbered">วางหลายคน</v-btn>
          </v-btn-toggle>
          <EmployeeSearch v-if="mode === 'search'" :event-id="ev.eventId" @select="e => add([e.empCode])" />
          <QrScanner v-else-if="mode === 'scan'" :paused="checking" @scan="c => add([c])" />
          <template v-else>
            <v-textarea v-model="pasted" rows="4" auto-grow label="รหัสพนักงาน บรรทัดละคน (หรือคั่นด้วยเว้นวรรค / จุลภาค)" placeholder="003796&#10;000481" />
            <v-btn color="primary" variant="tonal" block :disabled="!pasted.trim()" @click="addPasted">เพิ่มเข้ารายชื่อ</v-btn>
          </template>
        </section>
      </v-col>

      <v-col cols="12" md="7">
        <section class="ny-panel review">
          <div class="d-flex align-center mb-2">
            <div class="ny-step mb-0"><span class="ny-num">3</span>ตรวจรายชื่อแล้วบันทึก</div>
            <v-chip v-if="selected" size="small" variant="tonal" class="ml-2" :color="selected.prizeType === 'GRAND' ? 'amber-darken-2' : 'teal'">{{ selected.prizeName }}</v-chip>
            <v-spacer />
            <v-btn v-if="rows.length" variant="text" size="small" @click="clearAll">ล้างทั้งหมด</v-btn>
          </div>
          <v-progress-linear v-if="checking" indeterminate color="primary" height="2" class="mb-2" />

          <div v-if="!rows.length && !checking" class="ny-empty big">
            <v-icon size="32" class="mb-1">mdi-account-multiple-plus-outline</v-icon>
            <div>ค้นชื่อ สแกน QR หรือวางรหัสพนักงานทางซ้าย</div>
            <div class="text-caption">ระบบจะตรวจสิทธิ์ให้ก่อนบันทึก</div>
          </div>

          <ol class="ny-rows">
            <li v-for="(r, i) in rows" :key="`${r.code}-${i}`" class="ny-row" :class="`ny-st-${issue(r).color}`">
              <span class="ny-idx tabular">{{ i + 1 }}</span>
              <span class="ny-who">
                <span class="ny-nm">{{ r.fullName || r.code }}</span>
                <span class="ny-meta">{{ codeDept(r.empCode || r.code, r.department) }}</span>
              </span>
              <span class="ny-pill">{{ issue(r).text }}</span>
              <v-btn icon="mdi-close" size="x-small" variant="text" title="เอาออก" @click="remove(i)" />
            </li>
          </ol>

          <div v-if="rows.length" class="ny-foot">
            <div class="ny-sum">
              <b>{{ rows.length }} คน</b><span v-if="selected"> · รางวัลนี้เหลือ {{ selected.remaining }}</span>
              <div v-if="blocking" class="text-error">บันทึกไม่ได้ {{ blocking }} คน เอาออกก่อน</div>
              <div v-else-if="over" class="text-error">เกินจำนวนรางวัลที่เหลือ</div>
              <div v-else-if="warnings" class="text-warning">ต้องกดยืนยัน {{ warnings }} คน</div>
              <div v-else class="text-success">พร้อมบันทึก</div>
            </div>
            <v-btn color="primary" size="large" prepend-icon="mdi-content-save-check" :loading="saving" :disabled="!canSave" @click="save">บันทึก {{ rows.length }} คน</v-btn>
          </div>
        </section>

        <section v-if="saved.length" class="ny-panel done mt-3">
          <div class="d-flex align-center ga-2 mb-2">
            <v-icon color="success">mdi-check-circle</v-icon>
            <div class="font-weight-bold">บันทึกแล้ว · {{ saved[0].prizeName }}</div>
          </div>
          <ol class="ny-rows">
            <li v-for="(w, i) in saved" :key="w.drawId" class="ny-row ny-st-success">
              <span class="ny-idx tabular">{{ i + 1 }}</span>
              <span class="ny-who"><span class="ny-nm">{{ w.fullName }}</span><span class="ny-meta">{{ codeDept(w.empCode, w.department) }}</span></span>
              <span class="ny-pill">รอรับของ</span>
            </li>
          </ol>
          <div class="text-caption text-medium-emphasis mt-2">บันทึกผิดคน ยกเลิกได้ที่ <router-link to="/admin/draws">รายชื่อผู้ได้รางวัล</router-link></div>
        </section>
      </v-col>
    </v-row>
  </div>
</template>

<script setup>
import { codeDept } from '@/utils/format'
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

<style scoped>
.modes { width: 100%; }
.modes .v-btn { flex: 1; }
.done { border-color: #cdeedb; background: linear-gradient(170deg, #f3fcf6, #fff 60%); }
</style>
