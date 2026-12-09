-- AppUser (สิทธิ์แอดมิน/staff ผูกกับรหัสพนักงาน UserName = EmpCode) + AuditLog

IF OBJECT_ID('dbo.sp_get_AppUser','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_AppUser;
GO
CREATE PROCEDURE dbo.sp_get_AppUser
AS
BEGIN
    SET NOCOUNT ON;
    SELECT u.UserName, u.Role, e.EmpCode, e.FullName, e.Department, ISNULL(u.UpdatedAt, u.CreatedAt) AS UpdatedAt
    FROM dbo.M_AppUser u
    LEFT JOIN dbo.M_Employee e ON e.EmpCode = u.UserName
    WHERE u.IsActive = 1
    ORDER BY u.Role, u.UserName;
END
GO

IF OBJECT_ID('dbo.sp_update_AppUser','P') IS NOT NULL DROP PROCEDURE dbo.sp_update_AppUser;
GO
CREATE PROCEDURE dbo.sp_update_AppUser
    @UserName  nvarchar(100),
    @Role      nvarchar(10),
    @UpdatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    IF @Role NOT IN (N'ADMIN', N'STAFF') THROW 50001, N'สิทธิ์ต้องเป็น ADMIN หรือ STAFF', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.M_Employee WHERE EmpCode = @UserName) THROW 50004, N'ไม่พบรหัสพนักงานนี้ กรุณาเพิ่มในหน้าพนักงานก่อน', 1;
    IF @UserName = @UpdatedBy AND @Role <> N'ADMIN' THROW 50001, N'ลดสิทธิ์ของตัวเองไม่ได้', 1;
    IF EXISTS (SELECT 1 FROM dbo.M_AppUser WHERE UserName = @UserName)
        UPDATE dbo.M_AppUser SET Role = @Role, IsActive = 1, UpdatedBy = @UpdatedBy, UpdatedAt = SYSDATETIME() WHERE UserName = @UserName;
    ELSE
        INSERT INTO dbo.M_AppUser (UserName, Role, CreatedBy) VALUES (@UserName, @Role, @UpdatedBy);
    INSERT INTO dbo.T_AuditLog (Action, RefKey, Detail, ActionBy) VALUES (N'USER_SAVE', @UserName, @Role, @UpdatedBy);
END
GO

IF OBJECT_ID('dbo.sp_delete_AppUser','P') IS NOT NULL DROP PROCEDURE dbo.sp_delete_AppUser;
GO
CREATE PROCEDURE dbo.sp_delete_AppUser
    @UserName  nvarchar(100),
    @UpdatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    IF @UserName = @UpdatedBy THROW 50001, N'ลบสิทธิ์ของตัวเองไม่ได้', 1;
    UPDATE dbo.M_AppUser SET IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSDATETIME() WHERE UserName = @UserName;
    INSERT INTO dbo.T_AuditLog (Action, RefKey, ActionBy) VALUES (N'USER_DELETE', @UserName, @UpdatedBy);
END
GO

IF OBJECT_ID('dbo.sp_get_AuditLog','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_AuditLog;
GO
CREATE PROCEDURE dbo.sp_get_AuditLog
    @EventId  int = NULL,
    @Keyword  nvarchar(100) = NULL,
    @Page     int = 1,
    @PageSize int = 50
AS
BEGIN
    SET NOCOUNT ON;
    SELECT LogId, EventId, Action, RefKey, Detail, ActionBy, ActionAt, COUNT(*) OVER() AS TotalRows
    FROM dbo.T_AuditLog WITH (NOLOCK)
    WHERE (@EventId IS NULL OR EventId = @EventId)
      AND (@Keyword IS NULL OR Action LIKE @Keyword + N'%' OR RefKey LIKE @Keyword + N'%' OR ActionBy LIKE @Keyword + N'%')
    ORDER BY LogId DESC
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO
