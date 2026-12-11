<#
.SYNOPSIS
    TrackerKerja Modern — CLI Import Data (.ZIP / .SQL) dari Terminal.
.DESCRIPTION
    Menjalankan import paket sinkronisasi .zip atau dump .sql langsung ke server/database
    melalui CLI (mendukung eksekusi lokal maupun di dalam container Docker).
.EXAMPLE
    .\import-cli.ps1 -File "C:\backup\trackerkerja.zip"
.EXAMPLE
    .\import-cli.ps1 -File "C:\backup\dump.sql" -Clean
.EXAMPLE
    .\import-cli.ps1 -File "C:\backup\trackerkerja.zip" -DockerContainer "trackerkerja-backend"
#>
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [string]$File,

    [switch]$Clean,

    [string]$TriggeredBy = "cli-import",

    [string]$DockerContainer = ""
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path -LiteralPath $File)) {
    Write-Error "File tidak ditemukan: $File"
    exit 1
}

$resolvedFile = (Resolve-Path -LiteralPath $File).Path
$ext = [System.IO.Path]::GetExtension($resolvedFile).ToLowerInvariant()
if ($ext -ne ".zip" -and $ext -ne ".sql") {
    Write-Error "Format file tidak didukung ($ext). Gunakan file .zip atau .sql."
    exit 1
}

$extraArgs = @()
if ($Clean) { $extraArgs += "--clean" }
if (-not [string]::IsNullOrWhiteSpace($TriggeredBy)) {
    $extraArgs += "--triggered-by"
    $extraArgs += $TriggeredBy
}

if (-not [string]::IsNullOrWhiteSpace($DockerContainer)) {
    $fileName = [System.IO.Path]::GetFileName($resolvedFile)
    $remotePath = "/tmp/cli_import_$fileName"
    Write-Host "[Docker] Menyalin '$resolvedFile' ke container '$DockerContainer:$remotePath'..." -ForegroundColor Cyan
    & docker cp $resolvedFile "${DockerContainer}:${remotePath}"
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    try {
        Write-Host "[Docker] Menjalankan CLI import di dalam container '$DockerContainer'..." -ForegroundColor Cyan
        & docker exec -i $DockerContainer dotnet TrackerKerja.WebApi.dll import $remotePath @extraArgs
        $importExit = $LASTEXITCODE
    }
    finally {
        & docker exec $DockerContainer rm -f $remotePath 2>$null | Out-Null
    }
    exit $importExit
}

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$publishedDll = Join-Path $scriptDir "backend\src\TrackerKerja.WebApi\bin\Release\net8.0\publish\TrackerKerja.WebApi.dll"
$csproj = Join-Path $scriptDir "backend\src\TrackerKerja.WebApi\TrackerKerja.WebApi.csproj"

if (Test-Path -LiteralPath $publishedDll) {
    & dotnet $publishedDll import $resolvedFile @extraArgs
    exit $LASTEXITCODE
}

& dotnet run --project $csproj -- import $resolvedFile @extraArgs
exit $LASTEXITCODE
