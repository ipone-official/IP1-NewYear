<template>
  <div>
    <div class="d-flex flex-wrap align-end ga-3 mb-4">
      <div>
        <h1 class="text-h5 font-weight-bold mb-1">สุ่มรางวัล</h1>
        <div class="text-body-2 text-medium-emphasis">สุ่มจากคนที่เช็คอินแล้ว จับฉลากได้คนละครั้ง ส่วนรางวัลใหญ่ได้แม้เคยถูกจับฉลาก</div>
      </div>
      <v-spacer />
      <v-btn color="primary" size="small" prepend-icon="mdi-gesture-tap-button" :href="`${base}screen/${ev.eventId}/stage`" target="_blank">เวทีจับรางวัล (ปุ่ม Enter)</v-btn>
      <v-btn color="primary" variant="tonal" size="small" prepend-icon="mdi-monitor-share" :href="`${base}screen/${ev.eventId}/draw`" target="_blank">เปิดจอสุ่มรางวัล</v-btn>
    </div>
    <v-alert v-if="ev.current?.status !== 'OPEN'" type="warning" variant="tonal" density="compact" class="mb-4">งานนี้ยังไม่เปิด จึงยังสุ่มไม่ได้</v-alert>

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
          <div v-if="!prizes.length" class="ny-empty">ยังไม่มีรางวัลจับฉลาก/รางวัลใหญ่ ไปเพิ่มที่ <router-link to="/admin/prizes">ตั้งค่ารางวัล</router-link></div>
        </section>

        <section class="ny-panel">
          <div class="ny-step"><span class="ny-num">2</span>จำนวนที่จะสุ่มครั้งนี้</div>
          <div class="d-flex align-center ga-3 mb-3">
            <div class="stepper">
              <v-btn icon="mdi-minus" size="small" variant="text" :disabled="count <= 1" aria-label="ลดจำนวน" @click="count--" />
              <input v-model.number="count" type="number" min="1" :max="max" aria-label="จำนวนที่จะสุ่ม" class="tabular" @blur="clamp" />
              <v-btn icon="mdi-plus" size="small" variant="text" :disabled="count >= max" aria-label="เพิ่มจำนวน" @click="count++" />
            </div>
            <v-btn v-if="max > 1" variant="text" size="small" color="primary" @click="count = max">ทั้งหมดที่เหลือ ({{ max }})</v-btn>
          </div>
          <v-btn block size="x-large" color="primary" class="go" :disabled="!selected || ev.current?.status !== 'OPEN'" :loading="busy" prepend-icon="mdi-dice-multiple" @click="draw">
            สุ่ม {{ count }} คน
          </v-btn>
          <div v-if="selected" class="text-caption text-medium-emphasis text-center mt-2">{{ selected.prizeName }} · ผลขึ้นจอใหญ่พร้อมกัน</div>
        </section>
      </v-col>

      <v-col cols="12" md="7">
        <section class="ny-panel">
          <div class="d-flex align-center mb-2">
            <div class="ny-step mb-0"><v-icon size="20" color="amber-darken-2">mdi-party-popper</v-icon>ผลล่าสุด</div>
            <v-chip v-if="last.length" size="small" variant="tonal" class="ml-2" color="amber-darken-2">{{ last[0].prizeName }}</v-chip>
          </div>
          <div v-if="!last.length" class="ny-empty big">
            <v-icon size="32" class="mb-1">mdi-dice-multiple-outline</v-icon>
            <div>กดสุ่มแล้วผลจะแสดงที่นี่ และขึ้นจอใหญ่พร้อมกัน</div>
            <div class="text-caption">ถ้าคนที่ได้ไม่อยู่ในงาน กด "ไม่อยู่ สุ่มใหม่" ได้ทันที</div>
          </div>
          <ol class="ny-rows">
            <li v-for="(w, i) in last" :key="w.drawId" class="ny-row" :class="[`ny-st-${stColor[w.status]}`, { voided: w.status === 'VOID' }]">
              <span class="medal tabular">{{ i + 1 }}</span>
              <span class="ny-who">
                <span class="ny-nm">{{ w.fullName }}</span>
                <span class="ny-meta">{{ codeDept(w.empCode, w.department) }}</span>
              </span>
              <v-btn v-if="w.status === 'WON'" size="small" variant="text" color="error" :disabled="busy" @click="voidAndRedraw(w)">ไม่อยู่ สุ่มใหม่</v-btn>
              <span v-else class="ny-pill">{{ drawStatusText[w.status] }}</span>
            </li>
          </ol>
        </section>
      </v-col>
    </v-row>
  </div>
