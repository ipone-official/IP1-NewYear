-- Event (งาน) : SQL Server 2016 ไม่มี CREATE OR ALTER จึงใช้ DROP + CREATE

IF OBJECT_ID('dbo.sp_get_Event','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_Event;
GO
CREATE PROCEDURE dbo.sp_get_Event
    @EventId int = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT EventId, EventCode, EventName, Site, EventYear, EventDate, Venue, Status
    FROM dbo.M_Event
    WHERE IsActive = 1 AND (@EventId IS NULL OR EventId = @EventId)
    ORDER BY EventYear DESC, EventDate, EventId;
END
GO

IF OBJECT_ID('dbo.sp_create_Event','P') IS NOT NULL DROP PROCEDURE dbo.sp_create_Event;
GO
CREATE PROCEDURE dbo.sp_create_Event
    @EventCode nvarchar(20),
    @EventName nvarchar(200),
    @Site      nvarchar(10),
    @EventYear int,
    @EventDate date = NULL,
    @Venue     nvarchar(200) = NULL,
    @Status    nvarchar(10) = N'DRAFT',
    @CreatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @Site NOT IN (N'FAC', N'HQ') THROW 50001, N'ฝั่งของงานต้องเป็น FAC หรือ HQ', 1;
    IF @Status NOT IN (N'DRAFT', N'OPEN', N'CLOSED') THROW 50001, N'สถานะงานไม่ถูกต้อง', 1;
    IF EXISTS (SELECT 1 FROM dbo.M_Event WHERE EventCode = @EventCode) THROW 50001, N'รหัสงานนี้มีอยู่แล้ว', 1;

    BEGIN TRY
        BEGIN TRAN;
        INSERT INTO dbo.M_Event (EventCode, EventName, Site, EventYear, EventDate, Venue, Status, CreatedBy)
        VALUES (@EventCode, @EventName, @Site, @EventYear, @EventDate, @Venue, @Status, @CreatedBy);
        DECLARE @EventId int = SCOPE_IDENTITY();
        INSERT INTO dbo.T_AuditLog (EventId, Action, RefKey, Detail, ActionBy)
        VALUES (@EventId, N'EVENT_CREATE', @EventCode, @EventName, @CreatedBy);
        COMMIT;
        SELECT @EventId AS EventId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

IF OBJECT_ID('dbo.sp_update_Event','P') IS NOT NULL DROP PROCEDURE dbo.sp_update_Event;
GO
CREATE PROCEDURE dbo.sp_update_Event
    @EventId   int,
    @EventName nvarchar(200),
    @Site      nvarchar(10),
    @EventYear int,
    @EventDate date = NULL,
    @Venue     nvarchar(200) = NULL,
    @Status    nvarchar(10),
    @UpdatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    IF @Site NOT IN (N'FAC', N'HQ') THROW 50001, N'ฝั่งของงานต้องเป็น FAC หรือ HQ', 1;
    IF @Status NOT IN (N'DRAFT', N'OPEN', N'CLOSED') THROW 50001, N'สถานะงานไม่ถูกต้อง', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.M_Event WHERE EventId = @EventId AND IsActive = 1) THROW 50004, N'ไม่พบงาน', 1;
    IF EXISTS (SELECT 1 FROM dbo.M_Event WHERE EventId = @EventId AND Site <> @Site)
       AND EXISTS (SELECT 1 FROM dbo.T_Checkin WHERE EventId = @EventId AND IsActive = 1)
        THROW 50001, N'มีคนเช็คอินแล้ว เปลี่ยนฝั่งของงานไม่ได้', 1;

    BEGIN TRY
        BEGIN TRAN;
        UPDATE dbo.M_Event
        SET EventName = @EventName, Site = @Site, EventYear = @EventYear, EventDate = @EventDate,
            Venue = @Venue, Status = @Status, UpdatedBy = @UpdatedBy, UpdatedAt = SYSDATETIME()
        WHERE EventId = @EventId;
        INSERT INTO dbo.T_AuditLog (EventId, Action, RefKey, Detail, ActionBy)
        VALUES (@EventId, N'EVENT_UPDATE', CAST(@EventId AS nvarchar(20)), @Status, @UpdatedBy);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO
