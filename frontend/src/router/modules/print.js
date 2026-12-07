// หน้าพิมพ์ (ไม่มีเมนู) เปิดในแท็บใหม่แล้วกดพิมพ์
export default [
  { path: '/print/:eventId/checkin', name: 'PrintCheckin', component: () => import('@/views/print/PrintCheckin.vue'), meta: { role: 'STAFF' } }
]
