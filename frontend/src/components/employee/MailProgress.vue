<template>
  <transition name="mp">
    <v-card v-if="b && visible" class="mail-progress pa-4 mb-4">
      <div class="d-flex align-center ga-3">
        <div class="ico" :class="tone"><v-icon size="22">{{ icon }}</v-icon></div>
        <div class="flex-grow-1 min-w-0">
          <div class="ttl">{{ title }}</div>
          <div class="sub">{{ subtitle }}</div>
        </div>
        <v-btn v-if="running" variant="text" color="error" size="small" prepend-icon="mdi-stop-circle-outline" :loading="acting" @click="act('cancel')">หยุดส่ง</v-btn>
        <v-btn v-if="!running && b.failed" variant="tonal" color="primary" size="small" prepend-icon="mdi-refresh" :loading="acting" @click="act('retry')">ส่งซ้ำ {{ b.failed }} คนที่ล้มเหลว</v-btn>
        <v-btn v-if="!running" icon="mdi-close" variant="text" size="small" title="ซ่อน" @click="hide" />
      </div>

      <div class="track mt-3" role="progressbar" :aria-valuenow="done" :aria-valuemax="b.total" :aria-label="`ความคืบหน้าการส่ง${what}`">
        <i class="sent" :style="{ width: pct(b.sent) }" /><i class="fail" :style="{ width: pct(b.failed) }" />
      </div>

      <div class="stats mt-2">
        <span><b class="dot sent" />ส่งแล้ว {{ n(b.sent) }}</span>
        <span v-if="b.pending"><b class="dot wait" />รอส่ง {{ n(b.pending) }}</span>
        <span v-if="b.failed"><b class="dot fail" />ล้มเหลว {{ n(b.failed) }}</span>
        <span v-if="b.canceled"><b class="dot off" />ยกเลิก {{ n(b.canceled) }}</span>
        <span v-if="b.noEmail" class="muted">ไม่มี{{ sms ? 'เบอร์โทร' : 'อีเมล' }} {{ n(b.noEmail) }}</span>
        <span v-if="b.skipped" class="muted">อยู่ในคิวรอบก่อน {{ n(b.skipped) }}</span>
      </div>

      <v-expand-transition>
        <div v-if="b.failedList?.length && !running" class="fails mt-3">
          <div v-for="f in b.failedList" :key="f.empCode" class="fail-row">
            <span class="code">{{ f.empCode }}</span><span class="nm">{{ f.fullName }}</span>
            <span class="err">{{ f.lastError }}</span>
          </div>
        </div>
      </v-expand-transition>
    </v-card>
  </transition>
</template>

<script setup>
// ความคืบหน้าการส่งลิงก์ทั้งฝั่ง (คิวอยู่ที่เซิร์ฟเวอร์ ปิดหน้านี้ไปแล้วก็ยังส่งต่อ)
import { ref, computed, watch, onBeforeUnmount } from 'vue'
import { mailService } from '@/services/api'
import { useToast } from '@/composables/useToast'
import { siteText } from '@/messages/th'

const props = defineProps({ site: String, channel: { type: String, default: 'EMAIL' } })
const sms = computed(() => props.channel === 'SMS')
const what = computed(() => (sms.value ? 'SMS' : 'อีเมล'))
const toast = useToast()
const b = ref(null)
const acting = ref(false)
const hideKey = `ny_mail_hidden_${props.channel}`
const hidden = ref(Number(localStorage.getItem(hideKey) || 0))
let timer = null

const running = computed(() => b.value?.status === 'RUNNING')
const visible = computed(() => running.value || b.value?.batchId !== hidden.value)
const done = computed(() => (b.value ? b.value.sent + b.value.failed + b.value.canceled : 0))
const tone = computed(() => (running.value ? 'run' : b.value?.failed ? 'warn' : b.value?.status === 'CANCELED' ? 'off' : 'ok'))
const icon = computed(() => (sms.value
  ? { run: 'mdi-message-fast-outline', warn: 'mdi-message-alert-outline', off: 'mdi-message-off-outline', ok: 'mdi-message-check-outline' }
  : { run: 'mdi-email-fast-outline', warn: 'mdi-email-alert-outline', off: 'mdi-email-remove-outline', ok: 'mdi-email-check-outline' })[tone.value])
