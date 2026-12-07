const AdminLayout = () => import('@/layouts/AdminLayout.vue')
const v = name => () => import(`@/views/admin/${name}.vue`)

export default [
  {
    path: '/admin',
    component: AdminLayout,
    meta: { role: 'STAFF' },
    children: [
      { path: '', name: 'Dashboard', component: v('Dashboard') },
      { path: 'scan', name: 'ScanCheckin', component: v('ScanCheckin') },
      { path: 'claim', name: 'ScanClaim', component: v('ScanClaim') },
      { path: 'draws', name: 'Draws', component: v('Draws') },
      { path: 'draw', name: 'DrawControl', component: v('DrawControl'), meta: { role: 'ADMIN' } },
      { path: 'draw-manual', name: 'DrawManual', component: v('DrawManual'), meta: { role: 'ADMIN' } },
      { path: 'prizes', name: 'Prizes', component: v('Prizes'), meta: { role: 'ADMIN' } },
      { path: 'employees', name: 'Employees', component: v('Employees'), meta: { role: 'ADMIN' } },
      { path: 'departments', name: 'Departments', component: v('Departments'), meta: { role: 'ADMIN' } },
      { path: 'events', name: 'Events', component: v('Events'), meta: { role: 'ADMIN' } },
      { path: 'users', name: 'Users', component: v('Users'), meta: { role: 'ADMIN' } },
      { path: 'audit', name: 'AuditLog', component: v('AuditLog'), meta: { role: 'ADMIN' } }
    ]
  }
]
