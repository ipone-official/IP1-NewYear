import { defineStore } from 'pinia'
import { authService } from '@/services/api'
import { stopRealtime } from '@/services/realtime'

export const useAuthStore = defineStore('auth', {
  state: () => ({
    token: localStorage.getItem('ny_token'),
    user: JSON.parse(localStorage.getItem('ny_user') || 'null')
  }),
  getters: {
    isLoggedIn: s => !!s.token,
    roles: s => s.user?.roles || [],
    isAdmin() { return this.roles.includes('ADMIN') },
    isStaff() { return this.roles.includes('STAFF') },
    isEmployee() { return this.roles.includes('EMP') },
    home() { return this.isStaff ? '/admin' : '/me' }
  },
  actions: {
    set(res) {
      this.token = res.data.token
      this.user = res.data.user
      localStorage.setItem('ny_token', this.token)
      localStorage.setItem('ny_user', JSON.stringify(this.user))
    },
    async login(username, password) { this.set(await authService.login({ username, password })) },
    async loginLink(token) { this.set(await authService.link(token)) },
    async loginDev(username) { this.set(await authService.dev(username)) },
    logout() {
      stopRealtime()
      this.token = null
      this.user = null
      localStorage.removeItem('ny_token')
      localStorage.removeItem('ny_user')
      localStorage.removeItem('ny_me_cache')
    }
  }
})
