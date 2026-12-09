<template>
  <div class="pa-4">
    <div class="d-flex align-center mb-3">
      <v-btn icon="mdi-arrow-left" variant="text" @click="$router.back()" />
      <h1 class="text-h6 font-weight-bold">ประกาศผลรางวัล</h1>
      <v-spacer />
      <v-chip size="small" color="success" variant="tonal" prepend-icon="mdi-access-point">สด</v-chip>
    </div>
    <v-text-field v-model="q" prepend-inner-icon="mdi-magnify" placeholder="ค้นชื่อหรือรหัสพนักงาน" class="mb-4" clearable />
    <div v-if="!groups.length" class="text-center text-medium-emphasis pa-8">ยังไม่มีผลรางวัล</div>
    <div v-for="g in groups" :key="g.prize" class="mb-5">
      <div class="d-flex align-center ga-2 mb-2">
        <v-icon :color="g.type === 'GRAND' ? 'amber-darken-1' : 'primary'">{{ g.type === 'GRAND' ? 'mdi-trophy' : 'mdi-ticket-confirmation-outline' }}</v-icon>
        <div class="text-subtitle-1 font-weight-bold">{{ g.prize }}</div>
        <v-chip size="x-small" variant="tonal">{{ g.items.length }}</v-chip>
      </div>
      <v-card variant="outlined">
        <v-list density="compact">
          <v-list-item v-for="d in g.items" :key="d.drawId" :title="d.fullName" :subtitle="codeDept(d.empCode, d.department)">
            <template #append><v-chip :color="drawStatusColor[d.status]" size="x-small">{{ drawStatusText[d.status] }}</v-chip></template>
          </v-list-item>
        </v-list>
      </v-card>
    </div>
  </div>
</template>

<script setup>
import { codeDept } from '@/utils/format'
import { ref, computed, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { eventService } from '@/services/api'
import { useRealtime } from '@/composables/useRealtime'
import { drawStatusText, drawStatusColor } from '@/messages/th'

const route = useRoute()
const eventId = Number(route.params.eventId)
const list = ref([])
const q = ref('')

const groups = computed(() => {
  const k = (q.value || '').trim().toLowerCase()
  const rows = list.value.filter(d => !k || d.fullName.toLowerCase().includes(k) || d.empCode.startsWith(k))
  const m = new Map()
  for (const d of rows) {
    const key = d.prizeName
    if (!m.has(key)) m.set(key, { prize: key, type: d.prizeType, items: [] })
    m.get(key).items.push(d)
  }
  return [...m.values()].sort((a, b) => (a.type === 'GRAND' ? -1 : 1) - (b.type === 'GRAND' ? -1 : 1))
})

const load = async () => { list.value = (await eventService.winners(eventId)).data.items }
useRealtime(eventId, m => { if (['draw', 'drawVoid', 'claim', 'reconnected'].includes(m.type)) load() })
onMounted(load)
</script>
