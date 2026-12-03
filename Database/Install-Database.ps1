[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z][A-Za-z0-9_]*$')][string]$DatabaseName,
    [string]$ServerInstance='localhost\SQLEXPRESS',
    [switch]$UseSqlAuthentication,
    [string]$SqlUser,
    [ValidateSet('Optional','Mandatory','Strict')][string]$EncryptMode='Mandatory',
    [switch]$TrustServerCertificate
)
$ErrorActionPreference='Stop'
$sqlcmd=(Get-Command sqlcmd -ErrorAction Stop).Source
if($UseSqlAuthentication -and [string]::IsNullOrWhiteSpace($SqlUser)){ throw 'SqlUser is required with UseSqlAuthentication.' }
if($UseSqlAuthentication -and [string]::IsNullOrWhiteSpace($env:SQLCMDPASSWORD)){ throw 'Set SQLCMDPASSWORD in the process environment; passwords are never accepted as script arguments.' }
$connectionArgs=@('-S',$ServerInstance,'-b','-I','-W','-N'+$EncryptMode.Substring(0,1).ToLowerInvariant())
if($TrustServerCertificate){ $connectionArgs+='-C' }
if($UseSqlAuthentication){ $connectionArgs+=@('-U',$SqlUser) } else { $connectionArgs+='-E' }
function Invoke-SqlFile([string]$Database,[string]$Path,[hashtable]$Variables){
    $args=@($connectionArgs)+@('-d',$Database,'-i',$Path)
    foreach($entry in $Variables.GetEnumerator()){ $args+=@('-v',('{0}={1}' -f $entry.Key,$entry.Value)) }
    & $sqlcmd @args
    if($LASTEXITCODE -ne 0){ throw "SQL execution failed: $Path" }
}
$variables=@{DatabaseName=$DatabaseName}
Invoke-SqlFile 'master' (Join-Path $PSScriptRoot '000_CreateDatabase.sql') $variables
Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'Migrations') -Filter '*.sql' -File | Sort-Object Name | ForEach-Object { Invoke-SqlFile $DatabaseName $_.FullName $variables }
Invoke-SqlFile $DatabaseName (Join-Path $PSScriptRoot 'ReferenceData\ActivityCategories.sql') $variables
Invoke-SqlFile $DatabaseName (Join-Path $PSScriptRoot 'VerifyDatabase.sql') $variables
Write-Host "Database installation verified for $ServerInstance / $DatabaseName."
