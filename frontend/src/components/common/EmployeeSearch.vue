<template>
  <v-autocomplete
    v-model="selected"
    v-model:search="search"
    :items="items"
    :loading="loading"
    item-title="fullName"
    item-value="empCode"
    return-object
    no-filter
    clearable
    :label="label"
    prepend-inner-icon="mdi-account-search"
    no-data-text="พิมพ์ชื่อหรือรหัสพนักงานอย่างน้อย 2 ตัว"
    @update:model-value="pick"
  >
    <template #item="{ props: p, item }">
      <v-list-item v-bind="p" :subtitle="codeDept(item.raw.empCode, item.raw.department)">
        <template #append>
          <v-chip v-if="item.raw.checkinAt" size="x-small" color="success">เช็คอินแล้ว</v-chip>
        </template>
      </v-list-item>
    </template>
  </v-autocomplete>
</template>

<script setup>
import { codeDept } from '@/utils/format'
import { ref, watch } from 'vue'
import { employeeService } from '@/services/api'

const props = defineProps({ eventId: Number, site: String, label: { type: String, default: 'ค้นชื่อ / รหัสพนักงาน' } })
const emit = defineEmits(['select'])
const search = ref('')
const items = ref([])
const selected = ref(null)
const loading = ref(false)
let t = null

watch(search, v => {
  clearTimeout(t)
  if (!v || v.length < 2 || v === selected.value?.fullName) return
  t = setTimeout(async () => {
    loading.value = true
    try {
      items.value = (await employeeService.list({ keyword: v, eventId: props.eventId, site: props.site, pageSize: 20 })).data.items
    } finally { loading.value = false }
  }, 350)
})

function pick(v) {
  if (!v) return
  emit('select', v)
  setTimeout(() => { selected.value = null; search.value = ''; items.value = [] }, 50)
}
</script>