</template>

<script setup>
import { codeDept } from '@/utils/format'
const base = import.meta.env.BASE_URL
import { ref, computed, watch, onMounted } from 'vue'
import { useEventStore } from '@/stores/event'
import { prizeService, drawService } from '@/services/api'
import { swal } from '@/composables/useSwal'
import { useToast } from '@/composables/useToast'
import { prizeTypeText, drawStatusText } from '@/messages/th'

const ev = useEventStore()
const toast = useToast()
const prizes = ref([])
const prizeId = ref(null)
const count = ref(1)
const busy = ref(false)
const last = ref([])
const selected = computed(() => prizes.value.find(p => p.prizeId === prizeId.value))
const max = computed(() => Math.max(1, selected.value?.remaining || 1))
const stColor = { WON: 'warning', CLAIMED: 'success', VOID: 'grey' }
function clamp() { count.value = Math.min(max.value, Math.max(1, Math.floor(Number(count.value) || 1))) }
watch(max, clamp)

async function loadPrizes() {
  prizes.value = (await prizeService.list(ev.eventId)).data.filter(p => p.prizeType !== 'GIFT')
  if (!selected.value) prizeId.value = prizes.value.find(p => p.remaining > 0)?.prizeId ?? null
}

async function draw() {
  clamp()
  busy.value = true
  try {
    last.value = (await drawService.draw(ev.eventId, { prizeId: prizeId.value, count: count.value })).data
    await loadPrizes()
  } catch (e) { toast.error(e) } finally { busy.value = false }
}

async function voidAndRedraw(w) {
  const reason = await swal.prompt({ title: 'ยกเลิกผลแล้วสุ่มใหม่?', text: 'ระบบจะยกเลิกผลของคนนี้ แล้วสุ่มรางวัลเดิมใหม่ 1 คน', detail: `${w.fullName} - ${w.prizeName}`,
    label: 'เหตุผล', value: 'ไม่อยู่ในงาน', confirmText: 'ยกเลิกแล้วสุ่มใหม่', cancelText: 'ไม่ยกเลิก', danger: true })
  if (!reason) return
  busy.value = true
  try {
    await drawService.void(ev.eventId, w.drawId, reason)
    w.status = 'VOID'
    const again = (await drawService.draw(ev.eventId, { prizeId: w.prizeId, count: 1 })).data
    last.value = [...last.value, ...again]
    await loadPrizes()
  } catch (e) { toast.error(e) } finally { busy.value = false }
}

onMounted(() => loadPrizes().catch(e => toast.error(e)))
</script>

<style scoped>
.stepper { display: flex; align-items: center; gap: 2px; border: 1.5px solid #dbe7f6; border-radius: 14px; padding: 2px; background: #fbfdff; }
.stepper input { width: 64px; text-align: center; font: inherit; font-size: 22px; font-weight: 700; color: var(--ny-ink); border: 0; outline: 0; background: transparent; -moz-appearance: textfield; }
.stepper input::-webkit-inner-spin-button, .stepper input::-webkit-outer-spin-button { -webkit-appearance: none; margin: 0; }
.stepper:focus-within { border-color: var(--ny-primary); }
.go { font-size: 18px; font-weight: 700; letter-spacing: 0; border-radius: 14px; }
.medal { width: 26px; height: 26px; flex: none; border-radius: 50%; display: grid; place-items: center; font-size: 13px; font-weight: 700; color: #7a5200;
  background: linear-gradient(145deg, #ffe58a, #ffc83d); }
.voided { opacity: .6; }
.voided .ny-nm { text-decoration: line-through; }
.voided .medal { background: #e7edf5; color: var(--ny-muted); }
</style>

