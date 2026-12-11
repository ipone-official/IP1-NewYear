<template>
  <div>
    <PageHead title="พนักงาน" sub="HR นำเข้าและแก้ไขรายชื่อ กำหนดว่าใครไปงานไหน เช็คอินแทน และส่งบัตรทางอีเมลหรือ SMS">
      <v-btn variant="tonal" size="small" prepend-icon="mdi-file-upload-outline" @click="importDlg = true">นำเข้าจากไฟล์</v-btn>
      <v-btn variant="tonal" size="small" prepend-icon="mdi-email-fast-outline" @click="sendAll">ส่งลิงก์ทางอีเมล</v-btn>
      <v-btn variant="tonal" size="small" prepend-icon="mdi-message-text-fast-outline" @click="sendAllSms">ส่งบัตรทาง SMS</v-btn>
      <v-btn variant="tonal" size="small" prepend-icon="mdi-file-excel-outline" @click="exportCsv">Export เช็คอิน</v-btn>
      <v-btn color="primary" size="small" prepend-icon="mdi-account-plus" @click="openAdd">เพิ่มคน</v-btn>
    </PageHead>

    <MailProgress ref="mailBox" :site="ev.current?.site" />
    <MailProgress ref="smsBox" :site="ev.current?.site" channel="SMS" />

    <!-- แยกรายชื่อตามฝั่ง: เลือกสำนักงานใหญ่ก็เห็นแค่สำนักงานใหญ่ -->
    <nav class="site-tabs mb-3" aria-label="ฝั่งที่ไปงาน">
      <button v-for="s in siteTabs" :key="s.value" type="button" class="site-tab" :class="[`site-${s.value}`, { on: f.site === s.value }]"
        :aria-pressed="f.site === s.value" @click="f.site = s.value">
        <v-icon size="20">{{ s.icon }}</v-icon>
        <span class="st-name">{{ s.title }}</span>
        <span class="st-count tabular">{{ counts[s.value] ?? '…' }}</span>
      </button>
    </nav>

    <div v-if="f.site === 'UNSET' && counts.UNSET" class="hint-bar mb-3">
      <v-icon size="18">mdi-alert-circle-outline</v-icon>
      คนกลุ่มนี้ยังไม่ได้กำหนดว่าไปงานไหน จะไม่ได้รับบัตรและไม่ถูกนับในงานใดเลย เลือกคนแล้วกดย้ายไปฝั่งที่ถูกต้อง
    </div>
    <div v-else-if="eventSite && f.site !== eventSite && (f.site === 'HQ' || f.site === 'FAC')" class="hint-bar mb-3">
      <v-icon size="18">mdi-information-outline</v-icon>
      งานที่เลือกด้านบนเป็นงาน{{ siteText[eventSite] }} สถานะเช็คอินของคนฝั่ง{{ siteText[f.site] }}ดูได้โดยเลือกงาน{{ siteText[f.site] }}ที่ด้านบน
    </div>

    <section class="ny-panel ny-filters mb-3">
      <v-text-field v-model="f.keyword" :label="`ค้นชื่อ / รหัส / เบอร์ ใน${tabTitle}`" prepend-inner-icon="mdi-magnify" density="compact" hide-details clearable class="ny-kw" />
      <v-select v-if="showCheckin" v-model="f.checkedIn" :items="checkFilter" label="เช็คอิน (งานนี้)" density="compact" hide-details clearable class="ny-sel" />
      <v-select v-model="f.isActive" :items="activeFilter" label="สถานะ" density="compact" hide-details clearable class="ny-sel" />
    </section>

    <v-expand-transition>
      <div v-if="selected.length" class="bulk-bar mb-3">
        <v-icon color="sun">mdi-account-multiple-check</v-icon>
        <span class="font-weight-bold">เลือก {{ selected.length }} คน</span>
        <span class="text-caption" style="opacity:.75">ย้ายไป</span>
        <v-btn v-for="o in moveOptions" :key="o.value" size="small" :color="o.color" variant="flat" :loading="bulkBusy === o.value" @click="bulkSet(selected, o.value)">{{ o.title }}</v-btn>
        <v-spacer />
        <v-btn size="small" variant="text" color="white" prepend-icon="mdi-close" @click="selected = []">ล้างที่เลือก</v-btn>
      </div>
    </v-expand-transition>

    <div v-if="hasFilter && total" class="filter-bar mb-3">
      <span>ย้ายทั้ง <b>{{ total.toLocaleString() }}</b> คนที่กรองอยู่ไป</span>
      <v-btn v-for="o in moveOptions" :key="o.value" size="small" :color="o.color" variant="tonal" @click="bulkFiltered(o)">{{ o.title }}</v-btn>
    </div>

    <section class="ny-panel ny-clip">
      <v-data-table-server v-model="selected" show-select item-value="empCode" v-model:page="page" v-model:items-per-page="pageSize" :headers="headers" :items="items" :items-length="total"
        :loading="loading" density="comfortable" items-per-page-text="ต่อหน้า" no-data-text="ไม่มีข้อมูล" @update:options="load">
        <template #item.fullName="{ item }">
          <div class="ny-nm" :class="{ 'text-decoration-line-through text-medium-emphasis': !item.isActive }">{{ item.fullName }}</div>
          <div class="ny-meta">{{ item.empCode }}<span v-if="item.department"> · {{ item.department }}</span></div>
        </template>
        <template #item.contact="{ item }">
          <div class="ny-meta"><v-icon size="14">mdi-phone-outline</v-icon> {{ item.phone || '-' }}</div>
          <div class="ny-meta"><v-icon size="14">mdi-card-account-details-outline</v-icon> {{ item.citizenLast4 ? 'บัตร ...' + item.citizenLast4 : 'ไม่มีเลขบัตร' }}</div>
          <div v-if="item.email" class="ny-meta"><v-icon size="14">mdi-email-outline</v-icon> {{ item.email }}</div>
        </template>
        <template #item.checkinAt="{ item }">
          <span v-if="item.checkinAt" class="ny-pill ny-st-success">{{ fmtTime(item.checkinAt) }} · {{ methodText[item.checkinMethod] }}</span>
          <span v-else class="text-medium-emphasis">-</span>
        </template>
        <template #item.actions="{ item }">
          <v-menu>
            <template #activator="{ props }"><v-btn v-bind="props" icon="mdi-dots-vertical" variant="text" size="small" /></template>
            <v-list density="compact">
              <v-list-item prepend-icon="mdi-pencil" title="แก้ไขข้อมูล" @click="openEdit(item)" />
              <v-list-item v-if="!item.checkinAt" prepend-icon="mdi-login" title="เช็คอินให้" @click="checkin(item)" />
              <v-list-item v-else prepend-icon="mdi-undo" title="ยกเลิกเช็คอิน" @click="cancelCheckin(item)" />
              <v-list-item prepend-icon="mdi-link-variant" title="คัดลอกลิงก์ส่วนตัว" @click="copyLink(item)" />
              <v-list-item v-if="item.email" prepend-icon="mdi-email-outline" title="ส่งลิงก์ทางอีเมล" @click="sendOne(item)" />
              <v-list-item v-if="item.phone" prepend-icon="mdi-message-text-outline" title="ส่งบัตรทาง SMS" @click="sendSmsOne(item)" />
            </v-list>
          </v-menu>
        </template>
      </v-data-table-server>
    </section>

    <EmployeeImportDialog v-model="importDlg" @saved="load(); loadCounts()" />

    <v-dialog v-model="form.show" max-width="520">
      <v-card class="pa-5">
        <div class="text-h6">{{ form.isNew ? 'เพิ่มพนักงาน' : form.fullName }}</div>
        <div class="text-body-2 text-medium-emphasis mb-4">
          {{ form.isNew ? 'ต้องมีเลขบัตรประชาชนหรือเบอร์โทรอย่างน้อยหนึ่งอย่าง พนักงานใช้เป็นรหัสผ่าน' : form.empCode }}
        </div>
        <v-form ref="formRef" @submit.prevent="saveForm">
          <div class="form-grid">
            <v-text-field v-if="form.isNew" v-model="form.empCode" label="รหัสพนักงาน" :rules="[req]" />
            <v-text-field v-model="form.fullName" label="ชื่อ-นามสกุล" :rules="[req]" :class="{ wide: !form.isNew }" />
            <v-text-field v-model="form.citizenId" label="เลขบัตรประชาชน" inputmode="numeric" maxlength="17"
              :placeholder="form.citizenLast4 ? 'เว้นว่าง = ใช้เลขเดิม' : ''"
              :hint="form.citizenLast4 ? `เลขในระบบลงท้าย ${form.citizenLast4}` : 'ระบบเก็บแบบเข้ารหัส ดูเลขเต็มย้อนหลังไม่ได้'" persistent-hint
              :rules="[citizenRule]" />
            <v-text-field v-model="form.phone" label="เบอร์โทร" inputmode="tel" placeholder="0xxxxxxxxx" />
            <v-text-field v-model="form.email" label="อีเมล" type="email" class="wide" />
            <v-select v-model="form.site" :items="siteOptions" label="ไปงาน" clearable />
            <v-text-field v-model="form.department" label="แผนก (ไม่บังคับ)" />
          </div>
          <v-switch v-if="!form.isNew" v-model="form.isActive" color="primary" label="เข้าร่วมงาน (ปิด = ไม่อยู่ในรายชื่อ เช่น ลาออก)" hide-details />
          <div class="d-flex justify-end ga-2 mt-4">
            <v-btn variant="text" @click="form.show = false">ยกเลิก</v-btn>
            <v-btn type="submit" color="primary" :loading="busy">{{ form.isNew ? 'เพิ่ม' : 'บันทึก' }}</v-btn>
          </div>
        </v-form>
      </v-card>
    </v-dialog>
  </div>
