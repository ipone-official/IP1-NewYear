const v = name => () => import(`@/views/screen/${name}.vue`)

// จอใหญ่ (projector) เปิดด้วยบัญชี staff/แอดมิน
export default [
  { path: '/screen/:eventId/live', name: 'ScreenLive', component: v('ScreenLive'), meta: { role: 'STAFF' } },
  { path: '/screen/:eventId/draw', name: 'ScreenDraw', component: v('ScreenDraw'), meta: { role: 'STAFF' } },
  // เวทีจับรางวัล: คุมด้วยปุ่ม Enter ปุ่มเดียว (กดสุ่มได้เฉพาะแอดมิน เหมือนหน้าสุ่มรางวัล)
  { path: '/screen/:eventId/stage', name: 'ScreenStage', component: v('ScreenStage'), meta: { role: 'ADMIN' } },
  { path: '/screen/:eventId/qr', name: 'ScreenQr', component: v('ScreenQr'), meta: { role: 'STAFF' } },
  // ตู้หน้างาน: เจ้าหน้าที่ login ครั้งเดียว แล้วพนักงานสแกนบัตรกับเครื่องสแกนเองได้
  { path: '/screen/:eventId/kiosk', name: 'ScreenKiosk', component: v('ScreenKiosk'), meta: { role: 'STAFF' } },
  // ตู้จุดรับของขวัญ: ต่อเครื่องสแกนอีกตัว สแกนบัตรแล้วบอกของที่ต้องหยิบให้ + บันทึกรับแล้ว
  { path: '/screen/:eventId/claim', name: 'ScreenClaim', component: v('ScreenClaim'), meta: { role: 'STAFF' } }
]
