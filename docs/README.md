# ระบบลงทะเบียนงานปีใหม่ (IP1_NEWYEAR)

ASP.NET Core 8 + SignalR + Dapper/Stored Procedure (SQL Server 192.168.10.188, DB `IP1_NEWYEAR`) + Vue 3 + Vuetify

## โครงสร้าง
```
database/   tables/ procedures/ seed/  + deploy.ps1 (รันซ้ำได้)
backend/    NewYear.Api (Controllers, SignalR hub, wwwroot = หน้าเว็บที่ build แล้ว)
            NewYear.Core (DTO, Service, กติกา)  NewYear.Infrastructure (SqlExecutor, Repository, AD/LDAP, JWT, QR token, ส่งเมลผ่าน Microsoft Graph)
frontend/   Vue 3 (Vite) build ออกไปที่ frontend/dist
```

## รันบนเครื่องพัฒนา
```powershell
cd backend; dotnet run --project src/NewYear.Api        # http://localhost:5000  (API docs: /scalar/v1)
cd frontend; npm install; npm run dev                    # http://localhost:5173  (proxy /api, /hubs ไป :5000)
```
`appsettings.Development.json` มี connection string และเปิด `App:DevLogin` (ปุ่ม login ทดสอบโดยไม่ใช้รหัสผ่าน ใช้ได้เฉพาะ Development)

## Deploy (IIS)
1. `database\deploy.ps1 -ConnectionString "..."` (ครั้งแรกสร้าง DB ก่อน: `CREATE DATABASE IP1_NEWYEAR`) รันซ้ำได้ทุกครั้งที่อัปเดต
2. `cd frontend; npm run build` (ได้ไฟล์ใน `frontend/dist` คัดลอกทั้งหมดไปที่แอป IIS `/Web-HappyNewYear` ซึ่งมี `web.config` สำหรับ URL Rewrite มาให้แล้ว ต้องติดตั้ง IIS URL Rewrite module) หน้าเว็บอยู่ `/Web-HappyNewYear/` (`VITE_BASE`) และเรียก API ที่ `/ApiNewYear` (`VITE_API_URL`) ตาม `frontend/.env.production` ถ้าย้ายที่ติดตั้งต้องแก้ค่านี้แล้ว build ใหม่ · ทดสอบกับ API เครื่องตัวเอง (http://localhost:5000) ใช้ `npm run build:local`
3. `cd backend; dotnet publish src/NewYear.Api -c Release -o publish` แล้วเอา `publish` ขึ้น IIS (ต้องมี .NET 8 Hosting Bundle)
4. ใส่ค่าจริงใน `appsettings.Production.json` บนเครื่อง server (ไฟล์นี้ไม่อยู่ใน git):
   - `ConnectionStrings:Default` (แนะนำ login เฉพาะแอป ไม่ใช้ sa)
   - `Jwt:Key`, `Qr:Secret` สุ่มยาว 64 ตัวขึ้นไป (ห้ามใช้ค่าเดียวกับเครื่อง dev) ถ้าเปลี่ยน `Qr:Secret` ภายหลัง ลิงก์/QR ที่ส่งไปแล้วจะใช้ไม่ได้
   - `App:PublicUrl` = URL จริง รวมโฟลเดอร์ เช่น `https://portal.ip-one.com/Web-HappyNewYear` (ที่อยู่หน้าเว็บ ใช้สร้างลิงก์ในอีเมลและ QR หน้างาน)
   - `App:DevLogin` = `false`
   - `Graph:TenantId`, `Graph:ClientId`, `Graph:ClientSecret` (แอปใน Entra ID ที่มีสิทธิ์ Application `Mail.Send`)
   - `Graph:From` = กล่องเมลผู้ส่งที่มีอยู่จริง (แนะนำกล่อง no-reply) · `Graph:FromName` = ชื่อที่แสดงของผู้ส่ง เช่น `HR Happy New Year` · `Graph:PerMinute` ค่าเริ่มต้น 28 (โควตา Exchange Online ~30/นาที)
5. Application Pool: **Start Mode = AlwaysRunning** และ **Idle Time-out = 0** (งานส่งอีเมลเบื้องหลังจะได้ไม่หยุดเมื่อไม่มีคนเปิดเว็บ คิวอยู่ใน DB ไม่หาย)
6. **ต้องเปิด HTTPS** ไม่งั้นมือถือเปิดกล้องสแกน QR ไม่ได้ และติดตั้งเป็นแอป/เปิดบัตรตอนออฟไลน์ไม่ได้
7. IIS ต้องติดตั้ง/เปิด **WebSocket Protocol** (Windows Features) สำหรับจอเรียลไทม์
8. หลังขึ้นระบบ: เปิด `/me` บนมือถือ Android และ iPhone ลอง "เพิ่มไปยังหน้าจอโฮม" ปิดเน็ตแล้วเปิดบัตร และให้เจ้าหน้าที่สแกน

## เตรียมก่อนวันงาน
1. หลังบ้าน > พนักงาน > "ดึงรายชื่อล่าสุดจาก AD"
2. หลังบ้าน > แยกฝั่งตามแผนก > "เติมค่าแนะนำ" ตรวจ แล้วบันทึก (166 แผนก) แก้รายคนที่หน้าพนักงาน
3. หลังบ้าน > งาน > ใส่วันที่ สถานที่
4. หลังบ้าน > ตั้งค่ารางวัล > ของขวัญชุด A/B (จำนวน), รางวัลจับฉลาก, รางวัลใหญ่
5. หลังบ้าน > สิทธิ์ผู้ใช้ > เพิ่มเจ้าหน้าที่ (ชื่อ AD) เป็น STAFF
6. ส่งลิงก์ส่วนตัวทางอีเมล: หน้าพนักงาน > "ส่งลิงก์ทางอีเมล" (ทยอยส่ง ~28 ฉบับ/นาที ดูความคืบหน้าและส่งซ้ำคนที่ล้มเหลวได้ที่หน้าเดียวกัน) หรือให้พนักงาน login AD เอง
7. วันงาน: งาน > "เปิดลงทะเบียน" แล้วเปิดจอ QR เช็คอิน / จอยอดคนเข้างาน / จอสุ่มรางวัล

## กติกาที่ระบบใช้
- เช็คอินได้เฉพาะงานตามฝั่งของตัวเอง (ค่ารายคน > ค่าแผนก) และงานต้องอยู่สถานะ "เปิดลงทะเบียน"
- ของขวัญชุด A/B สุ่มให้อัตโนมัติตอนเช็คอิน ถ่วงตามจำนวนที่เหลือ 1 คน 1 ชุด
- จับฉลาก: 1 คนถูกได้ครั้งเดียวต่องาน · รางวัลใหญ่: ถูกได้แม้เคยถูกจับฉลาก (1 คน 1 รางวัลใหญ่)
- คนที่ถูกยกเลิกผลเพราะไม่อยู่ จะไม่ถูกสุ่มซ้ำในงานนั้น
- QR ทุกแบบเซ็นด้วย HMAC ปลอมไม่ได้ · QR หน้างานเปลี่ยนทุก 30 วินาที
- รับของแล้วสแกนซ้ำจะแจ้ง "รับไปแล้วเมื่อ ... โดย ..."
- ทุกการกระทำสำคัญบันทึกใน T_AuditLog (หน้าประวัติการทำงาน)