</template>

<script setup>
import { ref, reactive, watch, computed } from 'vue'
import EmployeeImportDialog from '@/components/employee/EmployeeImportDialog.vue'
import { useEventStore } from '@/stores/event'
import { employeeService, checkinService, adminService, mailService } from '@/services/api'
import { swal } from '@/composables/useSwal'
import { useToast } from '@/composables/useToast'
import MailProgress from '@/components/employee/MailProgress.vue'
import PageHead from '@/components/common/PageHead.vue'
import { siteText, siteOptions, methodText, msg } from '@/messages/th'
import { fmtTime } from '@/utils/format'
import { isCitizenId } from '@/utils/employeeImport'

const ev = useEventStore()
const toast = useToast()
const eventSite = computed(() => (ev.current?.site === 'HQ' || ev.current?.site === 'FAC' ? ev.current.site : null))
const f = reactive({ keyword: '', site: eventSite.value || 'HQ', checkedIn: null, isActive: null })
const siteTabs = [
  { value: 'HQ', title: 'สำนักงานใหญ่', icon: 'mdi-office-building-outline' },
  { value: 'FAC', title: 'โรงงาน', icon: 'mdi-factory' },
  { value: 'UNSET', title: 'ยังไม่จัด', icon: 'mdi-account-question-outline' },
  { value: 'NONE', title: 'ไม่เข้าร่วม', icon: 'mdi-account-cancel-outline' }
]
const tabTitle = computed(() => siteTabs.find(s => s.value === f.site)?.title || '')
const counts = reactive({})
// สถานะเช็คอินดูได้เฉพาะคนฝั่งเดียวกับงานที่เลือกอยู่
const showCheckin = computed(() => !!eventSite.value && f.site === eventSite.value)
const checkFilter = [{ title: 'เช็คอินแล้ว', value: true }, { title: 'ยังไม่เช็คอิน', value: false }]
const activeFilter = [{ title: 'เข้าร่วม', value: true }, { title: 'ปิดแล้ว', value: false }]
const headers = computed(() => [
  { title: 'พนักงาน', key: 'fullName', sortable: false },
  { title: 'ติดต่อ / รหัสผ่าน', key: 'contact', sortable: false },
  ...(showCheckin.value ? [{ title: 'เช็คอิน (งานนี้)', key: 'checkinAt', sortable: false }] : []),
  { title: '', key: 'actions', sortable: false, align: 'end' }
])
const items = ref([])
const mailBox = ref(null)
const smsBox = ref(null)
const total = ref(0)
const page = ref(1)
const pageSize = ref(25)
const loading = ref(false)
const busy = ref(false)
const form = reactive({ show: false })
const formRef = ref(null)
const importDlg = ref(false)
const selected = ref([])
const bulkBusy = ref('')
const bulkOptions = [
  { title: 'โรงงาน', value: 'FAC', color: 'sky' },
  { title: 'สำนักงานใหญ่', value: 'HQ', color: 'primary' },
  { title: 'ไม่เข้าร่วม', value: 'NONE', color: 'grey' }
]
// ย้ายได้ไปฝั่งอื่นที่ไม่ใช่แท็บที่เปิดอยู่
const moveOptions = computed(() => bulkOptions.filter(o => o.value !== f.site))
const hasFilter = computed(() => !!(f.keyword || f.checkedIn !== null || f.isActive !== null))

