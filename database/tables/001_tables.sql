-- IP1_NEWYEAR : ตารางทั้งหมด (SQL Server 2016)
-- รันซ้ำได้ (สร้างเฉพาะที่ยังไม่มี)

IF OBJECT_ID('dbo.M_Event','U') IS NULL
CREATE TABLE dbo.M_Event (
    EventId     int IDENTITY(1,1) NOT NULL CONSTRAINT PK_M_Event PRIMARY KEY,
    EventCode   nvarchar(20)  NOT NULL CONSTRAINT UQ_M_Event_EventCode UNIQUE,
    EventName   nvarchar(200) NOT NULL,
    Site        nvarchar(10)  NOT NULL,              -- FAC / HQ
    EventYear   int           NOT NULL,
    EventDate   date          NULL,
    Venue       nvarchar(200) NULL,
    Status      nvarchar(10)  NOT NULL CONSTRAINT DF_M_Event_Status DEFAULT N'DRAFT', -- DRAFT / OPEN / CLOSED
    CreatedBy   nvarchar(50)  NOT NULL,
    CreatedAt   datetime2     NOT NULL CONSTRAINT DF_M_Event_CreatedAt DEFAULT SYSDATETIME(),
    UpdatedBy   nvarchar(50)  NULL,
    UpdatedAt   datetime2     NULL,
    IsActive    bit           NOT NULL CONSTRAINT DF_M_Event_IsActive DEFAULT 1
);
GO

