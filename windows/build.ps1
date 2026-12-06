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

& $csc /nologo /target:winexe /platform:x64 /optimize+ @refs `
  "/out:$dist\SoNGPC.exe" `
  "$here\client.cs" "$here\common.cs" "$here\OnlineCheck.cs" "$here\LifecycleTrace.cs" "$here\RustDeskHiddenLease.cs" "$here\AssemblyInfo.Client.cs"
if ($LASTEXITCODE -ne 0) { throw 'SoNGPC.exe build failed' }

& $csc /nologo /target:winexe /platform:x64 /optimize+ @refs `
  "/out:$dist\SoNGPC-Admin.exe" `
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

Get-FileHash "$dist\SoNGPC.exe","$dist\SoNGPC-Admin.exe" -Algorithm SHA256
