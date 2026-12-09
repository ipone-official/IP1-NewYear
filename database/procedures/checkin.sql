-- Checkin (เช็คอิน) + สิทธิ์สุ่มของขวัญชุด A/B (พนักงานกดสุ่มเองหลังเช็คอิน)

-- จำนวนของขวัญชุด A/B ที่ยังเหลือให้สุ่มในงานนี้
IF OBJECT_ID('dbo.fn_GiftLeft','FN') IS NOT NULL DROP FUNCTION dbo.fn_GiftLeft;
GO
CREATE FUNCTION dbo.fn_GiftLeft (@EventId int) RETURNS int
AS
BEGIN
    RETURN ISNULL((
        SELECT SUM(CASE WHEN x.Remain > 0 THEN x.Remain ELSE 0 END)
        FROM (SELECT p.Qty - (SELECT COUNT(*) FROM dbo.T_Draw d WHERE d.PrizeId = p.PrizeId AND d.Status <> N'VOID') AS Remain
              FROM dbo.M_Prize p WHERE p.EventId = @EventId AND p.PrizeType = N'GIFT' AND p.IsActive = 1) x), 0);
END
GO

-- ภายใน: สุ่มชุดของขวัญให้ 1 คน ถ่วงน้ำหนักตามจำนวนที่เหลือของแต่ละชุด (เรียกภายใน transaction)
IF OBJECT_ID('dbo.sp_create_DrawGiftOne','P') IS NOT NULL DROP PROCEDURE dbo.sp_create_DrawGiftOne;
GO
CREATE PROCEDURE dbo.sp_create_DrawGiftOne
    @EventId   int,
    @EmpCode   nvarchar(10),
    @CreatedBy nvarchar(50),
    @GiftName  nvarchar(200) OUTPUT,
    @Assigned  bit = 0 OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @Assigned = 0;
    SET @GiftName = NULL;

    SELECT TOP 1 @GiftName = p.PrizeName
    FROM dbo.T_Draw d JOIN dbo.M_Prize p ON p.PrizeId = d.PrizeId
    WHERE d.EventId = @EventId AND d.EmpCode = @EmpCode AND d.Status <> N'VOID' AND p.PrizeType = N'GIFT';
    IF @GiftName IS NOT NULL RETURN;

    DECLARE @lockName nvarchar(50) = CONCAT(N'ny_gift_', @EventId);
    EXEC sp_getapplock @Resource = @lockName, @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;

    DECLARE @r TABLE (PrizeId int, PrizeName nvarchar(200), Remain int, CumRemain int);
    INSERT INTO @r (PrizeId, PrizeName, Remain, CumRemain)
    SELECT x.PrizeId, x.PrizeName, x.Remain, SUM(x.Remain) OVER (ORDER BY x.SortOrder, x.PrizeId ROWS UNBOUNDED PRECEDING)
    FROM (
        SELECT p.PrizeId, p.PrizeName, p.SortOrder,
               p.Qty - (SELECT COUNT(*) FROM dbo.T_Draw d WHERE d.PrizeId = p.PrizeId AND d.Status <> N'VOID') AS Remain
        FROM dbo.M_Prize p
        WHERE p.EventId = @EventId AND p.PrizeType = N'GIFT' AND p.IsActive = 1
    ) x
    WHERE x.Remain > 0;

    DECLARE @total int = (SELECT MAX(CumRemain) FROM @r);
    IF ISNULL(@total, 0) = 0 RETURN;   -- ยังไม่ได้ตั้งชุดของขวัญ หรือหมดแล้ว

    DECLARE @pick int = ABS(CHECKSUM(NEWID())) % @total;   -- 0 .. total-1
    DECLARE @PrizeId int;
    SELECT TOP 1 @PrizeId = PrizeId, @GiftName = PrizeName FROM @r WHERE CumRemain > @pick ORDER BY CumRemain;

    INSERT INTO dbo.T_Draw (EventId, PrizeId, EmpCode, BatchNo, Status, DrawnAt, CreatedBy)
    VALUES (@EventId, @PrizeId, @EmpCode, 0, N'WON', SYSDATETIME(), @CreatedBy);
    SET @Assigned = 1;
END
GO

