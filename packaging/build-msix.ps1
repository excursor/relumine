<#
.SYNOPSIS
  Builds the Microsoft Store version of Relumine: MSIX packages for x64 and ARM64 in one bundle,
  plus a test copy that can be registered on a PC in Developer Mode.

.DESCRIPTION
  Run after `dotnet build Relumine.csproj -c Release`, on Windows with the Windows SDK (MakeAppx).
  Output in out\msix\:
    Relumine_<version>.msixbundle - upload this to Partner Center. The Store signs it; it can't be installed before that.
    Relumine-msix-test.zip        - unsigned test copy with its own identity, "Relumine (test)"; see Install-Test.ps1 inside.
  Relumine.exe is AnyCPU, so both packages hold the same file; it runs natively on ARM64 and x64.
#>
param(
    [string] $Version,
    [string] $Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$bin = Join-Path $root "bin\$Configuration\net48"
$out = Join-Path $root 'out\msix'

if (-not $Version) {
    $Version = (Select-Xml -Path (Join-Path $root 'Relumine.csproj') -XPath '//Version').Node.InnerText
}
$v = [version]$Version
# The Store requires the fourth part of the package version to be 0.
$msixVersion = '{0}.{1}.{2}.0' -f $v.Major, $v.Minor, [math]::Max($v.Build, 0)

$identity = Get-Content (Join-Path $PSScriptRoot 'identity.json') -Raw | ConvertFrom-Json
$template = Get-Content (Join-Path $PSScriptRoot 'AppxManifest.xml') -Raw

$makeappx = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\makeappx.exe" -ErrorAction SilentlyContinue |
    Sort-Object { try { [version]$_.Directory.Parent.Name } catch { [version]'0.0' } } -Descending |
    Select-Object -First 1
if (-not $makeappx) { throw 'MakeAppx.exe not found - install the Windows SDK.' }
Write-Host "MakeAppx: $($makeappx.FullName)"
Write-Host "Package: $($identity.Name) $msixVersion, publisher $($identity.Publisher)"

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Force $out | Out-Null

function Esc([string] $s) { [System.Security.SecurityElement]::Escape($s) }

function New-Layout([string] $dir, [string] $arch, [string] $name, [string] $displayName) {
    New-Item -ItemType Directory -Force (Join-Path $dir 'Assets') | Out-Null
    Copy-Item (Join-Path $bin 'Relumine.exe'), (Join-Path $bin 'Relumine.exe.config'), (Join-Path $root 'LICENSE') -Destination $dir
    Copy-Item (Join-Path $PSScriptRoot 'Assets\*.png') -Destination (Join-Path $dir 'Assets')
    $tokens = [ordered]@{
        '__NAME__'                   = Esc $name
        '__PUBLISHER__'              = Esc $identity.Publisher
        '__PUBLISHER_DISPLAY_NAME__' = Esc $identity.PublisherDisplayName
        '__DISPLAY_NAME__'           = Esc $displayName
        '__VERSION__'                = $msixVersion
        '__ARCH__'                   = $arch
    }
    $manifest = $template
    foreach ($t in $tokens.GetEnumerator()) { $manifest = $manifest.Replace($t.Key, $t.Value) }
    if ($manifest -cmatch '__[A-Z_]+__') { throw "Token left in the manifest: $($Matches[0])" }
    [System.IO.File]::WriteAllText((Join-Path $dir 'AppxManifest.xml'), $manifest, (New-Object System.Text.UTF8Encoding $false))
}

# Store packages and bundle
$packages = Join-Path $out 'packages'
New-Item -ItemType Directory -Force $packages | Out-Null
foreach ($arch in 'x64', 'arm64') {
    $layout = Join-Path $out "layout-$arch"
    New-Layout $layout $arch $identity.Name 'Relumine'
    & $makeappx.FullName pack /d $layout /p (Join-Path $packages "Relumine_${msixVersion}_$arch.msix") /o
    if ($LASTEXITCODE) { throw "MakeAppx pack ($arch) failed" }
}
$bundle = Join-Path $out "Relumine_$msixVersion.msixbundle"
& $makeappx.FullName bundle /d $packages /p $bundle /bv $msixVersion /o
if ($LASTEXITCODE) { throw 'MakeAppx bundle failed' }

# Test copy: same files, its own identity, registered from the folder (no signature needed in Developer Mode)
$test = Join-Path $out 'Relumine-msix-test'
foreach ($arch in 'x64', 'arm64') {
    New-Layout (Join-Path $test $arch) $arch ($identity.Name + '.Test') 'Relumine (test)'
}
@'
# Registers the test copy of Relumine from this folder.
# Needs Developer Mode: Settings -> System -> For developers -> Developer Mode.
# Run:     powershell -ExecutionPolicy Bypass -File .\Install-Test.ps1
# Remove:  Get-AppxPackage *Relumine.Test* | Remove-AppxPackage
# Keep this folder in place while the test copy is registered - it runs from here.
$arch = if ($env:PROCESSOR_ARCHITECTURE -eq 'ARM64') { 'arm64' } else { 'x64' }
Add-AppxPackage -Register (Join-Path $PSScriptRoot "$arch\AppxManifest.xml")
Write-Host 'Relumine (test) is registered. Start it from the Start menu.'
'@ | Set-Content (Join-Path $test 'Install-Test.ps1') -Encoding ascii
Compress-Archive -Path (Join-Path $test '*') -DestinationPath (Join-Path $out 'Relumine-msix-test.zip') -Force

Get-ChildItem $out -File | ForEach-Object { Write-Host ('{0}  {1:N0} B' -f $_.Name, $_.Length) }
