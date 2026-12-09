# ไฟล์สำหรับ deploy ขึ้น IIS

- `web/` คัดลอกทั้งหมดไปที่แอป IIS `/Web-HappyNewYear` (ลบไฟล์เก่าก่อน เพราะชื่อไฟล์ใน assets เปลี่ยนทุกครั้ง)
- `api/` คัดลอกไปที่แอป IIS `/ApiNewYear` (หยุด Application Pool ก่อน แล้วค่อยเริ่มใหม่)
  - `appsettings.Production.json` ที่มีรหัสลับ **ไม่อยู่ใน git** ต้องมีอยู่บนเครื่อง server เอง (ห้ามลบตอนคัดลอกทับ)

สร้างใหม่: `cd frontend; npm run build` แล้วคัดลอก `frontend/dist` มาเป็น `web/`
และ `cd backend; dotnet publish src/NewYear.Api -c Release -o <โฟลเดอร์ชั่วคราว>` แล้วคัดลอกมาเป็น `api/` (ไม่เอา `wwwroot`, `*.pdb`, `appsettings.Development/Production.json`)
