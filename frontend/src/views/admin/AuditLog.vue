<template>
  <div>
    <PageHead title="ประวัติการทำงาน" sub="ทุกการเปลี่ยนแปลงในระบบ ใครทำ ทำอะไร เมื่อไร" />
    <section class="ny-panel ny-filters mb-3">
      <v-text-field v-model="keyword" label="ค้นการกระทำ / รหัส / ผู้ทำ" prepend-inner-icon="mdi-magnify" density="compact" hide-details clearable class="ny-kw" />
    </section>
    <section class="ny-panel ny-clip">
      <v-data-table-server v-model:page="page" v-model:items-per-page="pageSize" :headers="headers" :items="items" :items-length="total"
        :loading="loading" density="compact" items-per-page-text="ต่อหน้า" no-data-text="ไม่พบประวัติตามที่ค้น" loading-text="กำลังโหลด..." @update:options="load">
        <template #item.actionAt="{ value }"><span class="ny-meta tabular text-no-wrap">{{ fmtDateTime(value) }}</span></template>
        <template #item.action="{ value }"><span class="ny-pill act">{{ value }}</span></template>
        <template #item.refKey="{ value }"><span class="tabular">{{ value }}</span></template>
        <template #item.detail="{ value }"><span class="detail">{{ value }}</span></template>
        <template #item.actionBy="{ value }"><span class="text-no-wrap">{{ value }}</span></template>
      </v-data-table-server>
    </section>
  </div>
</template>

<script setup>
import { ref, watch } from 'vue'
import { adminService } from '@/services/api'
import { useToast } from '@/composables/useToast'
import { fmtDateTime } from '@/utils/format'
import PageHead from '@/components/common/PageHead.vue'

const toast = useToast()
const keyword = ref('')
const items = ref([])
const total = ref(0)
const page = ref(1)
const pageSize = ref(50)
const loading = ref(false)
const headers = [
  { title: 'เวลา', key: 'actionAt', sortable: false },
  { title: 'การกระทำ', key: 'action', sortable: false },
  { title: 'อ้างอิง', key: 'refKey', sortable: false },
  { title: 'รายละเอียด', key: 'detail', sortable: false },
  { title: 'ผู้ทำ', key: 'actionBy', sortable: false }
]

async function load() {
  loading.value = true
  try {
    const r = (await adminService.audit({ keyword: keyword.value || null, page: page.value, pageSize: pageSize.value })).data
    items.value = r.items
    total.value = r.total
  } catch (e) { toast.error(e) } finally { loading.value = false }
}
let t = null
watch(keyword, () => { clearTimeout(t); t = setTimeout(() => { page.value = 1; load() }, 400) })
</script>

<style scoped>
.act { --s: #1e7be6; --sbg: #e8f3ff; font-size: 11.5px; }
.detail { display: block; max-width: 520px; font-size: 13px; color: var(--ny-muted); overflow-wrap: anywhere; line-height: 1.5; padding-block: 4px; }
</style>