const title = computed(() => {
  const x = b.value
  if (!x) return ''
  if (running.value) return `กำลังส่งบัตรทาง${what.value}ให้งาน${siteText[x.site] || ''} ${n(done.value)} / ${n(x.total)}`
  if (x.status === 'CANCELED') return `หยุดส่งแล้ว ส่งไป ${n(x.sent)} จาก ${n(x.total)} คน`
  if (!x.total) return 'ไม่มีใครต้องส่งในรอบนี้'
  return x.failed ? `ส่ง${what.value}เสร็จ ${n(x.sent)} คน ล้มเหลว ${n(x.failed)} คน` : `ส่ง${what.value}ครบ ${n(x.sent)} คนแล้ว`
})
const subtitle = computed(() => {
  const x = b.value
  if (!x) return ''
  if (running.value) return `เหลืออีกประมาณ ${eta(x.etaSeconds)} · ปิดหน้านี้ได้ ระบบส่งต่อเอง`
  return `เริ่มโดย ${x.createdBy} เมื่อ ${new Date(x.createdAt).toLocaleString('th-TH', { dateStyle: 'medium', timeStyle: 'short' })}`
})

const n = v => Number(v || 0).toLocaleString('th-TH')
const pct = v => (b.value?.total ? `${(v / b.value.total) * 100}%` : '0%')
function eta(s) {
  if (s < 60) return 'ไม่ถึง 1 นาที'
  const m = Math.ceil(s / 60)
  return m < 60 ? `${m} นาที` : `${Math.floor(m / 60)} ชม. ${m % 60} นาที`
}

async function load() {
  if (!props.site) { b.value = null; return }
  try { b.value = (await mailService.latest(props.site, props.channel)).data } catch { /* เงียบ ไว้ลองรอบหน้า */ }
  schedule()
}
function schedule() {
  clearTimeout(timer)
  if (running.value) timer = setTimeout(load, 3000)
}

async function act(action) {
  acting.value = true
  try {
    b.value = (await mailService.act(b.value.batchId, action)).data
    toast.ok(action === 'retry' ? 'ส่งซ้ำคนที่ล้มเหลวแล้ว' : 'หยุดส่งแล้ว')
    schedule()
  } catch (e) { toast.error(e) } finally { acting.value = false }
}

function hide() {
  hidden.value = b.value.batchId
  localStorage.setItem(hideKey, String(b.value.batchId))
}

// เรียกจากหน้าแม่หลังเริ่มรอบใหม่
function show(batch) { b.value = batch; schedule() }
defineExpose({ show, load })

watch(() => props.site, load, { immediate: true })
onBeforeUnmount(() => clearTimeout(timer))
</script>

<style scoped>
.ico { width: 42px; height: 42px; flex: none; border-radius: 14px; display: grid; place-items: center; color: #fff; }
.ico.run { background: linear-gradient(145deg, #5cc0ff, var(--ny-primary)); }
.ico.run .v-icon { animation: fly 1.6s ease-in-out infinite; }
.ico.ok { background: linear-gradient(145deg, #22c55e, #15803d); }
.ico.warn { background: linear-gradient(145deg, #ffd25c, #e6a100); }
.ico.off { background: #94a3b8; }
@keyframes fly { 50% { transform: translateX(3px); } }
.ttl { font-weight: 700; font-size: 15.5px; color: var(--ny-ink); }
.sub { font-size: 13px; color: var(--ny-muted); }
.track { display: flex; height: 10px; border-radius: 999px; background: #e9f0fa; overflow: hidden; }
.track i { display: block; height: 100%; transition: width .6s var(--ease-out); }
.track .sent { background: linear-gradient(90deg, #4cb4f5, var(--ny-primary)); }
.track .fail { background: #f87171; }
.stats { display: flex; flex-wrap: wrap; gap: 4px 16px; font-size: 13px; color: var(--ny-ink); }
.stats span { display: inline-flex; align-items: center; gap: 6px; }
.stats .muted { color: var(--ny-muted); }
.dot { width: 8px; height: 8px; border-radius: 50%; }
.dot.sent { background: var(--ny-primary); } .dot.wait { background: #c9d8ec; } .dot.fail { background: #ef4444; } .dot.off { background: #94a3b8; }
.fails { max-height: 180px; overflow: auto; border-radius: 12px; background: #fff5f5; padding: 6px 10px; }
.fail-row { display: flex; gap: 10px; padding: 5px 0; font-size: 13px; border-bottom: 1px dashed #fbd5d5; }
.fail-row:last-child { border-bottom: 0; }
.fail-row .code { color: var(--ny-muted); flex: none; }
.fail-row .nm { font-weight: 600; flex: none; }
.fail-row .err { color: #b91c1c; min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; padding-block: .3em; margin-block: -.3em; }
.mp-enter-active { transition: opacity .3s ease, transform .45s var(--ease-spring); }
.mp-leave-active { transition: opacity .2s ease; }
.mp-enter-from { opacity: 0; transform: translateY(-8px); }
.mp-leave-to { opacity: 0; }
@media (prefers-reduced-motion: reduce) { .ico.run .v-icon { animation: none; } }
</style>
