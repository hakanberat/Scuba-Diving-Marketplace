:on error exit
SET NOCOUNT ON;

IF N'$(DatabaseName)' NOT LIKE N'[A-Za-z]%' OR N'$(DatabaseName)' LIKE N'%[^A-Za-z0-9_]%'
    THROW 50001, 'DatabaseName must contain only letters, numbers, and underscores and start with a letter.', 1;

IF DB_ID(N'$(DatabaseName)') IS NULL
BEGIN
    DECLARE @sql nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(N'$(DatabaseName)') + N';';
    EXEC sys.sp_executesql @sql;
END;
GO
