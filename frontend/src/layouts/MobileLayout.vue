<template>
  <v-main>
    <div class="mobile-wrap">
      <router-view v-slot="{ Component }">
        <transition name="page" mode="out-in"><component :is="Component" /></transition>
      </router-view>
    </div>
    <nav v-if="auth.isEmployee" class="dock">
      <router-link to="/me" class="dock-item" exact-active-class="on"><v-icon>mdi-qrcode</v-icon><span>ของฉัน</span></router-link>
      <router-link to="/me/history" class="dock-item" active-class="on"><v-icon>mdi-gift-outline</v-icon><span>ประวัติรางวัล</span></router-link>
      <router-link v-if="auth.isStaff" to="/admin" class="dock-item"><v-icon>mdi-view-dashboard-outline</v-icon><span>หลังบ้าน</span></router-link>
      <button class="dock-item" @click="logout"><v-icon>mdi-logout</v-icon><span>ออก</span></button>
    </nav>
  </v-main>
</template>

<script setup>
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
const auth = useAuthStore()
const router = useRouter()
const logout = () => { auth.logout(); router.push('/login') }
</script>

<style scoped>
.mobile-wrap { max-width: 520px; margin: 0 auto; padding-bottom: 104px; min-height: 100vh; }
.dock {
  position: fixed; left: 50%; bottom: calc(14px + env(safe-area-inset-bottom)); transform: translateX(-50%);
  display: flex; gap: 4px; padding: 6px; border-radius: 22px; z-index: 10;
  background: var(--glass); -webkit-backdrop-filter: var(--glass-blur); backdrop-filter: var(--glass-blur); border: 1px solid var(--glass-edge);
  box-shadow: 0 16px 40px -14px rgba(30, 90, 170, .35);
}
.dock-item {
  display: flex; flex-direction: column; align-items: center; gap: 2px; min-width: 84px; padding: 8px 10px; white-space: nowrap;
  border-radius: 16px; color: var(--ny-muted); text-decoration: none; font-size: 11px; background: none; border: 0; cursor: pointer;
}
.dock-item { transition: background .2s, transform .25s var(--ease-spring); }
.dock-item:active { transform: scale(.94); }
.dock-item.on { background: rgba(255, 255, 255, .9); box-shadow: 0 4px 12px -6px rgba(30, 90, 170, .45); color: var(--ny-primary); font-weight: 600; }
.dock-item.on .v-icon { color: var(--ny-primary); }
</style>
