<template>
  <div class="d-flex flex-column align-center justify-center pa-6 text-center" style="min-height:80vh">
    <v-progress-circular v-if="state === 'loading'" indeterminate color="primary" size="56" />
    <template v-else-if="state === 'ok'">
      <div class="done"><v-icon size="64" color="white">mdi-check-bold</v-icon></div>
      <div class="text-h5 font-weight-bold mt-4">{{ result.alreadyCheckedIn ? 'เช็คอินไว้แล้ว' : 'เช็คอินสำเร็จ' }}</div>
      <div class="text-body-1 mt-1">{{ result.fullName }}</div>
      <div class="text-body-2 text-medium-emphasis">{{ fmtTime(result.checkinAt) }} น.</div>
      <v-card v-if="result.giftName" class="pa-4 mt-5" variant="tonal" color="primary">
        <div class="text-caption">ของขวัญของคุณ</div>
        <div class="text-h6 font-weight-bold">{{ result.giftName }}</div>
      </v-card>
      <template v-else-if="result.giftRight">
        <div class="text-body-1 mt-5">คุณได้สิทธิ์ลุ้นของขวัญ 1 ชุด</div>
        <v-btn class="mt-3" color="sun" to="/me" size="x-large" prepend-icon="mdi-gift-open-outline">ไปกดลุ้นของขวัญ</v-btn>
      </template>
      <v-btn v-if="!result.giftRight" class="mt-6" color="primary" to="/me" size="large">ไปหน้าของฉัน</v-btn>
    </template>
    <template v-else>
      <v-icon size="56" color="error">mdi-alert-circle-outline</v-icon>
      <div class="text-h6 mt-3">{{ error }}</div>
      <v-btn class="mt-6" color="primary" to="/me">ไปหน้าของฉัน</v-btn>
    </template>
  </div>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRoute } from 'vue-router'
import { meService } from '@/services/api'
import { fmtTime } from '@/utils/format'

const route = useRoute()
const state = ref('loading')
const result = ref(null)
const error = ref('')

onMounted(async () => {
  try {
    result.value = (await meService.selfCheckin(route.query.t || '')).data
    state.value = 'ok'
  } catch (e) {
    error.value = e.message
    state.value = 'error'
  }
})
</script>

<style scoped>
.done { width: 112px; height: 112px; border-radius: 50%; background: linear-gradient(145deg, #22c55e, #15803d); display: grid; place-items: center; box-shadow: 0 0 0 12px rgba(34,197,94,.14), 0 20px 40px -12px rgba(21,128,61,.5); animation: pop .45s cubic-bezier(.2,1.4,.4,1) both; }
@keyframes pop { from { transform: scale(.5); opacity: 0; } to { transform: none; opacity: 1; } }
</style>
