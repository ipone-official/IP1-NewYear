-- Employee (รายชื่อพนักงาน) + DeptSite / EmpSite (แยกฝั่ง)

IF OBJECT_ID('dbo.sp_sync_Employee','P') IS NOT NULL DROP PROCEDURE dbo.sp_sync_Employee;
GO
CREATE PROCEDURE dbo.sp_sync_Employee
    @UpdatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    -- ดึงเฉพาะรหัสพนักงาน 00xxxx (ตัด vendor) และตัดแถวซ้ำ (1 คนมีหลายบัญชี AD เลือกแถวที่มีอีเมล)
    SELECT EmpCode, FullName, SamAccount, Email, Company, Department
    INTO #src
    FROM (
        SELECT LTRIM(RTRIM(EmployeeId)) AS EmpCode,
               LTRIM(RTRIM(FullName))   AS FullName,
               SamAccount,
               NULLIF(LTRIM(RTRIM(Email)), N'')      AS Email,
               NULLIF(LTRIM(RTRIM(Company)), N'')    AS Company,
               NULLIF(LTRIM(RTRIM(Department)), N'') AS Department,
               ROW_NUMBER() OVER (PARTITION BY LTRIM(RTRIM(EmployeeId))
                                  ORDER BY CASE WHEN ISNULL(Email, N'') = N'' THEN 1 ELSE 0 END, SamAccount) AS rn
        FROM IP1PORTAL.dbo.M_UserAd WITH (NOLOCK)
        WHERE LTRIM(RTRIM(EmployeeId)) LIKE N'00[0-9][0-9][0-9][0-9]'
    ) s
    WHERE rn = 1;

    DECLARE @Inserted int, @Updated int, @Missing int;

    BEGIN TRY
        BEGIN TRAN;

        UPDATE e
        SET FullName = s.FullName, SamAccount = s.SamAccount, Email = s.Email, Company = s.Company,
            Department = s.Department, Source = N'AD', InSource = 1, SyncedAt = SYSDATETIME(),
            UpdatedBy = @UpdatedBy, UpdatedAt = SYSDATETIME()
        FROM dbo.M_Employee e
        JOIN #src s ON s.EmpCode = e.EmpCode;
        SET @Updated = @@ROWCOUNT;

        INSERT INTO dbo.M_Employee (EmpCode, FullName, SamAccount, Email, Company, Department, Source, InSource, SyncedAt, CreatedBy)
        SELECT s.EmpCode, s.FullName, s.SamAccount, s.Email, s.Company, s.Department, N'AD', 1, SYSDATETIME(), @UpdatedBy
        FROM #src s
        WHERE NOT EXISTS (SELECT 1 FROM dbo.M_Employee e WHERE e.EmpCode = s.EmpCode);
        SET @Inserted = @@ROWCOUNT;

        -- คนที่หายไปจาก AD (อาจลาออก) ทำเครื่องหมายไว้ ไม่ลบ ไม่ปิดเอง ให้แอดมินตัดสิน
        UPDATE e SET InSource = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSDATETIME()
        FROM dbo.M_Employee e
        WHERE e.Source = N'AD' AND e.InSource = 1
          AND NOT EXISTS (SELECT 1 FROM #src s WHERE s.EmpCode = e.EmpCode);
        SET @Missing = @@ROWCOUNT;

        INSERT INTO dbo.T_AuditLog (Action, Detail, ActionBy)
        VALUES (N'EMP_SYNC', CONCAT(N'insert=', @Inserted, N' update=', @Updated, N' missing=', @Missing), @UpdatedBy);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH

    SELECT (SELECT COUNT(*) FROM #src) AS SourceCount, @Inserted AS Inserted, @Updated AS Updated, @Missing AS Missing;
END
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
    SELECT v.EmpCode, v.FullName, v.SamAccount, v.Email, v.Company, v.Department, v.Source, v.InSource, v.IsActive,
           v.Site, v.SiteFrom, es.Note AS SiteNote,
           c.CheckinAt, c.Method AS CheckinMethod,
           COUNT(*) OVER() AS TotalRows
    FROM dbo.vw_EmployeeSite v
    LEFT JOIN dbo.M_EmpSite es ON es.EmpCode = v.EmpCode AND es.IsActive = 1
    LEFT JOIN dbo.T_Checkin c ON c.EventId = @EventId AND c.EmpCode = v.EmpCode AND c.IsActive = 1
    WHERE (@Keyword IS NULL OR v.EmpCode LIKE @Keyword + N'%' OR v.FullName LIKE N'%' + @Keyword + N'%' OR v.SamAccount LIKE @Keyword + N'%')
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
CREATE PROCEDURE dbo.sp_get_EmployeeLogin
    @SamAccount nvarchar(100) = NULL,
    @EmpCode    nvarchar(10)  = NULL
AS
BEGIN
    SET NOCOUNT ON;
    -- คนที่ไม่ได้อยู่ใน M_Employee แต่เป็นแอดมิน/staff ก็ login ได้ (ไม่มี EmpCode)
    SELECT TOP 1 x.EmpCode, x.FullName, x.SamAccount, x.Email, x.Department, x.Site, x.IsActive, x.Role
    FROM (
        SELECT v.EmpCode, v.FullName, v.SamAccount, v.Email, v.Department, v.Site, v.IsActive, u.Role, 1 AS Ord
        FROM dbo.vw_EmployeeSite v
        LEFT JOIN dbo.M_AppUser u ON u.UserName = v.SamAccount AND u.IsActive = 1
        WHERE (@SamAccount IS NOT NULL AND v.SamAccount = @SamAccount)
           OR (@EmpCode IS NOT NULL AND v.EmpCode = @EmpCode)
        UNION ALL
        SELECT NULL, u.UserName, u.UserName, NULL, NULL, NULL, CAST(1 AS bit), u.Role, 2
        FROM dbo.M_AppUser u
        WHERE u.IsActive = 1 AND @SamAccount IS NOT NULL AND u.UserName = @SamAccount
    ) x
    ORDER BY x.Ord, CASE WHEN x.IsActive = 1 THEN 0 ELSE 1 END;
END
GO

IF OBJECT_ID('dbo.sp_create_Employee','P') IS NOT NULL DROP PROCEDURE dbo.sp_create_Employee;
GO
CREATE PROCEDURE dbo.sp_create_Employee
    @EmpCode    nvarchar(10),
    @FullName   nvarchar(200),
    @Department nvarchar(200) = NULL,
    @Email      nvarchar(200) = NULL,
    @Site       nvarchar(10)  = NULL,
    @CreatedBy  nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF EXISTS (SELECT 1 FROM dbo.M_Employee WHERE EmpCode = @EmpCode) THROW 50001, N'รหัสนี้มีอยู่แล้ว', 1;
    IF @Site IS NOT NULL AND @Site NOT IN (N'FAC', N'HQ', N'NONE') THROW 50001, N'ฝั่งไม่ถูกต้อง', 1;
    BEGIN TRY
        BEGIN TRAN;
        INSERT INTO dbo.M_Employee (EmpCode, FullName, Email, Department, Source, InSource, CreatedBy)
        VALUES (@EmpCode, @FullName, NULLIF(@Email, N''), NULLIF(@Department, N''), N'MANUAL', 1, @CreatedBy);
        IF @Site IS NOT NULL
            INSERT INTO dbo.M_EmpSite (EmpCode, Site, Note, CreatedBy) VALUES (@EmpCode, @Site, N'เพิ่มเอง', @CreatedBy);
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
    @EmpCode   nvarchar(10),
    @IsActive  bit,
    @Site      nvarchar(10) = NULL,   -- NULL = ใช้ค่าของแผนก
    @Note      nvarchar(500) = NULL,
    @UpdatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF NOT EXISTS (SELECT 1 FROM dbo.M_Employee WHERE EmpCode = @EmpCode) THROW 50004, N'ไม่พบพนักงาน', 1;
    IF @Site IS NOT NULL AND @Site NOT IN (N'FAC', N'HQ', N'NONE') THROW 50001, N'ฝั่งไม่ถูกต้อง', 1;
    BEGIN TRY
        BEGIN TRAN;
        UPDATE dbo.M_Employee SET IsActive = @IsActive, UpdatedBy = @UpdatedBy, UpdatedAt = SYSDATETIME()
        WHERE EmpCode = @EmpCode;

        IF @Site IS NULL
            DELETE FROM dbo.M_EmpSite WHERE EmpCode = @EmpCode;
        ELSE IF EXISTS (SELECT 1 FROM dbo.M_EmpSite WHERE EmpCode = @EmpCode)
            UPDATE dbo.M_EmpSite SET Site = @Site, Note = @Note, IsActive = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSDATETIME()
            WHERE EmpCode = @EmpCode;
        ELSE
            INSERT INTO dbo.M_EmpSite (EmpCode, Site, Note, CreatedBy) VALUES (@EmpCode, @Site, @Note, @UpdatedBy);

        INSERT INTO dbo.T_AuditLog (Action, RefKey, Detail, ActionBy)
        VALUES (N'EMP_UPDATE', @EmpCode, CONCAT(N'active=', @IsActive, N' site=', ISNULL(@Site, N'(แผนก)')), @UpdatedBy);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

IF OBJECT_ID('dbo.sp_update_EmpSite','P') IS NOT NULL DROP PROCEDURE dbo.sp_update_EmpSite;
GO
-- กำหนดฝั่งรายคนทีละหลายคน (เลือกหลายคน / import ไฟล์)
-- site: FAC / HQ / NONE = กำหนดเอง, DEPT = กลับไปใช้ค่าของแผนก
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

    IF EXISTS (SELECT 1 FROM #in WHERE Site IS NULL OR Site NOT IN (N'FAC', N'HQ', N'NONE', N'DEPT'))
        THROW 50001, N'ฝั่งไม่ถูกต้อง (ใช้ FAC, HQ, NONE หรือ DEPT)', 1;

    SELECT i.EmpCode INTO #missing FROM #in i
    WHERE NOT EXISTS (SELECT 1 FROM dbo.M_Employee e WHERE e.EmpCode = i.EmpCode);
    DELETE i FROM #in i JOIN #missing m ON m.EmpCode = i.EmpCode;

    BEGIN TRY
        BEGIN TRAN;
        DELETE es FROM dbo.M_EmpSite es JOIN #in i ON i.EmpCode = es.EmpCode WHERE i.Site = N'DEPT';

        UPDATE es SET Site = i.Site, IsActive = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSDATETIME()
        FROM dbo.M_EmpSite es JOIN #in i ON i.EmpCode = es.EmpCode
        WHERE i.Site <> N'DEPT';

        INSERT INTO dbo.M_EmpSite (EmpCode, Site, CreatedBy)
        SELECT i.EmpCode, i.Site, @UpdatedBy FROM #in i
        WHERE i.Site <> N'DEPT' AND NOT EXISTS (SELECT 1 FROM dbo.M_EmpSite es WHERE es.EmpCode = i.EmpCode);

        INSERT INTO dbo.T_AuditLog (Action, Detail, ActionBy)
        VALUES (N'EMP_SITE', CONCAT(N'rows=', (SELECT COUNT(*) FROM #in),
                                    N' FAC=', (SELECT COUNT(*) FROM #in WHERE Site = N'FAC'),
                                    N' HQ=', (SELECT COUNT(*) FROM #in WHERE Site = N'HQ'),
                                    N' NONE=', (SELECT COUNT(*) FROM #in WHERE Site = N'NONE'),
                                    N' DEPT=', (SELECT COUNT(*) FROM #in WHERE Site = N'DEPT')), @UpdatedBy);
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

IF OBJECT_ID('dbo.sp_get_DeptSite','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_DeptSite;
GO
CREATE PROCEDURE dbo.sp_get_DeptSite
AS
BEGIN
    SET NOCOUNT ON;
    SELECT d.Department, d.EmpCount, d.OverrideCount, ds.Site,
           CASE
               WHEN d.Department LIKE N'%-BP-%' THEN N'FAC'
               WHEN d.Department LIKE N'%-HO-NDN-%' THEN NULL
               WHEN d.Department LIKE N'%-HO-%' THEN N'HQ'
               WHEN UNICODE(LEFT(d.Department, 1)) BETWEEN 3584 AND 3711 THEN N'FAC'   -- ชื่อแผนกภาษาไทย (สายผลิต)
               ELSE NULL
           END AS SuggestSite,
           ds.UpdatedBy, ISNULL(ds.UpdatedAt, ds.CreatedAt) AS UpdatedAt
    FROM (
        SELECT ISNULL(e.Department, N'') AS Department,
               COUNT(*) AS EmpCount,
               SUM(CASE WHEN es.EmpCode IS NOT NULL THEN 1 ELSE 0 END) AS OverrideCount
        FROM dbo.M_Employee e
        LEFT JOIN dbo.M_EmpSite es ON es.EmpCode = e.EmpCode AND es.IsActive = 1
        WHERE e.IsActive = 1
        GROUP BY ISNULL(e.Department, N'')
    ) d
    LEFT JOIN dbo.M_DeptSite ds ON ds.Department = d.Department AND ds.IsActive = 1
    ORDER BY CASE WHEN ds.Site IS NULL THEN 0 ELSE 1 END, d.EmpCount DESC, d.Department;
END
GO

IF OBJECT_ID('dbo.sp_update_DeptSite','P') IS NOT NULL DROP PROCEDURE dbo.sp_update_DeptSite;
GO
CREATE PROCEDURE dbo.sp_update_DeptSite
    @Json      nvarchar(max),   -- [{"department":"IP1-BP-PDD","site":"FAC"}, ...] site ว่าง = ล้างค่า
    @UpdatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SELECT ISNULL(department, N'') AS Department, NULLIF(site, N'') AS Site
    INTO #in
    FROM OPENJSON(@Json) WITH (department nvarchar(200) '$.department', site nvarchar(10) '$.site');

    IF EXISTS (SELECT 1 FROM #in WHERE Site IS NOT NULL AND Site NOT IN (N'FAC', N'HQ', N'NONE'))
        THROW 50001, N'ฝั่งไม่ถูกต้อง', 1;

    BEGIN TRY
        BEGIN TRAN;
        DELETE ds FROM dbo.M_DeptSite ds JOIN #in i ON i.Department = ds.Department WHERE i.Site IS NULL;

        UPDATE ds SET Site = i.Site, IsActive = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSDATETIME()
        FROM dbo.M_DeptSite ds JOIN #in i ON i.Department = ds.Department
        WHERE i.Site IS NOT NULL;

        INSERT INTO dbo.M_DeptSite (Department, Site, CreatedBy)
        SELECT i.Department, i.Site, @UpdatedBy FROM #in i
        WHERE i.Site IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.M_DeptSite ds WHERE ds.Department = i.Department);

        INSERT INTO dbo.T_AuditLog (Action, Detail, ActionBy)
        VALUES (N'DEPT_SITE', CONCAT(N'rows=', (SELECT COUNT(*) FROM #in)), @UpdatedBy);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
    SELECT COUNT(*) AS Affected FROM #in;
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
           c.CheckinAt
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
