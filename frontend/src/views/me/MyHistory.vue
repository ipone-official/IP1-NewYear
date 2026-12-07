<template>
  <div class="pa-4">
    <h1 class="text-h6 font-weight-bold mb-1">ประวัติรางวัลของฉัน</h1>
    <div class="text-body-2 text-medium-emphasis mb-4">รางวัลทุกปีที่ได้รับผ่านระบบนี้</div>
    <div v-if="loading" class="d-flex justify-center pa-8"><v-progress-circular indeterminate color="primary" /></div>
    <v-card v-else-if="!groups.length" class="pa-6 text-center" variant="tonal">ยังไม่มีประวัติรางวัล</v-card>
    <div v-for="g in groups" :key="g.year" class="mb-6">
      <div class="text-overline">ปี {{ g.year + 543 }}</div>
      <div class="d-flex flex-column ga-3">
        <PrizeTicket v-for="d in g.items" :key="d.drawId" :item="d" show-event />
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { meService } from '@/services/api'
import { useToast } from '@/composables/useToast'
import PrizeTicket from '@/components/common/PrizeTicket.vue'

const draws = ref([])
const loading = ref(true)
const groups = computed(() => {
  const m = new Map()
  for (const d of draws.value) m.set(d.eventYear, [...(m.get(d.eventYear) || []), d])
  return [...m.entries()].map(([year, items]) => ({ year, items }))
})

onMounted(async () => {
  try { draws.value = (await meService.get()).data.draws } catch (e) { useToast().error(e) } finally { loading.value = false }
})
</script>
