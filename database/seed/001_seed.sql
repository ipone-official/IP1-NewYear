-- ข้อมูลตั้งต้น: งาน 2 งาน (สถานะ DRAFT ให้แอดมินแก้วันที่/สถานที่เอง) + แอดมินคนแรก

IF NOT EXISTS (SELECT 1 FROM dbo.M_Event WHERE EventCode = N'NY2027-FAC')
    INSERT INTO dbo.M_Event (EventCode, EventName, Site, EventYear, Status, CreatedBy)
    VALUES (N'NY2027-FAC', N'งานปีใหม่ 2570 - โรงงาน', N'FAC', 2027, N'DRAFT', N'system');

IF NOT EXISTS (SELECT 1 FROM dbo.M_Event WHERE EventCode = N'NY2027-HQ')
    INSERT INTO dbo.M_Event (EventCode, EventName, Site, EventYear, Status, CreatedBy)
    VALUES (N'NY2027-HQ', N'งานปีใหม่ 2570 - สำนักงานใหญ่', N'HQ', 2027, N'DRAFT', N'system');

-- แอดมินคนแรก (รหัสพนักงาน) ต้องมีชื่อในหน้าพนักงานด้วยถึงจะเข้าระบบได้
IF NOT EXISTS (SELECT 1 FROM dbo.M_AppUser WHERE UserName = N'003796')
    INSERT INTO dbo.M_AppUser (UserName, Role, CreatedBy) VALUES (N'003796', N'ADMIN', N'system');
GO
