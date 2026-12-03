[CmdletBinding()]
param(
    [string]$ServerInstance = 'localhost\SQLEXPRESS',
    [Parameter(Mandatory)][string]$BackupDirectory,
    [switch]$TrustServerCertificate
)

$ErrorActionPreference = 'Stop'
if ($ServerInstance -notmatch '^(localhost|\.|\(local\))\\[A-Za-z0-9_]+$') {
    throw 'Backup/restore verification is restricted to a named local SQL Server instance.'
}

$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$resolvedBackupDirectory = [IO.Path]::GetFullPath($BackupDirectory)
if ($resolvedBackupDirectory.StartsWith($projectRoot, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Backup verification files must remain outside the repository.'
}
if (-not (Test-Path -LiteralPath $resolvedBackupDirectory -PathType Container)) {
    throw "Backup directory does not exist: $resolvedBackupDirectory"
}

$runId = [Guid]::NewGuid().ToString('N').Substring(0, 12)
$databaseName = "DiveMarketplaceRestore_$runId"
$backupPath = Join-Path $resolvedBackupDirectory "$databaseName.bak"
$sqlcmd = (Get-Command sqlcmd -ErrorAction Stop).Source
$connectionArgs = @('-S', $ServerInstance, '-E', '-Nm', '-b', '-I', '-W')
if ($TrustServerCertificate) { $connectionArgs += '-C' }

function Invoke-CheckedSql([string]$Database, [string]$Query) {
    & $sqlcmd @connectionArgs -d $Database -Q $Query
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed for disposable database $Database." }
}

try {
    & (Join-Path $projectRoot 'Database\Install-Database.ps1') `
        -ServerInstance $ServerInstance -DatabaseName $databaseName `
        -EncryptMode Mandatory -TrustServerCertificate:$TrustServerCertificate
    if ($LASTEXITCODE -ne 0) { throw 'Disposable database installation failed.' }

    Invoke-CheckedSql $databaseName "CREATE TABLE dbo.RestoreProbe(Id int NOT NULL PRIMARY KEY,Value nvarchar(50) NOT NULL); INSERT dbo.RestoreProbe VALUES(1,N'before-backup');"
    & (Join-Path $projectRoot 'Database\Backup-Database.ps1') `
        -ServerInstance $ServerInstance -DatabaseName $databaseName `
        -BackupPath $backupPath -TrustServerCertificate:$TrustServerCertificate
    if ($LASTEXITCODE -ne 0) { throw 'Disposable database backup failed.' }

    Invoke-CheckedSql $databaseName "UPDATE dbo.RestoreProbe SET Value=N'after-backup' WHERE Id=1;"
    $escapedBackupPath = $backupPath.Replace("'", "''")
    Invoke-CheckedSql 'master' "ALTER DATABASE [$databaseName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; RESTORE DATABASE [$databaseName] FROM DISK=N'$escapedBackupPath' WITH REPLACE,CHECKSUM,RECOVERY; ALTER DATABASE [$databaseName] SET MULTI_USER;"
    Invoke-CheckedSql $databaseName "IF (SELECT Value FROM dbo.RestoreProbe WHERE Id=1)<>N'before-backup' THROW 50050,'Restored value mismatch.',1; IF (SELECT COUNT(*) FROM dbo.SchemaMigrations)<>2 THROW 50051,'Migration history mismatch.',1; IF (SELECT COUNT(*) FROM dbo.ActivityCategories)<>14 THROW 50052,'Reference data mismatch.',1; SELECT DB_NAME() DatabaseName,Value RestoredValue FROM dbo.RestoreProbe;"
    Write-Host "Disposable backup/restore verification passed: $databaseName"
}
finally {
    Invoke-CheckedSql 'master' "IF DB_ID(N'$databaseName') IS NOT NULL BEGIN ALTER DATABASE [$databaseName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$databaseName]; END"
    if (Test-Path -LiteralPath $backupPath -PathType Leaf) {
        Remove-Item -LiteralPath $backupPath -Force -ErrorAction Stop
    }
    Invoke-CheckedSql 'master' "IF DB_ID(N'$databaseName') IS NOT NULL THROW 50053,'Disposable database cleanup failed.',1;"
    if (Test-Path -LiteralPath $backupPath) { throw 'Temporary backup cleanup failed.' }
}
