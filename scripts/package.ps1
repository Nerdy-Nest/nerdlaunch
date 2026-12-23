# Makes the release downloads for one architecture from artifacts/publish/<rid>
# (run publish.ps1 first): the installer and the portable zip, in artifacts/release.
param(
    [ValidateSet('win-x64', 'win-arm64')]
    [string] $Rid = 'win-x64',
    # Defaults to the version in Directory.Build.props.
    [string] $Version
)

$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
$arch = $Rid.Substring(4)
$publish = Join-Path $root "artifacts/publish/$Rid"
$out = Join-Path $root 'artifacts/release'

if (-not (Test-Path (Join-Path $publish 'NerdLaunch.exe'))) {
    throw "Nothing published for $Rid. Run scripts/publish.ps1 -Rid $Rid first."
}

if (-not $Version) {
    [xml] $props = Get-Content (Join-Path $root 'Directory.Build.props')
    $Version = $props.Project.PropertyGroup.Version
}

New-Item -ItemType Directory -Force $out | Out-Null

# Portable zip: the published files in a NerdLaunch folder, plus portable.txt,
# next to NerdLaunch.exe, which makes both programs keep their settings in a Data
# folder there.
# The installer ships the publish folder, so the file must not be in there.
$marker = 'portable.txt'
if (Test-Path (Join-Path $publish $marker)) {
    throw "$publish has a $marker, so the installed app would be portable. Run scripts/publish.ps1 -Rid $Rid again."
}
$stage = Join-Path $root "artifacts/stage/$Rid/NerdLaunch"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory -Force $stage | Out-Null
Copy-Item "$publish/*" $stage -Recurse
Copy-Item (Join-Path $root "installer/$marker") $stage
$zip = Join-Path $out "NerdLaunch-$Version-portable-$arch.zip"
if (Test-Path $zip) { Remove-Item $zip }
Compress-Archive -Path $stage -DestinationPath $zip
Write-Host "Portable zip: $zip"

# Installer, with Inno Setup 7 or 6 from PATH or the usual install folders.
$iscc = (Get-Command ISCC.exe -ErrorAction SilentlyContinue).Source
if (-not $iscc) {
    $candidates = foreach ($folder in @(${env:ProgramFiles}, ${env:ProgramFiles(x86)}, (Join-Path $env:LOCALAPPDATA 'Programs'))) {
        foreach ($name in @('Inno Setup 7', 'Inno Setup 6')) {
            Join-Path $folder "$name\ISCC.exe"
        }
    }
    $iscc = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $iscc) {
    throw 'Inno Setup (ISCC.exe) not found. Install Inno Setup 6 or 7 from https://jrsoftware.org.'
}

& $iscc /Q "/DArch=$arch" "/DVersion=$Version" (Join-Path $root 'installer/nerdlaunch.iss')
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "Installer: $(Join-Path $out "NerdLaunch-$Version-Setup-$arch.exe")"
