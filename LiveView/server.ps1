# Starts the Unity Editor with this project (unless the live view already answers) and opens the page.
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path "$PSScriptRoot\..").Path
$url = 'http://localhost:8787/'
function Test-Up { try { (Invoke-WebRequest "$($url)status" -UseBasicParsing -TimeoutSec 2).StatusCode -eq 200 } catch { $false } }

if (-not (Test-Up)) {
    $ver = ((Get-Content "$project\ProjectSettings\ProjectVersion.txt")[0] -split ' ')[1]
    $unity = "C:\Program Files\Unity\Hub\Editor\$ver\Editor\Unity.exe"
    $running = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -like "*hide-and-seek*" -and $_.CommandLine -notlike '*-batchmode*' }
    if (-not $running) {
        Write-Host "Uruchamiam Unity $ver ..."
        Start-Process $unity -ArgumentList '-projectPath', "`"$project`""
    }
    Write-Host 'Czekam az Unity wystartuje podglad (pierwszy raz moze potrwac kilka minut)...'
    $t = 0
    while (-not (Test-Up)) { Start-Sleep 2; $t += 2; if ($t % 30 -eq 0) { Write-Host "  ... $t s" } }
}
Write-Host "Podglad dziala: $url"
Start-Process $url
