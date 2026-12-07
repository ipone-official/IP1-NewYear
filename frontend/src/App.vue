<template>
  <v-app>
    <div class="ny-backdrop" aria-hidden="true"><i /><i /><i /><i /></div>
    <router-view />
    <AppLoader v-if="routeLoading" overlay text="กำลังโหลด..." />
    <AppToast />
  </v-app>
</template>

<script setup>
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import AppToast from '@/components/common/AppToast.vue'
import AppLoader from '@/components/common/AppLoader.vue'

// แสดงหน้าโหลดเมื่อเปลี่ยนหน้าแล้วรอนานเกิน 180ms (หน้าเร็วจะไม่กะพริบ)
const router = useRouter()
const routeLoading = ref(false)
let t = null
router.beforeEach(() => { clearTimeout(t); t = setTimeout(() => { routeLoading.value = true }, 180) })
router.afterEach(() => { clearTimeout(t); routeLoading.value = false })
router.onError(() => { clearTimeout(t); routeLoading.value = false })
</script>
