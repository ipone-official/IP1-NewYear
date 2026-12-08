<template>
  <div>
    <PageHead title="พนักงาน" sub="รายชื่อจาก AD กำหนดว่าใครไปงานไหน เช็คอินแทน และส่งลิงก์ส่วนตัวทางอีเมล">
      <v-btn variant="tonal" size="small" prepend-icon="mdi-database-sync" :loading="syncing" @click="sync">ดึงรายชื่อล่าสุดจาก AD</v-btn>
      <v-btn variant="tonal" size="small" prepend-icon="mdi-file-upload-outline" @click="importDlg = true">Import ฝั่งจากไฟล์</v-btn>
      <v-btn variant="tonal" size="small" prepend-icon="mdi-email-fast-outline" @click="sendAll">ส่งลิงก์ทางอีเมล</v-btn>
      <v-btn variant="tonal" size="small" prepend-icon="mdi-file-excel-outline" @click="exportCsv">Export เช็คอิน</v-btn>
      <v-btn color="primary" size="small" prepend-icon="mdi-account-plus" @click="addDlg = true">เพิ่มคน</v-btn>
    </PageHead>

    <MailProgress ref="mailBox" :site="ev.current?.site" />

    <section class="ny-panel ny-filters mb-3">
      <v-text-field v-model="f.keyword" label="ค้นชื่อ / รหัส / AD" prepend-inner-icon="mdi-magnify" density="compact" hide-details clearable class="ny-kw" />
      <v-select v-model="f.site" :items="siteFilter" label="ไปงาน" density="compact" hide-details clearable class="ny-sel" />
      <v-select v-model="f.checkedIn" :items="checkFilter" label="เช็คอิน (งานนี้)" density="compact" hide-details clearable class="ny-sel" />
      <v-select v-model="f.isActive" :items="activeFilter" label="สถานะ" density="compact" hide-details clearable class="ny-sel" />
    </section>

    <v-expand-transition>
      <div v-if="selected.length" class="bulk-bar mb-3">
        <v-icon color="sun">mdi-account-multiple-check</v-icon>
        <span class="font-weight-bold">เลือก {{ selected.length }} คน</span>
        <span class="text-caption" style="opacity:.75">ย้ายไป</span>
        <v-btn v-for="o in bulkOptions" :key="o.value" size="small" :color="o.color" variant="flat" :loading="bulkBusy === o.value" @click="bulkSet(selected, o.value)">{{ o.title }}</v-btn>
        <v-spacer />
        <v-btn size="small" variant="text" color="white" prepend-icon="mdi-close" @click="selected = []">ล้างที่เลือก</v-btn>
      </div>
    </v-expand-transition>

    <div v-if="hasFilter && total" class="filter-bar mb-3">
      <span>ย้ายทั้ง <b>{{ total.toLocaleString() }}</b> คนที่กรองอยู่ไป</span>
      <v-btn v-for="o in bulkOptions" :key="o.value" size="small" :color="o.color" variant="tonal" @click="bulkFiltered(o)">{{ o.title }}</v-btn>
    </div>

    <section class="ny-panel ny-clip">
      <v-data-table-server v-model="selected" show-select item-value="empCode" v-model:page="page" v-model:items-per-page="pageSize" :headers="headers" :items="items" :items-length="total"
        :loading="loading" density="comfortable" items-per-page-text="ต่อหน้า" no-data-text="ไม่มีข้อมูล" @update:options="load">
        <template #item.fullName="{ item }">
          <div class="ny-nm" :class="{ 'text-decoration-line-through text-medium-emphasis': !item.isActive }">{{ item.fullName }}</div>
          <div class="ny-meta">{{ item.empCode }} · {{ item.samAccount || item.source }}<span v-if="!item.inSource" class="text-warning"> · ไม่พบใน AD แล้ว</span></div>
        </template>
        <template #item.site="{ item }">
          <span class="ny-pill" :class="`site-${item.site || 'UNSET'}`">{{ item.site ? siteText[item.site] : 'ยังไม่จัด' }}</span>
          <div class="ny-meta mt-1">{{ item.siteFrom === 'EMP' ? 'แก้รายคน' : item.siteFrom === 'DEPT' ? 'ตามแผนก' : '' }}</div>
        </template>
        <template #item.checkinAt="{ item }">
          <span v-if="item.checkinAt" class="ny-pill ny-st-success">{{ fmtTime(item.checkinAt) }} · {{ methodText[item.checkinMethod] }}</span>
          <span v-else class="text-medium-emphasis">-</span>
        </template>
        <template #item.actions="{ item }">
          <v-menu>
            <template #activator="{ props }"><v-btn v-bind="props" icon="mdi-dots-vertical" variant="text" size="small" /></template>
            <v-list density="compact">
              <v-list-item prepend-icon="mdi-pencil" title="แก้ฝั่ง / สถานะ" @click="openEdit(item)" />
              <v-list-item v-if="!item.checkinAt" prepend-icon="mdi-login" title="เช็คอินให้" @click="checkin(item)" />
              <v-list-item v-else prepend-icon="mdi-undo" title="ยกเลิกเช็คอิน" @click="cancelCheckin(item)" />
              <v-list-item prepend-icon="mdi-link-variant" title="คัดลอกลิงก์ส่วนตัว" @click="copyLink(item)" />
              <v-list-item v-if="item.email" prepend-icon="mdi-email-outline" title="ส่งลิงก์ทางอีเมล" @click="sendOne(item)" />
            </v-list>
          </v-menu>
        </template>
      </v-data-table-server>
    </section>

    <SiteImportDialog v-model="importDlg" @saved="load" />

    <v-dialog v-model="edit.show" max-width="440">
      <v-card class="pa-5">
        <div class="text-h6">{{ edit.fullName }}</div>
        <div class="text-body-2 text-medium-emphasis mb-4">{{ edit.empCode }} · {{ edit.department }}</div>
        <v-select v-model="edit.site" :items="[{ title: 'ตามแผนก', value: null }, ...siteOptions]" label="ไปงาน" class="mb-3" />
        <v-text-field v-model="edit.note" label="หมายเหตุ" class="mb-3" />
        <v-switch v-model="edit.isActive" color="primary" label="เข้าร่วมงาน (ปิด = ไม่อยู่ในรายชื่อ เช่น ลาออก)" hide-details />
        <div class="d-flex justify-end ga-2 mt-4">
          <v-btn variant="text" @click="edit.show = false">ยกเลิก</v-btn>
          <v-btn color="primary" :loading="busy" @click="saveEdit">บันทึก</v-btn>
        </div>
      </v-card>
    </v-dialog>

    <v-dialog v-model="addDlg" max-width="440">
      <v-card class="pa-5">
        <div class="text-h6 mb-1">เพิ่มคนเอง</div>
        <div class="text-body-2 text-medium-emphasis mb-4">สำหรับแขกหรือคนที่ไม่มีใน AD</div>
        <v-text-field v-model="add.empCode" label="รหัส (ไม่ซ้ำ เช่น G0001)" class="mb-3" />
        <v-text-field v-model="add.fullName" label="ชื่อ-นามสกุล" class="mb-3" />
        <v-text-field v-model="add.department" label="แผนก" class="mb-3" />
        <v-text-field v-model="add.email" label="อีเมล (ถ้ามี)" class="mb-3" />
        <v-select v-model="add.site" :items="siteOptions" label="ไปงาน" />
        <div class="d-flex justify-end ga-2 mt-4">
          <v-btn variant="text" @click="addDlg = false">ยกเลิก</v-btn>
          <v-btn color="primary" :disabled="!add.empCode || !add.fullName || !add.site" :loading="busy" @click="saveAdd">เพิ่ม</v-btn>
        </div>
      </v-card>
    </v-dialog>
  </div>
