-- IP1_NEWYEAR : คิวส่งลิงก์บัตรเข้างาน ทางอีเมล และ SMS (รันซ้ำได้)
-- ส่งทีละฉบับตามโควตา Exchange Online (~30 ฉบับ/นาที/กล่องเมล) ด้วยงานเบื้องหลังใน API
-- อยู่ในฐานข้อมูลจึงไม่หายเมื่อ API รีสตาร์ท และส่งซ้ำเฉพาะคนที่ล้มเหลวได้

IF OBJECT_ID('dbo.T_MailBatch','U') IS NULL
CREATE TABLE dbo.T_MailBatch (
    BatchId     int IDENTITY(1,1) NOT NULL CONSTRAINT PK_T_MailBatch PRIMARY KEY,
    Site        nvarchar(10)  NULL,                 -- FAC / HQ (NULL = ส่งรายคน)
    Total       int           NOT NULL,             -- จำนวนคนที่เข้าคิว
    NoEmail     int           NOT NULL,             -- คนในฝั่งที่ไม่มีอีเมล (ไม่เข้าคิว)
    Skipped     int           NOT NULL,             -- มีอยู่ในคิวอื่นที่ยังส่งไม่เสร็จ
    Status      nvarchar(10)  NOT NULL CONSTRAINT DF_T_MailBatch_Status DEFAULT N'RUNNING', -- RUNNING / DONE / CANCELED
    CreatedBy   nvarchar(50)  NOT NULL,
    CreatedAt   datetime2     NOT NULL CONSTRAINT DF_T_MailBatch_CreatedAt DEFAULT SYSDATETIME(),
    FinishedAt  datetime2     NULL
);
GO

IF OBJECT_ID('dbo.T_MailQueue','U') IS NULL
CREATE TABLE dbo.T_MailQueue (
    QueueId     int IDENTITY(1,1) NOT NULL CONSTRAINT PK_T_MailQueue PRIMARY KEY,
    BatchId     int           NOT NULL CONSTRAINT FK_T_MailQueue_Batch REFERENCES dbo.T_MailBatch (BatchId),
    EmpCode     nvarchar(10)  NOT NULL,
    Email       nvarchar(200) NOT NULL,
    Status      nvarchar(10)  NOT NULL CONSTRAINT DF_T_MailQueue_Status DEFAULT N'PENDING', -- PENDING / SENDING / SENT / FAILED / CANCELED
    Attempts    int           NOT NULL CONSTRAINT DF_T_MailQueue_Attempts DEFAULT 0,
    LastError   nvarchar(500) NULL,
    PickedAt    datetime2     NULL,
    SentAt      datetime2     NULL,
    UpdatedAt   datetime2     NULL
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_T_MailQueue_Status')
    CREATE INDEX IX_T_MailQueue_Status ON dbo.T_MailQueue (Status, QueueId) INCLUDE (BatchId, EmpCode);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_T_MailQueue_Batch')
    CREATE INDEX IX_T_MailQueue_Batch ON dbo.T_MailQueue (BatchId, Status);
GO

-- ช่องทางส่ง: EMAIL / SMS (คิว SMS เก็บเบอร์โทรไว้ในคอลัมน์ Email = ปลายทาง)
IF COL_LENGTH('dbo.T_MailBatch', 'Channel') IS NULL
    ALTER TABLE dbo.T_MailBatch ADD Channel nvarchar(10) NOT NULL CONSTRAINT DF_T_MailBatch_Channel DEFAULT N'EMAIL';
GO
IF COL_LENGTH('dbo.T_MailQueue', 'Channel') IS NULL
    ALTER TABLE dbo.T_MailQueue ADD Channel nvarchar(10) NOT NULL CONSTRAINT DF_T_MailQueue_Channel DEFAULT N'EMAIL';
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_T_MailQueue_Channel')
    CREATE INDEX IX_T_MailQueue_Channel ON dbo.T_MailQueue (Channel, Status, QueueId) INCLUDE (BatchId, EmpCode);
GO
