[CmdletBinding(SupportsShouldProcess,ConfirmImpact='High')]
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z][A-Za-z0-9_]*$')][string]$DatabaseName,
    [Parameter(Mandatory)][string]$ConfirmDatabaseName,
    [Parameter(Mandatory)][string]$BackupPath,
    [string]$ServerInstance='localhost\SQLEXPRESS',
    [switch]$TrustServerCertificate
)
$ErrorActionPreference='Stop'
if($DatabaseName -cne $ConfirmDatabaseName){ throw 'ConfirmDatabaseName must exactly match DatabaseName.' }
if($DatabaseName -cne 'DiveMarketplaceDb'){ throw 'This restore script is restricted to DiveMarketplaceDb.' }
$projectRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$resolvedBackup=[IO.Path]::GetFullPath($BackupPath)
if($resolvedBackup.StartsWith($projectRoot,[StringComparison]::OrdinalIgnoreCase)){ throw 'Database backups must be outside the project repository.' }
if(-not (Test-Path -LiteralPath $resolvedBackup -PathType Leaf)){ throw "Backup file does not exist: $resolvedBackup" }
$sqlcmd=(Get-Command sqlcmd -ErrorAction Stop).Source
$escapedPath=$resolvedBackup.Replace("'","''")
$connectionArgs=@('-S',$ServerInstance,'-d','master','-E','-b','-I','-W','-Nm')
if($TrustServerCertificate){ $connectionArgs+='-C' }
& $sqlcmd @connectionArgs -Q "RESTORE VERIFYONLY FROM DISK=N'$escapedPath' WITH CHECKSUM;"
if($LASTEXITCODE -ne 0){ throw 'Backup verification failed. The target database was not modified.' }
if(-not $PSCmdlet.ShouldProcess("$ServerInstance / $DatabaseName","Replace the database from verified backup $resolvedBackup")){ return }
$query="IF DB_ID(N'$DatabaseName') IS NOT NULL ALTER DATABASE [$DatabaseName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; RESTORE DATABASE [$DatabaseName] FROM DISK=N'$escapedPath' WITH REPLACE,CHECKSUM,RECOVERY; ALTER DATABASE [$DatabaseName] SET MULTI_USER; SELECT @@SERVERNAME ServerName,DB_NAME(DB_ID(N'$DatabaseName')) DatabaseName;"
& $sqlcmd @connectionArgs -Q $query
if($LASTEXITCODE -ne 0){ throw 'Restore failed. Inspect SQL Server state before any further operation.' }
Write-Host "Database restore completed: $ServerInstance / $DatabaseName"
