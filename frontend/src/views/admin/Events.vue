<template>
  <div>
    <PageHead title="งาน" sub="แต่ละงานมีรายชื่อ รางวัล และผลสุ่มแยกกัน เปิดลงทะเบียนเมื่อพร้อมให้เช็คอินและสุ่มรางวัล">
      <v-btn color="primary" size="small" prepend-icon="mdi-plus" @click="open()">เพิ่มงาน</v-btn>
    </PageHead>

    <div class="events">
      <section v-for="e in ev.events" :key="e.eventId" class="ny-panel evt" :class="[e.site === 'FAC' ? 'tone-mint' : 'tone-sky', { cur: e.eventId === ev.eventId }]">
        <div class="d-flex align-start ga-3">
          <span class="ny-tile big"><v-icon size="22">{{ e.site === 'FAC' ? 'mdi-factory' : 'mdi-office-building-outline' }}</v-icon></span>
          <div class="ny-who">
            <span class="evt-name">{{ e.eventName }}</span>
            <span class="ny-meta">{{ e.eventCode }} · {{ siteText[e.site] }}<span v-if="e.eventId === ev.eventId"> · กำลังดูงานนี้</span></span>
          </div>
          <span class="ny-pill" :class="`ny-st-${statusColor[e.status]}`">{{ eventStatusText[e.status] }}</span>
        </div>
        <div class="facts">
          <span><v-icon size="16">mdi-calendar-blank-outline</v-icon>{{ e.eventDate ? fmtDate(e.eventDate) : 'ยังไม่กำหนดวัน' }}</span>
          <span><v-icon size="16">mdi-map-marker-outline</v-icon>{{ e.venue || 'ยังไม่ระบุสถานที่' }}</span>
        </div>
        <div class="d-flex flex-wrap ga-2 mt-3">
          <v-btn v-if="e.status !== 'OPEN'" color="success" variant="flat" size="small" prepend-icon="mdi-door-open" @click="setStatus(e, 'OPEN')">เปิดลงทะเบียน</v-btn>
          <v-btn v-if="e.status === 'OPEN'" color="error" variant="tonal" size="small" prepend-icon="mdi-door-closed" @click="setStatus(e, 'CLOSED')">ปิดงาน</v-btn>
          <v-btn variant="text" size="small" prepend-icon="mdi-pencil-outline" @click="open(e)">แก้ไข</v-btn>
        </div>
      </section>
    </div>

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
import PageHead from '@/components/common/PageHead.vue'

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

<style scoped>
.events { display: grid; grid-template-columns: repeat(auto-fill, minmax(340px, 1fr)); gap: 12px; }
.evt { border-left: 4px solid var(--c); }
.evt.cur { box-shadow: 0 0 0 2px color-mix(in srgb, var(--c2) 45%, transparent), var(--ny-shadow); }
.ny-tile.big { width: 40px; height: 40px; border-radius: 12px; }
.evt-name { font-size: 16px; font-weight: 700; line-height: 1.45; padding-block: 1px; }
.facts { display: flex; flex-wrap: wrap; gap: 6px 18px; margin-top: 12px; padding: 8px 12px; border-radius: 12px; background: var(--soft); font-size: 13.5px; }
.facts span { display: inline-flex; align-items: center; gap: 6px; }
.facts .v-icon { color: var(--c); }
</style>
