<template>
  <v-card v-if="result" :color="color" variant="flat" class="pa-6 text-white result" rounded="xl" :key="result.title + (result.name || result.message)">
    <div class="d-flex align-center ga-3">
      <v-icon size="44">{{ icon }}</v-icon>
      <div style="min-width:0">
        <div class="text-overline" style="line-height:1.4">{{ result.title }}</div>
        <div class="text-h5 font-weight-bold" style="line-height:1.25">{{ result.name || result.message }}</div>
        <div v-if="result.sub" class="text-body-1" style="opacity:.92">{{ result.sub }}</div>
      </div>
    </div>
    <div v-if="result.extra" class="extra mt-4 pa-3 text-h6 font-weight-bold">{{ result.extra }}</div>
  </v-card>
  <div v-else class="ny-empty big wait">
    <v-icon size="40" class="mb-2">mdi-qrcode-scan</v-icon>
    <div>{{ placeholder }}</div>
  </div>
</template>

<script setup>
import { computed } from 'vue'
// result: { kind: ok|warn|error, title, name, sub, extra, message }
const props = defineProps({ result: Object, placeholder: { type: String, default: 'รอสแกน...' } })
const color = computed(() => ({ ok: '#16a34a', warn: '#ea7a0b', error: '#dc2626' }[props.result?.kind]))
const icon = computed(() => ({ ok: 'mdi-check-circle', warn: 'mdi-alert', error: 'mdi-close-circle' }[props.result?.kind]))
</script>

<style scoped>
.extra { background: rgba(255,255,255,.18); border-radius: 12px; }
.result { animation: in .3s ease both; }
@keyframes in { from { transform: translateY(8px); opacity: 0; } to { transform: none; opacity: 1; } }
.wait { background: #fff; padding: 44px 16px; font-size: 14px; }
</style>