IF OBJECT_ID('dbo.sp_create_Checkin','P') IS NOT NULL DROP PROCEDURE dbo.sp_create_Checkin;
GO
CREATE PROCEDURE dbo.sp_create_Checkin
    @EventId   int,
    @EmpCode   nvarchar(10),
    @Method    nvarchar(10),    -- SCAN / SELF / MANUAL
    @CreatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EventSite nvarchar(10), @EventStatus nvarchar(10);
    SELECT @EventSite = Site, @EventStatus = Status FROM dbo.M_Event WHERE EventId = @EventId AND IsActive = 1;
    IF @EventSite IS NULL THROW 50004, N'ไม่พบงาน', 1;
    IF @EventStatus <> N'OPEN' THROW 50001, N'งานนี้ยังไม่เปิดลงทะเบียน', 1;

    DECLARE @FullName nvarchar(200), @Department nvarchar(200), @Site nvarchar(10), @Active bit, @msg nvarchar(500);
    SELECT @FullName = FullName, @Department = Department, @Site = Site, @Active = IsActive
    FROM dbo.vw_EmployeeSite WHERE EmpCode = @EmpCode;

    IF @FullName IS NULL THROW 50004, N'ไม่พบรหัสพนักงานนี้', 1;
    IF @Active = 0 THROW 50001, N'พนักงานคนนี้ถูกปิดไม่ให้เข้าร่วมงาน กรุณาติดต่อแอดมิน', 1;
    IF @Site IS NULL OR @Site = N'NONE'
    BEGIN
        SET @msg = @FullName + N' ยังไม่ได้กำหนดว่าไปงานไหน กรุณาติดต่อแอดมิน';
        THROW 50001, @msg, 1;
    END
    IF @Site <> @EventSite
    BEGIN
        SET @msg = @FullName + N' สังกัดงาน' + CASE @Site WHEN N'FAC' THEN N'โรงงาน' ELSE N'สำนักงานใหญ่' END + N' ไม่ใช่งานนี้';
        THROW 50001, @msg, 1;
    END

    DECLARE @CheckinAt datetime2, @Already bit = 0, @GiftName nvarchar(200), @Assigned bit;

    BEGIN TRY
        BEGIN TRAN;
        SELECT @CheckinAt = CheckinAt FROM dbo.T_Checkin WITH (UPDLOCK, HOLDLOCK)
        WHERE EventId = @EventId AND EmpCode = @EmpCode AND IsActive = 1;

        IF @CheckinAt IS NOT NULL
            SET @Already = 1;
        ELSE
        BEGIN
            SET @CheckinAt = SYSDATETIME();
            INSERT INTO dbo.T_Checkin (EventId, EmpCode, CheckinAt, Method, CreatedBy)
            VALUES (@EventId, @EmpCode, @CheckinAt, @Method, @CreatedBy);
            INSERT INTO dbo.T_AuditLog (EventId, Action, RefKey, Detail, ActionBy)
            VALUES (@EventId, N'CHECKIN', @EmpCode, @Method, @CreatedBy);
        END

        -- ไม่แจกของขวัญตอนเช็คอินแล้ว: เช็คอินได้ "สิทธิ์" แล้วพนักงานกดสุ่มเองที่มือถือ (sp_create_GiftSpin)
        SET @Assigned = 0;
        SELECT TOP 1 @GiftName = p.PrizeName
        FROM dbo.T_Draw d JOIN dbo.M_Prize p ON p.PrizeId = d.PrizeId
        WHERE d.EventId = @EventId AND d.EmpCode = @EmpCode AND d.Status <> N'VOID' AND p.PrizeType = N'GIFT';
        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH

    SELECT @EmpCode AS EmpCode, @FullName AS FullName, @Department AS Department,
           @CheckinAt AS CheckinAt, @Method AS Method, @Already AS AlreadyCheckedIn,
           @GiftName AS GiftName, @Assigned AS GiftAssigned,
           CAST(CASE WHEN @GiftName IS NULL AND dbo.fn_GiftLeft(@EventId) > 0 THEN 1 ELSE 0 END AS bit) AS GiftRight;
END
GO

