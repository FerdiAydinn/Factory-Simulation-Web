<#
.SYNOPSIS
    Digital Factory Simulator (DFS) Kurulum Betiği
.DESCRIPTION
    Uygulamayı yerel bilgisayar veya Windows IIS üzerinde çalışacak şekilde derler, yayınlar ve başlatıcı oluşturur.
#>
param(
    [ValidateSet('Ask', 'Local', 'IIS')]
    [string]$Mode = 'Ask',
    [string]$PublishPath = '',
    [int]$Port = 5050,
    [switch]$NoPrompt
)

$ErrorActionPreference = 'Stop'
$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $RootDir

function Write-Step([string]$msg) {
    Write-Host "`n==> $msg" -ForegroundColor Cyan
}

function Resolve-DotNet {
    $cmd = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($cmd) {
        return $cmd.Source
    }
    $localDotNet = Join-Path $env:USERPROFILE ".dotnet\dotnet.exe"
    if (Test-Path $localDotNet) {
        return $localDotNet
    }

    Write-Step ".NET 8 SDK bulunamadi. Kullanici dizinine indiriliyor ($env:USERPROFILE\.dotnet)..."
    $installDir = Join-Path $env:USERPROFILE ".dotnet"
    New-Item -ItemType Directory -Force -Path $installDir | Out-Null
    $installer = Join-Path $installDir "dotnet-install.ps1"
    Invoke-WebRequest -Uri "https://dot.net/v1/dotnet-install.ps1" -OutFile $installer
    & $installer -Channel 8.0 -InstallDir $installDir
    if (!(Test-Path $localDotNet)) {
        throw ".NET 8 SDK kurulumu basarisiz oldu."
    }
    return $localDotNet
}

if ($Mode -eq 'Ask') {
    Write-Host "Kurulum modunu secin:" -ForegroundColor Yellow
    Write-Host "  [1] Hizli Yerel Kurulum (Masaustu / Kendi Bilgisayariniz - Onerilen)"
    Write-Host "  [2] IIS Kurulumu (Windows IIS Sunucusu)"
    $choice = Read-Host "Seciminiz (1 veya 2)"
    $Mode = if ($choice -eq '2') { 'IIS' } else { 'Local' }
}

if ([string]::IsNullOrWhiteSpace($PublishPath)) {
    $PublishPath = if ($Mode -eq 'IIS') { "C:\inetpub\wwwroot\DFS" } else { Join-Path $RootDir "publish" }
}

Write-Step "Gereksinimler kontrol ediliyor..."
$dotnet = Resolve-DotNet
Write-Host "Kullanilan dotnet: $dotnet" -ForegroundColor Green

$nodeCmd = Get-Command npm -ErrorAction SilentlyContinue
if ($nodeCmd) {
    Write-Step "Frontend (React + TypeScript) derleniyor..."
    Push-Location (Join-Path $RootDir "client")
    try {
        if (!(Test-Path "node_modules")) {
            npm install
        }
        npm run build
    } finally {
        Pop-Location
    }
} else {
    Write-Host "[BILGI] Node.js bulunamadi; mevcut derlenmis wwwroot kullanilacak." -ForegroundColor Yellow
}

Write-Step "Backend (ASP.NET Core 8.0) yayin paketi olusturuluyor -> $PublishPath"
New-Item -ItemType Directory -Force -Path $PublishPath | Out-Null
& $dotnet publish (Join-Path $RootDir "src\DFS.Api\DFS.Api.csproj") -c Release -o $PublishPath

# App_Data klasorlerini olustur (JSON veritabani ve loglar)
New-Item -ItemType Directory -Force -Path (Join-Path $PublishPath "App_Data\db") | Out-Null
New-Item -ItemType Directory -Force -Path (Join-Path $PublishPath "App_Data\logs") | Out-Null

if ($Mode -eq 'Local') {
    $launcherPath = Join-Path $PublishPath "DFS_Baslat.bat"
    $launcherContent = @"
@echo off
title Digital Factory Simulator (DFS) - http://localhost:$Port
echo Digital Factory Simulator baslatiliyor: http://localhost:$Port
echo Demo Giris: admin@dfs.local / Demo123!
start "" "http://localhost:$Port"
"$dotnet" "%~dp0DFS.Api.dll" --urls "http://localhost:$Port"
"@
    Set-Content -Path $launcherPath -Value $launcherContent -Encoding ASCII

    # Masaustu kisayolu olustur
    try {
        $desktop = [Environment]::GetFolderPath("Desktop")
        $shortcutPath = Join-Path $desktop "Digital Factory Simulator.lnk"
        $wsh = New-Object -ComObject WScript.Shell
        $sc = $wsh.CreateShortcut($shortcutPath)
        $sc.TargetPath = $launcherPath
        $sc.WorkingDirectory = $PublishPath
        $sc.Description = "Digital Factory Simulator (DFS)"
        $sc.Save()
        Write-Host "Masaustu kisayolu olusturuldu: $shortcutPath" -ForegroundColor Green
    } catch {
        Write-Host "[BILGI] Masaustu kisayolu olusturulamadi; $launcherPath uzerinden baslatabilirsiniz." -ForegroundColor Yellow
    }

    Write-Host "`n============================================================" -ForegroundColor Green
    Write-Host "  KURULUM TAMAMLANDI!" -ForegroundColor Green
    Write-Host "  Baslatmak icin: $launcherPath" -ForegroundColor White
    Write-Host "  Adres         : http://localhost:$Port" -ForegroundColor White
    Write-Host "  Demo Giris    : admin@dfs.local / Demo123!" -ForegroundColor White
    Write-Host "============================================================" -ForegroundColor Green

    if (!$NoPrompt) {
        $runNow = Read-Host "Uygulamayi simdi baslatmak ister misiniz? (E/H)"
        if ($runNow -match '^[EeYy]') {
            Start-Process -FilePath $launcherPath
        }
    }
}
elseif ($Mode -eq 'IIS') {
    Write-Step "IIS klasor izinleri (App_Data yazma yetkisi) ayarlaniyor..."
    try {
        icacls (Join-Path $PublishPath "App_Data") /grant "IIS_IUSRS:(OI)(CI)M" /T | Out-Null
        Write-Host "IIS_IUSRS yazma izni verildi." -ForegroundColor Green
    } catch {
        Write-Host "[UYARI] IIS_IUSRS izni verilemedi. Yonetici olarak calistirin veya App_Data klasorune yazma izni verin." -ForegroundColor Yellow
    }

    Write-Host "`n============================================================" -ForegroundColor Green
    Write-Host "  IIS YAYIN PAKETI HAZIR: $PublishPath" -ForegroundColor Green
    Write-Host "  1. .NET 8 Hosting Bundle yuklu oldugundan emin olun." -ForegroundColor White
    Write-Host "  2. IIS Manager -> Application Pools -> 'No Managed Code' havuz olusturun." -ForegroundColor White
    Write-Host "  3. Add Website -> Physical Path: $PublishPath" -ForegroundColor White
    Write-Host "  4. JSON verileriniz $PublishPath\App_Data\db icinde tutulacaktir." -ForegroundColor White
    Write-Host "============================================================" -ForegroundColor Green
}
