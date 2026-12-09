<template>
  <div>
    <div class="d-flex flex-wrap align-end ga-3 mb-5">
      <div>
        <h1 class="text-h5 font-weight-bold mb-1">ตั้งค่ารางวัล</h1>
        <div class="text-body-2 text-medium-emphasis">{{ ev.current?.eventName }}</div>
      </div>
      <v-spacer />
      <div v-if="prizes.length" class="totals">
        <div><b class="tabular">{{ n(sum('qty')) }}</b><span>รางวัลทั้งหมด</span></div>
        <div><b class="tabular">{{ n(sum('won')) }}</b><span>มีผู้ได้แล้ว</span></div>
        <div><b class="tabular">{{ n(sum('claimed')) }}</b><span>รับของแล้ว</span></div>
      </div>
    </div>

    <section v-for="t in types" :key="t.value" class="type-block mb-5" :class="`tone-${t.tone}`">
      <header class="type-head">
        <div class="type-ico"><v-icon size="20">{{ t.icon }}</v-icon></div>
        <div class="flex-grow-1 min-w-0">
          <div class="type-title">{{ t.title }}</div>
          <div class="type-hint">{{ t.hint }}</div>
        </div>
        <v-btn v-if="t.value === 'GIFT'" variant="text" size="small" prepend-icon="mdi-account-arrow-right" :loading="busy" @click="backfill">สุ่มให้คนที่เช็คอินแล้วแต่ยังไม่กดลุ้น</v-btn>
      </header>

      <div class="grid">
        <article v-for="p in byType(t.value)" :key="p.prizeId" class="prize" :class="{ out: p.remaining <= 0 }">
          <div class="d-flex align-start ga-2">
            <div class="flex-grow-1 min-w-0">
              <div class="p-name">{{ p.prizeName }}</div>
              <div class="p-sub">ลำดับ {{ p.sortOrder }}</div>
            </div>
            <v-btn icon="mdi-pencil-outline" size="x-small" variant="text" title="แก้ไข" @click="openEdit(p)" />
            <v-btn icon="mdi-delete-outline" size="x-small" variant="text" color="error" :disabled="p.won > 0"
              :title="p.won > 0 ? 'มีผู้ได้รางวัลนี้แล้ว ลบไม่ได้' : 'ลบ'" @click="remove(p)" />
          </div>

          <div class="p-left">
            <template v-if="p.remaining > 0"><b class="tabular">{{ n(p.remaining) }}</b><span>เหลือจาก {{ n(p.qty) }}</span></template>
            <template v-else><b class="done">ครบแล้ว</b><span>{{ n(p.qty) }} รางวัล</span></template>
          </div>

          <div class="bar" role="img" :aria-label="`รับแล้ว ${p.claimed} รอรับ ${p.won - p.claimed} เหลือ ${p.remaining} จาก ${p.qty}`">
            <i class="claimed" :style="{ width: pct(p.claimed, p.qty) }" />
            <i class="waiting" :style="{ width: pct(p.won - p.claimed, p.qty) }" />
          </div>
          <div class="legend">
            <span><b class="dot claimed" />รับแล้ว {{ n(p.claimed) }}</span>
            <span><b class="dot waiting" />รอรับ {{ n(p.won - p.claimed) }}</span>
          </div>
        </article>

        <button type="button" class="prize add" @click="openNew(t.value)">
          <v-icon size="22">mdi-plus</v-icon>
          <span>เพิ่ม{{ t.short }}</span>
        </button>
      </div>
    </section>

    <v-dialog v-model="dlg.show" max-width="440">
      <v-card class="pa-6">
        <div class="d-flex align-center ga-3 mb-5">
          <div class="type-ico sm" :class="`tone-${typeOf(dlg.prizeType).tone}`"><v-icon size="20">{{ typeOf(dlg.prizeType).icon }}</v-icon></div>
          <div>
            <div class="text-h6 font-weight-bold">{{ dlg.prizeId ? 'แก้ไขรางวัล' : 'เพิ่มรางวัล' }}</div>
            <div class="text-body-2 text-medium-emphasis">{{ typeOf(dlg.prizeType).title }}</div>
          </div>
        </div>
        <v-text-field v-model="dlg.prizeName" label="ชื่อรางวัล" class="mb-3" autofocus :placeholder="dlg.prizeType === 'GIFT' ? 'เช่น ชุด A' : 'เช่น บัตรกำนัล 1,000 บาท'" />
        <div class="d-flex ga-3">
          <v-text-field v-model.number="dlg.qty" type="number" min="1" label="จำนวน" />
          <v-text-field v-model.number="dlg.sortOrder" type="number" label="ลำดับที่แสดง" />
        </div>
        <div class="d-flex justify-end ga-2 mt-5">
          <v-btn variant="text" @click="dlg.show = false">ยกเลิก</v-btn>
          <v-btn color="primary" :disabled="!dlg.prizeName || dlg.qty < 1" :loading="busy" @click="save">บันทึก</v-btn>
        </div>
      </v-card>
    </v-dialog>
  </div>
