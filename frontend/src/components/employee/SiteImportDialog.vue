<template>
  <v-dialog v-model="open" max-width="720" scrollable>
    <v-card class="pa-0">
      <div class="dlg-head">
        <div class="ny-mark" style="width:44px;height:44px"><v-icon>mdi-file-upload-outline</v-icon></div>
        <div>
          <div class="text-h6 font-weight-bold">Import ฝั่งพนักงานจากไฟล์</div>
          <div class="text-body-2 text-muted">รองรับ .xlsx และ .csv · ต้องมีคอลัมน์รหัสพนักงานและฝั่ง</div>
        </div>
      </div>

      <v-card-text class="pa-6">
        <ol class="steps">
          <li>
            <div class="font-weight-bold">ดาวน์โหลดไฟล์ตัวอย่าง</div>
            <div class="text-body-2 text-muted">ไฟล์ Excel มีรายชื่อทุกคน ตัวกรองที่หัวคอลัมน์ และ dropdown ให้เลือกฝั่งในช่องสีเหลือง "ฝั่ง (กำหนดเอง)" ช่องที่เว้นว่างจะไม่ถูกเปลี่ยน มีคอลัมน์สูตรแสดงผลหลัง import และชีตสรุปจำนวน</div>
            <v-btn class="mt-2" variant="tonal" color="primary" prepend-icon="mdi-microsoft-excel" :loading="downloading" @click="downloadTemplate">ดาวน์โหลดไฟล์ Excel</v-btn>
          </li>
          <li>
            <div class="font-weight-bold">ค่าที่ใช้ในคอลัมน์ฝั่ง</div>
            <div class="d-flex flex-wrap ga-2 mt-2">
              <v-chip color="sky" variant="tonal">โรงงาน / FAC</v-chip>
              <v-chip color="primary" variant="tonal">สำนักงานใหญ่ / HQ</v-chip>
              <v-chip variant="tonal">ไม่เข้าร่วม / NONE</v-chip>
              <v-chip variant="outlined">ตามแผนก / DEPT</v-chip>
            </div>
          </li>
          <li>
            <div class="font-weight-bold mb-2">เลือกไฟล์</div>
            <label class="drop" :class="{ over: dragOver }" @dragover.prevent="dragOver = true" @dragleave="dragOver = false" @drop.prevent="onDrop">
              <input type="file" accept=".xlsx,.csv" hidden @change="e => pick(e.target.files[0])" />
              <v-icon size="36" color="primary">mdi-microsoft-excel</v-icon>
              <div class="font-weight-medium mt-1">{{ fileName || 'ลากไฟล์มาวาง หรือคลิกเพื่อเลือก' }}</div>
              <div class="text-caption text-muted">.xlsx หรือ .csv</div>
            </label>
          </li>
        </ol>

        <v-alert v-if="error" type="error" variant="tonal" class="mt-4">{{ error }}</v-alert>

        <template v-if="rows.length">
          <div class="summary mt-5">
            <div v-for="s in summary" :key="s.key" class="sum-item" :class="s.key">
              <div class="sum-num tabular">{{ s.count.toLocaleString() }}</div>
              <div class="sum-label">{{ s.label }}</div>
            </div>
          </div>
          <v-alert v-if="invalid.length" type="warning" variant="tonal" class="mt-4" density="compact">
            ค่าฝั่งไม่ถูกต้อง {{ invalid.length }} แถว (จะข้ามไป):
            <span v-for="(r, i) in invalid.slice(0, 8)" :key="r.row">{{ i ? ', ' : '' }}แถว {{ r.row }} "{{ r.raw }}"</span>
            <span v-if="invalid.length > 8"> ...</span>
          </v-alert>
          <v-alert v-if="result" :type="result.notFound ? 'warning' : 'success'" variant="tonal" class="mt-4">
            บันทึกแล้ว {{ result.affected }} คน
            <template v-if="result.notFound"> · ไม่พบรหัสในระบบ {{ result.notFound }} คน: {{ result.notFoundCodes }}</template>
          </v-alert>
        </template>
      </v-card-text>

      <v-divider />
      <div class="d-flex justify-end ga-2 pa-4">
        <v-btn variant="text" @click="open = false">{{ result ? 'ปิด' : 'ยกเลิก' }}</v-btn>
        <v-btn color="primary" :disabled="!valid.length || !!result" :loading="saving" prepend-icon="mdi-check" @click="save">
          บันทึก {{ valid.length.toLocaleString() }} คน
        </v-btn>
      </div>
    </v-card>
  </v-dialog>
