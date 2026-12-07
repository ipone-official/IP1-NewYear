<template>
  <div>
    <div class="d-flex flex-wrap align-center ga-2 mb-4">
      <div>
        <h1 class="text-h5 font-weight-bold">สุ่มรางวัล</h1>
        <div class="text-body-2 text-medium-emphasis">สุ่มจากคนที่เช็คอินแล้ว · จับฉลากได้คนละครั้ง · รางวัลใหญ่ได้แม้เคยถูกจับฉลาก</div>
      </div>
      <v-spacer />
      <v-btn color="secondary" variant="tonal" prepend-icon="mdi-monitor-share" :href="`${base}screen/${ev.eventId}/draw`" target="_blank">เปิดจอสุ่มรางวัล</v-btn>
    </div>
    <v-alert v-if="ev.current?.status !== 'OPEN'" type="warning" variant="tonal" class="mb-4">งานนี้ยังไม่เปิด จึงยังสุ่มไม่ได้</v-alert>

    <v-row>
      <v-col cols="12" md="5">
        <v-card class="pa-4">
          <div class="text-subtitle-1 font-weight-bold mb-3">เลือกรางวัล</div>
          <v-list density="comfortable" class="pa-0" mandatory>
            <v-list-item v-for="p in prizes" :key="p.prizeId" :active="prizeId === p.prizeId" color="primary" rounded="lg"
              :disabled="p.remaining <= 0" @click="prizeId = p.prizeId">
              <template #prepend><v-icon>{{ p.prizeType === 'GRAND' ? 'mdi-trophy' : 'mdi-ticket-confirmation-outline' }}</v-icon></template>
              <v-list-item-title>{{ p.prizeName }}</v-list-item-title>
              <v-list-item-subtitle>{{ prizeTypeText[p.prizeType] }} · เหลือ {{ p.remaining }} / {{ p.qty }}</v-list-item-subtitle>
            </v-list-item>
          </v-list>
          <div v-if="!prizes.length" class="text-body-2 text-medium-emphasis">ยังไม่มีรางวัลจับฉลาก/รางวัลใหญ่ ไปเพิ่มที่ <router-link to="/admin/prizes">ตั้งค่ารางวัล</router-link></div>

          <v-divider class="my-4" />
          <div class="d-flex align-center ga-3">
            <v-text-field v-model.number="count" type="number" min="1" :max="selected?.remaining || 1" label="จำนวนที่จะสุ่มครั้งนี้" style="max-width:180px" />
            <v-btn size="x-large" color="primary" :disabled="!selected || ev.current?.status !== 'OPEN'" :loading="busy" prepend-icon="mdi-dice-multiple" @click="draw">สุ่ม</v-btn>
          </div>
        </v-card>
      </v-col>

      <v-col cols="12" md="7">
        <v-card class="pa-4">
          <div class="d-flex align-center mb-2">
            <div class="text-subtitle-1 font-weight-bold">ผลล่าสุด <span v-if="last.length">· {{ last[0].prizeName }}</span></div>
          </div>
          <div v-if="!last.length" class="text-body-2 text-medium-emphasis pa-4 text-center">กดสุ่มแล้วผลจะแสดงที่นี่ และขึ้นจอใหญ่พร้อมกัน</div>
          <v-list density="comfortable" class="pa-0">
            <v-list-item v-for="(w, i) in last" :key="w.drawId" :class="{ 'text-disabled': w.status === 'VOID' }">
              <template #prepend><v-avatar color="primary" variant="tonal" size="32" class="tabular">{{ i + 1 }}</v-avatar></template>
              <v-list-item-title class="font-weight-medium">{{ w.fullName }}</v-list-item-title>
              <v-list-item-subtitle>{{ w.empCode }} · {{ w.department }}</v-list-item-subtitle>
              <template #append>
                <v-chip v-if="w.status === 'VOID'" size="small">ยกเลิก</v-chip>
                <v-btn v-else-if="w.status === 'WON'" size="small" variant="text" color="error" @click="voidAndRedraw(w)">ไม่อยู่ · สุ่มใหม่</v-btn>
                <v-chip v-else size="small" color="success">รับแล้ว</v-chip>
              </template>
            </v-list-item>
          </v-list>
        </v-card>
      </v-col>
    </v-row>
  </div>
</template>

<script setup>
const base = import.meta.env.BASE_URL
import { ref, computed, onMounted } from 'vue'
import { useEventStore } from '@/stores/event'
import { prizeService, drawService } from '@/services/api'
import { swal } from '@/composables/useSwal'
import { useToast } from '@/composables/useToast'
import { prizeTypeText } from '@/messages/th'

const ev = useEventStore()
const toast = useToast()
const prizes = ref([])
const prizeId = ref(null)
const count = ref(1)
const busy = ref(false)
const last = ref([])
const selected = computed(() => prizes.value.find(p => p.prizeId === prizeId.value))

async function loadPrizes() {
  prizes.value = (await prizeService.list(ev.eventId)).data.filter(p => p.prizeType !== 'GIFT')
  if (!selected.value) prizeId.value = prizes.value.find(p => p.remaining > 0)?.prizeId ?? null
}

async function draw() {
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
