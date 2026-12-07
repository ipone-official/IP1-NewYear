// ข้อความ/ชื่อสถานะภาษาไทยทั้งหมด
export const siteText = { FAC: 'โรงงาน', HQ: 'สำนักงานใหญ่', NONE: 'ไม่เข้าร่วม' }
export const siteOptions = [
  { title: 'โรงงาน', value: 'FAC' },
  { title: 'สำนักงานใหญ่', value: 'HQ' },
  { title: 'ไม่เข้าร่วม', value: 'NONE' }
]
// ค่าที่ยอมรับในไฟล์ import (ไม่สนตัวพิมพ์ / ช่องว่าง)
export const siteImportWords = {
  FAC: ['fac', 'factory', 'โรงงาน', 'รง', 'รง.'],
  HQ: ['hq', 'ho', 'head office', 'สำนักงานใหญ่', 'สนญ', 'สนญ.', 'สำนักงาน'],
  NONE: ['none', 'no', 'ไม่เข้าร่วม', 'ไม่ไป', 'ไม่ร่วม'],
  DEPT: ['dept', 'ตามแผนก', 'แผนก', 'ล้าง']
}
export const eventStatusText = { DRAFT: 'ยังไม่เปิด', OPEN: 'เปิดลงทะเบียน', CLOSED: 'ปิดงานแล้ว' }
export const eventStatusOptions = Object.entries(eventStatusText).map(([value, title]) => ({ value, title }))
export const prizeTypeText = { GIFT: 'ของขวัญ', LUCKY: 'จับฉลาก', GRAND: 'รางวัลใหญ่' }
export const prizeTypeOptions = Object.entries(prizeTypeText).map(([value, title]) => ({ value, title }))
export const drawStatusText = { WON: 'รอรับ', CLAIMED: 'รับแล้ว', VOID: 'ยกเลิก' }
export const drawStatusColor = { WON: 'warning', CLAIMED: 'success', VOID: 'grey' }
export const methodText = { SCAN: 'สแกน QR', SELF: 'สแกนเอง', MANUAL: 'ค้นชื่อ' }
export const roleText = { ADMIN: 'แอดมิน', STAFF: 'เจ้าหน้าที่' }

export const msg = {
  saved: 'บันทึกสำเร็จ',
  networkError: 'เชื่อมต่อระบบไม่ได้',
  confirmVoid: 'ยกเลิกผลรางวัลนี้? (เช่น คนถูกไม่อยู่) แล้วสุ่มใหม่ได้',
  noEvent: 'ยังไม่ได้เลือกงาน'
}