</template>

<script setup>
import { ref, computed, watch } from 'vue'
import { employeeService, adminService } from '@/services/api'
import { readSiteFile } from '@/utils/siteImport'
import { useToast } from '@/composables/useToast'

const open = defineModel({ type: Boolean })
const emit = defineEmits(['saved'])
const toast = useToast()
const rows = ref([])
const fileName = ref('')
const error = ref('')
const result = ref(null)
const saving = ref(false)
const downloading = ref(false)
const dragOver = ref(false)

watch(open, v => { if (v) { rows.value = []; fileName.value = ''; error.value = ''; result.value = null } })

const valid = computed(() => rows.value.filter(r => r.site))
const invalid = computed(() => rows.value.filter(r => r.site === undefined))
const count = k => rows.value.filter(r => r.site === k).length
const summary = computed(() => [
  { key: 'FAC', label: 'โรงงาน', count: count('FAC') },
  { key: 'HQ', label: 'สำนักงานใหญ่', count: count('HQ') },
  { key: 'NONE', label: 'ไม่เข้าร่วม', count: count('NONE') },
  { key: 'DEPT', label: 'กลับไปตามแผนก', count: count('DEPT') },
  { key: 'SKIP', label: 'ว่าง (ไม่เปลี่ยน)', count: count('') }
])

async function pick(file) {
  if (!file) return
  fileName.value = file.name
  error.value = ''
  result.value = null
  try { rows.value = await readSiteFile(file); if (!rows.value.length) error.value = 'ไม่พบรายการในไฟล์' }
  catch (e) { rows.value = []; error.value = e.message || 'อ่านไฟล์ไม่ได้' }
}
function onDrop(e) { dragOver.value = false; pick(e.dataTransfer.files[0]) }

async function downloadTemplate() {
  downloading.value = true
  try {
    const d = new Date()
    const stamp = `${d.getFullYear()}${String(d.getMonth() + 1).padStart(2, '0')}${String(d.getDate()).padStart(2, '0')}`
    await adminService.download('/api/employees/site-template', `employee-site-${stamp}.xlsx`)
  } catch (e) { toast.error(e) } finally { downloading.value = false }
}

async function save() {
  saving.value = true
  try {
    result.value = (await employeeService.saveSites(valid.value.map(r => ({ empCode: r.empCode, site: r.site })))).data
    toast.ok(`บันทึกฝั่งแล้ว ${result.value.affected} คน`)
    emit('saved')
  } catch (e) { toast.error(e) } finally { saving.value = false }
}
</script>

<style scoped>
.dlg-head { display: flex; gap: 14px; align-items: center; padding: 20px 24px; background: linear-gradient(180deg, var(--ny-ice), #fff); border-bottom: 1px solid var(--ny-line); }
.steps { padding-left: 22px; display: grid; gap: 18px; }
.steps li::marker { color: var(--ny-primary); font-weight: 700; }
.drop { display: flex; flex-direction: column; align-items: center; padding: 22px; border: 2px dashed #b9cff5; border-radius: 16px; background: #f7faff; cursor: pointer; transition: background .15s, border-color .15s; text-align: center; }
.drop:hover, .drop.over { background: var(--ny-ice); border-color: var(--ny-primary); }
.summary { display: grid; grid-template-columns: repeat(auto-fit, minmax(110px, 1fr)); gap: 10px; }
.sum-item { border-radius: 14px; padding: 12px 14px; background: #f5f7fb; border: 1px solid var(--ny-line); }
.sum-item.FAC { background: #e8f7fe; }
.sum-item.HQ { background: var(--ny-ice); }
.sum-num { font-family: var(--ny-font-head); font-size: 24px; font-weight: 700; color: var(--ny-navy); }
.sum-label { font-size: 13px; color: var(--ny-muted); }
</style>
