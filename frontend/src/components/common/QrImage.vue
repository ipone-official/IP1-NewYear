<template>
  <img v-if="src" :src="src" :width="size" :height="size" alt="QR code" style="image-rendering:pixelated;display:block" />
  <div v-else :style="{ width: size + 'px', height: size + 'px' }" />
</template>

<script setup>
import { ref, watch } from 'vue'
import QRCode from 'qrcode'

const props = defineProps({ value: { type: String, default: '' }, size: { type: Number, default: 240 }, dark: { type: String, default: '#174a8c' } })
const src = ref('')

watch(() => [props.value, props.size], async () => {
  src.value = props.value
    ? await QRCode.toDataURL(props.value, { width: props.size * 2, margin: 1, errorCorrectionLevel: 'M', color: { dark: props.dark, light: '#ffffff' } })
    : ''
}, { immediate: true })
</script>
