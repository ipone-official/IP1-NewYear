import { reactive } from 'vue'

const state = reactive({ show: false, text: '', color: 'success', timeout: 2500 })

export function useToast() {
  const show = (text, color = 'success', timeout = 2500) => Object.assign(state, { show: true, text, color, timeout })
  return {
    state,
    ok: t => show(t, 'success'),
    error: e => show(typeof e === 'string' ? e : e?.message || 'เกิดข้อผิดพลาด', 'error', 4000),
    info: t => show(t, 'info')
  }
}
