<template>
  <v-menu v-model="open" :close-on-content-click="false" location="bottom start" offset="6" content-class="ny-date-menu">
    <template #activator="{ props }">
      <v-text-field v-bind="{ ...props, ...$attrs }" :model-value="display" :label="label" readonly
        prepend-inner-icon="mdi-calendar-month-outline" :clearable="clearable && !!modelValue" class="ny-date-field"
        @click:clear="emit('update:modelValue', '')" />
    </template>

    <div class="cal">
      <div class="cal-head">
        <button class="nav" type="button" aria-label="ก่อนหน้า" @click="step(-1)"><v-icon>mdi-chevron-left</v-icon></button>
        <button class="title" type="button" @click="view = view === 'day' ? 'month' : 'day'">
          <template v-if="view === 'day'">{{ months[cur.m] }} {{ cur.y + 543 }}</template>
          <template v-else>ปี {{ cur.y + 543 }}</template>
          <v-icon size="18">{{ view === 'day' ? 'mdi-menu-down' : 'mdi-menu-up' }}</v-icon>
        </button>
        <button class="nav" type="button" aria-label="ถัดไป" @click="step(1)"><v-icon>mdi-chevron-right</v-icon></button>
      </div>

      <template v-if="view === 'day'">
        <div class="week">
          <span v-for="(w, i) in weekdays" :key="w" :class="{ we: i === 0 || i === 6 }">{{ w }}</span>
        </div>
        <div class="grid">
          <button v-for="d in days" :key="d.key" type="button" class="day"
            :class="{ out: !d.inMonth, today: d.iso === todayIso, sel: d.iso === modelValue, we: d.dow === 0 || d.dow === 6 }"
            @click="pick(d.iso)">{{ d.n }}</button>
        </div>
      </template>

      <div v-else class="months">
        <button v-for="(m, i) in monthsShort" :key="m" type="button" class="mon" :class="{ sel: sel && sel.y === cur.y && sel.m === i }"
          @click="cur.m = i; view = 'day'">{{ m }}</button>
      </div>

      <div class="cal-foot">
        <span class="picked">{{ modelValue ? longText(modelValue) : 'ยังไม่ได้เลือกวัน' }}</span>
        <v-spacer />
        <v-btn size="small" variant="text" color="primary" @click="pick(todayIso)">วันนี้</v-btn>
      </div>
    </div>
  </v-menu>
</template>

<script setup>
// ช่องเลือกวันที่ (ปฏิทินไทย พ.ศ.) ค่าเป็น 'YYYY-MM-DD'
import { ref, reactive, computed, watch } from 'vue'

defineOptions({ inheritAttrs: false })
const props = defineProps({ modelValue: { type: String, default: '' }, label: String, clearable: { type: Boolean, default: true } })
const emit = defineEmits(['update:modelValue'])

const months = ['มกราคม', 'กุมภาพันธ์', 'มีนาคม', 'เมษายน', 'พฤษภาคม', 'มิถุนายน', 'กรกฎาคม', 'สิงหาคม', 'กันยายน', 'ตุลาคม', 'พฤศจิกายน', 'ธันวาคม']
const monthsShort = ['ม.ค.', 'ก.พ.', 'มี.ค.', 'เม.ย.', 'พ.ค.', 'มิ.ย.', 'ก.ค.', 'ส.ค.', 'ก.ย.', 'ต.ค.', 'พ.ย.', 'ธ.ค.']
const weekdays = ['อา', 'จ', 'อ', 'พ', 'พฤ', 'ศ', 'ส']
const weekdaysLong = ['อาทิตย์', 'จันทร์', 'อังคาร', 'พุธ', 'พฤหัสบดี', 'ศุกร์', 'เสาร์']

const pad = n => String(n).padStart(2, '0')
const iso = (y, m, d) => `${y}-${pad(m + 1)}-${pad(d)}`
const parse = v => { const [y, m, d] = (v || '').slice(0, 10).split('-').map(Number); return y ? { y, m: m - 1, d } : null }
const now = new Date()
const todayIso = iso(now.getFullYear(), now.getMonth(), now.getDate())

