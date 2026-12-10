const pad = n => String(n).padStart(2, '0')

export function fmtDate(v) {
  if (!v) return '-'
  const d = new Date(v)
  return `${pad(d.getDate())}/${pad(d.getMonth() + 1)}/${d.getFullYear() + 543}`
}

export function fmtTime(v) {
  if (!v) return '-'
  const d = new Date(v)
  return `${pad(d.getHours())}:${pad(d.getMinutes())}`
}

export function fmtDateTime(v) {
  return v ? `${fmtDate(v)} ${fmtTime(v)}` : '-'
}

export const fmtNum = n => (n ?? 0).toLocaleString('th-TH')

export function pct(a, b) {
  return b ? Math.round((a / b) * 100) : 0
}

export const thMonths = ['มกราคม', 'กุมภาพันธ์', 'มีนาคม', 'เมษายน', 'พฤษภาคม', 'มิถุนายน', 'กรกฎาคม', 'สิงหาคม', 'กันยายน', 'ตุลาคม', 'พฤศจิกายน', 'ธันวาคม']
export const thWeekdays = ['อาทิตย์', 'จันทร์', 'อังคาร', 'พุธ', 'พฤหัสบดี', 'ศุกร์', 'เสาร์']

// แยกวันที่เป็นส่วน ๆ สำหรับแสดงแบบตั๋ว: { day, month, year (พ.ศ.), weekday, daysLeft }
export function dateParts(v) {
  if (!v) return null
  const [y, m, d] = String(v).slice(0, 10).split('-').map(Number)
  const dt = new Date(y, m - 1, d)
  const today = new Date(); today.setHours(0, 0, 0, 0)
  return { day: d, month: thMonths[m - 1], year: y + 543, weekday: thWeekdays[dt.getDay()], daysLeft: Math.round((dt - today) / 86400000) }
}

// "รหัส · แผนก" ตัดแผนกออกถ้าไม่มี (HR ไม่บังคับกรอกแผนกแล้ว)
export const codeDept = (code, dept) => (dept ? `${code} · ${dept}` : code || '')

// ตัวอักษรแรกของชื่อสำหรับวงกลมรูปโปรไฟล์ (ข้ามคำนำหน้า และสระหน้า เ แ โ ใ ไ)
export const initial = n => (n || '?').trim().replace(/^(นาย|นางสาว|นาง|น\.ส\.|Mr\.?|Mrs\.?|Ms\.?|Miss)\s*/i, '').replace(/^[เแโใไ]/, '').charAt(0).toUpperCase()