</template>

<script setup>
import { ref, reactive, watch, computed } from 'vue'
import SiteImportDialog from '@/components/employee/SiteImportDialog.vue'
import { useEventStore } from '@/stores/event'
import { employeeService, checkinService, adminService, mailService } from '@/services/api'
import { swal } from '@/composables/useSwal'
import { useToast } from '@/composables/useToast'
import MailProgress from '@/components/employee/MailProgress.vue'
import PageHead from '@/components/common/PageHead.vue'
import { siteText, siteOptions, methodText, msg } from '@/messages/th'
import { fmtTime } from '@/utils/format'

const ev = useEventStore()
const toast = useToast()
const f = reactive({ keyword: '', site: null, checkedIn: null, isActive: null })
const siteFilter = [...siteOptions, { title: 'ยังไม่จัด', value: 'UNSET' }]
const checkFilter = [{ title: 'เช็คอินแล้ว', value: true }, { title: 'ยังไม่เช็คอิน', value: false }]
const activeFilter = [{ title: 'เข้าร่วม', value: true }, { title: 'ปิดแล้ว', value: false }]
const headers = [
  { title: 'พนักงาน', key: 'fullName', sortable: false },
  { title: 'แผนก', key: 'department', sortable: false },
  { title: 'ไปงาน', key: 'site', sortable: false },
  { title: 'เช็คอิน (งานนี้)', key: 'checkinAt', sortable: false },
  { title: '', key: 'actions', sortable: false, align: 'end' }
]
const items = ref([])
const mailBox = ref(null)
const total = ref(0)
const page = ref(1)
const pageSize = ref(25)
const loading = ref(false)
const syncing = ref(false)
const busy = ref(false)
const edit = reactive({ show: false })
const addDlg = ref(false)
const importDlg = ref(false)
const selected = ref([])
const bulkBusy = ref('')
const bulkOptions = [
  { title: 'โรงงาน', value: 'FAC', color: 'sky' },
  { title: 'สำนักงานใหญ่', value: 'HQ', color: 'primary' },
  { title: 'ไม่เข้าร่วม', value: 'NONE', color: 'grey' },
  { title: 'ตามแผนก', value: 'DEPT', color: 'blue-grey' }
]
const hasFilter = computed(() => !!(f.keyword || f.site || f.checkedIn !== null || f.isActive !== null))

