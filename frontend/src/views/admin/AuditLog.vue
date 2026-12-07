<template>
  <div>
    <h1 class="text-h5 font-weight-bold mb-4">ประวัติการทำงาน</h1>
    <v-card class="pa-4 mb-4">
      <v-text-field v-model="keyword" label="ค้นการกระทำ / รหัส / ผู้ทำ" prepend-inner-icon="mdi-magnify" style="max-width:360px" clearable />
    </v-card>
    <v-card>
      <v-data-table-server v-model:page="page" v-model:items-per-page="pageSize" :headers="headers" :items="items" :items-length="total"
        :loading="loading" density="compact" items-per-page-text="ต่อหน้า" no-data-text="ไม่มีข้อมูล" @update:options="load">
        <template #item.actionAt="{ value }">{{ fmtDateTime(value) }}</template>
      </v-data-table-server>
    </v-card>
  </div>
</template>

<script setup>
import { ref, watch } from 'vue'
import { adminService } from '@/services/api'
import { useToast } from '@/composables/useToast'
import { fmtDateTime } from '@/utils/format'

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
