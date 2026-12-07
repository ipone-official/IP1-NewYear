// อ่านไฟล์กำหนดฝั่งพนักงาน (.xlsx / .csv) -> [{ row, empCode, site, raw }]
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

// หาคอลัมน์จากหัวตาราง ถ้าไม่มีหัว: คอลัมน์แรก = รหัส, คอลัมน์ที่สอง = ฝั่ง
function findColumns(rows) {
  for (let r = 0; r < Math.min(rows.length, 5); r++) {
    const h = rows[r].map(x => clean(x).toLowerCase())
    const emp = h.findIndex(x => /รหัส|empcode|emp code|employee/.test(x))
    if (emp < 0) continue
    let site = h.findIndex(x => /กำหนดเอง|ตั้งใหม่|new site/.test(x))
    if (site < 0) site = h.findIndex(x => /ฝั่ง|ไปงาน|site/.test(x))
    if (site < 0) throw new Error('ไม่พบคอลัมน์ "ฝั่ง" ในไฟล์')
    return { start: r + 1, emp, site }
  }
  return { start: 0, emp: 0, site: 1 }
}

export async function readSiteFile(file) {
  const rows = await readRows(file)
  const { start, emp, site } = findColumns(rows)
  const out = []
  for (let i = start; i < rows.length; i++) {
    const empCode = normEmpCode(rows[i][emp])
    if (!empCode) continue
    const raw = clean(rows[i][site])
    out.push({ row: i + 1, empCode, raw, site: normSite(raw) })
  }
  return out
}