-- กดสุ่มของขวัญชุด A/B (พนักงานกดเองที่มือถือ หรือเจ้าหน้าที่สแกนที่จุดแจกของแทน)
-- Result: OK = สุ่มได้แล้ว, ALREADY = เคยสุ่มไปแล้ว, NOT_IN = ยังไม่ได้เช็คอินงานนี้, EMPTY = ของหมด/ยังไม่ได้ตั้ง
IF OBJECT_ID('dbo.sp_create_GiftSpin','P') IS NOT NULL DROP PROCEDURE dbo.sp_create_GiftSpin;
GO
CREATE PROCEDURE dbo.sp_create_GiftSpin
    @EventId   int,
    @EmpCode   nvarchar(10),
    @CreatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @Result nvarchar(10), @GiftName nvarchar(200), @Assigned bit = 0;

    IF NOT EXISTS (SELECT 1 FROM dbo.T_Checkin WHERE EventId = @EventId AND EmpCode = @EmpCode AND IsActive = 1)
        SET @Result = N'NOT_IN';
    ELSE
    BEGIN
        BEGIN TRY
            BEGIN TRAN;
            EXEC dbo.sp_create_DrawGiftOne @EventId, @EmpCode, @CreatedBy, @GiftName OUTPUT, @Assigned OUTPUT;
            IF @Assigned = 1
                INSERT INTO dbo.T_AuditLog (EventId, Action, RefKey, Detail, ActionBy)
                VALUES (@EventId, N'GIFT_SPIN', @EmpCode, @GiftName, @CreatedBy);
            COMMIT;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK;
            THROW;
        END CATCH
        SET @Result = CASE WHEN @Assigned = 1 THEN N'OK' WHEN @GiftName IS NOT NULL THEN N'ALREADY' ELSE N'EMPTY' END;
    END

    SELECT @Result AS Result, @EmpCode AS EmpCode, e.FullName, @GiftName AS GiftName,
           (SELECT TOP 1 d.DrawId FROM dbo.T_Draw d JOIN dbo.M_Prize p ON p.PrizeId = d.PrizeId
            WHERE d.EventId = @EventId AND d.EmpCode = @EmpCode AND d.Status <> N'VOID' AND p.PrizeType = N'GIFT') AS DrawId
    FROM dbo.M_Employee e WHERE e.EmpCode = @EmpCode;
END
GO

IF OBJECT_ID('dbo.sp_delete_Checkin','P') IS NOT NULL DROP PROCEDURE dbo.sp_delete_Checkin;
GO
CREATE PROCEDURE dbo.sp_delete_Checkin
    @EventId   int,
    @EmpCode   nvarchar(10),
    @UpdatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRAN;
        UPDATE dbo.T_Checkin SET IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSDATETIME()
        WHERE EventId = @EventId AND EmpCode = @EmpCode AND IsActive = 1;
        IF @@ROWCOUNT = 0 THROW 50004, N'คนนี้ยังไม่ได้เช็คอิน', 1;

        -- ของขวัญที่ยังไม่ได้รับ คืนกลับเข้ากอง
        UPDATE d SET Status = N'VOID', VoidReason = N'ยกเลิกเช็คอิน', UpdatedBy = @UpdatedBy, UpdatedAt = SYSDATETIME()
        FROM dbo.T_Draw d JOIN dbo.M_Prize p ON p.PrizeId = d.PrizeId
        WHERE d.EventId = @EventId AND d.EmpCode = @EmpCode AND d.Status = N'WON' AND p.PrizeType = N'GIFT';

        INSERT INTO dbo.T_AuditLog (EventId, Action, RefKey, ActionBy) VALUES (@EventId, N'CHECKIN_CANCEL', @EmpCode, @UpdatedBy);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

IF OBJECT_ID('dbo.sp_create_DrawGiftBackfill','P') IS NOT NULL DROP PROCEDURE dbo.sp_create_DrawGiftBackfill;
GO
CREATE PROCEDURE dbo.sp_create_DrawGiftBackfill
    @EventId   int,
    @CreatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    -- แจกชุดของขวัญให้คนที่เช็คอินแล้วแต่ยังไม่ได้ (เช่น ตั้งชุดของขวัญหลังเปิดงาน)
    DECLARE @list TABLE (EmpCode nvarchar(10) PRIMARY KEY);
    INSERT INTO @list
    SELECT c.EmpCode FROM dbo.T_Checkin c
    WHERE c.EventId = @EventId AND c.IsActive = 1
      AND NOT EXISTS (SELECT 1 FROM dbo.T_Draw d JOIN dbo.M_Prize p ON p.PrizeId = d.PrizeId
                      WHERE d.EventId = @EventId AND d.EmpCode = c.EmpCode AND d.Status <> N'VOID' AND p.PrizeType = N'GIFT');

    DECLARE @emp nvarchar(10), @gift nvarchar(200), @assigned bit, @count int = 0;
    DECLARE cur CURSOR LOCAL FAST_FORWARD FOR SELECT EmpCode FROM @list ORDER BY NEWID();
    OPEN cur;
    FETCH NEXT FROM cur INTO @emp;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        BEGIN TRAN;
        EXEC dbo.sp_create_DrawGiftOne @EventId, @emp, @CreatedBy, @gift OUTPUT, @assigned OUTPUT;
        COMMIT;
        IF @assigned = 1 SET @count += 1;
        IF @gift IS NULL BREAK;   -- ของหมดแล้ว
        FETCH NEXT FROM cur INTO @emp;
    END
    CLOSE cur; DEALLOCATE cur;

    INSERT INTO dbo.T_AuditLog (EventId, Action, Detail, ActionBy) VALUES (@EventId, N'GIFT_BACKFILL', CONCAT(N'assigned=', @count), @CreatedBy);
    SELECT @count AS Assigned, (SELECT COUNT(*) FROM @list) - @count AS NotAssigned;
