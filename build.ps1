# build.ps1
# Run this on the MAIN PC after installing the .NET 8 SDK.
# Right-click > Run with PowerShell, or in a terminal:  powershell -ExecutionPolicy Bypass -File build.ps1

$ErrorActionPreference = "Stop"
Set-Location -Path $PSScriptRoot

Write-Host "Building Jnob (single-file, self-contained)..." -ForegroundColor Cyan

dotnet publish -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true

$exe = Join-Path $PSScriptRoot "bin\Release\net8.0-windows\win-x64\publish\Jnob.exe"

if (Test-Path $exe) {
    Write-Host ""
    Write-Host "DONE. Your program is here:" -ForegroundColor Green
    Write-Host "  $exe" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Copy that single .exe anywhere and double-click to run. No .NET install needed to run it."
} else {
    Write-Host "Build finished but the .exe was not found where expected. Check the output above." -ForegroundColor Red
}
