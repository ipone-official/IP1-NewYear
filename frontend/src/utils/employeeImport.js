// อ่านไฟล์รายชื่อพนักงานของ HR (.xlsx / .csv)
// -> [{ row, empCode, fullName, citizenId, phone, email, site, department, siteRaw }]
// หัวคอลัมน์ต้องตรงกับไฟล์ที่ API สร้าง (ExcelReports.EmployeeTemplate) แต่สลับลำดับได้
import { siteImportWords } from '@/messages/th'

const wordToSite = Object.fromEntries(
  Object.entries(siteImportWords).flatMap(([site, words]) => words.map(w => [w, site]))
)

const clean = v => String(v ?? '').replace(/^="?|"$/g, '').trim()

// รหัสพนักงานใน Excel มักโดนตัด 0 ข้างหน้า เช่น 3796 -> 003796
export function normEmpCode(v) {
  const s = clean(v)
  return /^\d{1,5}$/.test(s) ? s.padStart(6, '0') : s.toUpperCase()
}

// '' = ไม่เปลี่ยน, undefined = ค่าไม่ถูกต้อง
export function normSite(v) {
  const s = clean(v).toLowerCase().replace(/\s+/g, ' ')
  if (!s) return ''
  return wordToSite[s]
}

function parseCsv(text) {
  const rows = []
  let row = [], cell = '', q = false
  for (let i = 0; i < text.length; i++) {
    const c = text[i]
    if (q) {
      if (c === '"' && text[i + 1] === '"') { cell += '"'; i++ } else if (c === '"') q = false; else cell += c
    } else if (c === '"') q = true
    else if (c === ',' || c === '\t' || c === ';') { row.push(cell); cell = '' }
    else if (c === '\n' || c === '\r') {
      if (c === '\r' && text[i + 1] === '\n') i++
      row.push(cell); rows.push(row); row = []; cell = ''
    } else cell += c
  }
  if (cell || row.length) { row.push(cell); rows.push(row) }
  return rows.filter(r => r.some(x => String(x).trim()))
}

async function readRows(file) {
  if (/\.xlsx$/i.test(file.name)) {
    const { default: readXlsxFile } = await import('read-excel-file')
    return readXlsxFile(file)
  }
  if (/\.(csv|txt)$/i.test(file.name)) return parseCsv((await file.text()).replace(/^﻿/, ''))
  throw new Error('รองรับเฉพาะไฟล์ .xlsx และ .csv (ถ้าเป็น .xls ให้เปิดแล้ว Save As เป็น .xlsx ก่อน)')
}

const COLS = {
  empCode: /รหัสพนักงาน|^รหัส$|empcode|emp code|employee id/,
  fullName: /ชื่อ|name/,
  citizenId: /เลขบัตร|บัตรประชาชน|citizen|id card|national/,
  phone: /เบอร์|โทร|phone|mobile|tel/,
  email: /อีเมล|email|e-mail|mail/,
  site: /ฝั่ง|ไปงาน|site/,
  department: /แผนก|department|dept/
}

// หาแถวหัวตาราง (5 แถวแรก) ใช้คอลัมน์แรกที่ชื่อตรง
function findColumns(rows) {
  for (let r = 0; r < Math.min(rows.length, 5); r++) {
    const h = rows[r].map(x => clean(x).toLowerCase())
    if (h.findIndex(x => COLS.empCode.test(x)) < 0) continue
    const cols = {}
    for (const [k, re] of Object.entries(COLS)) cols[k] = h.findIndex(x => re.test(x) && !/4 ตัวท้าย/.test(x))
    if (cols.fullName === cols.empCode) cols.fullName = h.findIndex((x, i) => i !== cols.empCode && COLS.fullName.test(x))
    return { start: r + 1, cols }
  }
  throw new Error('ไม่พบหัวตาราง ต้องมีคอลัมน์ "รหัสพนักงาน" (ใช้ไฟล์ที่ดาวน์โหลดจากระบบได้เลย)')
}

export async function readEmployeeFile(file) {
  const rows = await readRows(file)
  const { start, cols } = findColumns(rows)
  const get = (row, k) => (cols[k] >= 0 ? clean(row[cols[k]]) : '')
  const out = []
  for (let i = start; i < rows.length; i++) {
    const empCode = normEmpCode(rows[i][cols.empCode])
    if (!empCode) continue
    const siteRaw = get(rows[i], 'site')
    out.push({
      row: i + 1, empCode,
      fullName: get(rows[i], 'fullName'),
      citizenId: get(rows[i], 'citizenId').replace(/\D/g, ''),
      phone: get(rows[i], 'phone'),
      email: get(rows[i], 'email'),
      department: get(rows[i], 'department'),
      siteRaw, site: normSite(siteRaw)
    })
  }
  return out
}

// ตรวจหลักสุดท้ายของเลขบัตรประชาชน (mod 11) แบบเดียวกับฝั่ง API
export function isCitizenId(d) {
  if (!/^\d{13}$/.test(d)) return false
  const sum = [...d.slice(0, 12)].reduce((s, c, i) => s + Number(c) * (13 - i), 0)
  return (11 - sum % 11) % 10 === Number(d[12])
}
