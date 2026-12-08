<template>
  <img v-if="src" :src="src" :width="size" :height="size" alt="QR code" :style="{ display: 'block', imageRendering: hasLogo ? 'auto' : 'pixelated' }" />
  <div v-else :style="{ width: size + 'px', height: size + 'px' }" />
</template>

<script setup>
// QR พร้อมโลโก้บริษัทตรงกลาง
// โลโก้อยู่ที่ public/brand/logo.png (ถ้าไม่มีไฟล์ จะแสดง QR ธรรมดา)
// มีโลโก้ใช้ error correction ระดับ H (เสียหายได้ ~30%) โลโก้กินพื้นที่ ~22% ของความกว้าง จึงยังสแกนได้
import { ref, watch } from 'vue'
import QRCode from 'qrcode'

const props = defineProps({
  value: { type: String, default: '' },
  size: { type: Number, default: 240 },
  dark: { type: String, default: '#174a8c' },
  logo: { type: Boolean, default: true }
})
const src = ref('')
const hasLogo = ref(false)

const LOGO_URL = `${import.meta.env.BASE_URL}brand/logo.png`
const LOGO_RATIO = 0.22
let logoPromise = null
function loadLogo() {
  // โหลดครั้งเดียวทั้งแอป
  logoPromise ??= new Promise(resolve => {
    const img = new Image()
    img.onload = () => resolve(img.naturalWidth ? img : null)
    img.onerror = () => resolve(null)
    img.src = LOGO_URL
  })
  return logoPromise
}

async function render() {
  if (!props.value) { src.value = ''; return }
  const px = props.size * 2 // วาดละเอียด 2 เท่า ให้คมบนจอมือถือ
  const logo = props.logo ? await loadLogo() : null
  hasLogo.value = !!logo
  if (!logo) {
    src.value = await QRCode.toDataURL(props.value, { width: px, margin: 1, errorCorrectionLevel: 'M', color: { dark: props.dark, light: '#ffffff' } })
    return
  }
  const canvas = document.createElement('canvas')
  await QRCode.toCanvas(canvas, props.value, { width: px, margin: 1, errorCorrectionLevel: 'H', color: { dark: props.dark, light: '#ffffff' } })
  const ctx = canvas.getContext('2d')
  const box = Math.round(canvas.width * LOGO_RATIO)
  const x = (canvas.width - box) / 2
  // พื้นขาวมุมมนรอบโลโก้ ให้แยกจากจุด QR ชัดเจน
  ctx.fillStyle = '#ffffff'
  ctx.beginPath()
  ctx.roundRect(x, x, box, box, box * 0.22)
  ctx.fill()
  const pad = box * 0.1
  const inner = box - pad * 2
  const scale = Math.min(inner / logo.naturalWidth, inner / logo.naturalHeight)
  const w = logo.naturalWidth * scale
  const h = logo.naturalHeight * scale
  ctx.imageSmoothingQuality = 'high'
  ctx.drawImage(logo, (canvas.width - w) / 2, (canvas.height - h) / 2, w, h)
  src.value = canvas.toDataURL('image/png')
}

watch(() => [props.value, props.size, props.dark], render, { immediate: true })
</script>
