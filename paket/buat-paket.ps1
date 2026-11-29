# Membuat paket distribusi SunSaver (aplikasi desktop + Web API) siap pakai tanpa install .NET.
# Jalankan di Windows dengan .NET 10 SDK:  powershell -ExecutionPolicy Bypass -File paket\buat-paket.ps1
$ErrorActionPreference = 'Stop'
$akar = Split-Path $PSScriptRoot -Parent
$tujuan = Join-Path $akar 'dist\SunSaver-1.0'
if (Test-Path $tujuan) { Remove-Item $tujuan -Recurse -Force }
New-Item -ItemType Directory -Path "$tujuan\app", "$tujuan\api", "$tujuan\database" | Out-Null

dotnet publish "$akar\SunSaver.App" -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o "$tujuan\app"
dotnet publish "$akar\SunSaver.Api" -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o "$tujuan\api"

Copy-Item "$akar\supabase\migrations\*.sql" "$tujuan\database"
Copy-Item "$akar\supabase\tests\stub_auth_lokal.sql" "$tujuan\database"
Copy-Item "$PSScriptRoot\Jalankan-SunSaver.bat", "$PSScriptRoot\Jalankan-API.bat" $tujuan
Copy-Item "$akar\PANDUAN_PENGGUNAAN.md" $tujuan

Compress-Archive -Path "$tujuan\*" -DestinationPath "$akar\dist\SunSaver-1.0.zip" -Force
Write-Host "Paket siap: $akar\dist\SunSaver-1.0.zip"