</template>

<script setup>
import { ref, reactive, onMounted } from 'vue'
import { useEventStore } from '@/stores/event'
import { prizeService, drawService } from '@/services/api'
import { swal } from '@/composables/useSwal'
import { useToast } from '@/composables/useToast'
import { msg } from '@/messages/th'

const ev = useEventStore()
const toast = useToast()
const prizes = ref([])
const busy = ref(false)
const dlg = reactive({ show: false, prizeId: null, prizeType: 'GIFT', prizeName: '', qty: 1, sortOrder: 0 })
const types = [
  { value: 'GIFT', tone: 'sky', icon: 'mdi-gift-outline', title: 'ของขวัญชุด A / B', short: 'ชุดของขวัญ', hint: 'ทุกคนที่เช็คอินได้สิทธิ์ลุ้น 1 ชุด กดลุ้นเองในมือถือ (หรือสแกนที่จุดแจกของ ระบบสุ่มให้) สุ่มตามจำนวนที่เหลือของแต่ละชุด' },
  { value: 'LUCKY', tone: 'mint', icon: 'mdi-ticket-confirmation-outline', title: 'รางวัลจับฉลาก', short: 'รางวัลจับฉลาก', hint: 'สุ่มบนเวทีจากคนที่เช็คอินแล้ว 1 คนได้ครั้งเดียวต่องาน' },
  { value: 'GRAND', tone: 'gold', icon: 'mdi-trophy-outline', title: 'รางวัลใหญ่', short: 'รางวัลใหญ่', hint: 'สุ่มแยก หรือบันทึกผลที่ผู้บริหารจับเอง ได้แม้เคยถูกจับฉลากแล้ว' }
]
const typeOf = v => types.find(t => t.value === v) || types[0]
const byType = v => prizes.value.filter(p => p.prizeType === v).sort((a, b) => a.sortOrder - b.sortOrder)
const sum = k => prizes.value.reduce((s, p) => s + (p[k] || 0), 0)
const n = v => Number(v || 0).toLocaleString('th-TH')
const pct = (v, total) => (total ? `${Math.max(0, Math.min(100, (v / total) * 100))}%` : '0%')

const load = async () => { prizes.value = (await prizeService.list(ev.eventId)).data }
const openNew = type => Object.assign(dlg, { show: true, prizeId: null, prizeType: type, prizeName: '', qty: 1, sortOrder: byType(type).length + 1 })
const openEdit = p => Object.assign(dlg, { show: true, ...p })

async function save() {
  busy.value = true
  try {
    const body = { prizeType: dlg.prizeType, prizeName: dlg.prizeName, qty: dlg.qty, sortOrder: dlg.sortOrder || 0, eventId: ev.eventId }
    if (dlg.prizeId) await prizeService.update(ev.eventId, dlg.prizeId, body)
    else await prizeService.create(ev.eventId, body)
    dlg.show = false
    toast.ok(msg.saved)
    await load()
  } catch (e) { toast.error(e) } finally { busy.value = false }
}

async function remove(p) {
  if (!await swal.confirm({ title: 'ลบของรางวัลนี้?', detail: p.prizeName, confirmText: 'ลบ', cancelText: 'ไม่ลบ', danger: true })) return
  try { await prizeService.remove(ev.eventId, p.prizeId); await load() } catch (e) { toast.error(e) }
}

async function backfill() {
  if (!await swal.confirm({
    title: 'สุ่มของขวัญให้คนที่ยังไม่กดลุ้น?',
    text: 'ทุกคนที่เช็คอินแล้วแต่ยังไม่ได้กดลุ้นในมือถือ จะถูกสุ่มชุดของขวัญให้ทันที (ใช้ตอนท้ายงาน หรือหลังเพิ่มจำนวนของขวัญ)',
    confirmText: 'สุ่มให้เลย'
  })) return
  busy.value = true
  try {
    const r = (await drawService.giftBackfill(ev.eventId)).data
    toast.ok(`สุ่มให้ ${r.assigned} คน${r.notAssigned ? ` · ของไม่พอ ${r.notAssigned} คน` : ''}`)
    await load()
  } catch (e) { toast.error(e) } finally { busy.value = false }
}

onMounted(() => load().catch(e => toast.error(e)))
</script>

