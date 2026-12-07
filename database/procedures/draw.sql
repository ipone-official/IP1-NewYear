-- Prize (รางวัล) + Draw (ผลสุ่ม / รับรางวัล)

IF OBJECT_ID('dbo.sp_get_Prize','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_Prize;
GO
CREATE PROCEDURE dbo.sp_get_Prize
    @EventId   int,
    @PrizeType nvarchar(10) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT p.PrizeId, p.EventId, p.PrizeType, p.PrizeName, p.Qty, p.SortOrder,
           ISNULL(s.Won, 0) AS Won, ISNULL(s.Claimed, 0) AS Claimed, p.Qty - ISNULL(s.Won, 0) AS Remaining
    FROM dbo.M_Prize p
    OUTER APPLY (
        SELECT COUNT(*) AS Won, SUM(CASE WHEN d.Status = N'CLAIMED' THEN 1 ELSE 0 END) AS Claimed
        FROM dbo.T_Draw d WITH (NOLOCK) WHERE d.PrizeId = p.PrizeId AND d.Status <> N'VOID'
    ) s
    WHERE p.EventId = @EventId AND p.IsActive = 1 AND (@PrizeType IS NULL OR p.PrizeType = @PrizeType)
    ORDER BY CASE p.PrizeType WHEN N'GIFT' THEN 0 WHEN N'LUCKY' THEN 1 ELSE 2 END, p.SortOrder, p.PrizeId;
END
GO

IF OBJECT_ID('dbo.sp_create_Prize','P') IS NOT NULL DROP PROCEDURE dbo.sp_create_Prize;
GO
CREATE PROCEDURE dbo.sp_create_Prize
    @EventId   int,
    @PrizeType nvarchar(10),
    @PrizeName nvarchar(200),
    @Qty       int,
    @SortOrder int = 0,
    @CreatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    IF @PrizeType NOT IN (N'GIFT', N'LUCKY', N'GRAND') THROW 50001, N'ประเภทรางวัลไม่ถูกต้อง', 1;
    IF @Qty < 1 THROW 50001, N'จำนวนต้องมากกว่า 0', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.M_Event WHERE EventId = @EventId AND IsActive = 1) THROW 50004, N'ไม่พบงาน', 1;
    INSERT INTO dbo.M_Prize (EventId, PrizeType, PrizeName, Qty, SortOrder, CreatedBy)
    VALUES (@EventId, @PrizeType, @PrizeName, @Qty, @SortOrder, @CreatedBy);
    DECLARE @PrizeId int = SCOPE_IDENTITY();
    INSERT INTO dbo.T_AuditLog (EventId, Action, RefKey, Detail, ActionBy)
    VALUES (@EventId, N'PRIZE_CREATE', CAST(@PrizeId AS nvarchar(20)), CONCAT(@PrizeType, N' ', @PrizeName, N' x', @Qty), @CreatedBy);
    SELECT @PrizeId AS PrizeId;
END
GO

IF OBJECT_ID('dbo.sp_update_Prize','P') IS NOT NULL DROP PROCEDURE dbo.sp_update_Prize;
GO
CREATE PROCEDURE dbo.sp_update_Prize
    @PrizeId   int,
    @PrizeName nvarchar(200),
    @Qty       int,
    @SortOrder int,
    @UpdatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @used int = (SELECT COUNT(*) FROM dbo.T_Draw WHERE PrizeId = @PrizeId AND Status <> N'VOID');
    IF @Qty < @used OR @Qty < 1 THROW 50001, N'จำนวนน้อยกว่าที่แจก/สุ่มไปแล้ว', 1;
    UPDATE dbo.M_Prize SET PrizeName = @PrizeName, Qty = @Qty, SortOrder = @SortOrder, UpdatedBy = @UpdatedBy, UpdatedAt = SYSDATETIME()
    WHERE PrizeId = @PrizeId AND IsActive = 1;
    IF @@ROWCOUNT = 0 THROW 50004, N'ไม่พบรางวัล', 1;
    INSERT INTO dbo.T_AuditLog (Action, RefKey, Detail, ActionBy)
    VALUES (N'PRIZE_UPDATE', CAST(@PrizeId AS nvarchar(20)), CONCAT(@PrizeName, N' x', @Qty), @UpdatedBy);
