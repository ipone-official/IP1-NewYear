<template>
  <v-dialog v-model="open" max-width="760" scrollable>
    <v-card class="pa-0">
      <div class="dlg-head">
        <div class="ny-mark" style="width:44px;height:44px"><v-icon>mdi-file-upload-outline</v-icon></div>
        <div>
          <div class="text-h6 font-weight-bold">นำเข้ารายชื่อพนักงานจากไฟล์</div>
          <div class="text-body-2 text-muted">รองรับ .xlsx และ .csv · รหัสที่มีอยู่แล้วจะอัปเดต รหัสใหม่จะเพิ่มเข้าไป</div>
        </div>
      </div>

      <v-card-text class="pa-6">
        <ol class="steps">
          <li>
            <div class="font-weight-bold">ดาวน์โหลดไฟล์รายชื่อ</div>
            <div class="text-body-2 text-muted">
              ไฟล์ Excel มีรายชื่อที่อยู่ในระบบตอนนี้ แก้ไขหรือเพิ่มคนต่อท้ายได้เลย
              คอลัมน์: รหัสพนักงาน, ชื่อ-นามสกุล, เลขบัตรประชาชน, เบอร์โทร, อีเมล, ฝั่ง, แผนก (ไม่บังคับ)
            </div>
            <v-btn class="mt-2" variant="tonal" color="primary" prepend-icon="mdi-microsoft-excel" :loading="downloading" @click="downloadTemplate">ดาวน์โหลดไฟล์ Excel</v-btn>
          </li>
          <li>
            <div class="font-weight-bold">กติกา</div>
            <ul class="rules text-body-2 text-muted">
              <li>ช่องที่เว้นว่าง = ใช้ค่าเดิมในระบบ (คนใหม่ต้องมีชื่อ และเลขบัตรหรือเบอร์โทรอย่างน้อยหนึ่งอย่าง)</li>
              <li>ระบบไม่เก็บเลขบัตรเต็ม ไฟล์ที่ดาวน์โหลดจึงไม่มีเลขบัตร กรอกเฉพาะคนใหม่หรือคนที่ต้องแก้</li>
              <li>ฝั่ง: โรงงาน / สำนักงานใหญ่ / ไม่เข้าร่วม (หรือ FAC / HQ / NONE)</li>
              <li>ถ้ามีแถวไหนผิด จะไม่บันทึกเลยสักแถว</li>
            </ul>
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
            <div v-for="s in summary" :key="s.label" class="sum-item">
              <div class="sum-num tabular">{{ s.count.toLocaleString() }}</div>
              <div class="sum-label">{{ s.label }}</div>
            </div>
          </div>
          <v-alert v-if="problems.length" type="error" variant="tonal" class="mt-4" density="compact">
            แก้ในไฟล์ก่อน {{ problems.length }} แถว:
            <div v-for="p in problems.slice(0, 8)" :key="p.row + p.text">แถว {{ p.row }} ({{ p.empCode }}): {{ p.text }}</div>
            <div v-if="problems.length > 8">...</div>
          </v-alert>
          <v-alert v-if="result" type="success" variant="tonal" class="mt-4">
            เพิ่มใหม่ {{ result.inserted.toLocaleString() }} คน · อัปเดต {{ result.updated.toLocaleString() }} คน
          </v-alert>
        </template>
      </v-card-text>

      <v-divider />
      <div class="d-flex justify-end ga-2 pa-4">
        <v-btn variant="text" @click="open = false">{{ result ? 'ปิด' : 'ยกเลิก' }}</v-btn>
        <v-btn color="primary" :disabled="!rows.length || !!problems.length || !!result" :loading="saving" prepend-icon="mdi-check" @click="save">
          นำเข้า {{ rows.length.toLocaleString() }} คน
        </v-btn>
      </div>
    </v-card>
  </v-dialog>
</template>

<script setup>
import { ref, computed, watch } from 'vue'
import { employeeService, adminService } from '@/services/api'
import { readEmployeeFile, isCitizenId } from '@/utils/employeeImport'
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

// ล้างทุกอย่างตอนปิด: ไม่ให้เลขบัตรค้างอยู่ในหน่วยความจำของหน้า
watch(open, () => { rows.value = []; fileName.value = ''; error.value = ''; result.value = null })

