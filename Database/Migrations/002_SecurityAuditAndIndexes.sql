:on error exit
USE [$(DatabaseName)];
GO
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;
    IF OBJECT_ID(N'dbo.SchemaMigrations', N'U') IS NULL THROW 50002, 'Migration 001 must be applied first.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.SchemaMigrations WHERE Version = N'002')
    BEGIN
        IF COL_LENGTH(N'dbo.AppUsers', N'FailedLoginCount') IS NULL
            ALTER TABLE dbo.AppUsers ADD FailedLoginCount int NOT NULL CONSTRAINT DF_AppUsers_FailedLoginCount DEFAULT 0;
        IF COL_LENGTH(N'dbo.AppUsers', N'LockoutEndUtc') IS NULL
            ALTER TABLE dbo.AppUsers ADD LockoutEndUtc datetime2(0) NULL;
        IF COL_LENGTH(N'dbo.AppUsers', N'LastLoginAtUtc') IS NULL
            ALTER TABLE dbo.AppUsers ADD LastLoginAtUtc datetime2(0) NULL;

        IF OBJECT_ID(N'dbo.SecurityAuditEvents', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.SecurityAuditEvents
            (
                Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_SecurityAuditEvents PRIMARY KEY,
                ActorUserId int NULL,
                EventType nvarchar(100) NOT NULL,
                EntityType nvarchar(100) NOT NULL,
                EntityId nvarchar(100) NULL,
                Outcome nvarchar(30) NOT NULL,
                OccurredAtUtc datetime2(0) NOT NULL CONSTRAINT DF_SecurityAuditEvents_OccurredAtUtc DEFAULT SYSUTCDATETIME(),
                CONSTRAINT FK_SecurityAuditEvents_Actor FOREIGN KEY (ActorUserId) REFERENCES dbo.AppUsers(Id),
                CONSTRAINT CK_SecurityAuditEvents_Outcome CHECK (Outcome IN (N'Succeeded', N'Denied', N'Failed'))
            );
        END;

        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Activities') AND name=N'IX_Activities_PublicSearch')
            CREATE INDEX IX_Activities_PublicSearch ON dbo.Activities(IsActive,ActivityCategoryId,Country,City,CreatedAt DESC) INCLUDE (DiveCenterId,Name,Price,CurrencyCode);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Activities') AND name=N'IX_Activities_DiveCenter')
            CREATE INDEX IX_Activities_DiveCenter ON dbo.Activities(DiveCenterId,IsActive,Name);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Instructors') AND name=N'IX_Instructors_DiveCenter')
            CREATE INDEX IX_Instructors_DiveCenter ON dbo.Instructors(DiveCenterId,IsActive,FirstName,LastName);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.DiveCenterApplications') AND name=N'IX_DiveCenterApplications_Status')
            CREATE INDEX IX_DiveCenterApplications_Status ON dbo.DiveCenterApplications(Status,CreatedAt DESC) INCLUDE (AppUserId,DiveCenterId);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.DiveCenterUsers') AND name=N'IX_DiveCenterUsers_AppUser')
            CREATE INDEX IX_DiveCenterUsers_AppUser ON dbo.DiveCenterUsers(AppUserId,DiveCenterId) INCLUDE (IsOwner);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Reservations') AND name=N'IX_Reservations_Customer')
            CREATE INDEX IX_Reservations_Customer ON dbo.Reservations(CustomerUserId,CreatedAt DESC);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Reservations') AND name=N'IX_Reservations_Center')
            CREATE INDEX IX_Reservations_Center ON dbo.Reservations(DiveCenterId,Status,ReservationDate) INCLUDE (TotalPrice,CurrencyCode,CreatedAt);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Photos') AND name=N'IX_Photos_Center')
            CREATE INDEX IX_Photos_Center ON dbo.Photos(DiveCenterId,IsCover DESC,Id);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Photos') AND name=N'IX_Photos_Activity')
            CREATE INDEX IX_Photos_Activity ON dbo.Photos(ActivityId,IsCover DESC,Id);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Photos') AND name=N'UX_Photos_CenterCover')
            CREATE UNIQUE INDEX UX_Photos_CenterCover ON dbo.Photos(DiveCenterId) WHERE DiveCenterId IS NOT NULL AND IsCover=1;
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Photos') AND name=N'UX_Photos_ActivityCover')
            CREATE UNIQUE INDEX UX_Photos_ActivityCover ON dbo.Photos(ActivityId) WHERE ActivityId IS NOT NULL AND IsCover=1;
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.Notifications') AND name=N'IX_Notifications_User')
            CREATE INDEX IX_Notifications_User ON dbo.Notifications(AppUserId,IsRead,Id DESC) INCLUDE (CreatedAt);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.SecurityAuditEvents') AND name=N'IX_SecurityAuditEvents_OccurredAt')
            CREATE INDEX IX_SecurityAuditEvents_OccurredAt ON dbo.SecurityAuditEvents(OccurredAtUtc DESC,EventType);

        INSERT dbo.SchemaMigrations(Version,Description) VALUES (N'002',N'Account lockout, security audit events, and query indexes');
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
