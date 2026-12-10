import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import meRoutes from './modules/me'
import adminRoutes from './modules/admin'
import screenRoutes from './modules/screen'
import printRoutes from './modules/print'

const routes = [
  { path: '/', redirect: () => useAuthStore().home },
  { path: '/login', name: 'Login', component: () => import('@/views/auth/Login.vue'), meta: { public: true } },
  { path: '/link', name: 'LinkLogin', component: () => import('@/views/auth/LinkLogin.vue'), meta: { public: true } },
  // ลิงก์สั้นจาก SMS
  { path: '/s/:code', name: 'ShortLink', component: () => import('@/views/auth/LinkLogin.vue'), meta: { public: true } },
  ...meRoutes,
  ...adminRoutes,
  ...screenRoutes,
  ...printRoutes,
  { path: '/:pathMatch(.*)*', redirect: '/' }
]

const router = createRouter({ history: createWebHistory(import.meta.env.BASE_URL), routes })

router.beforeEach(to => {
  const auth = useAuthStore()
  if (to.meta.public) return true
  if (!auth.isLoggedIn) return { path: '/login', query: { r: to.fullPath } }
  if (to.meta.role === 'ADMIN' && !auth.isAdmin) return auth.home
  if (to.meta.role === 'STAFF' && !auth.isStaff) return auth.home
  if (to.meta.role === 'EMP' && !auth.isEmployee) return auth.home
  return true
})

export default router
