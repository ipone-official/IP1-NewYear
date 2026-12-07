<template>
  <!-- จอใหญ่: ย่อเหลือไอคอน เอาเมาส์ชี้แล้วกางออก (ลอยทับเนื้อหา) / กดปุ่มเมนูเพื่อปักให้กางค้าง -->
  <v-navigation-drawer v-model="drawer" :rail="isRail" :expand-on-hover="isRail" :permanent="mdAndUp" rail-width="88" width="272"
    class="side" :class="{ collapsed: isRail && !hover, peek: isRail && hover }" border="0" floating
    @mouseenter="hover = true" @mouseleave="hover = false">
    <div class="side-panel">
    <div class="brand">
      <div class="ny-mark" style="width:40px;height:40px;border-radius:12px"><v-icon size="22">mdi-qrcode</v-icon></div>
      <div class="fade" style="line-height:1.25">
        <div class="font-weight-bold ny-head">งานปีใหม่</div>
        <div class="text-caption ny-accent">I.P. One ระบบลงทะเบียน</div>
      </div>
    </div>
    <v-list density="comfortable" nav class="px-2">
      <template v-for="g in visibleMenu" :key="g.title">
        <v-list-subheader class="group"><span class="fade">{{ g.title }}</span></v-list-subheader>
        <v-list-item v-for="m in g.items" :key="m.to" :to="m.to" :prepend-icon="m.icon" :title="m.title" exact rounded="lg" class="nav-item" />
      </template>
    </v-list>
    </div>
  </v-navigation-drawer>

  <v-app-bar flat class="topbar" height="72">
    <v-btn icon variant="text" :title="mdAndUp ? (rail ? 'ปักเมนูให้กางค้าง' : 'ย่อเมนู') : 'เมนู'" @click="mdAndUp ? toggleRail() : (drawer = !drawer)">
      <v-icon>{{ mdAndUp ? (rail ? 'mdi-dock-left' : 'mdi-arrow-collapse-left') : 'mdi-menu' }}</v-icon>
    </v-btn>
    <EventPicker class="ml-1" />
    <v-chip v-if="ev.current" class="ml-3 d-none d-sm-flex" size="small" :color="statusColor[ev.current.status]" variant="tonal">
      <v-icon start size="10">mdi-circle</v-icon>{{ siteText[ev.current.site] }} · {{ eventStatusText[ev.current.status] }}
    </v-chip>
    <v-spacer />
    <v-menu>
      <template #activator="{ props }">
        <v-btn v-bind="props" variant="text" class="mr-2 px-2">
          <v-avatar color="primary" size="32" class="mr-2"><span class="text-caption font-weight-bold">{{ initials }}</span></v-avatar>
          <span class="d-none d-sm-inline">{{ auth.user?.fullName }}</span>
          <v-icon end>mdi-chevron-down</v-icon>
        </v-btn>
      </template>
      <v-list density="compact" min-width="200">
        <v-list-item v-if="auth.isEmployee" to="/me" prepend-icon="mdi-qrcode" title="หน้าของฉัน" />
        <v-list-item prepend-icon="mdi-logout" title="ออกจากระบบ" @click="logout" />
      </v-list>
    </v-menu>
  </v-app-bar>

  <v-main>
    <v-container fluid class="pa-4 pa-md-8" style="max-width: 1440px">
      <router-view v-if="ev.loaded" v-slot="{ Component, route }">
        <transition name="page" mode="out-in">
          <component :is="Component" :key="route.path + ev.eventId" />
        </transition>
      </router-view>
      <AppLoader v-else class="mt-16" text="กำลังโหลดข้อมูลงาน" />
    </v-container>
  </v-main>
</template>

<script setup>
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useDisplay } from 'vuetify'
import { useAuthStore } from '@/stores/auth'
import { useEventStore } from '@/stores/event'
import { siteText, eventStatusText } from '@/messages/th'
import EventPicker from '@/components/common/EventPicker.vue'
import AppLoader from '@/components/common/AppLoader.vue'

const auth = useAuthStore()
const ev = useEventStore()
const router = useRouter()
const { mdAndUp } = useDisplay()
const drawer = ref(true)
// เริ่มแบบย่อ (ชี้แล้วกาง) จำค่าที่ผู้ใช้เลือกไว้ในเครื่อง
const rail = ref(localStorage.getItem('ny-rail') !== '0')
const hover = ref(false)
const isRail = computed(() => rail.value && mdAndUp.value)
const toggleRail = () => { rail.value = !rail.value; hover.value = false; localStorage.setItem('ny-rail', rail.value ? '1' : '0') }
const statusColor = { DRAFT: 'grey', OPEN: 'success', CLOSED: 'error' }
const initials = computed(() => (auth.user?.fullName || '?').trim().slice(0, 1).toUpperCase())

