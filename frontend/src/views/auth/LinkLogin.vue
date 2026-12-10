<template>
  <v-main class="ny-hero ny-pattern">
    <div class="d-flex flex-column align-center justify-center pa-6 text-center" style="min-height:100vh">
      <template v-if="!error">
        <v-progress-circular indeterminate color="primary" size="48" />
        <div class="mt-4">กำลังเปิดหน้าของคุณ...</div>
      </template>
      <v-card v-else class="pa-6" max-width="360">
        <v-icon color="error" size="40">mdi-link-variant-off</v-icon>
        <div class="text-h6 mt-2">{{ error }}</div>
        <v-btn class="mt-4" color="primary" to="/login">เข้าสู่ระบบด้วยรหัสพนักงาน</v-btn>
      </v-card>
    </div>
  </v-main>
</template>

<script setup>
import { ref, onMounted } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const error = ref('')

onMounted(async () => {
  try {
    await auth.loginLink(route.params.code || route.query.t)
    router.replace('/me')
  } catch (e) { error.value = e.message }
})
</script>
