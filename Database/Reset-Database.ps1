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
if($DatabaseName -cne 'DiveMarketplaceDb'){ throw 'This release reset script is restricted to DiveMarketplaceDb.' }
& (Join-Path $PSScriptRoot 'Backup-Database.ps1') -DatabaseName $DatabaseName -BackupPath $BackupPath -ServerInstance $ServerInstance -TrustServerCertificate:$TrustServerCertificate
if($LASTEXITCODE -ne 0){ throw 'Verified backup is mandatory before reset.' }
if(-not $PSCmdlet.ShouldProcess("$ServerInstance / $DatabaseName",'Drop, recreate, migrate, seed approved reference data, and verify')){ return }
$sqlcmd=(Get-Command sqlcmd -ErrorAction Stop).Source
$dropQuery="IF DB_NAME(DB_ID(N'$DatabaseName'))<>N'$DatabaseName' THROW 50031,'Exact database identity was not verified.',1; ALTER DATABASE [$DatabaseName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$DatabaseName];"
$args=@('-S',$ServerInstance,'-d','master','-E','-b','-I','-W','-Nm','-Q',$dropQuery)
if($TrustServerCertificate){ $args+='-C' }
& $sqlcmd @args
if($LASTEXITCODE -ne 0){ throw 'Database reset stopped because drop failed.' }
& (Join-Path $PSScriptRoot 'Install-Database.ps1') -DatabaseName $DatabaseName -ServerInstance $ServerInstance -EncryptMode Mandatory -TrustServerCertificate:$TrustServerCertificate
if($LASTEXITCODE -ne 0){ throw 'Database recreation or verification failed. Recover from the verified backup.' }
Write-Host "Database reset completed and verified: $ServerInstance / $DatabaseName"