const menu = [
  { title: 'หน้างาน', items: [
    { to: '/admin', icon: 'mdi-view-dashboard-outline', title: 'ภาพรวม' },
    { to: '/admin/scan', icon: 'mdi-qrcode-scan', title: 'สแกนเช็คอิน' },
    { to: '/admin/claim', icon: 'mdi-gift-open-outline', title: 'จุดแจกของรางวัล' },
    { to: '/admin/draws', icon: 'mdi-format-list-checks', title: 'รายชื่อผู้ได้รางวัล' }
  ] },
  { title: 'รางวัล', items: [
    { to: '/admin/draw', icon: 'mdi-dice-multiple-outline', title: 'สุ่มรางวัล', admin: true },
    { to: '/admin/draw-manual', icon: 'mdi-clipboard-check-outline', title: 'บันทึกผลจับนอกระบบ', admin: true },
    { to: '/admin/prizes', icon: 'mdi-trophy-outline', title: 'ตั้งค่ารางวัล', admin: true }
  ] },
  { title: 'รายชื่อ', items: [
    { to: '/admin/employees', icon: 'mdi-account-group-outline', title: 'พนักงาน', admin: true },
    { to: '/admin/departments', icon: 'mdi-sitemap-outline', title: 'แยกฝั่งตามแผนก', admin: true }
  ] },
  { title: 'ตั้งค่า', items: [
    { to: '/admin/events', icon: 'mdi-calendar-star', title: 'งาน', admin: true },
    { to: '/admin/users', icon: 'mdi-shield-account-outline', title: 'สิทธิ์ผู้ใช้', admin: true },
    { to: '/admin/audit', icon: 'mdi-history', title: 'ประวัติการทำงาน', admin: true }
  ] }
]
const visibleMenu = computed(() => menu
  .map(g => ({ ...g, items: g.items.filter(i => !i.admin || auth.isAdmin) }))
  .filter(g => g.items.length))

onMounted(() => ev.load())
const logout = () => { auth.logout(); router.push('/login') }
</script>

<style scoped>
.side { background: transparent !important; overflow: visible; transition: width .3s cubic-bezier(.2, .8, .2, 1) !important; }
.side :deep(.v-navigation-drawer__content) { overflow: visible; }
.side.peek .side-panel { box-shadow: var(--glass-shadow), 0 30px 60px -24px rgba(20, 50, 110, .45); background: rgba(255, 255, 255, .96); }
.brand { display: flex; align-items: center; gap: 12px; padding: 20px 0 16px 17px; white-space: nowrap; }
.fade { transition: opacity .2s ease .06s; white-space: nowrap; }
.collapsed .fade { opacity: 0; transition-delay: 0s; }
.collapsed .group { position: relative; }
.collapsed .group::after { content: ""; position: absolute; left: 50%; top: 50%; width: 18px; height: 2px; margin-left: -9px; border-radius: 2px; background: rgba(30, 90, 170, .15); }
.side-panel {
  margin: 12px 0 12px 12px; height: calc(100% - 24px); overflow-y: auto; overflow-x: hidden;
  transition: box-shadow .25s, background .25s;
  border-radius: 24px; border: 1px solid var(--ny-line);
  background: rgba(255, 255, 255, .86);
  -webkit-backdrop-filter: var(--glass-blur); backdrop-filter: var(--glass-blur);
  border-color: var(--glass-edge) !important;
  box-shadow: var(--glass-shadow);
  color: var(--ny-ink);
}
.side :deep(.v-navigation-drawer__content) { position: relative; z-index: 1; }
.group { font-size: 12px; font-weight: 600; letter-spacing: .06em; color: var(--ny-muted); min-height: 32px; }
.nav-item { margin-bottom: 2px; color: #33445f; position: relative; padding-inline-start: 17px !important; white-space: nowrap; }
.nav-item :deep(.v-list-item-title) { transition: opacity .2s ease .06s; }
.collapsed .nav-item :deep(.v-list-item-title) { opacity: 0; transition-delay: 0s; }
.side-panel { scrollbar-width: thin; scrollbar-color: rgba(30, 90, 170, .2) transparent; }
.nav-item :deep(.v-icon) { color: #6b84ad; opacity: 1; }
.nav-item { transition: background .2s, transform .25s var(--ease-spring); }
.nav-item:hover { background: rgba(255, 255, 255, .6); }
.nav-item:active { transform: scale(.98); }
.nav-item.v-list-item--active { background: rgba(255, 255, 255, .85); box-shadow: 0 4px 14px -8px rgba(30, 90, 170, .45); color: var(--ny-primary); font-weight: 600; }
.nav-item.v-list-item--active :deep(.v-icon) { color: var(--ny-primary); }
.nav-item.v-list-item--active::before { content: ""; position: absolute; left: -8px; top: 9px; bottom: 9px; width: 4px; border-radius: 4px; background: var(--ny-sun); }
.nav-item.v-list-item--active :deep(.v-list-item__overlay) { opacity: 0; }
.topbar { background: rgba(246, 249, 253, .8) !important; -webkit-backdrop-filter: var(--glass-blur); backdrop-filter: var(--glass-blur); border-bottom: 1px solid transparent; }
</style>
