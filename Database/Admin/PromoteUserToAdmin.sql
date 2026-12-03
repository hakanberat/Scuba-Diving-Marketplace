:on error exit
USE [$(DatabaseName)];
GO
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO
IF N'$(AdminEmail)'=N'' OR N'$(AdminEmail)'=N'REPLACE_WITH_REGISTERED_EMAIL'
    THROW 50010, 'Pass a registered email with -v AdminEmail="user@example.com".', 1;
BEGIN TRY
    BEGIN TRANSACTION;
    IF NOT EXISTS (SELECT 1 FROM dbo.AppUsers WHERE Email=LOWER(LTRIM(RTRIM(N'$(AdminEmail)'))) AND IsActive=1)
        THROW 50011, 'No active registered user was found for the supplied email.', 1;
    UPDATE dbo.AppUsers SET Role=N'Admin' WHERE Email=LOWER(LTRIM(RTRIM(N'$(AdminEmail)'))) AND IsActive=1;
    INSERT dbo.SecurityAuditEvents(ActorUserId,EventType,EntityType,EntityId,Outcome)
    SELECT Id,N'FirstAdministratorPromoted',N'AppUser',CONVERT(nvarchar(100),Id),N'Succeeded'
    FROM dbo.AppUsers WHERE Email=LOWER(LTRIM(RTRIM(N'$(AdminEmail)')));
    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