<style scoped>
/* สีประจำประเภท: ของขวัญ = ฟ้า, จับฉลาก = เขียวมิ้นต์, รางวัลใหญ่ = ทอง */
.tone-sky { --c: #1e7be6; --c2: #5cc0ff; --soft: #e8f3ff; --wait: #a9d4ff; }
.tone-mint { --c: #0f9b8e; --c2: #5fe0c8; --soft: #e3f7f3; --wait: #9fe6d9; }
.tone-gold { --c: #c98a00; --c2: #ffd25c; --soft: #fff6dc; --wait: #ffe08a; }

.totals { display: flex; gap: 8px; }
.totals > div { background: #fff; border: 1px solid var(--ny-line); border-radius: 14px; padding: 6px 14px; min-width: 92px; box-shadow: var(--ny-shadow); }
.totals b { display: block; font-size: 18px; line-height: 1.3; color: var(--ny-ink); }
.totals span { font-size: 12px; color: var(--ny-muted); }

.type-head { display: flex; align-items: center; gap: 12px; margin-bottom: 10px; }
.type-ico { width: 38px; height: 38px; flex: none; border-radius: 12px; display: grid; place-items: center; color: #fff;
  background: linear-gradient(145deg, var(--c2), var(--c)); box-shadow: 0 10px 20px -10px var(--c); }
.type-ico.sm { width: 36px; height: 36px; border-radius: 11px; }
.type-title { font-size: 16px; font-weight: 700; color: var(--ny-ink); line-height: 1.5; }
.type-hint { font-size: 12.5px; color: var(--ny-muted); line-height: 1.5; }

.grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(210px, 1fr)); gap: 12px; }
.prize { position: relative; background: #fff; border: 1px solid var(--ny-line); border-radius: 16px; padding: 10px 8px 12px 14px;
  box-shadow: var(--ny-shadow); overflow: hidden; transition: box-shadow .2s ease, transform .2s var(--ease-out); }
/* เส้นสีประจำประเภทด้านซ้ายของการ์ด */
.prize::before { content: ""; position: absolute; left: 0; top: 12px; bottom: 12px; width: 4px; border-radius: 0 4px 4px 0; background: linear-gradient(var(--c2), var(--c)); }
.prize:hover { transform: translateY(-2px); box-shadow: 0 2px 4px rgba(30, 90, 170, .05), 0 18px 36px -20px rgba(30, 90, 170, .4); }
.tone-gold .prize:not(.add) { background: linear-gradient(160deg, #fffdf5, #fff 45%); border-color: #f6e3a8; }
.p-name { font-size: 14.5px; font-weight: 700; color: var(--ny-ink); line-height: 1.5; overflow-wrap: anywhere; }
.p-sub { font-size: 12px; color: var(--ny-muted); }
.p-left { display: flex; align-items: baseline; gap: 6px; margin: 4px 0 6px; padding-right: 6px; }
.p-left b { font-size: 22px; line-height: 1.2; color: var(--c); font-weight: 700; }
.p-left b.done { font-size: 16px; }
.p-left span { font-size: 12.5px; color: var(--ny-muted); }
.bar { display: flex; height: 6px; margin-right: 6px; border-radius: 999px; background: var(--soft); overflow: hidden; }
.bar i { display: block; height: 100%; transition: width .5s var(--ease-out); }
.bar .claimed { background: linear-gradient(90deg, var(--c2), var(--c)); }
.bar .waiting { background: var(--wait); }
.legend { display: flex; gap: 12px; margin-top: 6px; font-size: 12px; color: var(--ny-muted); }
.legend span { display: inline-flex; align-items: center; gap: 6px; }
.dot { width: 8px; height: 8px; border-radius: 50%; }
.dot.claimed { background: var(--c); }
.dot.waiting { background: var(--wait); }
.prize.out .p-left b { color: var(--ny-muted); }

.prize.add { display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 2px; min-height: 112px;
  background: transparent; border: 2px dashed color-mix(in srgb, var(--c) 35%, transparent); box-shadow: none; color: var(--c);
  font: inherit; font-weight: 600; cursor: pointer; }
.prize.add::before { display: none; }
.prize.add:hover { background: var(--soft); transform: none; box-shadow: none; }
.prize.add:focus-visible { outline: 3px solid color-mix(in srgb, var(--c) 45%, transparent); outline-offset: 2px; }

@media (max-width: 600px) { .totals { width: 100%; } .totals > div { flex: 1; min-width: 0; } }
@media (prefers-reduced-motion: reduce) { .prize, .bar i { transition: none; } .prize:hover { transform: none; } }
</style>
