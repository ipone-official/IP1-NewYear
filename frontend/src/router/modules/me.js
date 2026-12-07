const MobileLayout = () => import('@/layouts/MobileLayout.vue')

export default [
  {
    path: '/me',
    component: MobileLayout,
    meta: { role: 'EMP' },
    children: [
      { path: '', name: 'MyHome', component: () => import('@/views/me/MyHome.vue') },
      { path: 'history', name: 'MyHistory', component: () => import('@/views/me/MyHistory.vue') }
    ]
  },
  {
    path: '/checkin',
    component: MobileLayout,
    meta: { role: 'EMP' },
    children: [{ path: '', name: 'SelfCheckin', component: () => import('@/views/me/SelfCheckin.vue') }]
  },
  {
    path: '/winners/:eventId',
    component: MobileLayout,
    children: [{ path: '', name: 'Winners', component: () => import('@/views/me/Winners.vue') }]
  }
]