END
GO

IF OBJECT_ID('dbo.sp_delete_Prize','P') IS NOT NULL DROP PROCEDURE dbo.sp_delete_Prize;
GO
CREATE PROCEDURE dbo.sp_delete_Prize
    @PrizeId   int,
    @UpdatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM dbo.T_Draw WHERE PrizeId = @PrizeId AND Status <> N'VOID')
        THROW 50001, N'รางวัลนี้มีผู้ได้รับแล้ว ลบไม่ได้', 1;
    UPDATE dbo.M_Prize SET IsActive = 0, UpdatedBy = @UpdatedBy, UpdatedAt = SYSDATETIME() WHERE PrizeId = @PrizeId;
    INSERT INTO dbo.T_AuditLog (Action, RefKey, ActionBy) VALUES (N'PRIZE_DELETE', CAST(@PrizeId AS nvarchar(20)), @UpdatedBy);
END
GO

IF OBJECT_ID('dbo.sp_create_Draw','P') IS NOT NULL DROP PROCEDURE dbo.sp_create_Draw;
GO
CREATE PROCEDURE dbo.sp_create_Draw
    @EventId   int,
    @PrizeId   int,
    @Count     int,
    @CreatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @PrizeType nvarchar(10), @Qty int, @Status nvarchar(10);
    SELECT @PrizeType = PrizeType, @Qty = Qty FROM dbo.M_Prize WHERE PrizeId = @PrizeId AND EventId = @EventId AND IsActive = 1;
    SELECT @Status = Status FROM dbo.M_Event WHERE EventId = @EventId;
    IF @PrizeType IS NULL THROW 50004, N'ไม่พบรางวัล', 1;
    IF @PrizeType = N'GIFT' THROW 50001, N'ของขวัญชุด A/B แจกอัตโนมัติตอนเช็คอิน', 1;
    IF @Status <> N'OPEN' THROW 50001, N'งานยังไม่เปิด', 1;
    IF @Count < 1 THROW 50001, N'จำนวนต้องมากกว่า 0', 1;

    DECLARE @BatchNo int;
    BEGIN TRY
        BEGIN TRAN;
        DECLARE @lockName nvarchar(50) = CONCAT(N'ny_draw_', @EventId);
        EXEC sp_getapplock @Resource = @lockName, @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;

        DECLARE @Remain int = @Qty - (SELECT COUNT(*) FROM dbo.T_Draw WHERE PrizeId = @PrizeId AND Status <> N'VOID');
        IF @Remain <= 0 THROW 50001, N'รางวัลนี้สุ่มครบแล้ว', 1;
        IF @Count > @Remain SET @Count = @Remain;

        SET @BatchNo = ISNULL((SELECT MAX(BatchNo) FROM dbo.T_Draw WHERE EventId = @EventId), 0) + 1;

        -- ผู้มีสิทธิ์: เช็คอินแล้ว, ยังไม่ถูกรางวัลประเภทเดียวกัน (จับฉลาก 1 ครั้ง / รางวัลใหญ่ 1 ครั้ง)
        -- และไม่ใช่คนที่เคยถูกยกเลิกเพราะไม่อยู่ (VOID ของรางวัลจับฉลาก/รางวัลใหญ่)
        INSERT INTO dbo.T_Draw (EventId, PrizeId, EmpCode, BatchNo, Status, DrawnAt, CreatedBy)
        SELECT TOP (@Count) @EventId, @PrizeId, c.EmpCode, @BatchNo, N'WON', SYSDATETIME(), @CreatedBy
        FROM dbo.T_Checkin c
        JOIN dbo.M_Employee e ON e.EmpCode = c.EmpCode AND e.IsActive = 1
        WHERE c.EventId = @EventId AND c.IsActive = 1
          AND NOT EXISTS (
              SELECT 1 FROM dbo.T_Draw d JOIN dbo.M_Prize p ON p.PrizeId = d.PrizeId
              WHERE d.EventId = @EventId AND d.EmpCode = c.EmpCode
                AND ((d.Status <> N'VOID' AND p.PrizeType = @PrizeType)
                  OR (d.Status = N'VOID' AND p.PrizeType <> N'GIFT')))
        ORDER BY NEWID();

        IF @@ROWCOUNT = 0 THROW 50001, N'ไม่มีผู้มีสิทธิ์เหลือให้สุ่มแล้ว', 1;

        INSERT INTO dbo.T_AuditLog (EventId, Action, RefKey, Detail, ActionBy)
        VALUES (@EventId, N'DRAW', CAST(@PrizeId AS nvarchar(20)), CONCAT(N'batch=', @BatchNo, N' count=', @Count), @CreatedBy);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH

    EXEC dbo.sp_get_Draw @EventId = @EventId, @BatchNo = @BatchNo, @PageSize = 1000;
