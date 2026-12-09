-- คิวส่งลิงก์บัตรเข้างาน ทางอีเมลและ SMS (ใช้คู่กับงานเบื้องหลัง MailQueueWorker ใน API)
-- @Channel = EMAIL / SMS  ปลายทาง (อีเมลหรือเบอร์โทร) เก็บในคอลัมน์ Email

IF OBJECT_ID('dbo.sp_create_MailBatch','P') IS NOT NULL DROP PROCEDURE dbo.sp_create_MailBatch;
GO
-- สร้างรอบส่งของทั้งฝั่ง: ใส่ทุกคนที่ไปงานฝั่งนั้นและมีอีเมลเข้าคิว
-- คนที่ยังมีคิวค้าง (รอส่ง/กำลังส่ง) จากรอบก่อน จะข้าม ไม่ส่งซ้ำ
CREATE PROCEDURE dbo.sp_create_MailBatch
    @Site      nvarchar(10),
    @CreatedBy nvarchar(50),
    @Channel   nvarchar(10) = N'EMAIL'
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRAN;
        DECLARE @emp TABLE (EmpCode nvarchar(10) PRIMARY KEY, Email nvarchar(200) NULL, Busy bit NOT NULL);
        INSERT INTO @emp (EmpCode, Email, Busy)
        SELECT v.EmpCode, NULLIF(LTRIM(RTRIM(CASE @Channel WHEN N'SMS' THEN v.Phone ELSE v.Email END)), N''),
               CASE WHEN EXISTS (SELECT 1 FROM dbo.T_MailQueue q WITH (UPDLOCK)
                                 WHERE q.EmpCode = v.EmpCode AND q.Channel = @Channel AND q.Status IN (N'PENDING', N'SENDING')) THEN 1 ELSE 0 END
        FROM dbo.vw_EmployeeSite v
        WHERE v.Site = @Site AND v.IsActive = 1;

        DECLARE @Total int   = (SELECT COUNT(*) FROM @emp WHERE Email IS NOT NULL AND Busy = 0);
        DECLARE @NoEmail int = (SELECT COUNT(*) FROM @emp WHERE Email IS NULL);
        DECLARE @Skipped int = (SELECT COUNT(*) FROM @emp WHERE Email IS NOT NULL AND Busy = 1);

        INSERT INTO dbo.T_MailBatch (Site, Channel, Total, NoEmail, Skipped, Status, CreatedBy, FinishedAt)
        VALUES (@Site, @Channel, @Total, @NoEmail, @Skipped, CASE WHEN @Total = 0 THEN N'DONE' ELSE N'RUNNING' END, @CreatedBy,
                CASE WHEN @Total = 0 THEN SYSDATETIME() END);
        DECLARE @BatchId int = SCOPE_IDENTITY();

        INSERT INTO dbo.T_MailQueue (BatchId, EmpCode, Email, Channel)
        SELECT @BatchId, EmpCode, Email, @Channel FROM @emp WHERE Email IS NOT NULL AND Busy = 0 ORDER BY EmpCode;

        INSERT INTO dbo.T_AuditLog (Action, RefKey, Detail, ActionBy)
        VALUES (N'MAIL_BATCH', CAST(@BatchId AS nvarchar(20)), CONCAT(N'channel=', @Channel, N' site=', @Site, N' total=', @Total, N' noEmail=', @NoEmail, N' skipped=', @Skipped), @CreatedBy);
        COMMIT;

        SELECT @BatchId AS BatchId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

