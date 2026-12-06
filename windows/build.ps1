$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = Split-Path -Parent $here
$dist = Join-Path $here 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null

$version = (Get-Content -LiteralPath (Join-Path $root 'VERSION') -Raw).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw "Invalid VERSION: $version" }

$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { throw "csc.exe not found: $csc" }

$refs = @('/reference:System.Windows.Forms.dll','/reference:System.Drawing.dll','/reference:System.Web.Extensions.dll')
$iconSource = Join-Path $root 'assets\SoNGPC-256.png'
$iconPath = Join-Path $dist 'SoNGPC.ico'
$iconBuilderExe = Join-Path $dist 'IconBuilder.exe'
if (-not (Test-Path -LiteralPath $iconSource)) { throw "Icon source missing: $iconSource" }
$expectedIconSourceSha = 'c2dc14e979826c791bd96e1b6a2ce48156869acb73819a33e6801dd44efb0576'
$actualIconSourceSha = (Get-FileHash -LiteralPath $iconSource -Algorithm SHA256).Hash.ToLowerInvariant()
if ($actualIconSourceSha -ne $expectedIconSourceSha) { throw "Icon source SHA256 mismatch: $actualIconSourceSha" }

& $csc /nologo /target:exe /platform:x64 /optimize+ /reference:System.Drawing.dll `
  "/out:$iconBuilderExe" "$here\IconBuilder.cs"
if ($LASTEXITCODE -ne 0) { throw 'IconBuilder.exe build failed' }

& $iconBuilderExe $iconSource $iconPath
if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $iconPath)) { throw 'ICO generation failed' }

& $csc /nologo /target:winexe /platform:x64 /optimize+ @refs `
  "/out:$dist\SoNGPC.exe" `
  "/win32icon:$iconPath" `
  "$here\client.cs" "$here\common.cs" "$here\OnlineCheck.cs" "$here\LifecycleTrace.cs" "$here\RustDeskHiddenLease.cs" "$here\AssemblyInfo.Client.cs"
if ($LASTEXITCODE -ne 0) { throw 'SoNGPC.exe build failed' }

& $csc /nologo /target:winexe /platform:x64 /optimize+ @refs `
  "/out:$dist\SoNGPC-Admin.exe" `
  "/win32icon:$iconPath" `
  "$here\admin.cs" "$here\common.cs" "$here\SessionWatch.cs" "$here\LifecycleTrace.cs" "$here\AssemblyInfo.Admin.cs"
if ($LASTEXITCODE -ne 0) { throw 'SoNGPC-Admin.exe build failed' }

$client = Get-Item -LiteralPath "$dist\SoNGPC.exe"
$admin = Get-Item -LiteralPath "$dist\SoNGPC-Admin.exe"
$clientVersion = $client.VersionInfo.ProductVersion
$adminVersion = $admin.VersionInfo.ProductVersion
if ($clientVersion -notlike "$version*") { throw "Client ProductVersion mismatch: $clientVersion vs $version" }
if ($adminVersion -notlike "$version*") { throw "Admin ProductVersion mismatch: $adminVersion vs $version" }
if ($client.VersionInfo.ProductName -ne 'SoNG PC Remote Support') { throw "Unexpected client ProductName: $($client.VersionInfo.ProductName)" }
if ($admin.VersionInfo.ProductName -ne 'SoNG PC Remote Support') { throw "Unexpected admin ProductName: $($admin.VersionInfo.ProductName)" }

Add-Type -AssemblyName System.Drawing
foreach ($exePath in @("$dist\SoNGPC.exe","$dist\SoNGPC-Admin.exe")) {
  $embedded = [System.Drawing.Icon]::ExtractAssociatedIcon($exePath)
  if ($null -eq $embedded) { throw "Embedded icon verification failed: $exePath" }
  try {
    $bmp = $embedded.ToBitmap()
    try {
      if ($bmp.Width -lt 16 -or $bmp.Height -lt 16) { throw "Embedded icon dimensions invalid: $exePath" }
      Write-Host ("EMBEDDED_ICON_OK " + (Split-Path -Leaf $exePath) + " " + $bmp.Width + "x" + $bmp.Height)
    } finally { $bmp.Dispose() }
  } finally { $embedded.Dispose() }
}

Get-FileHash "$dist\SoNGPC.exe","$dist\SoNGPC-Admin.exe","$iconPath" -Algorithm SHA256