END
GO

IF OBJECT_ID('dbo.sp_get_CheckinStat','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_CheckinStat;
GO
CREATE PROCEDURE dbo.sp_get_CheckinStat
    @EventId int
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Site nvarchar(10) = (SELECT Site FROM dbo.M_Event WHERE EventId = @EventId);
    SELECT
        (SELECT COUNT(*) FROM dbo.vw_EmployeeSite WHERE Site = @Site AND IsActive = 1) AS Eligible,
        (SELECT COUNT(*) FROM dbo.T_Checkin WHERE EventId = @EventId AND IsActive = 1) AS CheckedIn,
        ISNULL(SUM(CASE WHEN p.PrizeType = N'GIFT' THEN 1 ELSE 0 END), 0) AS GiftTotal,
        ISNULL(SUM(CASE WHEN p.PrizeType = N'GIFT' AND d.Status = N'CLAIMED' THEN 1 ELSE 0 END), 0) AS GiftClaimed,
        ISNULL(SUM(CASE WHEN p.PrizeType <> N'GIFT' THEN 1 ELSE 0 END), 0) AS PrizeWon,
        ISNULL(SUM(CASE WHEN p.PrizeType <> N'GIFT' AND d.Status = N'CLAIMED' THEN 1 ELSE 0 END), 0) AS PrizeClaimed
    FROM dbo.T_Draw d WITH (NOLOCK)
    JOIN dbo.M_Prize p ON p.PrizeId = d.PrizeId
    WHERE d.EventId = @EventId AND d.Status <> N'VOID';
END
GO

IF OBJECT_ID('dbo.sp_get_CheckinDept','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_CheckinDept;
GO
CREATE PROCEDURE dbo.sp_get_CheckinDept
    @EventId int
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Site nvarchar(10) = (SELECT Site FROM dbo.M_Event WHERE EventId = @EventId);
    SELECT ISNULL(v.Department, N'(ไม่ระบุแผนก)') AS Department,
           COUNT(*) AS Eligible,
           SUM(CASE WHEN c.CheckinId IS NOT NULL THEN 1 ELSE 0 END) AS CheckedIn
    FROM dbo.vw_EmployeeSite v
    LEFT JOIN dbo.T_Checkin c WITH (NOLOCK) ON c.EventId = @EventId AND c.EmpCode = v.EmpCode AND c.IsActive = 1
    WHERE v.Site = @Site AND v.IsActive = 1
    GROUP BY ISNULL(v.Department, N'(ไม่ระบุแผนก)')
    ORDER BY COUNT(*) DESC;
END
GO

IF OBJECT_ID('dbo.sp_get_CheckinRecent','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_CheckinRecent;
GO
CREATE PROCEDURE dbo.sp_get_CheckinRecent
    @EventId int,
    @Top     int = 20
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (@Top) c.EmpCode, e.FullName, e.Department, c.CheckinAt, c.Method
    FROM dbo.T_Checkin c WITH (NOLOCK)
    JOIN dbo.M_Employee e ON e.EmpCode = c.EmpCode
    WHERE c.EventId = @EventId AND c.IsActive = 1
    ORDER BY c.CheckinAt DESC;
END
GO

IF OBJECT_ID('dbo.sp_get_ExportCheckin','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_ExportCheckin;
GO
CREATE PROCEDURE dbo.sp_get_ExportCheckin
    @EventId int
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Site nvarchar(10) = (SELECT Site FROM dbo.M_Event WHERE EventId = @EventId);
    SELECT v.EmpCode, v.FullName, v.Department, v.Company, c.CheckinAt, c.Method AS CheckinMethod,
           STUFF((SELECT N', ' + p.PrizeName + CASE d.Status WHEN N'CLAIMED' THEN N' (รับแล้ว)' ELSE N' (รอรับ)' END
                  FROM dbo.T_Draw d JOIN dbo.M_Prize p ON p.PrizeId = d.PrizeId
                  WHERE d.EventId = @EventId AND d.EmpCode = v.EmpCode AND d.Status <> N'VOID'
                  ORDER BY p.PrizeType, p.SortOrder
                  FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 2, N'') AS Prizes
    FROM dbo.vw_EmployeeSite v
    LEFT JOIN dbo.T_Checkin c ON c.EventId = @EventId AND c.EmpCode = v.EmpCode AND c.IsActive = 1
    WHERE v.Site = @Site AND v.IsActive = 1
    ORDER BY v.Department, v.EmpCode;
END
GO
