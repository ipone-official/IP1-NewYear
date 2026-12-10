<template>
  <div ref="box" class="bc128" role="img" :aria-label="`บาร์โค้ด ${value}`">
    <canvas ref="cv" />
  </div>
</template>

<script setup>
// บาร์โค้ด Code 128 วาดบน canvas (ไม่ต้องใช้ไลบรารี)
// ตัวเลขล้วนใช้ชุด C (2 หลักต่อ 1 ช่อง แท่งจึงกว้าง อ่านจากจอมือถือง่าย) นอกนั้นใช้ชุด B
// แท่งเล็กสุดกว้างเป็นจำนวนเต็มพิกเซลของจอจริง: ถ้าเป็นเศษพิกเซล แท่งจะกว้างไม่เท่ากันและเครื่องยิงอ่านพลาด
import { computed, ref, watch, onMounted, onBeforeUnmount } from 'vue'

const props = defineProps({
  value: { type: String, required: true },
  height: { type: Number, default: 90 }   // ความสูงเป็น CSS px
})

// ความกว้างแท่ง/ช่องว่างของแต่ละค่า 0-106 (ตามมาตรฐาน Code 128)
const P = ('212222 222122 222221 121223 121322 131222 122213 122312 132212 221213 221312 231212 112232 122132 122231 113222 ' +
  '123122 123221 223211 221132 221231 213212 223112 312131 311222 321122 321221 312212 322112 322211 212123 212321 ' +
  '232121 111323 131123 131321 112313 132113 132311 211313 231113 231311 112133 112331 132131 113123 113321 133121 ' +
  '313121 211331 231131 213113 213311 213131 311123 311321 331121 312113 312311 332111 314111 221411 431111 111224 ' +
  '111422 121124 121421 141122 141221 112214 112412 122114 122411 142112 142211 241211 221114 413111 241112 134111 ' +
  '111242 121142 121241 114212 124112 124211 411212 421112 421211 212141 214121 412121 111143 111341 131141 114113 ' +
  '114311 411113 411311 113141 114131 311141 411131 211412 211214 211232 2331112').split(' ')
const START_B = 104, START_C = 105, CODE_B = 100, STOP = 106
const QUIET = 10

function encode(text) {
  const s = String(text || '')
  const codes = []
  if (/^\d+$/.test(s) && s.length >= 2) {
    codes.push(START_C)
    const even = s.length - (s.length % 2)
    for (let i = 0; i < even; i += 2) codes.push(+s.slice(i, i + 2))
    if (even < s.length) { codes.push(CODE_B); codes.push(s.charCodeAt(even) - 32) }
  } else {
    codes.push(START_B)
    for (const ch of s) {
      const c = ch.charCodeAt(0)
      codes.push(c >= 32 && c <= 127 ? c - 32 : 0)
    }
  }
  const check = codes.reduce((sum, c, i) => sum + c * (i || 1), 0) % 103
  return [...codes, check, STOP]
}

const modules = computed(() => {
  const out = []
  for (const code of encode(props.value)) for (const n of P[code]) out.push(+n)
  return out   // สลับ แท่ง/ช่องว่าง เริ่มจากแท่ง
})

const box = ref(null)
const cv = ref(null)
let ro = null

function draw() {
  const el = box.value, c = cv.value
  if (!el || !c) return
  const dpr = window.devicePixelRatio || 1
  const total = modules.value.reduce((a, n) => a + n, 0) + QUIET * 2
  const avail = Math.floor(el.clientWidth * dpr)
  const m = Math.max(1, Math.floor(avail / total))          // พิกเซลจอจริงต่อ 1 module
  const h = Math.round(props.height * dpr)
  c.width = m * total; c.height = h
  c.style.width = `${c.width / dpr}px`; c.style.height = `${props.height}px`
  const g = c.getContext('2d')
  g.fillStyle = '#fff'; g.fillRect(0, 0, c.width, h)
  g.fillStyle = '#000'
  let x = QUIET * m
  modules.value.forEach((n, i) => { if (i % 2 === 0) g.fillRect(x, 0, n * m, h); x += n * m })
}

onMounted(() => { draw(); ro = new ResizeObserver(draw); ro.observe(box.value) })
onBeforeUnmount(() => ro?.disconnect())
watch(() => [props.value, props.height], draw)
</script>

<style scoped>
.bc128 { display: flex; justify-content: center; width: 100%; background: #fff; line-height: 0; }
.bc128 canvas { display: block; image-rendering: pixelated; }
</style>
