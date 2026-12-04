# SPDX-License-Identifier: GPL-3.0-or-later
# Reproducible build script for EXELITY v0.1.0 Beta WPF Launcher (.NET Framework 4.8)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$csc  = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpf  = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF"

if (-not (Test-Path $csc)) { throw "csc.exe not found at $csc" }

$sources = @(
    (Join-Path $PSScriptRoot "Program.cs"),
    (Join-Path $PSScriptRoot "Strings.cs"),
    (Join-Path $PSScriptRoot "HardwareInfo.cs"),
    (Join-Path $PSScriptRoot "LauncherCore.cs"),
    (Join-Path $PSScriptRoot "CacheAndImport.cs"),
    (Join-Path $PSScriptRoot "PreloadWindow.cs"),
    (Join-Path $PSScriptRoot "Telemetry.cs"),
    (Join-Path $PSScriptRoot "OverlayWindow.cs"),
    (Join-Path $PSScriptRoot "ThemeFactory.cs"),
    (Join-Path $PSScriptRoot "MainWindow.cs"),
    (Join-Path $PSScriptRoot "MainWindow.Tabs.cs")
)

$outExe   = Join-Path $root "EXELITY.exe"
$iconPath = Join-Path $root "branding\EXELITY.ico"
$manifest = Join-Path $PSScriptRoot "app.manifest"

$argsList = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/utf8output",
    "/out:$outExe",
    "/win32icon:$iconPath",
    "/win32manifest:$manifest",
    "/reference:$wpf\PresentationCore.dll",
    "/reference:$wpf\PresentationFramework.dll",
    "/reference:$wpf\WindowsBase.dll",
    "/reference:System.Xaml.dll",
    "/reference:System.Management.dll",
    "/reference:System.Windows.Forms.dll",
    "/reference:System.Drawing.dll"
) + $sources

& $csc @argsList
if ($LASTEXITCODE -ne 0) { throw "Compilation failed with exit code $LASTEXITCODE" }

$fi = Get-Item $outExe
Write-Output ("Built OK: {0} ({1:N0} bytes)" -f $fi.FullName, $fi.Length)
