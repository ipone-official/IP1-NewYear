import { defineStore } from 'pinia'
import { eventService } from '@/services/api'

// งานที่แอดมิน/staff กำลังดูแลอยู่ (จำไว้ในเครื่อง)
export const useEventStore = defineStore('event', {
  state: () => ({
    events: [],
    eventId: Number(localStorage.getItem('ny_event')) || null,
    loaded: false
  }),
  getters: {
    current: s => s.events.find(e => e.eventId === s.eventId) || null
  },
  actions: {
    async load(force = false) {
      if (this.loaded && !force) return
      this.events = (await eventService.list()).data
      this.loaded = true
      if (!this.current) {
        const open = this.events.find(e => e.status === 'OPEN')
        this.select((open || this.events[0])?.eventId ?? null)
      }
    },
    select(id) {
      this.eventId = id
      if (id) localStorage.setItem('ny_event', id)
    }
  }
})