END
GO

IF OBJECT_ID('dbo.sp_get_Draw','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_Draw;
GO
CREATE PROCEDURE dbo.sp_get_Draw
    @EventId   int = NULL,
    @DrawId    int = NULL,
    @PrizeType nvarchar(10) = NULL,
    @PrizeId   int = NULL,
    @Status    nvarchar(10) = NULL,   -- WON / CLAIMED / VOID / ACTIVE (= ไม่ VOID)
    @Keyword   nvarchar(100) = NULL,
    @BatchNo   int = NULL,
    @ExcludeGift bit = 0,
    @Page      int = 1,
    @PageSize  int = 50
AS
BEGIN
    SET NOCOUNT ON;
    SELECT d.DrawId, d.EventId, ev.EventName, d.PrizeId, p.PrizeName, p.PrizeType,
           d.EmpCode, e.FullName, e.Department, d.BatchNo, d.Status,
           d.DrawnAt, d.ClaimedAt, d.ClaimedBy, d.VoidReason,
           COUNT(*) OVER() AS TotalRows
    FROM dbo.T_Draw d
    JOIN dbo.M_Prize p ON p.PrizeId = d.PrizeId
    JOIN dbo.M_Event ev ON ev.EventId = d.EventId
    JOIN dbo.M_Employee e ON e.EmpCode = d.EmpCode
    WHERE (@EventId IS NULL OR d.EventId = @EventId)
      AND (@DrawId IS NULL OR d.DrawId = @DrawId)
      AND (@PrizeType IS NULL OR p.PrizeType = @PrizeType)
      AND (@PrizeId IS NULL OR d.PrizeId = @PrizeId)
      AND (@Status IS NULL OR (@Status = N'ACTIVE' AND d.Status <> N'VOID') OR d.Status = @Status)
      AND (@Keyword IS NULL OR d.EmpCode LIKE @Keyword + N'%' OR e.FullName LIKE N'%' + @Keyword + N'%')
      AND (@BatchNo IS NULL OR d.BatchNo = @BatchNo)
      AND (@ExcludeGift = 0 OR p.PrizeType <> N'GIFT')
    ORDER BY d.DrawId DESC
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

IF OBJECT_ID('dbo.sp_update_DrawVoid','P') IS NOT NULL DROP PROCEDURE dbo.sp_update_DrawVoid;
GO
CREATE PROCEDURE dbo.sp_update_DrawVoid
    @DrawId    int,
    @Reason    nvarchar(500),
    @UpdatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Status nvarchar(10), @EventId int;
    SELECT @Status = Status, @EventId = EventId FROM dbo.T_Draw WHERE DrawId = @DrawId;
    IF @Status IS NULL THROW 50004, N'ไม่พบผลรางวัล', 1;
    IF @Status = N'CLAIMED' THROW 50001, N'รับรางวัลไปแล้ว ยกเลิกไม่ได้', 1;
    IF @Status = N'VOID' THROW 50001, N'ผลนี้ถูกยกเลิกไปแล้ว', 1;
    UPDATE dbo.T_Draw SET Status = N'VOID', VoidReason = @Reason, UpdatedBy = @UpdatedBy, UpdatedAt = SYSDATETIME()
    WHERE DrawId = @DrawId AND Status = N'WON';
    INSERT INTO dbo.T_AuditLog (EventId, Action, RefKey, Detail, ActionBy) VALUES (@EventId, N'DRAW_VOID', CAST(@DrawId AS nvarchar(20)), @Reason, @UpdatedBy);
    EXEC dbo.sp_get_Draw @DrawId = @DrawId;
END
GO

IF OBJECT_ID('dbo.sp_update_DrawClaim','P') IS NOT NULL DROP PROCEDURE dbo.sp_update_DrawClaim;
GO
CREATE PROCEDURE dbo.sp_update_DrawClaim
    @DrawId    int,
    @UpdatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Status nvarchar(10), @EventId int, @ClaimedAt datetime2, @ClaimedBy nvarchar(50), @msg nvarchar(500);
    SELECT @Status = Status, @EventId = EventId, @ClaimedAt = ClaimedAt, @ClaimedBy = ClaimedBy FROM dbo.T_Draw WHERE DrawId = @DrawId;
    IF @Status IS NULL THROW 50004, N'ไม่พบผลรางวัล', 1;
    IF @Status = N'VOID' THROW 50001, N'รางวัลนี้ถูกยกเลิกแล้ว', 1;
    IF @Status = N'CLAIMED'
    BEGIN
        SET @msg = N'รับไปแล้วเมื่อ ' + CONVERT(nvarchar(5), @ClaimedAt, 108) + N' น. โดย ' + ISNULL(@ClaimedBy, N'-');
        THROW 50009, @msg, 1;
    END
    UPDATE dbo.T_Draw SET Status = N'CLAIMED', ClaimedAt = SYSDATETIME(), ClaimedBy = @UpdatedBy, UpdatedBy = @UpdatedBy, UpdatedAt = SYSDATETIME()
    WHERE DrawId = @DrawId AND Status = N'WON';
    IF @@ROWCOUNT = 0 THROW 50009, N'รับไปแล้ว', 1;   -- กันสแกนพร้อมกัน 2 เครื่อง
    INSERT INTO dbo.T_AuditLog (EventId, Action, RefKey, ActionBy) VALUES (@EventId, N'CLAIM', CAST(@DrawId AS nvarchar(20)), @UpdatedBy);
    EXEC dbo.sp_get_Draw @DrawId = @DrawId;
END
GO

IF OBJECT_ID('dbo.sp_get_DrawPool','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_DrawPool;
GO
CREATE PROCEDURE dbo.sp_get_DrawPool
    @EventId int,
    @Top     int = 120
AS
BEGIN
    SET NOCOUNT ON;
    -- รายชื่อสุ่มสำหรับแอนิเมชันหมุนบนจอ (ไม่มีผลต่อการสุ่มจริง)
    SELECT TOP (@Top) e.EmpCode, e.FullName, e.Department
    FROM dbo.T_Checkin c WITH (NOLOCK)
    JOIN dbo.M_Employee e ON e.EmpCode = c.EmpCode
    WHERE c.EventId = @EventId AND c.IsActive = 1
    ORDER BY NEWID();
END
GO

IF OBJECT_ID('dbo.sp_get_MyDraw','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_MyDraw;
GO
CREATE PROCEDURE dbo.sp_get_MyDraw
    @EmpCode nvarchar(10)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT d.DrawId, d.EventId, ev.EventName, ev.EventYear, p.PrizeType, p.PrizeName, d.Status, d.DrawnAt, d.ClaimedAt
    FROM dbo.T_Draw d
    JOIN dbo.M_Prize p ON p.PrizeId = d.PrizeId
    JOIN dbo.M_Event ev ON ev.EventId = d.EventId
    WHERE d.EmpCode = @EmpCode AND d.Status <> N'VOID'
    ORDER BY ev.EventYear DESC, d.EventId DESC, CASE p.PrizeType WHEN N'GRAND' THEN 0 WHEN N'LUCKY' THEN 1 ELSE 2 END, d.DrawId;
END
GO

-- ===== บันทึกผู้ได้รางวัลจากการจับฉลากนอกระบบ (เช่น ผู้บริหารจับรางวัลใหญ่เอง) =====
-- ตรวจรายชื่อ: @EmpCodes = รหัสพนักงานคั่นด้วย , (ส่งมาจาก API ที่ตัดช่องว่าง/แปลง QR แล้ว)
-- Issue: NOT_FOUND / DUPLICATE / ALREADY_WON = บันทึกไม่ได้, INACTIVE / NOT_CHECKED_IN / OTHER_SITE / VOIDED = เตือน ต้องยืนยัน
IF OBJECT_ID('dbo.fn_DrawManualCheck','IF') IS NOT NULL DROP FUNCTION dbo.fn_DrawManualCheck;
GO
CREATE FUNCTION dbo.fn_DrawManualCheck (@EventId int, @PrizeId int, @EmpCodes nvarchar(max))
RETURNS TABLE
AS
RETURN
    WITH src AS (
        SELECT LTRIM(RTRIM(s.value)) AS Code,
               ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS Seq
        FROM STRING_SPLIT(@EmpCodes, N',') s
        WHERE LTRIM(RTRIM(s.value)) <> N''
    ), num AS (
        SELECT Code, Seq, ROW_NUMBER() OVER (PARTITION BY Code ORDER BY Seq) AS Dup FROM src
    ), x AS (
        SELECT n.Seq, n.Code, v.EmpCode, v.FullName, v.Department, v.Site, v.IsActive,
               CASE WHEN c.EmpCode IS NULL THEN CAST(0 AS bit) ELSE CAST(1 AS bit) END AS CheckedIn,
               CASE
                 WHEN v.EmpCode IS NULL THEN N'NOT_FOUND'
                 WHEN n.Dup > 1 THEN N'DUPLICATE'
                 WHEN EXISTS (SELECT 1 FROM dbo.T_Draw d JOIN dbo.M_Prize p ON p.PrizeId = d.PrizeId
                              WHERE d.EventId = @EventId AND d.EmpCode = v.EmpCode AND d.Status <> N'VOID'
                                AND p.PrizeType = (SELECT PrizeType FROM dbo.M_Prize WHERE PrizeId = @PrizeId)) THEN N'ALREADY_WON'
                 WHEN v.IsActive = 0 THEN N'INACTIVE'
                 WHEN c.EmpCode IS NULL THEN N'NOT_CHECKED_IN'
                 WHEN v.Site IS NULL OR v.Site <> ev.Site THEN N'OTHER_SITE'
                 WHEN EXISTS (SELECT 1 FROM dbo.T_Draw d JOIN dbo.M_Prize p ON p.PrizeId = d.PrizeId
                              WHERE d.EventId = @EventId AND d.EmpCode = v.EmpCode AND d.Status = N'VOID' AND p.PrizeType <> N'GIFT') THEN N'VOIDED'
                 ELSE N'OK'
               END AS Issue
        FROM num n
        CROSS JOIN (SELECT Site FROM dbo.M_Event WHERE EventId = @EventId) ev
        LEFT JOIN dbo.vw_EmployeeSite v ON v.EmpCode = n.Code
        LEFT JOIN dbo.T_Checkin c ON c.EventId = @EventId AND c.EmpCode = v.EmpCode AND c.IsActive = 1
    )
    SELECT Seq, Code, EmpCode, FullName, Department, Site, IsActive, CheckedIn, Issue,
           CASE WHEN Issue IN (N'NOT_FOUND', N'DUPLICATE', N'ALREADY_WON') THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END AS IsBlocking
    FROM x;
GO

IF OBJECT_ID('dbo.sp_get_DrawManualCheck','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_DrawManualCheck;
GO
CREATE PROCEDURE dbo.sp_get_DrawManualCheck
    @EventId  int,
    @PrizeId  int,
    @EmpCodes nvarchar(max)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Seq, Code, EmpCode, FullName, Department, Site, IsActive, CheckedIn, Issue, IsBlocking
    FROM dbo.fn_DrawManualCheck(@EventId, @PrizeId, @EmpCodes)
    ORDER BY Seq;
END
GO

IF OBJECT_ID('dbo.sp_create_DrawManual','P') IS NOT NULL DROP PROCEDURE dbo.sp_create_DrawManual;
GO
CREATE PROCEDURE dbo.sp_create_DrawManual
    @EventId   int,
    @PrizeId   int,
    @EmpCodes  nvarchar(max),
    @Force     bit = 0,          -- 1 = ยืนยันแล้วว่าบันทึกคนที่มีคำเตือน (ยังไม่เช็คอิน ฯลฯ)
    @CreatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @PrizeType nvarchar(10), @Qty int, @Status nvarchar(10);
    SELECT @PrizeType = PrizeType, @Qty = Qty FROM dbo.M_Prize WHERE PrizeId = @PrizeId AND EventId = @EventId AND IsActive = 1;
    SELECT @Status = Status FROM dbo.M_Event WHERE EventId = @EventId;
    IF @PrizeType IS NULL THROW 50004, N'ไม่พบรางวัล', 1;
    IF @PrizeType = N'GIFT' THROW 50001, N'ของขวัญชุด A/B แจกอัตโนมัติตอนเช็คอิน', 1;
    IF @Status = N'DRAFT' THROW 50001, N'งานยังไม่เปิด จึงยังบันทึกผู้ได้รางวัลไม่ได้', 1;

    DECLARE @BatchNo int, @Count int;
    BEGIN TRY
        BEGIN TRAN;
        DECLARE @lockName nvarchar(50) = CONCAT(N'ny_draw_', @EventId);
        EXEC sp_getapplock @Resource = @lockName, @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 10000;

        SELECT * INTO #c FROM dbo.fn_DrawManualCheck(@EventId, @PrizeId, @EmpCodes);
        IF NOT EXISTS (SELECT 1 FROM #c) THROW 50001, N'ยังไม่มีรายชื่อ', 1;
        IF EXISTS (SELECT 1 FROM #c WHERE IsBlocking = 1) THROW 50009, N'มีรายชื่อที่บันทึกไม่ได้ (ไม่พบ/ซ้ำ/ได้รางวัลประเภทนี้ไปแล้ว) กรุณาตรวจรายชื่ออีกครั้ง', 1;
        IF @Force = 0 AND EXISTS (SELECT 1 FROM #c WHERE Issue <> N'OK') THROW 50001, N'มีรายชื่อที่ต้องยืนยันก่อนบันทึก', 1;

        SELECT @Count = COUNT(*) FROM #c;
        DECLARE @Remain int = @Qty - (SELECT COUNT(*) FROM dbo.T_Draw WHERE PrizeId = @PrizeId AND Status <> N'VOID');
        IF @Count > @Remain
        BEGIN
            DECLARE @msg nvarchar(200) = CONCAT(N'รางวัลนี้เหลือ ', @Remain, N' รางวัล แต่ใส่รายชื่อมา ', @Count, N' คน');
            THROW 50001, @msg, 1;
        END

        SET @BatchNo = ISNULL((SELECT MAX(BatchNo) FROM dbo.T_Draw WHERE EventId = @EventId), 0) + 1;

        INSERT INTO dbo.T_Draw (EventId, PrizeId, EmpCode, BatchNo, Status, DrawnAt, CreatedBy)
        SELECT @EventId, @PrizeId, EmpCode, @BatchNo, N'WON', SYSDATETIME(), @CreatedBy
        FROM #c ORDER BY Seq;

        INSERT INTO dbo.T_AuditLog (EventId, Action, RefKey, Detail, ActionBy)
        VALUES (@EventId, N'DRAW_MANUAL', CAST(@PrizeId AS nvarchar(20)),
                LEFT(CONCAT(N'batch=', @BatchNo, N' count=', @Count, N' force=', @Force, N' emp=', @EmpCodes), 1000), @CreatedBy);
        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH

    EXEC dbo.sp_get_Draw @EventId = @EventId, @BatchNo = @BatchNo, @PageSize = 1000;
END
GO
