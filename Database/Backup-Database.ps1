[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z][A-Za-z0-9_]*$')][string]$DatabaseName,
    [Parameter(Mandatory)][string]$BackupPath,
    [string]$ServerInstance='localhost\SQLEXPRESS',
    [switch]$TrustServerCertificate
)
$ErrorActionPreference='Stop'
$sqlcmd=(Get-Command sqlcmd -ErrorAction Stop).Source
$resolvedDirectory=[IO.Path]::GetFullPath((Split-Path -Parent $BackupPath))
$projectRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if($resolvedDirectory.StartsWith($projectRoot,[StringComparison]::OrdinalIgnoreCase)){ throw 'Database backups must be stored outside the project repository.' }
if(-not (Test-Path -LiteralPath $resolvedDirectory -PathType Container)){ throw "Backup directory does not exist: $resolvedDirectory" }
$escapedPath=[IO.Path]::GetFullPath($BackupPath).Replace("'","''")
$query="SET NOCOUNT ON; IF DB_NAME(DB_ID(N'$DatabaseName'))<>N'$DatabaseName' THROW 50030,'Exact database identity was not verified.',1; BACKUP DATABASE [$DatabaseName] TO DISK=N'$escapedPath' WITH COPY_ONLY,CHECKSUM,INIT,STATS=10; RESTORE VERIFYONLY FROM DISK=N'$escapedPath' WITH CHECKSUM; SELECT @@SERVERNAME ServerName,DB_NAME(DB_ID(N'$DatabaseName')) DatabaseName,N'$escapedPath' VerifiedBackupPath;"
$args=@('-S',$ServerInstance,'-d','master','-E','-b','-I','-W','-Nm','-Q',$query)
if($TrustServerCertificate){ $args+='-C' }
& $sqlcmd @args
if($LASTEXITCODE -ne 0){ throw 'Backup or RESTORE VERIFYONLY failed. No destructive action is permitted.' }
Write-Host "Backup created and verified: $escapedPath"