IF OBJECT_ID('dbo.M_Employee','U') IS NULL
CREATE TABLE dbo.M_Employee (
    EmpCode     nvarchar(10)  NOT NULL CONSTRAINT PK_M_Employee PRIMARY KEY,
    FullName    nvarchar(200) NOT NULL,
    SamAccount  nvarchar(100) NULL,
    Email       nvarchar(200) NULL,
    Company     nvarchar(200) NULL,
    Department  nvarchar(200) NULL,
    Source      nvarchar(10)  NOT NULL CONSTRAINT DF_M_Employee_Source DEFAULT N'AD', -- AD / MANUAL
    InSource    bit           NOT NULL CONSTRAINT DF_M_Employee_InSource DEFAULT 1,     -- ยังอยู่ใน M_UserAd รอบ sync ล่าสุด
    SyncedAt    datetime2     NULL,
    CreatedBy   nvarchar(50)  NOT NULL,
    CreatedAt   datetime2     NOT NULL CONSTRAINT DF_M_Employee_CreatedAt DEFAULT SYSDATETIME(),
    UpdatedBy   nvarchar(50)  NULL,
    UpdatedAt   datetime2     NULL,
    IsActive    bit           NOT NULL CONSTRAINT DF_M_Employee_IsActive DEFAULT 1  -- แอดมินปิด = ไม่เข้าร่วม
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_M_Employee_SamAccount')
    CREATE INDEX IX_M_Employee_SamAccount ON dbo.M_Employee (SamAccount);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_M_Employee_Department')
    CREATE INDEX IX_M_Employee_Department ON dbo.M_Employee (Department);
GO

IF OBJECT_ID('dbo.M_DeptSite','U') IS NULL
CREATE TABLE dbo.M_DeptSite (
    Department  nvarchar(200) NOT NULL CONSTRAINT PK_M_DeptSite PRIMARY KEY,
    Site        nvarchar(10)  NOT NULL,              -- FAC / HQ / NONE
    CreatedBy   nvarchar(50)  NOT NULL,
    CreatedAt   datetime2     NOT NULL CONSTRAINT DF_M_DeptSite_CreatedAt DEFAULT SYSDATETIME(),
    UpdatedBy   nvarchar(50)  NULL,
    UpdatedAt   datetime2     NULL,
    IsActive    bit           NOT NULL CONSTRAINT DF_M_DeptSite_IsActive DEFAULT 1
);
GO

IF OBJECT_ID('dbo.M_EmpSite','U') IS NULL
CREATE TABLE dbo.M_EmpSite (
    EmpCode     nvarchar(10)  NOT NULL CONSTRAINT PK_M_EmpSite PRIMARY KEY,
    Site        nvarchar(10)  NOT NULL,              -- FAC / HQ / NONE (ทับค่าของแผนก)
    Note        nvarchar(500) NULL,
    CreatedBy   nvarchar(50)  NOT NULL,
    CreatedAt   datetime2     NOT NULL CONSTRAINT DF_M_EmpSite_CreatedAt DEFAULT SYSDATETIME(),
    UpdatedBy   nvarchar(50)  NULL,
    UpdatedAt   datetime2     NULL,
    IsActive    bit           NOT NULL CONSTRAINT DF_M_EmpSite_IsActive DEFAULT 1
);
GO

IF OBJECT_ID('dbo.M_Prize','U') IS NULL
CREATE TABLE dbo.M_Prize (
    PrizeId     int IDENTITY(1,1) NOT NULL CONSTRAINT PK_M_Prize PRIMARY KEY,
    EventId     int           NOT NULL CONSTRAINT FK_M_Prize_Event REFERENCES dbo.M_Event(EventId),
    PrizeType   nvarchar(10)  NOT NULL,              -- GIFT / LUCKY / GRAND
    PrizeName   nvarchar(200) NOT NULL,
    Qty         int           NOT NULL,
    SortOrder   int           NOT NULL CONSTRAINT DF_M_Prize_SortOrder DEFAULT 0,
    CreatedBy   nvarchar(50)  NOT NULL,
    CreatedAt   datetime2     NOT NULL CONSTRAINT DF_M_Prize_CreatedAt DEFAULT SYSDATETIME(),
    UpdatedBy   nvarchar(50)  NULL,
    UpdatedAt   datetime2     NULL,
    IsActive    bit           NOT NULL CONSTRAINT DF_M_Prize_IsActive DEFAULT 1
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_M_Prize_EventId')
    CREATE INDEX IX_M_Prize_EventId ON dbo.M_Prize (EventId, PrizeType);
GO

IF OBJECT_ID('dbo.T_Checkin','U') IS NULL
CREATE TABLE dbo.T_Checkin (
    CheckinId   int IDENTITY(1,1) NOT NULL CONSTRAINT PK_T_Checkin PRIMARY KEY,
    EventId     int           NOT NULL CONSTRAINT FK_T_Checkin_Event REFERENCES dbo.M_Event(EventId),
    EmpCode     nvarchar(10)  NOT NULL,
    CheckinAt   datetime2     NOT NULL,
    Method      nvarchar(10)  NOT NULL,              -- SCAN / SELF / MANUAL
    CreatedBy   nvarchar(50)  NOT NULL,
    CreatedAt   datetime2     NOT NULL CONSTRAINT DF_T_Checkin_CreatedAt DEFAULT SYSDATETIME(),
    UpdatedBy   nvarchar(50)  NULL,
    UpdatedAt   datetime2     NULL,
    IsActive    bit           NOT NULL CONSTRAINT DF_T_Checkin_IsActive DEFAULT 1  -- 0 = ยกเลิกเช็คอิน
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_T_Checkin_Event_Emp')
    CREATE UNIQUE INDEX UX_T_Checkin_Event_Emp ON dbo.T_Checkin (EventId, EmpCode) WHERE IsActive = 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_T_Checkin_Event_At')
    CREATE INDEX IX_T_Checkin_Event_At ON dbo.T_Checkin (EventId, CheckinAt DESC) INCLUDE (EmpCode, IsActive);
GO

IF OBJECT_ID('dbo.T_Draw','U') IS NULL
CREATE TABLE dbo.T_Draw (
    DrawId      int IDENTITY(1,1) NOT NULL CONSTRAINT PK_T_Draw PRIMARY KEY,
    EventId     int           NOT NULL CONSTRAINT FK_T_Draw_Event REFERENCES dbo.M_Event(EventId),
    PrizeId     int           NOT NULL CONSTRAINT FK_T_Draw_Prize REFERENCES dbo.M_Prize(PrizeId),
    EmpCode     nvarchar(10)  NOT NULL,
    BatchNo     int           NOT NULL,              -- รอบการกดสุ่ม (ใช้แสดงผลบนจอ)
    Status      nvarchar(10)  NOT NULL,              -- WON / CLAIMED / VOID
    DrawnAt     datetime2     NOT NULL,
    ClaimedAt   datetime2     NULL,
    ClaimedBy   nvarchar(50)  NULL,
    VoidReason  nvarchar(500) NULL,
    CreatedBy   nvarchar(50)  NOT NULL,
    CreatedAt   datetime2     NOT NULL CONSTRAINT DF_T_Draw_CreatedAt DEFAULT SYSDATETIME(),
    UpdatedBy   nvarchar(50)  NULL,
    UpdatedAt   datetime2     NULL,
    IsActive    bit           NOT NULL CONSTRAINT DF_T_Draw_IsActive DEFAULT 1
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_T_Draw_Event')
    CREATE INDEX IX_T_Draw_Event ON dbo.T_Draw (EventId, Status) INCLUDE (PrizeId, EmpCode, BatchNo);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_T_Draw_EmpCode')
    CREATE INDEX IX_T_Draw_EmpCode ON dbo.T_Draw (EmpCode) INCLUDE (EventId, PrizeId, Status);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_T_Draw_PrizeId')
    CREATE INDEX IX_T_Draw_PrizeId ON dbo.T_Draw (PrizeId, Status);
GO

IF OBJECT_ID('dbo.M_AppUser','U') IS NULL
CREATE TABLE dbo.M_AppUser (
    UserName    nvarchar(100) NOT NULL CONSTRAINT PK_M_AppUser PRIMARY KEY,  -- AD SamAccount
    Role        nvarchar(10)  NOT NULL,              -- ADMIN / STAFF
    CreatedBy   nvarchar(50)  NOT NULL,
    CreatedAt   datetime2     NOT NULL CONSTRAINT DF_M_AppUser_CreatedAt DEFAULT SYSDATETIME(),
    UpdatedBy   nvarchar(50)  NULL,
    UpdatedAt   datetime2     NULL,
    IsActive    bit           NOT NULL CONSTRAINT DF_M_AppUser_IsActive DEFAULT 1
);
GO

IF OBJECT_ID('dbo.T_AuditLog','U') IS NULL
CREATE TABLE dbo.T_AuditLog (
    LogId       bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_T_AuditLog PRIMARY KEY,
    EventId     int           NULL,
    Action      nvarchar(50)  NOT NULL,
    RefKey      nvarchar(50)  NULL,
    Detail      nvarchar(1000) NULL,
    ActionBy    nvarchar(50)  NOT NULL,
    ActionAt    datetime2     NOT NULL CONSTRAINT DF_T_AuditLog_ActionAt DEFAULT SYSDATETIME()
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_T_AuditLog_ActionAt')
    CREATE INDEX IX_T_AuditLog_ActionAt ON dbo.T_AuditLog (ActionAt DESC);
GO

-- ฝั่งของพนักงาน = ค่ารายคน ถ้าไม่มีใช้ค่าของแผนก
IF OBJECT_ID('dbo.vw_EmployeeSite','V') IS NOT NULL DROP VIEW dbo.vw_EmployeeSite;
GO
CREATE VIEW dbo.vw_EmployeeSite
AS
SELECT e.EmpCode, e.FullName, e.SamAccount, e.Email, e.Company, e.Department, e.Source, e.InSource, e.IsActive,
       COALESCE(es.Site, ds.Site) AS Site,
       CASE WHEN es.EmpCode IS NOT NULL THEN N'EMP' WHEN ds.Department IS NOT NULL THEN N'DEPT' ELSE NULL END AS SiteFrom
FROM dbo.M_Employee e
LEFT JOIN dbo.M_EmpSite  es ON es.EmpCode = e.EmpCode AND es.IsActive = 1
LEFT JOIN dbo.M_DeptSite ds ON ds.Department = ISNULL(e.Department, N'') AND ds.IsActive = 1;
GO