async function loadCounts() {
  const rs = await Promise.all(siteTabs.map(s => employeeService.list({ site: s.value, page: 1, pageSize: 1 }).catch(() => null)))
  siteTabs.forEach((s, i) => { counts[s.value] = rs[i] ? rs[i].data.total.toLocaleString() : '-' })
}
loadCounts()

async function bulkSet(codes, site) {
  bulkBusy.value = site
  try {
    const r = await employeeService.saveSites(codes.map(empCode => ({ empCode, site })))
    toast.ok(r.message)
    selected.value = []
    load(); loadCounts()
  } catch (e) { toast.error(e) } finally { bulkBusy.value = '' }
}

async function bulkFiltered(o) {
  if (!await swal.confirm({ title: `ย้ายไป "${o.title}"?`, text: 'ทุกคนที่ตรงกับตัวกรองตอนนี้จะถูกย้ายฝั่ง', detail: `${total.value.toLocaleString()} คน`, confirmText: 'ย้ายเลย' })) return
  try {
    const all = (await employeeService.list({ ...f, eventId: ev.eventId, page: 1, pageSize: 5000 })).data.items
    await bulkSet(all.map(e => e.empCode), o.value)
  } catch (e) { toast.error(e) }
}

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
// เปลี่ยนแท็บ: ล้างที่เลือกไว้ และตัวกรองเช็คอินถ้าแท็บนี้ไม่มีคอลัมน์เช็คอิน
watch(() => f.site, () => { selected.value = []; if (!showCheckin.value) f.checkedIn = null })
// เปลี่ยนงานด้านบน: เปิดแท็บฝั่งของงานนั้น
watch(eventSite, s => { if (s) f.site = s })

