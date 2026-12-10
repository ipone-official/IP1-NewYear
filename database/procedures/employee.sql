-- Employee (รายชื่อพนักงาน)  HR นำเข้าและจัดการเอง  ฝั่ง (FAC/HQ/NONE) อยู่ที่ M_Employee.Site
-- เลขบัตรประชาชนไม่เคยเข้ามาถึง SQL: API แปลงเป็น HMAC (CitizenHash) + 4 ตัวท้ายก่อนส่งมา

-- ของเดิมที่เลิกใช้ (ดึงจาก AD / ฝั่งตามแผนก)
IF OBJECT_ID('dbo.sp_sync_Employee','P') IS NOT NULL DROP PROCEDURE dbo.sp_sync_Employee;
IF OBJECT_ID('dbo.sp_get_DeptSite','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_DeptSite;
IF OBJECT_ID('dbo.sp_update_DeptSite','P') IS NOT NULL DROP PROCEDURE dbo.sp_update_DeptSite;
GO

IF OBJECT_ID('dbo.sp_get_Employee','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_Employee;
GO
CREATE PROCEDURE dbo.sp_get_Employee
    @Keyword    nvarchar(100) = NULL,
    @Site       nvarchar(10)  = NULL,   -- FAC / HQ / NONE / UNSET / NULL = ทั้งหมด
    @Department nvarchar(200) = NULL,
    @EventId    int = NULL,             -- ใส่เพื่อดูสถานะเช็คอินของงานนั้น
    @CheckedIn  bit = NULL,
    @IsActive   bit = NULL,
    @Page       int = 1,
    @PageSize   int = 50
AS
BEGIN
    SET NOCOUNT ON;
    SELECT v.EmpCode, v.FullName, v.Email, v.Phone, v.CitizenLast4, v.Department, v.Source, v.IsActive,
           v.Site, v.SiteFrom,
           c.CheckinAt, c.Method AS CheckinMethod,
           COUNT(*) OVER() AS TotalRows
    FROM dbo.vw_EmployeeSite v
    LEFT JOIN dbo.T_Checkin c ON c.EventId = @EventId AND c.EmpCode = v.EmpCode AND c.IsActive = 1
    WHERE (@Keyword IS NULL OR v.EmpCode LIKE @Keyword + N'%' OR v.FullName LIKE N'%' + @Keyword + N'%' OR v.Phone LIKE N'%' + @Keyword + N'%')
      AND (@Site IS NULL OR (@Site = N'UNSET' AND v.Site IS NULL) OR v.Site = @Site)
      AND (@Department IS NULL OR ISNULL(v.Department, N'') = @Department)
      AND (@CheckedIn IS NULL OR (@CheckedIn = 1 AND c.CheckinId IS NOT NULL) OR (@CheckedIn = 0 AND c.CheckinId IS NULL))
      AND (@IsActive IS NULL OR v.IsActive = @IsActive)
    ORDER BY v.EmpCode
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

IF OBJECT_ID('dbo.sp_get_EmployeeLogin','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_EmployeeLogin;
GO
-- ข้อมูลสำหรับตรวจรหัสผ่าน (API เทียบ CitizenHash / Phone เอง) + สิทธิ์แอดมิน/เจ้าหน้าที่
CREATE PROCEDURE dbo.sp_get_EmployeeLogin
    @EmpCode nvarchar(10)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT e.EmpCode, e.FullName, e.Email, e.Phone, e.Department, e.Site, e.IsActive, e.CitizenHash, u.Role
    FROM dbo.M_Employee e
    LEFT JOIN dbo.M_AppUser u ON u.UserName = e.EmpCode AND u.IsActive = 1
    WHERE e.EmpCode = @EmpCode;
END
GO

IF OBJECT_ID('dbo.sp_create_Employee','P') IS NOT NULL DROP PROCEDURE dbo.sp_create_Employee;
GO
CREATE PROCEDURE dbo.sp_create_Employee
    @EmpCode      nvarchar(10),
    @FullName     nvarchar(200),
    @Department   nvarchar(200) = NULL,
    @Email        nvarchar(200) = NULL,
    @Phone        nvarchar(20)  = NULL,
    @CitizenHash  varbinary(32) = NULL,
    @CitizenLast4 nvarchar(4)   = NULL,
    @Site         nvarchar(10)  = NULL,
    @CreatedBy    nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF EXISTS (SELECT 1 FROM dbo.M_Employee WHERE EmpCode = @EmpCode) THROW 50001, N'รหัสนี้มีอยู่แล้ว', 1;
    IF @Site IS NOT NULL AND @Site NOT IN (N'FAC', N'HQ', N'NONE') THROW 50001, N'ฝั่งไม่ถูกต้อง', 1;
    BEGIN TRY
        BEGIN TRAN;
        INSERT INTO dbo.M_Employee (EmpCode, FullName, Email, Phone, CitizenHash, CitizenLast4, Department, Site, Source, InSource, CreatedBy)
        VALUES (@EmpCode, @FullName, NULLIF(@Email, N''), NULLIF(@Phone, N''), @CitizenHash, NULLIF(@CitizenLast4, N''),
                NULLIF(@Department, N''), @Site, N'MANUAL', 1, @CreatedBy);
        INSERT INTO dbo.T_AuditLog (Action, RefKey, Detail, ActionBy) VALUES (N'EMP_CREATE', @EmpCode, @FullName, @CreatedBy);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

IF OBJECT_ID('dbo.sp_update_Employee','P') IS NOT NULL DROP PROCEDURE dbo.sp_update_Employee;
GO
CREATE PROCEDURE dbo.sp_update_Employee
    @EmpCode      nvarchar(10),
    @FullName     nvarchar(200),
    @Department   nvarchar(200) = NULL,
    @Email        nvarchar(200) = NULL,
    @Phone        nvarchar(20)  = NULL,
    @CitizenHash  varbinary(32) = NULL,  -- NULL = ไม่เปลี่ยนเลขบัตร
    @CitizenLast4 nvarchar(4)   = NULL,
    @Site         nvarchar(10)  = NULL,
    @IsActive     bit,
    @UpdatedBy    nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF NOT EXISTS (SELECT 1 FROM dbo.M_Employee WHERE EmpCode = @EmpCode) THROW 50004, N'ไม่พบพนักงาน', 1;
    IF @Site IS NOT NULL AND @Site NOT IN (N'FAC', N'HQ', N'NONE') THROW 50001, N'ฝั่งไม่ถูกต้อง', 1;
    BEGIN TRY
        BEGIN TRAN;
        UPDATE dbo.M_Employee
        SET FullName = @FullName, Department = NULLIF(@Department, N''), Email = NULLIF(@Email, N''), Phone = NULLIF(@Phone, N''),
            CitizenHash = ISNULL(@CitizenHash, CitizenHash),
            CitizenLast4 = CASE WHEN @CitizenHash IS NULL THEN CitizenLast4 ELSE NULLIF(@CitizenLast4, N'') END,
            Site = @Site, IsActive = @IsActive, UpdatedBy = @UpdatedBy, UpdatedAt = SYSDATETIME()
        WHERE EmpCode = @EmpCode;
        INSERT INTO dbo.T_AuditLog (Action, RefKey, Detail, ActionBy)
        VALUES (N'EMP_UPDATE', @EmpCode,
                CONCAT(N'active=', @IsActive, N' site=', ISNULL(@Site, N'-'), CASE WHEN @CitizenHash IS NULL THEN N'' ELSE N' citizen=changed' END),
                @UpdatedBy);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

IF OBJECT_ID('dbo.sp_import_Employee','P') IS NOT NULL DROP PROCEDURE dbo.sp_import_Employee;
GO
-- นำเข้าจากไฟล์ของ HR: มีรหัสอยู่แล้ว = อัปเดต, ยังไม่มี = เพิ่ม
-- ช่องที่ว่างในไฟล์ = คงค่าเดิมไว้ (ยกเว้นชื่อ ที่ต้องมีเสมอ)
CREATE PROCEDURE dbo.sp_import_Employee
    @Json      nvarchar(max),   -- [{"empCode","fullName","department","email","phone","citizenHash"(hex),"citizenLast4","site"}]
    @UpdatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT EmpCode, FullName, Department, Email, Phone, CitizenLast4, Site,
           CASE WHEN CitizenHex IS NULL THEN NULL ELSE CONVERT(varbinary(32), CitizenHex, 2) END AS CitizenHash
    INTO #in
    FROM (
        SELECT LTRIM(RTRIM(empCode)) AS EmpCode,
               NULLIF(LTRIM(RTRIM(fullName)), N'')     AS FullName,
               NULLIF(LTRIM(RTRIM(department)), N'')   AS Department,
               NULLIF(LTRIM(RTRIM(email)), N'')        AS Email,
               NULLIF(LTRIM(RTRIM(phone)), N'')        AS Phone,
               NULLIF(LTRIM(RTRIM(citizenHash)), N'')  AS CitizenHex,
               NULLIF(LTRIM(RTRIM(citizenLast4)), N'') AS CitizenLast4,
               NULLIF(UPPER(LTRIM(RTRIM(site))), N'')  AS Site,
               ROW_NUMBER() OVER (PARTITION BY LTRIM(RTRIM(empCode)) ORDER BY (SELECT NULL)) AS rn
        FROM OPENJSON(@Json) WITH (
            empCode nvarchar(10) '$.empCode', fullName nvarchar(200) '$.fullName', department nvarchar(200) '$.department',
            email nvarchar(200) '$.email', phone nvarchar(20) '$.phone', citizenHash nvarchar(64) '$.citizenHash',
            citizenLast4 nvarchar(4) '$.citizenLast4', site nvarchar(10) '$.site')
        WHERE NULLIF(LTRIM(RTRIM(empCode)), N'') IS NOT NULL
    ) x WHERE rn = 1;

    IF EXISTS (SELECT 1 FROM #in WHERE Site IS NOT NULL AND Site NOT IN (N'FAC', N'HQ', N'NONE'))
        THROW 50001, N'ฝั่งไม่ถูกต้อง (ใช้ FAC, HQ หรือ NONE)', 1;
    IF EXISTS (SELECT 1 FROM #in i WHERE i.FullName IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.M_Employee e WHERE e.EmpCode = i.EmpCode))
        THROW 50001, N'พนักงานใหม่ต้องมีชื่อ', 1;

    DECLARE @Inserted int, @Updated int;
    BEGIN TRY
        BEGIN TRAN;
        UPDATE e
        SET FullName = ISNULL(i.FullName, e.FullName), Department = ISNULL(i.Department, e.Department),
            Email = ISNULL(i.Email, e.Email), Phone = ISNULL(i.Phone, e.Phone),
            CitizenHash = ISNULL(i.CitizenHash, e.CitizenHash),
            CitizenLast4 = CASE WHEN i.CitizenHash IS NULL THEN e.CitizenLast4 ELSE i.CitizenLast4 END,
            Site = ISNULL(i.Site, e.Site), UpdatedBy = @UpdatedBy, UpdatedAt = SYSDATETIME()
        FROM dbo.M_Employee e JOIN #in i ON i.EmpCode = e.EmpCode;
        SET @Updated = @@ROWCOUNT;

        INSERT INTO dbo.M_Employee (EmpCode, FullName, Department, Email, Phone, CitizenHash, CitizenLast4, Site, Source, InSource, CreatedBy)
        SELECT i.EmpCode, i.FullName, i.Department, i.Email, i.Phone, i.CitizenHash, i.CitizenLast4, i.Site, N'IMPORT', 1, @UpdatedBy
        FROM #in i
        WHERE NOT EXISTS (SELECT 1 FROM dbo.M_Employee e WHERE e.EmpCode = i.EmpCode);
        SET @Inserted = @@ROWCOUNT;

        INSERT INTO dbo.T_AuditLog (Action, Detail, ActionBy)
        VALUES (N'EMP_IMPORT', CONCAT(N'insert=', @Inserted, N' update=', @Updated), @UpdatedBy);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH

    SELECT @Inserted AS Inserted, @Updated AS Updated;
END
GO

IF OBJECT_ID('dbo.sp_update_EmpSite','P') IS NOT NULL DROP PROCEDURE dbo.sp_update_EmpSite;
GO
-- กำหนดฝั่งหลายคนพร้อมกัน (เลือกจากตาราง)
CREATE PROCEDURE dbo.sp_update_EmpSite
    @Json      nvarchar(max),   -- [{"empCode":"003796","site":"FAC"}, ...]
    @UpdatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT EmpCode, Site
    INTO #in
    FROM (
        SELECT LTRIM(RTRIM(empCode)) AS EmpCode, UPPER(LTRIM(RTRIM(site))) AS Site,
               ROW_NUMBER() OVER (PARTITION BY LTRIM(RTRIM(empCode)) ORDER BY (SELECT NULL)) AS rn
        FROM OPENJSON(@Json) WITH (empCode nvarchar(10) '$.empCode', site nvarchar(10) '$.site')
        WHERE NULLIF(LTRIM(RTRIM(empCode)), N'') IS NOT NULL
    ) x WHERE rn = 1;

    IF EXISTS (SELECT 1 FROM #in WHERE Site IS NULL OR Site NOT IN (N'FAC', N'HQ', N'NONE'))
        THROW 50001, N'ฝั่งไม่ถูกต้อง (ใช้ FAC, HQ หรือ NONE)', 1;

    SELECT i.EmpCode INTO #missing FROM #in i
    WHERE NOT EXISTS (SELECT 1 FROM dbo.M_Employee e WHERE e.EmpCode = i.EmpCode);
    DELETE i FROM #in i JOIN #missing m ON m.EmpCode = i.EmpCode;

    BEGIN TRY
        BEGIN TRAN;
        UPDATE e SET Site = i.Site, UpdatedBy = @UpdatedBy, UpdatedAt = SYSDATETIME()
        FROM dbo.M_Employee e JOIN #in i ON i.EmpCode = e.EmpCode;

        INSERT INTO dbo.T_AuditLog (Action, Detail, ActionBy)
        VALUES (N'EMP_SITE', CONCAT(N'rows=', (SELECT COUNT(*) FROM #in),
                                    N' FAC=', (SELECT COUNT(*) FROM #in WHERE Site = N'FAC'),
                                    N' HQ=', (SELECT COUNT(*) FROM #in WHERE Site = N'HQ'),
                                    N' NONE=', (SELECT COUNT(*) FROM #in WHERE Site = N'NONE')), @UpdatedBy);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH

    SELECT (SELECT COUNT(*) FROM #in) AS Affected,
           (SELECT COUNT(*) FROM #missing) AS NotFound,
           STUFF((SELECT TOP 50 N', ' + EmpCode FROM #missing ORDER BY EmpCode FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 2, N'') AS NotFoundCodes;
END
GO

IF OBJECT_ID('dbo.sp_get_Me','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_Me;
GO
CREATE PROCEDURE dbo.sp_get_Me
    @EmpCode nvarchar(10)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT v.EmpCode, v.FullName, v.Department, v.Email, v.Site, v.IsActive,
           ev.EventId, ev.EventName, ev.EventDate, ev.Venue, ev.Status AS EventStatus,
           c.CheckinAt,
           CAST(CASE WHEN c.CheckinAt IS NOT NULL
                      AND NOT EXISTS (SELECT 1 FROM dbo.T_Draw d JOIN dbo.M_Prize p ON p.PrizeId = d.PrizeId
                                      WHERE d.EventId = ev.EventId AND d.EmpCode = v.EmpCode AND d.Status <> N'VOID' AND p.PrizeType = N'GIFT')
                      AND dbo.fn_GiftLeft(ev.EventId) > 0 THEN 1 ELSE 0 END AS bit) AS GiftRight
    FROM dbo.vw_EmployeeSite v
    OUTER APPLY (
        SELECT TOP 1 e.EventId, e.EventName, e.EventDate, e.Venue, e.Status
        FROM dbo.M_Event e
        WHERE e.IsActive = 1 AND e.Site = v.Site
        ORDER BY CASE e.Status WHEN N'OPEN' THEN 0 WHEN N'DRAFT' THEN 1 ELSE 2 END, e.EventYear DESC, e.EventId DESC
    ) ev
    LEFT JOIN dbo.T_Checkin c ON c.EventId = ev.EventId AND c.EmpCode = v.EmpCode AND c.IsActive = 1
    WHERE v.EmpCode = @EmpCode;
END
GO

-- ลิงก์สั้นของพนักงาน: ใช้รหัสเดิมถ้ายังเหลืออายุเกินครึ่ง ไม่งั้นบันทึกรหัสใหม่ที่ API สุ่มมา
IF OBJECT_ID('dbo.sp_create_ShortLink','P') IS NOT NULL DROP PROCEDURE dbo.sp_create_ShortLink;
GO
CREATE PROCEDURE dbo.sp_create_ShortLink
    @EmpCode   nvarchar(10),
    @Code      varchar(12),
    @ExpiresAt datetime2(0)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @half datetime2(0) = DATEADD(SECOND, DATEDIFF(SECOND, SYSDATETIME(), @ExpiresAt) / 2, SYSDATETIME());
    DECLARE @old varchar(12) = (SELECT TOP 1 Code FROM dbo.T_ShortLink WHERE EmpCode = @EmpCode AND ExpiresAt > @half ORDER BY ExpiresAt DESC);
    IF @old IS NOT NULL BEGIN SELECT @old AS Code; RETURN; END
    INSERT INTO dbo.T_ShortLink (Code, EmpCode, ExpiresAt) VALUES (@Code, @EmpCode, @ExpiresAt);
    SELECT @Code AS Code;
END
GO

IF OBJECT_ID('dbo.sp_get_ShortLink','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_ShortLink;
GO
CREATE PROCEDURE dbo.sp_get_ShortLink
    @Code varchar(12)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT EmpCode, ExpiresAt FROM dbo.T_ShortLink WHERE Code = @Code COLLATE Latin1_General_CS_AS;
END
GO
