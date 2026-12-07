<template>
  <div>
    <div class="d-flex align-center mb-4">
      <h1 class="text-h5 font-weight-bold">งาน</h1>
      <v-spacer />
      <v-btn color="primary" prepend-icon="mdi-plus" @click="open()">เพิ่มงาน</v-btn>
    </div>
    <v-row>
      <v-col v-for="e in ev.events" :key="e.eventId" cols="12" md="6">
        <v-card class="pa-5">
          <div class="d-flex align-start">
            <div>
              <div class="text-caption text-medium-emphasis">{{ e.eventCode }} · {{ siteText[e.site] }}</div>
              <div class="text-h6 font-weight-bold">{{ e.eventName }}</div>
              <div class="text-body-2">{{ fmtDate(e.eventDate) }}<span v-if="e.venue"> · {{ e.venue }}</span></div>
            </div>
            <v-spacer />
            <v-chip :color="statusColor[e.status]" variant="flat" size="small">{{ eventStatusText[e.status] }}</v-chip>
          </div>
          <div class="d-flex flex-wrap ga-2 mt-4">
            <v-btn v-if="e.status !== 'OPEN'" color="success" variant="tonal" size="small" @click="setStatus(e, 'OPEN')">เปิดลงทะเบียน</v-btn>
            <v-btn v-if="e.status === 'OPEN'" color="error" variant="tonal" size="small" @click="setStatus(e, 'CLOSED')">ปิดงาน</v-btn>
            <v-btn variant="text" size="small" prepend-icon="mdi-pencil" @click="open(e)">แก้ไข</v-btn>
          </div>
        </v-card>
      </v-col>
    </v-row>

    <v-dialog v-model="dlg.show" max-width="480">
      <v-card class="pa-5">
        <div class="text-h6 mb-4">{{ dlg.eventId ? 'แก้ไขงาน' : 'เพิ่มงาน' }}</div>
        <v-text-field v-model="dlg.eventCode" label="รหัสงาน" :disabled="!!dlg.eventId" class="mb-3" placeholder="NY2028-FAC" />
        <v-text-field v-model="dlg.eventName" label="ชื่องาน" class="mb-3" />
        <div class="d-flex ga-3 mb-3">
          <v-select v-model="dlg.site" :items="siteOptions.filter(s => s.value !== 'NONE')" label="ฝั่ง" />
          <v-text-field v-model.number="dlg.eventYear" type="number" label="ปี (ค.ศ.)" />
        </div>
        <DateField v-model="dlg.eventDate" label="วันที่จัดงาน" class="mb-3" />
        <div class="d-flex ga-3">
          <v-text-field v-model="dlg.venue" label="สถานที่" prepend-inner-icon="mdi-map-marker-outline" />
          <v-select v-model="dlg.status" :items="eventStatusOptions" label="สถานะ" style="max-width:180px" />
        </div>
        <div class="d-flex justify-end ga-2 mt-5">
          <v-btn variant="text" @click="dlg.show = false">ยกเลิก</v-btn>
          <v-btn color="primary" :loading="busy" :disabled="!dlg.eventCode || !dlg.eventName || !dlg.site" @click="save">บันทึก</v-btn>
        </div>
      </v-card>
    </v-dialog>
  </div>
</template>

<script setup>
import { reactive, ref } from 'vue'
import { useEventStore } from '@/stores/event'
import { eventService } from '@/services/api'
import { swal } from '@/composables/useSwal'
import { useToast } from '@/composables/useToast'
import { siteText, siteOptions, eventStatusText, eventStatusOptions, msg } from '@/messages/th'
import { fmtDate } from '@/utils/format'
import DateField from '@/components/common/DateField.vue'

const ev = useEventStore()
const toast = useToast()
const busy = ref(false)
const statusColor = { DRAFT: 'grey', OPEN: 'success', CLOSED: 'error' }
const dlg = reactive({ show: false })

function open(e) {
  Object.assign(dlg, e
    ? { ...e, eventDate: e.eventDate ? e.eventDate.slice(0, 10) : '' }
    : { eventId: null, eventCode: '', eventName: '', site: 'FAC', eventYear: new Date().getFullYear() + 1, eventDate: '', venue: '', status: 'DRAFT' })
  dlg.show = true
}

const body = e => ({ eventCode: e.eventCode, eventName: e.eventName, site: e.site, eventYear: e.eventYear, eventDate: e.eventDate || null, venue: e.venue || null, status: e.status })

async function save() {
  busy.value = true
  try {
    if (dlg.eventId) await eventService.update(dlg.eventId, body(dlg))
    else await eventService.create(body(dlg))
    dlg.show = false
    toast.ok(msg.saved)
    await ev.load(true)
  } catch (e) { toast.error(e) } finally { busy.value = false }
}

async function setStatus(e, status) {
  if (status === 'CLOSED' && !await swal.confirm({ title: 'ปิดงานนี้?', text: 'หลังปิดแล้วจะเช็คอินและสุ่มรางวัลไม่ได้อีก', detail: e.eventName, confirmText: 'ปิดงาน', danger: true })) return
  try {
    await eventService.update(e.eventId, body({ ...e, eventDate: e.eventDate?.slice(0, 10), status }))
    await ev.load(true)
  } catch (err) { toast.error(err) }
}
</script>
