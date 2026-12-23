# Publishes the agent and the settings app, both Native AOT, into
# artifacts/publish/<rid>, which is the layout the installer ships: NerdLaunch.exe
# and LICENSE.txt, and an App folder with the settings app and everything else
# (AppInfo.AppFolderName). Then checks that layout, the agent's disk budget and
# that no networking or WebView2 files are in it.
param(
    [ValidateSet('win-x64', 'win-arm64')]
    [string] $Rid = 'win-x64',
    [string] $Configuration = 'Release',
    # Overrides the version in Directory.Build.props (the release workflow passes the tag's).
    [string] $Version
)

$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root "artifacts/publish/$Rid"
$platform = if ($Rid -eq 'win-arm64') { 'ARM64' } else { 'x64' }

# The agent's disk budget from the brief.
$agentMaxBytes = 5MB

# Native AOT finds the C++ linker through vcvarsall, which calls vswhere.exe by name.
# Some Visual Studio installs don't put its folder on PATH, so add it for this process.
$vsInstaller = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer'
if ((Test-Path $vsInstaller) -and ($env:PATH -notlike "*$vsInstaller*")) {
    $env:PATH = "$env:PATH;$vsInstaller"
}

if (Test-Path $out) {
    Remove-Item $out -Recurse -Force
}

# No debug symbols in what ships (the agent's native PDB alone is several MB).
$common = @('-c', $Configuration, '-r', $Rid, '-p:DebugType=none', '-p:NativeDebugSymbols=false')
if ($Version) {
    $common += "-p:Version=$Version"
}

dotnet publish "$root/src/NerdLaunch.Agent/NerdLaunch.Agent.csproj" @common -o $out
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

dotnet publish "$root/src/NerdLaunch.Settings/NerdLaunch.Settings.csproj" @common -o (Join-Path $out 'App') -p:Platform=$platform
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

# A symbols file left over from an earlier local build can still be copied in.
Get-ChildItem $out -Recurse -Filter *.pdb | Remove-Item

# The MIT licence asks to be included with every copy.
Copy-Item "$root/LICENSE" (Join-Path $out 'LICENSE.txt')

# Only what a person needs to see at the top level, and both programs where
# the other one looks.
$topLevel = (Get-ChildItem $out | Sort-Object Name | ForEach-Object Name) -join ', '
if ($topLevel -ne 'App, LICENSE.txt, NerdLaunch.exe') {
    Write-Error "Unexpected files next to NerdLaunch.exe: $topLevel"
}
if (-not (Test-Path (Join-Path $out 'App/NerdLaunch.Settings.exe'))) {
    Write-Error 'The settings app is missing from the App folder.'
}

$agentBytes = (Get-Item (Join-Path $out 'NerdLaunch.exe')).Length
Write-Host ('NerdLaunch.exe is {0:N2} MB (budget {1:N0} MB)' -f ($agentBytes / 1MB), ($agentMaxBytes / 1MB))
if ($agentBytes -gt $agentMaxBytes) {
    Write-Error 'The agent is over its disk budget.'
}

# No networking assemblies or WebView2 files in what ships.
& "$PSScriptRoot/check-no-network.ps1" -PublishFolder $out
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Published to $out"