async function bulkSet(codes, site) {
  bulkBusy.value = site
  try {
    const r = await employeeService.saveSites(codes.map(empCode => ({ empCode, site })))
    toast.ok(r.message)
    selected.value = []
    load()
  } catch (e) { toast.error(e) } finally { bulkBusy.value = '' }
}

async function bulkFiltered(o) {
  if (!await swal.confirm({ title: `ย้ายไป "${o.title}"?`, text: 'ทุกคนที่ตรงกับตัวกรองตอนนี้จะถูกย้ายฝั่ง', detail: `${total.value.toLocaleString()} คน`, confirmText: 'ย้ายเลย' })) return
  try {
    const all = (await employeeService.list({ ...f, eventId: ev.eventId, page: 1, pageSize: 5000 })).data.items
    await bulkSet(all.map(e => e.empCode), o.value)
  } catch (e) { toast.error(e) }
}
const add = reactive({ empCode: '', fullName: '', department: '', email: '', site: null })

async function load() {
  loading.value = true
  try {
    const r = (await employeeService.list({ ...f, eventId: ev.eventId, page: page.value, pageSize: pageSize.value })).data
    items.value = r.items
    total.value = r.total
  } catch (e) { toast.error(e) } finally { loading.value = false }
}
let t = null
watch(f, () => { clearTimeout(t); t = setTimeout(() => { page.value = 1; load() }, 400) })

