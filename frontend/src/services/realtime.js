import * as signalR from '@microsoft/signalr'
import { apiBase } from './http'

// การเชื่อมต่อ SignalR ตัวเดียวทั้งแอป แล้วเข้ากลุ่มตามงาน
let conn = null
let starting = null
const groups = new Map() // eventId -> จำนวนหน้าที่ใช้อยู่
const handlers = new Set()

function build() {
  conn = new signalR.HubConnectionBuilder()
    .withUrl(`${apiBase}/hubs/event`, { accessTokenFactory: () => localStorage.getItem('ny_token') || '' })
    .withAutomaticReconnect([0, 1000, 3000, 5000, 10000, 15000, 30000])
    .configureLogging(signalR.LogLevel.Warning)
    .build()
  conn.on('update', m => handlers.forEach(h => h(m)))
  conn.onreconnected(() => {
    for (const id of groups.keys()) conn.invoke('Join', id)
    handlers.forEach(h => h({ type: 'reconnected' }))
  })
  conn.onclose(() => {
    conn = null
    starting = null
  })
}

async function ensure() {
  if (!conn) build()
  if (conn.state === signalR.HubConnectionState.Connected) return
  if (!starting) starting = conn.start().catch(e => { starting = null; throw e })
  await starting
}

export async function joinEvent(eventId) {
  groups.set(eventId, (groups.get(eventId) || 0) + 1)
  for (let i = 0; i < 5; i++) {
    try { await ensure(); await conn.invoke('Join', eventId); return } catch { await new Promise(r => setTimeout(r, 2000)) }
  }
}

export async function leaveEvent(eventId) {
  const n = (groups.get(eventId) || 1) - 1
  if (n > 0) return groups.set(eventId, n)
  groups.delete(eventId)
  if (conn?.state === signalR.HubConnectionState.Connected) await conn.invoke('Leave', eventId).catch(() => {})
}

export function onUpdate(fn) {
  handlers.add(fn)
  return () => handlers.delete(fn)
}

export function stopRealtime() {
  groups.clear()
  conn?.stop()
}
