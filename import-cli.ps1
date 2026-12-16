<#
.SYNOPSIS
    TrackerKerja Modern — CLI Import Data (Server Induk / File Lokal .ZIP & .SQL).
.DESCRIPTION
    Menjalankan import data melalui terminal server:
    1) Langsung dari Server Induk (Remote Host) dengan verifikasi Password Admin:
       - Token (-Token)
       - Password Admin (-AdminPassword)
       - Host Server Induk (-HostUrl)
       - SSL Enable (-Ssl true/false)
       - Pengosongan Data (-Clean true/false)
    2) Dari file paket lokal (.zip atau .sql) menggunakan parameter -File.
.EXAMPLE
    .\import-cli.ps1 -HostUrl "https://tracker.saidilmuna.space" -Token "SYNC_TOKEN_ANDA" -AdminPassword "PasswordAdmin!" -Ssl true -Clean false
.EXAMPLE
    .\import-cli.ps1 -Remote
.EXAMPLE
    .\import-cli.ps1 -HostUrl "https://tracker.saidilmuna.space" -Token "SYNC_TOKEN_ANDA" -AdminPassword "PasswordAdmin!" -Ssl true -Clean true -DockerContainer "trackerkerja_backend"
.EXAMPLE
    .\import-cli.ps1 -File "C:\backup\trackerkerja.zip" -Clean true
#>
param(
    [Parameter(Position = 0)]
    [string]$File = "",

    [Alias("HostServer", "HostInduk")]
    [string]$HostUrl = "",

    [Alias("ApiKey", "SyncToken")]
    [string]$Token = "",

    [Alias("Password")]
    [string]$AdminPassword = "",

    [string]$AdminEmail = "",

    [string]$Ssl = "",

    [Alias("PengosonganData", "Clear")]
    [string]$Clean = "",

    [switch]$Remote,

    [string]$IncludeFiles = "true",

    [string]$TriggeredBy = "cli-import",

    [string]$DockerContainer = ""
)

$ErrorActionPreference = "Stop"

function ConvertTo-CliBoolString([string]$val, [string]$defaultVal, [string]$fieldName) {
    if ([string]::IsNullOrWhiteSpace($val)) { return $defaultVal }
    switch ($val.Trim().ToLowerInvariant()) {
        "true"  { return "true" }
        "$true" { return "true" }
        "1"     { return "true" }
        "yes"   { return "true" }
        "ya"    { return "true" }
        "false" { return "false" }
        "$false"{ return "false" }
        "0"     { return "false" }
        "no"    { return "false" }
        "tidak" { return "false" }
        default {
            Write-Error "Nilai $fieldName tidak valid ('$val'). Gunakan 'true' atau 'false'."
            exit 1
        }
    }
}

$isRemoteMode = $Remote.IsPresent -or (-not [string]::IsNullOrWhiteSpace($HostUrl)) -or ([string]::IsNullOrWhiteSpace($File) -and (-not [string]::IsNullOrWhiteSpace($Token)))

if (-not $isRemoteMode -and [string]::IsNullOrWhiteSpace($File)) {
    Write-Host "Pilih mode CLI Import:" -ForegroundColor Cyan
    Write-Host "  [1] Import dari Server Induk (Remote Host)"
    Write-Host "  [2] Import dari File Lokal (.ZIP / .SQL)"
    $choice = Read-Host "Pilihan [1/2] (default: 1)"
    if ([string]::IsNullOrWhiteSpace($choice) -or $choice.Trim() -eq "1") {
        $isRemoteMode = $true
    } else {
        $File = Read-Host "Masukkan path file .zip atau .sql"
    }
}

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$publishedDll = Join-Path $scriptDir "backend\src\TrackerKerja.WebApi\bin\Release\net8.0\publish\TrackerKerja.WebApi.dll"
$csproj = Join-Path $scriptDir "backend\src\TrackerKerja.WebApi\TrackerKerja.WebApi.csproj"

