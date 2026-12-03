:on error exit
USE [$(DatabaseName)];
GO
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.SchemaMigrations', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.SchemaMigrations
        (
            Version nvarchar(50) NOT NULL CONSTRAINT PK_SchemaMigrations PRIMARY KEY,
            Description nvarchar(200) NOT NULL,
            AppliedAtUtc datetime2(0) NOT NULL CONSTRAINT DF_SchemaMigrations_AppliedAtUtc DEFAULT SYSUTCDATETIME()
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.SchemaMigrations WHERE Version = N'001')
    BEGIN
        IF OBJECT_ID(N'dbo.DiveCenters', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.DiveCenters
            (
                Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_DiveCenters PRIMARY KEY,
                Name nvarchar(200) NOT NULL,
                Description nvarchar(max) NULL,
                Country nvarchar(100) NULL,
                City nvarchar(100) NULL,
                Address nvarchar(500) NULL,
                MapLocation nvarchar(500) NULL,
                Phone nvarchar(50) NULL,
                Email nvarchar(200) NULL,
                Website nvarchar(300) NULL,
                LogoUrl nvarchar(500) NULL,
                IsActive bit NOT NULL CONSTRAINT DF_DiveCenters_IsActive DEFAULT 1,
                CreatedAt datetime2(0) NOT NULL CONSTRAINT DF_DiveCenters_CreatedAt DEFAULT SYSUTCDATETIME()
            );
        END;

        IF OBJECT_ID(N'dbo.AppUsers', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.AppUsers
            (
                Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_AppUsers PRIMARY KEY,
                FirstName nvarchar(100) NOT NULL,
                LastName nvarchar(100) NOT NULL,
                Email nvarchar(200) NOT NULL,
                PasswordHash nvarchar(1000) NOT NULL,
                Role nvarchar(20) NOT NULL,
                Phone nvarchar(50) NULL,
                IsActive bit NOT NULL CONSTRAINT DF_AppUsers_IsActive DEFAULT 1,
                FailedLoginCount int NOT NULL CONSTRAINT DF_AppUsers_FailedLoginCount DEFAULT 0,
                LockoutEndUtc datetime2(0) NULL,
                LastLoginAtUtc datetime2(0) NULL,
                CreatedAt datetime2(0) NOT NULL CONSTRAINT DF_AppUsers_CreatedAt DEFAULT SYSUTCDATETIME(),
                CONSTRAINT UQ_AppUsers_Email UNIQUE (Email),
                CONSTRAINT CK_AppUsers_Role CHECK (Role IN (N'Admin', N'DiveCenter', N'Customer')),
                CONSTRAINT CK_AppUsers_FailedLoginCount CHECK (FailedLoginCount >= 0)
            );
        END;

        IF OBJECT_ID(N'dbo.DiveCenterUsers', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.DiveCenterUsers
            (
                Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_DiveCenterUsers PRIMARY KEY,
                DiveCenterId int NOT NULL,
                AppUserId int NOT NULL,
                IsOwner bit NOT NULL CONSTRAINT DF_DiveCenterUsers_IsOwner DEFAULT 1,
                CreatedAt datetime2(0) NOT NULL CONSTRAINT DF_DiveCenterUsers_CreatedAt DEFAULT SYSUTCDATETIME(),
                CONSTRAINT FK_DiveCenterUsers_DiveCenters FOREIGN KEY (DiveCenterId) REFERENCES dbo.DiveCenters(Id),
                CONSTRAINT FK_DiveCenterUsers_AppUsers FOREIGN KEY (AppUserId) REFERENCES dbo.AppUsers(Id),
                CONSTRAINT UQ_DiveCenterUsers_CenterUser UNIQUE (DiveCenterId, AppUserId)
            );
        END;

        IF OBJECT_ID(N'dbo.ActivityCategories', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.ActivityCategories
            (
                Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ActivityCategories PRIMARY KEY,
                Name nvarchar(100) NOT NULL,
                Slug nvarchar(100) NOT NULL,
                IsActive bit NOT NULL CONSTRAINT DF_ActivityCategories_IsActive DEFAULT 1,
                CONSTRAINT UQ_ActivityCategories_Slug UNIQUE (Slug)
            );
        END;

        IF OBJECT_ID(N'dbo.Instructors', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.Instructors
            (
                Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Instructors PRIMARY KEY,
                DiveCenterId int NOT NULL,
                FirstName nvarchar(100) NOT NULL,
                LastName nvarchar(100) NOT NULL,
                Bio nvarchar(max) NULL,
                PhotoUrl nvarchar(500) NULL,
                CertificationAgency nvarchar(50) NULL,
                InstructorNumber nvarchar(100) NULL,
                IsActive bit NOT NULL CONSTRAINT DF_Instructors_IsActive DEFAULT 1,
                CreatedAt datetime2(0) NOT NULL CONSTRAINT DF_Instructors_CreatedAt DEFAULT SYSUTCDATETIME(),
                CONSTRAINT FK_Instructors_DiveCenters FOREIGN KEY (DiveCenterId) REFERENCES dbo.DiveCenters(Id)
            );
        END;

        IF OBJECT_ID(N'dbo.Activities', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.Activities
            (
                Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Activities PRIMARY KEY,
                DiveCenterId int NOT NULL,
                ActivityCategoryId int NOT NULL,
                Name nvarchar(200) NOT NULL,
                ShortDescription nvarchar(500) NULL,
                Description nvarchar(max) NULL,
                Country nvarchar(100) NULL,
                City nvarchar(100) NULL,
                Location nvarchar(500) NULL,
                MapLocation nvarchar(500) NULL,
                Price decimal(18,2) NOT NULL,
                CurrencyCode char(3) NOT NULL,
                Duration nvarchar(100) NULL,
                MinimumAge int NULL,
                MinimumCertification nvarchar(200) NULL,
                MaxParticipants int NULL,
                Included nvarchar(max) NULL,
                NotIncluded nvarchar(max) NULL,
                Requirements nvarchar(max) NULL,
                MainImageUrl nvarchar(500) NULL,
                IsActive bit NOT NULL CONSTRAINT DF_Activities_IsActive DEFAULT 1,
                CreatedAt datetime2(0) NOT NULL CONSTRAINT DF_Activities_CreatedAt DEFAULT SYSUTCDATETIME(),
                UpdatedAt datetime2(0) NULL,
                CONSTRAINT FK_Activities_DiveCenters FOREIGN KEY (DiveCenterId) REFERENCES dbo.DiveCenters(Id),
                CONSTRAINT FK_Activities_ActivityCategories FOREIGN KEY (ActivityCategoryId) REFERENCES dbo.ActivityCategories(Id),
                CONSTRAINT CK_Activities_Price CHECK (Price >= 0),
                CONSTRAINT CK_Activities_CurrencyCode CHECK (CurrencyCode IN ('TRY', 'USD', 'EUR', 'GBP')),
                CONSTRAINT CK_Activities_MinimumAge CHECK (MinimumAge IS NULL OR MinimumAge BETWEEN 0 AND 120),
                CONSTRAINT CK_Activities_MaxParticipants CHECK (MaxParticipants IS NULL OR MaxParticipants > 0),
                CONSTRAINT UQ_Activities_IdCenter UNIQUE (Id, DiveCenterId)
            );
        END;

        IF OBJECT_ID(N'dbo.Reservations', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.Reservations
            (
                Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Reservations PRIMARY KEY,
                ReservationNumber nvarchar(60) NOT NULL,
                ActivityId int NOT NULL,
                DiveCenterId int NOT NULL,
                CustomerUserId int NOT NULL,
                ReservationDate date NOT NULL,
                Participants int NOT NULL,
                UnitPrice decimal(18,2) NOT NULL,
                CurrencyCode char(3) NOT NULL,
                TotalPrice decimal(18,2) NOT NULL,
                Status nvarchar(20) NOT NULL CONSTRAINT DF_Reservations_Status DEFAULT N'Pending',
                CustomerNotes nvarchar(2000) NULL,
                DiveCenterNotes nvarchar(2000) NULL,
                ContactEmail nvarchar(200) NULL,
                ContactPhone nvarchar(50) NULL,
                ContactWhatsApp nvarchar(50) NULL,
                ContactByEmail bit NOT NULL CONSTRAINT DF_Reservations_ContactByEmail DEFAULT 0,
                ContactByPhone bit NOT NULL CONSTRAINT DF_Reservations_ContactByPhone DEFAULT 0,
                ContactByWhatsApp bit NOT NULL CONSTRAINT DF_Reservations_ContactByWhatsApp DEFAULT 0,
                CreatedAt datetime2(0) NOT NULL CONSTRAINT DF_Reservations_CreatedAt DEFAULT SYSUTCDATETIME(),
                UpdatedAt datetime2(0) NULL,
                ConfirmedAt datetime2(0) NULL,
                CancelledAt datetime2(0) NULL,
                CONSTRAINT UQ_Reservations_ReservationNumber UNIQUE (ReservationNumber),
                CONSTRAINT FK_Reservations_Activities FOREIGN KEY (ActivityId, DiveCenterId) REFERENCES dbo.Activities(Id, DiveCenterId),
                CONSTRAINT FK_Reservations_DiveCenters FOREIGN KEY (DiveCenterId) REFERENCES dbo.DiveCenters(Id),
                CONSTRAINT FK_Reservations_AppUsers FOREIGN KEY (CustomerUserId) REFERENCES dbo.AppUsers(Id),
                CONSTRAINT CK_Reservations_Participants CHECK (Participants > 0),
                CONSTRAINT CK_Reservations_UnitPrice CHECK (UnitPrice >= 0),
                CONSTRAINT CK_Reservations_TotalPrice CHECK (TotalPrice = UnitPrice * Participants),
                CONSTRAINT CK_Reservations_CurrencyCode CHECK (CurrencyCode IN ('TRY', 'USD', 'EUR', 'GBP')),
                CONSTRAINT CK_Reservations_Status CHECK (Status IN (N'Pending', N'Confirmed', N'Rejected', N'Cancelled')),
                CONSTRAINT CK_Reservations_ContactMethod CHECK (ContactByEmail = 1 OR ContactByPhone = 1 OR ContactByWhatsApp = 1),
                CONSTRAINT CK_Reservations_WhatsApp CHECK (ContactByWhatsApp = 0 OR ContactWhatsApp IS NOT NULL)
            );
        END;

        IF OBJECT_ID(N'dbo.Photos', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.Photos
            (
                Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Photos PRIMARY KEY,
                DiveCenterId int NULL,
                ActivityId int NULL,
                ImageUrl nvarchar(500) NOT NULL,
                Caption nvarchar(200) NULL,
                IsCover bit NOT NULL CONSTRAINT DF_Photos_IsCover DEFAULT 0,
                ImageData varbinary(max) NULL,
                ContentType nvarchar(100) NULL,
                CreatedAt datetime2(0) NOT NULL CONSTRAINT DF_Photos_CreatedAt DEFAULT SYSUTCDATETIME(),
                CONSTRAINT FK_Photos_DiveCenters FOREIGN KEY (DiveCenterId) REFERENCES dbo.DiveCenters(Id),
                CONSTRAINT FK_Photos_Activities FOREIGN KEY (ActivityId) REFERENCES dbo.Activities(Id),
                CONSTRAINT CK_Photos_OneParent CHECK ((DiveCenterId IS NOT NULL AND ActivityId IS NULL) OR (DiveCenterId IS NULL AND ActivityId IS NOT NULL)),
                CONSTRAINT CK_Photos_ContentPair CHECK ((ImageData IS NULL AND ContentType IS NULL) OR (ImageData IS NOT NULL AND ContentType IN (N'image/jpeg', N'image/png', N'image/webp')))
            );
        END;

        IF OBJECT_ID(N'dbo.DiveCenterApplications', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.DiveCenterApplications
            (
                Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_DiveCenterApplications PRIMARY KEY,
                AppUserId int NOT NULL,
                Name nvarchar(200) NOT NULL,
                Description nvarchar(max) NULL,
                Country nvarchar(100) NOT NULL,
                City nvarchar(100) NOT NULL,
                Address nvarchar(500) NULL,
                Phone nvarchar(50) NULL,
                Website nvarchar(300) NULL,
                MapLocation nvarchar(500) NULL,
                Status nvarchar(20) NOT NULL CONSTRAINT DF_DiveCenterApplications_Status DEFAULT N'Pending',
                ReviewNotes nvarchar(2000) NULL,
                DiveCenterId int NULL,
                CreatedAt datetime2(0) NOT NULL CONSTRAINT DF_DiveCenterApplications_CreatedAt DEFAULT SYSUTCDATETIME(),
                ReviewedAt datetime2(0) NULL,
                ReviewedByUserId int NULL,
                CONSTRAINT UQ_DiveCenterApplications_AppUser UNIQUE (AppUserId),
                CONSTRAINT FK_DiveCenterApplications_AppUsers FOREIGN KEY (AppUserId) REFERENCES dbo.AppUsers(Id),
                CONSTRAINT FK_DiveCenterApplications_DiveCenters FOREIGN KEY (DiveCenterId) REFERENCES dbo.DiveCenters(Id),
                CONSTRAINT FK_DiveCenterApplications_ReviewedBy FOREIGN KEY (ReviewedByUserId) REFERENCES dbo.AppUsers(Id),
                CONSTRAINT CK_DiveCenterApplications_Status CHECK (Status IN (N'Pending', N'Approved', N'Rejected'))
            );
        END;

        IF OBJECT_ID(N'dbo.Notifications', N'U') IS NULL
        BEGIN
            CREATE TABLE dbo.Notifications
            (
                Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Notifications PRIMARY KEY,
                AppUserId int NOT NULL,
                EventKey nvarchar(100) NOT NULL,
                Title nvarchar(200) NOT NULL,
                Message nvarchar(1000) NOT NULL,
                LinkUrl nvarchar(300) NOT NULL,
                IsRead bit NOT NULL CONSTRAINT DF_Notifications_IsRead DEFAULT 0,
                CreatedAt datetime2(0) NOT NULL CONSTRAINT DF_Notifications_CreatedAt DEFAULT SYSUTCDATETIME(),
                CONSTRAINT FK_Notifications_AppUsers FOREIGN KEY (AppUserId) REFERENCES dbo.AppUsers(Id),
                CONSTRAINT UQ_Notifications_UserEvent UNIQUE (AppUserId, EventKey)
            );
        END;

        INSERT dbo.SchemaMigrations(Version, Description) VALUES (N'001', N'Initial marketplace schema');
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