IF OBJECT_ID('dbo.sp_get_MailQueueNext','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_MailQueueNext;
GO
-- หยิบคิวถัดไปมาส่ง (ล็อกแถวไว้ไม่ให้หยิบซ้ำ) พร้อมข้อมูลพนักงานสำหรับทำอีเมล
-- คิวที่ค้างสถานะ "กำลังส่ง" เกิน 10 นาที (API ดับกลางทาง) จะกลับมารอส่งใหม่
CREATE PROCEDURE dbo.sp_get_MailQueueNext
    @Take    int = 1,
    @Channel nvarchar(10) = N'EMAIL'
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.T_MailQueue SET Status = N'PENDING', UpdatedAt = SYSDATETIME()
    WHERE Status = N'SENDING' AND Channel = @Channel AND PickedAt < DATEADD(MINUTE, -10, SYSDATETIME());

    DECLARE @picked TABLE (QueueId int, BatchId int, EmpCode nvarchar(10), Email nvarchar(200));
    WITH q AS (
        SELECT TOP (@Take) * FROM dbo.T_MailQueue WITH (UPDLOCK, READPAST, ROWLOCK)
        WHERE Status = N'PENDING' AND Channel = @Channel ORDER BY QueueId
    )
    UPDATE q SET Status = N'SENDING', PickedAt = SYSDATETIME(), Attempts = Attempts + 1, UpdatedAt = SYSDATETIME()
    OUTPUT inserted.QueueId, inserted.BatchId, inserted.EmpCode, inserted.Email INTO @picked;

    SELECT p.QueueId, p.BatchId, p.Email, v.EmpCode, v.FullName, v.Department, v.Company, v.Site, v.IsActive
    FROM @picked p
    JOIN dbo.vw_EmployeeSite v ON v.EmpCode = p.EmpCode;

    -- คนที่ถูกลบจากระบบระหว่างรอ: ปิดคิวทิ้ง
    UPDATE q SET Status = N'CANCELED', LastError = N'ไม่พบพนักงาน', UpdatedAt = SYSDATETIME()
    FROM dbo.T_MailQueue q JOIN @picked p ON p.QueueId = q.QueueId
    WHERE NOT EXISTS (SELECT 1 FROM dbo.vw_EmployeeSite v WHERE v.EmpCode = p.EmpCode);
END
GO

IF OBJECT_ID('dbo.sp_update_MailQueue','P') IS NOT NULL DROP PROCEDURE dbo.sp_update_MailQueue;
GO
-- บันทึกผลการส่ง 1 ฉบับ: SENT / FAILED  และปิดรอบเมื่อไม่มีคิวค้าง
CREATE PROCEDURE dbo.sp_update_MailQueue
    @QueueId int,
    @Status  nvarchar(10),
    @Error   nvarchar(500) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @BatchId int;
    UPDATE dbo.T_MailQueue
    SET Status = @Status, LastError = CASE WHEN @Status = N'SENT' THEN NULL ELSE @Error END,
        SentAt = CASE WHEN @Status = N'SENT' THEN SYSDATETIME() ELSE SentAt END, UpdatedAt = SYSDATETIME(),
        @BatchId = BatchId
    WHERE QueueId = @QueueId;

    UPDATE dbo.T_MailBatch SET Status = N'DONE', FinishedAt = SYSDATETIME()
    WHERE BatchId = @BatchId AND Status = N'RUNNING'
      AND NOT EXISTS (SELECT 1 FROM dbo.T_MailQueue WHERE BatchId = @BatchId AND Status IN (N'PENDING', N'SENDING'));
END
GO

IF OBJECT_ID('dbo.sp_get_MailBatch','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_MailBatch;
GO
-- สรุปความคืบหน้ารอบส่ง (@BatchId NULL = รอบล่าสุดของฝั่งนั้น)
CREATE PROCEDURE dbo.sp_get_MailBatch
    @BatchId int = NULL,
    @Site    nvarchar(10) = NULL,
    @Channel nvarchar(10) = N'EMAIL'
AS
BEGIN
    SET NOCOUNT ON;
    IF @BatchId IS NULL
        SELECT TOP 1 @BatchId = BatchId FROM dbo.T_MailBatch WHERE Site = @Site AND Channel = @Channel ORDER BY BatchId DESC;

    SELECT b.BatchId, b.Site, b.Channel, b.Total, b.NoEmail, b.Skipped, b.Status, b.CreatedBy, b.CreatedAt, b.FinishedAt,
           SUM(CASE WHEN q.Status = N'SENT' THEN 1 ELSE 0 END)     AS Sent,
           SUM(CASE WHEN q.Status = N'FAILED' THEN 1 ELSE 0 END)   AS Failed,
           SUM(CASE WHEN q.Status IN (N'PENDING', N'SENDING') THEN 1 ELSE 0 END) AS Pending,
           SUM(CASE WHEN q.Status = N'CANCELED' THEN 1 ELSE 0 END) AS Canceled,
           MAX(q.SentAt) AS LastSentAt
    FROM dbo.T_MailBatch b
    LEFT JOIN dbo.T_MailQueue q ON q.BatchId = b.BatchId
    WHERE b.BatchId = @BatchId
    GROUP BY b.BatchId, b.Site, b.Channel, b.Total, b.NoEmail, b.Skipped, b.Status, b.CreatedBy, b.CreatedAt, b.FinishedAt;
END
GO

IF OBJECT_ID('dbo.sp_get_MailQueueFailed','P') IS NOT NULL DROP PROCEDURE dbo.sp_get_MailQueueFailed;
GO
CREATE PROCEDURE dbo.sp_get_MailQueueFailed
    @BatchId int
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP 100 q.EmpCode, e.FullName, q.Email, q.LastError, q.Attempts
    FROM dbo.T_MailQueue q WITH (NOLOCK)
    LEFT JOIN dbo.M_Employee e ON e.EmpCode = q.EmpCode
    WHERE q.BatchId = @BatchId AND q.Status = N'FAILED'
    ORDER BY q.QueueId;
END
GO

IF OBJECT_ID('dbo.sp_update_MailBatch','P') IS NOT NULL DROP PROCEDURE dbo.sp_update_MailBatch;
GO
-- @Action = RETRY (ส่งซ้ำคนที่ล้มเหลว) / CANCEL (หยุดคิวที่ยังไม่ได้ส่ง)
CREATE PROCEDURE dbo.sp_update_MailBatch
    @BatchId   int,
    @Action    nvarchar(10),
    @UpdatedBy nvarchar(50)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    BEGIN TRY
        BEGIN TRAN;
        DECLARE @n int = 0;
        IF @Action = N'RETRY'
        BEGIN
            UPDATE dbo.T_MailQueue SET Status = N'PENDING', UpdatedAt = SYSDATETIME() WHERE BatchId = @BatchId AND Status = N'FAILED';
            SET @n = @@ROWCOUNT;
            IF @n > 0 UPDATE dbo.T_MailBatch SET Status = N'RUNNING', FinishedAt = NULL WHERE BatchId = @BatchId;
        END
        ELSE IF @Action = N'CANCEL'
        BEGIN
            UPDATE dbo.T_MailQueue SET Status = N'CANCELED', LastError = N'ยกเลิกโดยแอดมิน', UpdatedAt = SYSDATETIME()
            WHERE BatchId = @BatchId AND Status = N'PENDING';
            SET @n = @@ROWCOUNT;
            UPDATE dbo.T_MailBatch SET Status = N'CANCELED', FinishedAt = SYSDATETIME() WHERE BatchId = @BatchId AND Status = N'RUNNING';
        END
        ELSE THROW 50001, N'คำสั่งไม่ถูกต้อง', 1;

        INSERT INTO dbo.T_AuditLog (Action, RefKey, Detail, ActionBy)
        VALUES (CONCAT(N'MAIL_', @Action), CAST(@BatchId AS nvarchar(20)), CONCAT(N'rows=', @n), @UpdatedBy);
        COMMIT;
        SELECT @n AS Affected;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO
