:on error exit
USE [$(DatabaseName)];
GO
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @Categories table (Name nvarchar(100) NOT NULL, Slug nvarchar(100) NOT NULL PRIMARY KEY);
    INSERT @Categories(Name,Slug) VALUES
        (N'Scuba Course',N'scuba-course'),(N'Try Dive',N'try-dive'),(N'Fun Dive',N'fun-dive'),
        (N'Boat Dive',N'boat-dive'),(N'Shore Dive',N'shore-dive'),(N'Night Dive',N'night-dive'),
        (N'Wreck Dive',N'wreck-dive'),(N'Deep Dive',N'deep-dive'),(N'Technical Dive',N'technical-dive'),
        (N'Specialty Dive',N'specialty-dive'),(N'Dive Tour',N'dive-tour'),(N'Liveaboard',N'liveaboard'),
        (N'Equipment Rental',N'equipment-rental'),(N'Other',N'other');
    UPDATE target SET target.Name=source.Name FROM dbo.ActivityCategories target JOIN @Categories source ON source.Slug=target.Slug;
    INSERT dbo.ActivityCategories(Name,Slug,IsActive)
    SELECT source.Name,source.Slug,1 FROM @Categories source
    WHERE NOT EXISTS (SELECT 1 FROM dbo.ActivityCategories target WHERE target.Slug=source.Slug);
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
