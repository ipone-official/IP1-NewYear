import http from './http'

// รวม service ทุกโมดูล (ชื่อตรงกับ Controller ฝั่ง backend)
export const authService = {
  config: () => http.get('/api/auth/config'),
  login: body => http.post('/api/auth/login', body),
  link: token => http.post('/api/auth/link', { token }),
  dev: username => http.post('/api/auth/dev', { username })
}

export const meService = {
  get: () => http.get('/api/me'),
  selfCheckin: token => http.post('/api/me/checkin', { token }),
  giftSpin: eventId => http.post('/api/me/gift-spin', { eventId })
}

export const eventService = {
  list: () => http.get('/api/events'),
  get: id => http.get(`/api/events/${id}`),
  create: body => http.post('/api/events', body),
  update: (id, body) => http.put(`/api/events/${id}`, body),
  dashboard: id => http.get(`/api/events/${id}/dashboard`),
  winners: id => http.get(`/api/events/${id}/winners`),
  qr: id => http.get(`/api/events/${id}/qr`)
}

export const employeeService = {
  list: params => http.get('/api/employees', { params }),
  create: body => http.post('/api/employees', body),
  update: (empCode, body) => http.put(`/api/employees/${empCode}`, body),
  saveSites: items => http.put('/api/employees/sites', items),
  import: rows => http.post('/api/employees/import', rows),
  link: empCode => http.get(`/api/employees/${empCode}/link`),
  sendLinks: body => http.post('/api/employees/send-links', body)
}

export const checkinService = {
  scan: (eventId, code, kiosk = false) => http.post('/api/checkin/scan', { eventId, code, kiosk }),
  manual: (eventId, empCode) => http.post('/api/checkin/manual', { eventId, empCode }),
  cancel: (eventId, empCode) => http.delete(`/api/checkin/${eventId}/${empCode}`)
}

export const prizeService = {
  list: (eventId, prizeType) => http.get(`/api/events/${eventId}/prizes`, { params: { prizeType } }),
  create: (eventId, body) => http.post(`/api/events/${eventId}/prizes`, body),
  update: (eventId, id, body) => http.put(`/api/events/${eventId}/prizes/${id}`, body),
  remove: (eventId, id) => http.delete(`/api/events/${eventId}/prizes/${id}`)
}

export const drawService = {
  list: (eventId, params) => http.get(`/api/events/${eventId}/draws`, { params }),
  draw: (eventId, body) => http.post(`/api/events/${eventId}/draws`, body),
  pool: eventId => http.get(`/api/events/${eventId}/draws/pool`),
  void: (eventId, drawId, reason) => http.post(`/api/events/${eventId}/draws/${drawId}/void`, { reason }),
  claim: (eventId, drawId) => http.post(`/api/events/${eventId}/draws/${drawId}/claim`),
  claimScan: (eventId, code) => http.post(`/api/events/${eventId}/draws/claim-scan`, { code }),
  giftBackfill: eventId => http.post(`/api/events/${eventId}/draws/gift-backfill`),
  manualCheck: (eventId, body) => http.post(`/api/events/${eventId}/draws/manual/check`, body),
  manualSave: (eventId, body) => http.post(`/api/events/${eventId}/draws/manual`, body)
}

export const adminService = {
  users: () => http.get('/api/users'),
  saveUser: body => http.put('/api/users', body),
  deleteUser: userName => http.delete(`/api/users/${encodeURIComponent(userName)}`),
  createAccount: body => http.post('/api/accounts', body),
  setPassword: (userName, password) => http.put(`/api/accounts/${encodeURIComponent(userName)}/password`, { password }),
  audit: params => http.get('/api/audit', { params }),
  async download(path, filename) {
    const res = await http.get(path, { responseType: 'blob' })
    const url = URL.createObjectURL(res.data)
    const a = document.createElement('a')
    a.href = url
    a.download = filename
    a.click()
    URL.revokeObjectURL(url)
  }
}

export const mailService = {
  start: (site, channel = 'EMAIL') => http.post('/api/mail-batches', { site, channel }),
  latest: (site, channel = 'EMAIL') => http.get('/api/mail-batches/latest', { params: { site, channel } }),
  smsPreview: () => http.get('/api/sms/preview'),
  act: (batchId, action) => http.post(`/api/mail-batches/${batchId}/${action}`)
}