const open = ref(false)
const view = ref('day')
const sel = computed(() => parse(props.modelValue))
const cur = reactive({ y: now.getFullYear(), m: now.getMonth() })
watch(open, v => {
  if (!v) return
  view.value = 'day'
  const s = sel.value
  Object.assign(cur, s ? { y: s.y, m: s.m } : { y: now.getFullYear(), m: now.getMonth() })
})

const days = computed(() => {
  const first = new Date(cur.y, cur.m, 1)
  const start = new Date(cur.y, cur.m, 1 - first.getDay())
  return Array.from({ length: 42 }, (_, i) => {
    const d = new Date(start.getFullYear(), start.getMonth(), start.getDate() + i)
    return { key: i, n: d.getDate(), dow: d.getDay(), inMonth: d.getMonth() === cur.m, iso: iso(d.getFullYear(), d.getMonth(), d.getDate()) }
  })
})

function step(n) {
  if (view.value === 'month') { cur.y += n; return }
  const d = new Date(cur.y, cur.m + n, 1)
  cur.y = d.getFullYear(); cur.m = d.getMonth()
}

function longText(v) {
  const p = parse(v)
  if (!p) return ''
  const dow = new Date(p.y, p.m, p.d).getDay()
  return `วัน${weekdaysLong[dow]}ที่ ${p.d} ${months[p.m]} ${p.y + 543}`
}
const display = computed(() => longText(props.modelValue))

function pick(v) { emit('update:modelValue', v); open.value = false }
</script>

<style scoped>
.cal { width: 316px; padding: 14px; background: #fff; border-radius: 18px; border: 1px solid var(--ny-line); box-shadow: 0 24px 50px -20px rgba(30, 90, 170, .4); }
.cal-head { display: flex; align-items: center; gap: 4px; margin-bottom: 10px; }
.nav { width: 36px; height: 36px; border-radius: 10px; display: grid; place-items: center; color: var(--ny-primary); background: var(--ny-ice); transition: background .15s; }
.nav:hover { background: #dcecff; }
.title { flex: 1; display: flex; align-items: center; justify-content: center; gap: 2px; height: 36px; border-radius: 10px; font-weight: 700; font-size: 16px; color: var(--ny-ink); }
.title:hover { background: #f4f8ff; }
.week, .grid { display: grid; grid-template-columns: repeat(7, 1fr); gap: 4px; }
.week span { text-align: center; font-size: 12px; font-weight: 600; color: var(--ny-muted); padding: 4px 0; }
.week span.we { color: #e0791b; }
.day { height: 38px; border-radius: 11px; font-size: 14px; color: var(--ny-ink); position: relative; transition: background .12s, color .12s; }
.day:hover { background: var(--ny-ice); }
.day.we { color: #c2620f; }
.day.out { color: #b8c4d6; }
.day.today { box-shadow: inset 0 0 0 1.5px var(--ny-sun); font-weight: 700; }
.day.today::after { content: ""; position: absolute; left: 50%; bottom: 5px; width: 4px; height: 4px; margin-left: -2px; border-radius: 50%; background: var(--ny-sun-dark); }
.day.sel { background: linear-gradient(145deg, #4aa3f5, var(--ny-primary)); color: #fff; font-weight: 700; box-shadow: 0 6px 14px -6px rgba(30, 123, 230, .8); }
.day.sel::after { background: #fff; }
.months { display: grid; grid-template-columns: repeat(3, 1fr); gap: 8px; padding: 4px 0; }
.mon { height: 48px; border-radius: 12px; font-size: 15px; color: var(--ny-ink); background: #f7faff; border: 1px solid var(--ny-line); }
.mon:hover { background: var(--ny-ice); border-color: #b9d6fa; }
.mon.sel { background: var(--ny-primary); color: #fff; border-color: transparent; }
.cal-foot { display: flex; align-items: center; margin-top: 10px; padding-top: 10px; border-top: 1px dashed var(--ny-line); }
.picked { font-size: 13px; color: var(--ny-muted); }
.ny-date-field :deep(input) { cursor: pointer; }
</style>
