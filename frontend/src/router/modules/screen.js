const v = name => () => import(`@/views/screen/${name}.vue`)

// จอใหญ่ (projector) เปิดด้วยบัญชี staff/แอดมิน
export default [
  { path: '/screen/:eventId/live', name: 'ScreenLive', component: v('ScreenLive'), meta: { role: 'STAFF' } },
  { path: '/screen/:eventId/draw', name: 'ScreenDraw', component: v('ScreenDraw'), meta: { role: 'STAFF' } },
  { path: '/screen/:eventId/qr', name: 'ScreenQr', component: v('ScreenQr'), meta: { role: 'STAFF' } }
]