async function sync() {
  syncing.value = true
  try {
    const r = (await employeeService.sync()).data
    toast.ok(`ดึงแล้ว ${r.sourceCount} คน · ใหม่ ${r.inserted} · หายจาก AD ${r.missing}`)
    load()
  } catch (e) { toast.error(e) } finally { syncing.value = false }
}

const openEdit = e => Object.assign(edit, { show: true, ...e, site: e.siteFrom === 'EMP' ? e.site : null, note: e.siteNote || '' })

async function saveEdit() {
  busy.value = true
  try {
    await employeeService.update(edit.empCode, { isActive: edit.isActive, site: edit.site, note: edit.note })
    edit.show = false
    toast.ok(msg.saved)
    load()
  } catch (e) { toast.error(e) } finally { busy.value = false }
}

async function saveAdd() {
  busy.value = true
  try {
    await employeeService.create({ ...add })
    addDlg.value = false
    Object.assign(add, { empCode: '', fullName: '', department: '', email: '', site: null })
    toast.ok(msg.saved)
    load()
  } catch (e) { toast.error(e) } finally { busy.value = false }
}

async function checkin(e) {
  try { await checkinService.manual(ev.eventId, e.empCode); toast.ok(`เช็คอิน ${e.fullName} แล้ว`); load() } catch (err) { toast.error(err) }
}

async function cancelCheckin(e) {
  if (!await swal.confirm({ title: 'ยกเลิกเช็คอิน?', text: 'ของขวัญที่ยังไม่รับจะถูกคืนเข้ากอง', detail: `${e.empCode} ${e.fullName}`, confirmText: 'ยกเลิกเช็คอิน', cancelText: 'ไม่ยกเลิก', danger: true })) return
  try { await checkinService.cancel(ev.eventId, e.empCode); toast.ok('ยกเลิกแล้ว'); load() } catch (err) { toast.error(err) }
}

async function copyLink(e) {
  try {
    const link = (await employeeService.link(e.empCode)).data
    await navigator.clipboard.writeText(link)
    toast.ok('คัดลอกลิงก์แล้ว ส่งให้พนักงานทาง Line/อีเมลได้')
  } catch (err) { toast.error(err) }
}

async function sendOne(e) {
  try { const r = await employeeService.sendLinks({ empCode: e.empCode }); toast.ok(r.message) } catch (err) { toast.error(err) }
}

async function sendAll() {
  const site = ev.current?.site
  if (!await swal.confirm({
    title: 'ส่งลิงก์ทางอีเมล?',
    text: `ส่งลิงก์ส่วนตัวให้ทุกคนที่ไปงาน${siteText[site]} คนที่ไม่มีอีเมลจะข้ามไป ระบบทยอยส่งประมาณ 28 ฉบับต่อนาทีตามโควตาของ Microsoft ปิดหน้านี้ได้ระหว่างส่ง`,
    icon: 'info', confirmText: 'เริ่มส่ง'
  })) return
  try {
    const r = await mailService.start(site)
    mailBox.value?.show(r.data)
    toast.ok(r.message)
  } catch (err) { toast.error(err) }
}

const exportCsv = () => adminService.download(`/api/events/${ev.eventId}/export/checkin`, `checkin-${ev.current?.eventCode}.xlsx`)
</script>

<style scoped>
.bulk-bar, .filter-bar { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; padding: 10px 14px; border-radius: 16px; }
.bulk-bar { background: linear-gradient(135deg, #3b97f2, var(--ny-primary)); color: #fff; box-shadow: var(--ny-shadow); }
.filter-bar { background: var(--ny-ice); color: var(--ny-navy); font-size: 14px; }
.site-FAC { --s: #0f9b8e; --sbg: #e3f7f3; }
.site-HQ { --s: #1e7be6; --sbg: #e8f3ff; }
.site-NONE { --s: #94a3b8; --sbg: #f1f5f9; }
.site-UNSET { --s: #e5484d; --sbg: #fde8e8; }
</style>
