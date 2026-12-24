# Author: Jaco Smit & Google Gemini
# Date: 2026-12-17
<#
.SYNOPSIS
    Compiles JNS.AirfieldOps.dll against Sea Power's installed BepInEx 5, Harmony, and UnityEngine assemblies.
#>
[CmdletBinding()]
param(
    [string]$GameDir = "E:\SteamLibrary\steamapps\common\Sea Power",
    [string]$CscPath = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$modRoot = Split-Path -Parent $scriptDir
$srcDir = Join-Path $scriptDir "src"
$outDll = Join-Path $modRoot "JNS.AirfieldOps.dll"
$logFile = Join-Path $scriptDir "build.log"

function Write-BuildLog([string]$Level, [string]$Message) {
    $line = "[$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')] [$Level] $Message"
    Add-Content -Path $logFile -Value $line -Encoding UTF8
    if ($Level -eq "ERROR") { Write-Error $Message } else { Write-Output $Message }
}

if (Test-Path $logFile) {
    $fi = Get-Item $logFile
    if ($fi.Length -gt 262144) { Move-Item $logFile "$logFile.old" -Force }
}

if (-not (Test-Path $CscPath)) { Write-BuildLog "ERROR" "C# compiler not found: $CscPath"; exit 1 }

$bepCore = Join-Path $GameDir "BepInEx\core"
$managed = Join-Path $GameDir "Sea Power_Data\Managed"

$refs = @(
    (Join-Path $managed "mscorlib.dll"),
    (Join-Path $managed "netstandard.dll"),
    (Join-Path $managed "System.dll"),
    (Join-Path $managed "System.Core.dll"),
    (Join-Path $bepCore "BepInEx.dll"),
    (Join-Path $bepCore "0Harmony.dll"),
    (Join-Path $managed "UnityEngine.dll"),
    (Join-Path $managed "UnityEngine.CoreModule.dll"),
    (Join-Path $managed "UnityEngine.InputLegacyModule.dll"),
    (Join-Path $managed "UnityEngine.IMGUIModule.dll"),
    (Join-Path $managed "UnityEngine.TextRenderingModule.dll")
)

foreach ($r in $refs) {
    if (-not (Test-Path $r)) { Write-BuildLog "ERROR" "Missing reference assembly: $r"; exit 1 }
}

$sources = Get-ChildItem -Path $srcDir -Filter "*.cs" | Sort-Object Name | ForEach-Object { $_.FullName }
if (-not $sources) { Write-BuildLog "ERROR" "No C# source files found in $srcDir"; exit 1 }

$argsList = @(
    "/nologo",
    "/noconfig",
    "/nostdlib+",
    "/target:library",
    "/optimize+",
    "/langversion:5",
    "/warn:4",
    "/out:$outDll"
)
foreach ($r in $refs) { $argsList += "/reference:$r" }
$argsList += $sources

Write-BuildLog "INFO" "Compiling JNS.AirfieldOps.dll..."
$output = & $CscPath @argsList 2>&1
$exitCode = $LASTEXITCODE
foreach ($o in $output) { Write-BuildLog "INFO" "$o" }

if ($exitCode -ne 0) {
    Write-BuildLog "ERROR" "Compilation failed with exit code $exitCode."
    exit $exitCode
}

$size = (Get-Item $outDll).Length
Write-BuildLog "INFO" "Build succeeded: $outDll ($size bytes)."
