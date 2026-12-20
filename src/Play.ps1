# Starts the game as a normal Windows application. Builds it first if needed.
#   .\Play.ps1            build if there is no build yet, then play
#   .\Play.ps1 -Rebuild   build again after changing something
param([switch]$Rebuild)
$ErrorActionPreference = 'Stop'

$exe = Join-Path $PSScriptRoot 'Build\AIDevMeSimulator.exe'
if ($Rebuild -or -not (Test-Path $exe)) {
    $version = (Select-String -Path "$PSScriptRoot\ProjectSettings\ProjectVersion.txt" -Pattern '^m_EditorVersion: (\S+)').Matches[0].Groups[1].Value
    $roots = @("$env:ProgramFiles\Unity\Hub\Editor")
    $custom = "$env:APPDATA\UnityHub\secondaryInstallPath.json"
    if (Test-Path $custom) {
        $path = Get-Content $custom -Raw | ConvertFrom-Json
        if ($path) { $roots += $path }
    }
    # The project's own version if installed, otherwise the newest Unity 6.
    $unity = $roots | Where-Object { Test-Path $_ } | Get-ChildItem -Directory |
        Where-Object { $_.Name -like '6000.*' -and (Test-Path "$($_.FullName)\Editor\Unity.exe") } |
        Sort-Object { $_.Name -eq $version }, { [version]($_.Name -replace '[a-z].*$') } -Descending |
        Select-Object -First 1
    if (-not $unity) {
        Write-Host "Unity $version is not installed. Install it with Unity Hub (https://unity.com/download), sign in once, then run this again." -ForegroundColor Yellow
        exit 1
    }

    Write-Host "Building with Unity $($unity.Name). The first build takes several minutes..."
    $log = Join-Path $PSScriptRoot 'Logs\build.log'
    New-Item -ItemType Directory -Force (Split-Path $log) | Out-Null
    $arguments = "-batchmode -projectPath `"$PSScriptRoot`" -buildTarget Win64 -executeMethod BuildGame.Windows -logFile `"$log`""
    $process = Start-Process "$($unity.FullName)\Editor\Unity.exe" $arguments -PassThru -Wait
    if ($process.ExitCode -ne 0) {
        Write-Host "The build failed (exit code $($process.ExitCode)). Close the Unity editor if this project is open in it. Details: $log" -ForegroundColor Red
        exit 1
    }
}
# Always full screen at the size of the display, whatever size the game was last run at.
Add-Type -AssemblyName System.Windows.Forms
$display = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
Start-Process $exe -ArgumentList '-screen-fullscreen', '1', '-window-mode', 'borderless', '-screen-width', $display.Width, '-screen-height', $display.Height
