<template>
  <div>
    <div class="d-flex flex-wrap align-center ga-2 mb-1">
      <h1 class="text-h5 font-weight-bold">แยกฝั่งตามแผนก</h1>
      <v-spacer />
      <v-btn variant="tonal" prepend-icon="mdi-auto-fix" @click="applySuggest">เติมค่าแนะนำให้แผนกที่ยังว่าง</v-btn>
      <v-btn color="primary" prepend-icon="mdi-content-save" :disabled="!dirtyCount" :loading="busy" @click="save">บันทึก ({{ dirtyCount }})</v-btn>
    </div>
    <div class="text-body-2 text-medium-emphasis mb-4">
      กำหนดว่าแต่ละแผนกไปงานไหน ถ้าบางคนไม่ตรงกับแผนก ไปแก้รายคนที่หน้า <router-link to="/admin/employees">พนักงาน</router-link> (ค่ารายคนใช้ก่อนค่าแผนก)
    </div>

    <v-row class="mb-2">
      <v-col v-for="c in summary" :key="c.label" cols="6" md="3"><StatCard :label="c.label" :value="c.value" :hint="c.hint" :icon="c.icon" :tone="c.tone" /></v-col>
    </v-row>

    <v-card class="pa-4">
      <div class="d-flex flex-wrap ga-3 mb-3">
        <v-text-field v-model="q" placeholder="ค้นแผนก" prepend-inner-icon="mdi-magnify" style="max-width:280px" clearable />
        <v-select v-model="filter" :items="filterOptions" style="max-width:220px" />
        <v-spacer />
        <template v-if="picked.length">
          <span class="align-self-center text-body-2">เลือก {{ picked.length }} แผนก →</span>
          <v-btn v-for="s in siteOptions" :key="s.value" variant="outlined" @click="setMany(s.value)">{{ s.title }}</v-btn>
        </template>
      </div>
      <v-data-table v-model="picked" :headers="headers" :items="rows" item-value="department" show-select density="compact"
        :items-per-page="50" items-per-page-text="ต่อหน้า" no-data-text="ไม่มีข้อมูล">
        <template #item.department="{ value }"><span :class="{ 'text-medium-emphasis font-italic': !value }">{{ value || '(ไม่ระบุแผนก)' }}</span></template>
        <template #item.site="{ item }">
          <v-btn-toggle v-model="item.site" density="compact" variant="outlined" divided color="primary" @update:model-value="item.dirty = true">
            <v-btn v-for="s in siteOptions" :key="s.value" :value="s.value" size="small">{{ s.title }}</v-btn>
          </v-btn-toggle>
        </template>
        <template #item.suggestSite="{ value }"><span class="text-medium-emphasis">{{ value ? siteText[value] : '-' }}</span></template>
        <template #item.dirty="{ item }"><v-icon v-if="item.dirty" color="warning" size="16">mdi-circle-edit-outline</v-icon></template>
      </v-data-table>
    </v-card>
  </div>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { employeeService } from '@/services/api'
import { useToast } from '@/composables/useToast'
import { siteText, siteOptions, msg } from '@/messages/th'
import StatCard from '@/components/common/StatCard.vue'

const toast = useToast()
const all = ref([])
const q = ref('')
const filter = ref('ALL')
const picked = ref([])
const busy = ref(false)
const filterOptions = [{ title: 'ทุกแผนก', value: 'ALL' }, { title: 'ยังไม่จัด', value: 'UNSET' }, ...siteOptions]
const headers = [
  { title: 'แผนก', key: 'department' },
  { title: 'คน', key: 'empCount', align: 'end' },
  { title: 'ไปงาน', key: 'site', sortable: false },
  { title: 'ค่าแนะนำ', key: 'suggestSite' },
  { title: '', key: 'dirty', sortable: false, width: 32 }
]

const rows = computed(() => all.value.filter(r =>
  (!q.value || r.department.toLowerCase().includes(q.value.toLowerCase())) &&
  (filter.value === 'ALL' || (filter.value === 'UNSET' ? !r.site : r.site === filter.value))))
const dirtyCount = computed(() => all.value.filter(r => r.dirty).length)
const sum = site => all.value.filter(r => (site ? r.site === site : !r.site)).reduce((a, r) => a + r.empCount, 0)
const summary = computed(() => [
  { label: 'โรงงาน', value: sum('FAC'), hint: 'คน (ตามแผนก)', icon: 'mdi-factory', tone: 'sky' },
  { label: 'สำนักงานใหญ่', value: sum('HQ'), hint: 'คน (ตามแผนก)', icon: 'mdi-office-building-outline', tone: 'blue' },
  { label: 'ไม่เข้าร่วม', value: sum('NONE'), hint: 'คน', icon: 'mdi-account-off-outline', tone: 'gold' },
  { label: 'ยังไม่จัด', value: sum(null), hint: `${all.value.filter(r => !r.site).length} แผนก`, icon: 'mdi-help-circle-outline', tone: 'green' }
])

async function load() {
  all.value = (await employeeService.departments()).data.map(r => ({ ...r, dirty: false }))
  picked.value = []
}

function applySuggest() {
  let n = 0
  for (const r of all.value) if (!r.site && r.suggestSite) { r.site = r.suggestSite; r.dirty = true; n++ }
  toast.info(`เติมค่าแนะนำ ${n} แผนก ตรวจแล้วกดบันทึก`)
}

function setMany(site) {
  for (const r of all.value) if (picked.value.includes(r.department)) { r.site = site; r.dirty = true }
  picked.value = []
}

async function save() {
  busy.value = true
  try {
    await employeeService.saveDepartments(all.value.filter(r => r.dirty).map(r => ({ department: r.department, site: r.site || null })))
    toast.ok(msg.saved)
    await load()
  } catch (e) { toast.error(e) } finally { busy.value = false }
}

onMounted(() => load().catch(e => toast.error(e)))
</script>