if ($isRemoteMode) {
    Write-Host "================================================================" -ForegroundColor Cyan
    Write-Host " TrackerKerja Modern — CLI Import dari Server Induk" -ForegroundColor Cyan
    Write-Host "================================================================" -ForegroundColor Cyan

    if ([string]::IsNullOrWhiteSpace($Token)) {
        $Token = Read-Host "1. Token Sinkronisasi / JWT"
    }
    if ([string]::IsNullOrWhiteSpace($AdminPassword)) {
        $secPw = Read-Host "2. Password Admin" -AsSecureString
        $bstr = [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($secPw)
        try {
            $AdminPassword = [System.Runtime.InteropServices.Marshal]::PtrToStringAuto($bstr)
        } finally {
            [System.Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
        }
    }
    if ([string]::IsNullOrWhiteSpace($HostUrl)) {
        $HostUrl = Read-Host "3. Host Server Induk (contoh: https://tracker.saidilmuna.space)"
    }
    if ([string]::IsNullOrWhiteSpace($Ssl)) {
        $Ssl = Read-Host "4. SSL Enable (true/false) [default: true]"
    }
    if ([string]::IsNullOrWhiteSpace($Clean)) {
        $Clean = Read-Host "5. Pengosongan Data (true/false) [default: false]"
    }

    $sslNorm = ConvertTo-CliBoolString $Ssl "true" "SSL Enable (-Ssl)"
    $cleanNorm = ConvertTo-CliBoolString $Clean "false" "Pengosongan Data (-Clean)"
    $incNorm = ConvertTo-CliBoolString $IncludeFiles "true" "IncludeFiles"

    $cliArgs = @(
        "import",
        "--host", $HostUrl,
        "--token", $Token,
        "--admin-password", $AdminPassword,
        "--ssl", $sslNorm,
        "--clean", $cleanNorm,
        "--include-files", $incNorm,
        "--non-interactive"
    )

    if (-not [string]::IsNullOrWhiteSpace($AdminEmail)) {
        $cliArgs += "--admin-email"
        $cliArgs += $AdminEmail
    }
    if (-not [string]::IsNullOrWhiteSpace($TriggeredBy) -and $TriggeredBy -ne "cli-import") {
        $cliArgs += "--triggered-by"
        $cliArgs += $TriggeredBy
    }

    if (-not [string]::IsNullOrWhiteSpace($DockerContainer)) {
        Write-Host "[Docker] Menjalankan CLI import dari Server Induk di dalam container '$DockerContainer'..." -ForegroundColor Cyan
        & docker exec -i $DockerContainer dotnet TrackerKerja.WebApi.dll @cliArgs
        exit $LASTEXITCODE
    }

    if (Test-Path -LiteralPath $publishedDll) {
        & dotnet $publishedDll @cliArgs
        exit $LASTEXITCODE
    }

    & dotnet run --project $csproj -- @cliArgs
    exit $LASTEXITCODE
}

# Mode File Lokal (.zip / .sql)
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

$cleanFileNorm = ConvertTo-CliBoolString $Clean "false" "Pengosongan Data (-Clean)"
$extraArgs = @("--clean", $cleanFileNorm)
if (-not [string]::IsNullOrWhiteSpace($AdminPassword)) {
    $extraArgs += "--admin-password"
    $extraArgs += $AdminPassword
}
if (-not [string]::IsNullOrWhiteSpace($AdminEmail)) {
    $extraArgs += "--admin-email"
    $extraArgs += $AdminEmail
}
if (-not [string]::IsNullOrWhiteSpace($TriggeredBy)) {
    $extraArgs += "--triggered-by"
    $extraArgs += $TriggeredBy
}

if (-not [string]::IsNullOrWhiteSpace($DockerContainer)) {
    $fileName = [System.IO.Path]::GetFileName($resolvedFile)
    $remotePath = "/tmp/cli_import_$fileName"
    Write-Host "[Docker] Menyalin '$resolvedFile' ke container '${DockerContainer}:${remotePath}'..." -ForegroundColor Cyan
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

if (Test-Path -LiteralPath $publishedDll) {
    & dotnet $publishedDll import $resolvedFile @extraArgs
    exit $LASTEXITCODE
}

& dotnet run --project $csproj -- import $resolvedFile @extraArgs
exit $LASTEXITCODE
