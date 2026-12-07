import axios from 'axios'
import router from '@/router'
import { msg } from '@/messages/th'

// ที่อยู่ API (ไม่มี / ท้าย) ว่างไว้ = อยู่โฟลเดอร์เดียวกับหน้าเว็บ
export const apiBase = (import.meta.env.VITE_API_URL || import.meta.env.BASE_URL).replace(/\/$/, '')

const http = axios.create({ baseURL: apiBase, timeout: 30000 })

http.interceptors.request.use(cfg => {
  const token = localStorage.getItem('ny_token')
  if (token) cfg.headers.Authorization = `Bearer ${token}`
  return cfg
})

http.interceptors.response.use(
  res => (res.config.responseType === 'blob' ? res : res.data),
  err => {
    if (err.response?.status === 401 && !err.config.url.startsWith('/api/auth/')) {
      localStorage.removeItem('ny_token')
      localStorage.removeItem('ny_user')
      localStorage.removeItem('ny_me_cache')
      router.push({ path: '/login', query: { r: router.currentRoute.value.fullPath } })
    }
    return Promise.reject(err.response?.data ?? { success: false, message: msg.networkError })
  }
)

export default http