const phoneOk = p => { const d = String(p).replace(/\D/g, '').replace(/^66(\d{9})$/, '0$1'); return /^0\d{8,9}$/.test(d) || /^\d{9}$/.test(d) }

// ตรวจแบบเดียวกับ API ให้รู้ก่อนกดนำเข้า (API ตรวจซ้ำอีกรอบ)
const problems = computed(() => {
  const out = []
  const seen = new Set()
  for (const r of rows.value) {
    const add = text => out.push({ row: r.row, empCode: r.empCode, text })
    if (seen.has(r.empCode)) add('รหัสซ้ำในไฟล์')
    seen.add(r.empCode)
    if (r.citizenId && !isCitizenId(r.citizenId)) add('เลขบัตรประชาชนไม่ถูกต้อง')
    if (r.phone && !phoneOk(r.phone)) add('เบอร์โทรไม่ถูกต้อง')
    if (r.site === undefined) add(`ฝั่ง "${r.siteRaw}" ไม่ถูกต้อง`)
  }
  return out
})

const count = fn => rows.value.filter(fn).length
const summary = computed(() => [
  { label: 'ทั้งหมด', count: rows.value.length },
  { label: 'มีเลขบัตร', count: count(r => r.citizenId) },
  { label: 'มีเบอร์โทร', count: count(r => r.phone) },
  { label: 'โรงงาน', count: count(r => r.site === 'FAC') },
  { label: 'สำนักงานใหญ่', count: count(r => r.site === 'HQ') },
  { label: 'ไม่เข้าร่วม', count: count(r => r.site === 'NONE') }
])

async function pick(file) {
  if (!file) return
  fileName.value = file.name
  error.value = ''
  result.value = null
  try { rows.value = await readEmployeeFile(file); if (!rows.value.length) error.value = 'ไม่พบรายการในไฟล์' }
  catch (e) { rows.value = []; error.value = e.message || 'อ่านไฟล์ไม่ได้' }
}
function onDrop(e) { dragOver.value = false; pick(e.dataTransfer.files[0]) }

async function downloadTemplate() {
  downloading.value = true
  try {
    const d = new Date()
    const stamp = `${d.getFullYear()}${String(d.getMonth() + 1).padStart(2, '0')}${String(d.getDate()).padStart(2, '0')}`
    await adminService.download('/api/employees/template', `employees-${stamp}.xlsx`)
  } catch (e) { toast.error(e) } finally { downloading.value = false }
}

async function save() {
  saving.value = true
  try {
    const body = rows.value.map(r => ({
      row: r.row, empCode: r.empCode, fullName: r.fullName, citizenId: r.citizenId, phone: r.phone,
      email: r.email, department: r.department, site: r.site || null
    }))
    const r = await employeeService.import(body)
    result.value = r.data
    rows.value = rows.value.map(x => ({ ...x, citizenId: x.citizenId ? 'x' : '' }))
    toast.ok(r.message)
    emit('saved')
  } catch (e) { error.value = e.message || 'นำเข้าไม่สำเร็จ' } finally { saving.value = false }
}
</script>

<style scoped>
.dlg-head { display: flex; gap: 14px; align-items: center; padding: 20px 24px; background: linear-gradient(180deg, var(--ny-ice), #fff); border-bottom: 1px solid var(--ny-line); }
.steps { padding-left: 22px; display: grid; gap: 18px; }
.steps > li::marker { color: var(--ny-primary); font-weight: 700; }
.rules { padding-left: 18px; margin-top: 4px; line-height: 1.7; }
.drop { display: flex; flex-direction: column; align-items: center; padding: 22px; border: 2px dashed #b9cff5; border-radius: 16px; background: #f7faff; cursor: pointer; transition: background .15s, border-color .15s; text-align: center; }
.drop:hover, .drop.over { background: var(--ny-ice); border-color: var(--ny-primary); }
.summary { display: grid; grid-template-columns: repeat(auto-fit, minmax(110px, 1fr)); gap: 10px; }
.sum-item { border-radius: 14px; padding: 12px 14px; background: #f5f7fb; border: 1px solid var(--ny-line); }
.sum-num { font-family: var(--ny-font-head); font-size: 24px; font-weight: 700; color: var(--ny-navy); }
.sum-label { font-size: 13px; color: var(--ny-muted); }
</style>
