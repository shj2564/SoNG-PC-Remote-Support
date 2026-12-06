$ErrorActionPreference = 'Stop'

$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = Split-Path -Parent $here
$dist = Join-Path $here 'dist'

& (Join-Path $here 'build.ps1')
if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }

$sourceExe = Join-Path $dist 'SoNGPC-Admin.exe'
$sourceIco = Join-Path $dist 'SoNGPC.ico'
$installDir = Join-Path $env:LOCALAPPDATA 'SoNG-PC-Admin'
$targetExe = Join-Path $installDir 'SoNGPC-Admin.exe'
$targetIco = Join-Path $installDir 'SoNGPC.ico'

New-Item -ItemType Directory -Force -Path $installDir | Out-Null

if (Test-Path -LiteralPath $targetExe) {
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    Copy-Item -LiteralPath $targetExe -Destination (Join-Path $installDir "SoNGPC-Admin.exe.before-install-$stamp") -Force
}

Copy-Item -LiteralPath $sourceExe -Destination $targetExe -Force
Copy-Item -LiteralPath $sourceIco -Destination $targetIco -Force

$desktop = [Environment]::GetFolderPath('Desktop')
$shortcutPath = Join-Path $desktop 'SoNG PC 관리자.lnk'
$ws = New-Object -ComObject WScript.Shell
$shortcut = $ws.CreateShortcut($shortcutPath)
$shortcut.TargetPath = $targetExe
$shortcut.WorkingDirectory = $installDir
$shortcut.IconLocation = "$targetIco,0"
$shortcut.Description = 'SoNG PC Remote Support 관리자'
$shortcut.Save()

$expectedVersion = (Get-Content -LiteralPath (Join-Path $root 'VERSION') -Raw).Trim()
$installed = Get-Item -LiteralPath $targetExe
if ($installed.VersionInfo.ProductVersion -notlike "$expectedVersion*") {
    throw "Installed ProductVersion mismatch: $($installed.VersionInfo.ProductVersion) vs $expectedVersion"
}

Add-Type -AssemblyName System.Drawing
$embedded = [System.Drawing.Icon]::ExtractAssociatedIcon($targetExe)
if ($null -eq $embedded) { throw 'Installed admin icon verification failed.' }
try {
    $bmp = $embedded.ToBitmap()
    try {
        if ($bmp.Width -lt 16 -or $bmp.Height -lt 16) { throw 'Installed admin icon dimensions invalid.' }
    } finally {
        $bmp.Dispose()
    }
} finally {
    $embedded.Dispose()
}

$checkShortcut = $ws.CreateShortcut($shortcutPath)
if ($checkShortcut.TargetPath -ne $targetExe) { throw 'Shortcut target verification failed.' }
if ($checkShortcut.IconLocation -ne "$targetIco,0") { throw 'Shortcut icon verification failed.' }

$ie4uinit = Join-Path $env:SystemRoot 'System32\ie4uinit.exe'
if (Test-Path -LiteralPath $ie4uinit) {
    & $ie4uinit -show | Out-Null
}

Write-Host "ADMIN_INSTALL_OK"
Write-Host "VERSION=$($installed.VersionInfo.ProductVersion)"
Write-Host "EXE_SHA256=$((Get-FileHash -LiteralPath $targetExe -Algorithm SHA256).Hash.ToLowerInvariant())"
Write-Host "ICO_SHA256=$((Get-FileHash -LiteralPath $targetIco -Algorithm SHA256).Hash.ToLowerInvariant())"
Write-Host "SHORTCUT=$shortcutPath"
