// หน้าต่างยืนยัน / ถามข้อความ (SweetAlert2) ตกแต่งให้เข้ากับธีม ดู theme/swal.css
import Swal from 'sweetalert2'
import 'sweetalert2/dist/sweetalert2.min.css'
import '@/theme/swal.css'

const CLS = {
  container: 'ny-swal',
  popup: 'ny-swal-popup',
  icon: 'ny-swal-icon',
  title: 'ny-swal-title',
  htmlContainer: 'ny-swal-text',
  input: 'ny-swal-input',
  validationMessage: 'ny-swal-valid',
  actions: 'ny-swal-actions',
  confirmButton: 'ny-swal-btn ok',
  cancelButton: 'ny-swal-btn cancel'
}

const base = Swal.mixin({
  buttonsStyling: false,
  reverseButtons: true,
  focusCancel: false,
  showClass: { popup: 'ny-swal-in' },
  hideClass: { popup: '' }, // ไม่ใส่อนิเมชันตอนปิด: ปิดทันที ไม่ค้างถ้าเบราว์เซอร์หยุดอนิเมชัน
  customClass: CLS
})


const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]))

// ถามยืนยัน: คืน true เมื่อกดยืนยัน
// danger = ปุ่มสีแดง (ลบ / ยกเลิก / ปิดงาน)
async function confirm({ title, text = '', detail = '', confirmText = 'ยืนยัน', cancelText = 'ไม่ใช่ตอนนี้', danger = false, icon } = {}) {
  const r = await base.fire({
    title,
    html: (text ? `<p>${esc(text)}</p>` : '') + (detail ? `<div class="ny-swal-detail">${esc(detail)}</div>` : ''),
    icon: icon || (danger ? 'warning' : 'question'),
    showCancelButton: true,
    confirmButtonText: confirmText,
    cancelButtonText: cancelText,
    customClass: { ...CLS, confirmButton: `ny-swal-btn ok${danger ? ' danger' : ''}` }
  })
  return r.isConfirmed
}

// ถามข้อความ 1 บรรทัด: คืนข้อความ หรือ null เมื่อกดยกเลิก
async function prompt({ title, text = '', detail = '', label = '', value = '', placeholder = '', confirmText = 'ตกลง', cancelText = 'ยกเลิก', required = 'กรุณากรอกข้อมูล', danger = false } = {}) {
  const r = await base.fire({
    title,
    html: (text ? `<p>${esc(text)}</p>` : '') + (detail ? `<div class="ny-swal-detail">${esc(detail)}</div>` : ''),
    icon: danger ? 'warning' : 'question',
    input: 'text',
    inputLabel: label,
    inputValue: value,
    inputPlaceholder: placeholder,
    showCancelButton: true,
    confirmButtonText: confirmText,
    cancelButtonText: cancelText,
    customClass: { ...CLS, confirmButton: `ny-swal-btn ok${danger ? ' danger' : ''}`, inputLabel: 'ny-swal-label' },
    inputValidator: v => (!v || !v.trim()) && required ? required : undefined
  })
  return r.isConfirmed ? r.value.trim() : null
}

// แจ้งผลสำคัญ (ปุ่มเดียว)
function alert({ title, text = '', icon = 'success', confirmText = 'ตกลง' } = {}) {
  return base.fire({ title, html: text ? `<p>${esc(text)}</p>` : '', icon, confirmButtonText: confirmText })
}

export const swal = { confirm, prompt, alert }
export function useSwal() { return swal }
