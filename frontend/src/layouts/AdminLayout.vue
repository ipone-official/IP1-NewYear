<template>
  <!-- จอใหญ่: ย่อเหลือไอคอน เอาเมาส์ชี้แล้วกางออก (ลอยทับเนื้อหา) / กดปุ่มเมนูเพื่อปักให้กางค้าง -->
  <v-navigation-drawer v-model="drawer" :rail="isRail" :expand-on-hover="isRail" :permanent="mdAndUp" rail-width="88" width="272"
    class="side" :class="{ collapsed: isRail && !hover, peek: isRail && hover }" border="0" floating
    @mouseenter="hover = true" @mouseleave="hover = false">
    <div class="side-panel">
    <div class="brand">
      <div class="mark"><v-icon size="22">mdi-qrcode</v-icon></div>
      <div class="fade brand-text">
        <div class="brand-name">งานปีใหม่</div>
        <div class="brand-sub">I.P. One ระบบลงทะเบียน</div>
      </div>
    </div>
    <v-list density="comfortable" nav class="px-2">
      <template v-for="g in visibleMenu" :key="g.title">
        <v-list-subheader class="group"><span class="fade">{{ g.title }}</span></v-list-subheader>
        <v-list-item v-for="m in g.items" :key="m.to" :to="m.to" :title="m.title" exact rounded="lg" class="nav-item" :class="`tone-${g.tone}`">
          <template #prepend><span class="tile"><v-icon size="20">{{ m.icon }}</v-icon></span></template>
        </v-list-item>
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
  { title: 'หน้างาน', tone: 'sky', items: [
    { to: '/admin', icon: 'mdi-view-dashboard-outline', title: 'ภาพรวม' },
    { to: '/admin/scan', icon: 'mdi-qrcode-scan', title: 'สแกนเช็คอิน' },
    { to: '/admin/claim', icon: 'mdi-gift-open-outline', title: 'จุดแจกของรางวัล' },
    { to: '/admin/draws', icon: 'mdi-format-list-checks', title: 'รายชื่อผู้ได้รางวัล' }
  ] },
  { title: 'รางวัล', tone: 'sun', items: [
    { to: '/admin/draw', icon: 'mdi-dice-multiple-outline', title: 'สุ่มรางวัล', admin: true },
    { to: '/admin/draw-manual', icon: 'mdi-clipboard-check-outline', title: 'บันทึกผลจับนอกระบบ', admin: true },
    { to: '/admin/prizes', icon: 'mdi-trophy-outline', title: 'ตั้งค่ารางวัล', admin: true }
  ] },
  { title: 'รายชื่อ', tone: 'mint', items: [
    { to: '/admin/employees', icon: 'mdi-account-group-outline', title: 'พนักงาน', admin: true },
    { to: '/admin/departments', icon: 'mdi-sitemap-outline', title: 'แยกฝั่งตามแผนก', admin: true }
  ] },
  { title: 'ตั้งค่า', tone: 'slate', items: [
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
/* แถบเมนู: แผงน้ำเงินเข้มไล่สี ตัดกับเนื้อหาสีขาว ไฮไลต์สีเหลือง */
.side { background: transparent !important; overflow: visible; transition: width .3s cubic-bezier(.2, .8, .2, 1) !important; }
.side :deep(.v-navigation-drawer__content) { overflow: visible; position: relative; z-index: 1; }
.side-panel {
  position: relative; isolation: isolate;
  margin: 12px 0 12px 12px; height: calc(100% - 24px); overflow-y: auto; overflow-x: hidden;
  border-radius: 26px; color: #fff;
  background:
    radial-gradient(120% 60% at 100% 0%, rgba(255, 214, 102, .3), transparent 55%),
    radial-gradient(90% 50% at 0% 100%, rgba(140, 214, 255, .45), transparent 60%),
    linear-gradient(170deg, #63b8fa 0%, #3d9cf3 40%, #2a86ea 100%);
  box-shadow: 0 1px 0 rgba(255, 255, 255, .35) inset, 0 20px 44px -24px rgba(30, 110, 210, .55);
  scrollbar-width: thin; scrollbar-color: rgba(255, 255, 255, .25) transparent;
  transition: box-shadow .25s; transform: translateZ(0); contain: paint;
}
/* จุดแสงเล็ก ๆ ให้รู้สึกเป็นงานฉลอง */
.side-panel::before {
  content: ""; position: absolute; inset: 0; z-index: -1; pointer-events: none; opacity: .5;
  background-image: radial-gradient(1.5px 1.5px at 22% 14%, #fff, transparent), radial-gradient(1px 1px at 70% 9%, #ffe08a, transparent),
    radial-gradient(1.5px 1.5px at 84% 28%, #fff, transparent), radial-gradient(1px 1px at 12% 46%, #ffe08a, transparent),
    radial-gradient(1px 1px at 60% 62%, #fff, transparent), radial-gradient(1.5px 1.5px at 30% 88%, #ffe08a, transparent);
}
.side.peek .side-panel { box-shadow: 0 1px 0 rgba(255, 255, 255, .25) inset, 0 30px 70px -20px rgba(10, 50, 120, .7); }

.brand { display: flex; align-items: center; gap: 12px; padding: 20px 0 18px 18px; white-space: nowrap; }
.mark { width: 40px; height: 40px; flex: none; border-radius: 13px; display: grid; place-items: center; color: #134c9c;
  background: linear-gradient(145deg, #ffe08a, var(--ny-sun) 60%, #f5ad00); box-shadow: 0 8px 18px -8px rgba(255, 190, 40, .9); }
.brand-text { line-height: 1.35; }
.brand-name { font-weight: 700; font-size: 17px; letter-spacing: -.01em; }
.brand-sub { font-size: 12px; color: rgba(255, 255, 255, .88); }
.fade { transition: opacity .2s ease .06s; white-space: nowrap; }
.collapsed .fade { opacity: 0; transition-delay: 0s; }

.group { font-size: 12.5px; font-weight: 600; color: rgba(255, 255, 255, .88) !important; min-height: 34px; padding-top: 8px; }
.collapsed .group { position: relative; }
.collapsed .group::after { content: ""; position: absolute; left: 50%; top: 55%; width: 18px; height: 2px; margin-left: -9px; border-radius: 2px; background: rgba(255, 255, 255, .22); }

/* รายการเมนู */
.nav-item { margin-bottom: 3px; min-height: 46px !important; color: rgba(255, 255, 255, .9) !important; position: relative;
  padding-inline-start: 12px !important; white-space: nowrap; transition: background-color .18s ease, color .18s ease, box-shadow .18s ease, transform .2s var(--ease-out); }
.nav-item :deep(.v-list-item__spacer) { width: 12px !important; }
.nav-item :deep(.v-list-item-title) { font-size: 14.5px; font-weight: 600; text-shadow: 0 1px 2px rgba(10, 60, 130, .25); line-height: 1.6 !important; padding-block: 2px; overflow: visible; transition: opacity .2s ease .06s; }
.collapsed .nav-item :deep(.v-list-item-title) { opacity: 0; transition-delay: 0s; }
.nav-item :deep(.v-list-item__overlay) { opacity: 0 !important; }
.tile { --c: #bfe2ff; width: 36px; height: 36px; flex: none; border-radius: 11px; display: grid; place-items: center;
  background: rgba(255, 255, 255, .2); color: var(--c); box-shadow: 0 0 0 1px rgba(255, 255, 255, .18) inset;
  transition: background-color .18s ease, color .18s ease, transform .2s var(--ease-out); }
.tile .v-icon { color: inherit !important; opacity: 1; }
.tone-sky .tile { --c: #fff; --solid: linear-gradient(145deg, #5cc0ff, #1e7be6); }
.tone-sun .tile { --c: #ffe48f; --solid: linear-gradient(145deg, #ffe08a, #f5ad00); }
.tone-mint .tile { --c: #b6fff0; --solid: linear-gradient(145deg, #5fe0c8, #0f9b8e); }
.tone-slate .tile { --c: #fff; --solid: linear-gradient(145deg, #9fb4d6, #5b6f92); }
.nav-item:hover { background: rgba(255, 255, 255, .18); color: #fff !important; }
.nav-item:hover .tile { transform: scale(1.06); background: rgba(255, 255, 255, .18); }
.nav-item:active { transform: scale(.98); }

/* หน้าที่เปิดอยู่: แผ่นขาว ตัวอักษรน้ำเงิน กล่องไอคอนสีเต็มตามหมวด เส้นเหลืองด้านซ้าย */
.nav-item.v-list-item--active :deep(.v-list-item-title) { text-shadow: none; }
.nav-item.v-list-item--active { background: #fff; color: #1765c4 !important; font-weight: 700; box-shadow: 0 12px 24px -14px rgba(5, 30, 80, .8); }
.nav-item.v-list-item--active .tile { background: var(--solid); color: #fff; box-shadow: 0 6px 12px -6px rgba(0, 40, 100, .55); }
.tone-sun.v-list-item--active .tile { color: #5c3d00; }
.nav-item.v-list-item--active::before { content: ""; position: absolute; left: -8px; top: 10px; bottom: 10px; width: 4px; border-radius: 4px;
  background: var(--ny-sun); box-shadow: 0 0 10px rgba(255, 200, 61, .9); }
.collapsed .nav-item.v-list-item--active { background: transparent; box-shadow: none; }
.collapsed .nav-item.v-list-item--active .tile { box-shadow: 0 0 0 3px rgba(255, 255, 255, .9), 0 8px 16px -6px rgba(0, 30, 80, .7); }

:deep(.v-list) { background: transparent !important; color: inherit; }
@media (prefers-reduced-motion: reduce) { .nav-item, .tile { transition: none; } .nav-item:hover .tile { transform: none; } }

.topbar { background: rgba(246, 249, 253, .8) !important; -webkit-backdrop-filter: var(--glass-blur); backdrop-filter: var(--glass-blur); border-bottom: 1px solid transparent; }
</style>