const req = v => !!String(v ?? '').trim() || 'ต้องกรอก'
const citizenRule = v => {
  const d = String(v ?? '').replace(/\D/g, '')
  return !d || isCitizenId(d) || 'เลขบัตรไม่ถูกต้อง (ต้องเป็นเลข 13 หลักที่ถูกต้อง)'
}

const blank = { empCode: '', fullName: '', citizenId: '', citizenLast4: null, phone: '', email: '', department: '', site: null, isActive: true }
const openAdd = () => Object.assign(form, blank, { show: true, isNew: true, site: f.site === 'HQ' || f.site === 'FAC' || f.site === 'NONE' ? f.site : null })
const openEdit = e => Object.assign(form, blank, e, { show: true, isNew: false, citizenId: '' })

async function saveForm() {
  if (!(await formRef.value.validate()).valid) return
  busy.value = true
  try {
    const body = {
      fullName: form.fullName, citizenId: form.citizenId || null, phone: form.phone || null, email: form.email || null,
      department: form.department || null, site: form.site
    }
    if (form.isNew) await employeeService.create({ ...body, empCode: form.empCode })
    else await employeeService.update(form.empCode, { ...body, isActive: form.isActive })
    form.show = false
    toast.ok(msg.saved)
    load(); loadCounts()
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

// SMS เสียเครดิตทุกข้อความ: ยืนยันพร้อมตัวอย่างข้อความและจำนวนเครดิตต่อคนก่อนส่ง
async function smsInfo() {
  const p = (await mailService.smsPreview()).data
  if (!p.configured) throw new Error('ยังไม่ได้ตั้งค่าการส่ง SMS ใน appsettings ของ API')
  return p
}

async function sendSmsOne(e) {
  try {
    const p = await smsInfo()
    if (!await swal.confirm({ title: `ส่งบัตรทาง SMS ให้ ${e.fullName}?`, text: `ไปที่เบอร์ ${e.phone} ใช้ ${p.segments} เครดิต`, detail: p.text, confirmText: 'ส่ง SMS' })) return
    const r = await employeeService.sendLinks({ empCode: e.empCode, channel: 'SMS' })
    toast.ok(r.message)
  } catch (err) { toast.error(err) }
}

async function sendAllSms() {
  const site = ev.current?.site
  try {
    const p = await smsInfo()
    if (!await swal.confirm({
      title: 'ส่งบัตรทาง SMS ทั้งงาน?',
      text: `ส่งให้ทุกคนที่ไปงาน${siteText[site]} ที่มีเบอร์โทร คนละ ${p.segments} เครดิต คนที่ไม่มีเบอร์จะข้ามไป คนที่ยังอยู่ในคิวรอบก่อนจะไม่ส่งซ้ำ ปิดหน้านี้ได้ระหว่างส่ง`,
      detail: p.text, icon: 'info', confirmText: 'เริ่มส่ง SMS'
    })) return
    const r = await mailService.start(site, 'SMS')
    smsBox.value?.show(r.data)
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
.site-tabs { display: grid; grid-template-columns: repeat(4, 1fr); gap: 10px; }
.site-tab { display: flex; align-items: center; gap: 10px; padding: 12px 16px; border-radius: 16px; background: #fff; color: var(--ny-ink);
  box-shadow: inset 0 0 0 1px var(--ny-line); text-align: left; transition: box-shadow .15s ease, background .15s ease; }
.site-tab .v-icon { color: var(--s); }
.site-tab:hover { box-shadow: inset 0 0 0 1.5px var(--s); }
.site-tab:focus-visible { outline: 3px solid rgba(30, 123, 230, .35); outline-offset: 2px; }
.site-tab.on { background: var(--s); color: #fff; box-shadow: 0 10px 24px -14px var(--s); }
.site-tab.on .v-icon { color: #fff; }
.st-name { flex: 1; font-weight: 700; font-size: 15px; }
.st-count { min-width: 34px; padding: 2px 10px; border-radius: 99px; background: var(--sbg); color: var(--s); font-weight: 700; font-size: 14px; text-align: center; }
.site-tab.on .st-count { background: rgba(255, 255, 255, .22); color: #fff; }
.hint-bar { display: flex; align-items: center; gap: 8px; padding: 10px 14px; border-radius: 14px; background: #fff7e6; color: #8a5a00; font-size: 14px; }
@media (max-width: 720px) { .site-tabs { grid-template-columns: 1fr 1fr; } }
.form-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 4px 12px; }
.form-grid .wide { grid-column: 1 / -1; }
@media (max-width: 520px) { .form-grid { grid-template-columns: 1fr; } }
</style>
