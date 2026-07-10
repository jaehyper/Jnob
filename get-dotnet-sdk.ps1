# get-dotnet-sdk.ps1
# Installs the .NET 8 SDK into your user profile WITHOUT admin rights.
# Use this only if you cannot run "winget install Microsoft.DotNet.SDK.8" (which needs admin).
# After it finishes, open a NEW PowerShell window, then run build.ps1.

$ErrorActionPreference = "Stop"

$installDir = Join-Path $env:USERPROFILE ".dotnet"
Write-Host "Installing .NET 8 SDK to $installDir (no admin required)..." -ForegroundColor Cyan

$script = Join-Path $env:TEMP "dotnet-install.ps1"
Invoke-WebRequest -Uri "https://dot.net/v1/dotnet-install.ps1" -OutFile $script -UseBasicParsing
& $script -Channel 8.0 -InstallDir $installDir

# Make dotnet available in THIS session
$env:PATH = "$installDir;$env:PATH"

Write-Host ""
Write-Host "Installed. To use dotnet in every new terminal, add this folder to your PATH:" -ForegroundColor Green
Write-Host "  $installDir" -ForegroundColor Yellow
Write-Host ""
Write-Host "Doing that permanently for your user now..."
$userPath = [Environment]::GetEnvironmentVariable("Path", "User")
if ($userPath -notlike "*$installDir*") {
    [Environment]::SetEnvironmentVariable("Path", "$installDir;$userPath", "User")
    Write-Host "Added to your user PATH. Open a NEW terminal for it to take effect." -ForegroundColor Green
} else {
    Write-Host "Already on your user PATH."
}
