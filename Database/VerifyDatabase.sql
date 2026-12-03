:on error exit
USE [$(DatabaseName)];
GO
SET NOCOUNT ON;
DECLARE @RequiredTables table (Name sysname NOT NULL PRIMARY KEY);
INSERT @RequiredTables(Name) VALUES (N'Activities'),(N'ActivityCategories'),(N'AppUsers'),(N'DiveCenterApplications'),(N'DiveCenters'),(N'DiveCenterUsers'),(N'Instructors'),(N'Notifications'),(N'Photos'),(N'Reservations'),(N'SchemaMigrations'),(N'SecurityAuditEvents');
IF EXISTS (SELECT 1 FROM @RequiredTables required WHERE OBJECT_ID(N'dbo.'+required.Name,N'U') IS NULL)
    THROW 50020, 'One or more required tables are missing.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.SchemaMigrations WHERE Version=N'001') OR NOT EXISTS (SELECT 1 FROM dbo.SchemaMigrations WHERE Version=N'002')
    THROW 50021, 'Required schema migrations are not recorded.', 1;
IF COL_LENGTH(N'dbo.Photos',N'ImageData') IS NULL OR COL_LENGTH(N'dbo.AppUsers',N'FailedLoginCount') IS NULL
    THROW 50022, 'Required schema columns are missing.', 1;
IF (SELECT COUNT(*) FROM dbo.ActivityCategories WHERE Slug IN (N'scuba-course',N'try-dive',N'fun-dive',N'boat-dive',N'shore-dive',N'night-dive',N'wreck-dive',N'deep-dive',N'technical-dive',N'specialty-dive',N'dive-tour',N'liveaboard',N'equipment-rental',N'other'))<>14
    THROW 50023, 'Approved activity reference data is incomplete.', 1;
SELECT DB_NAME() DatabaseName,(SELECT COUNT(*) FROM dbo.SchemaMigrations) AppliedMigrationCount,(SELECT COUNT(*) FROM dbo.ActivityCategories) ActivityCategoryCount;
GO
