# Publishes the agent (Native AOT) and the settings app (self-contained) into
# one folder, artifacts/publish/<rid>, which is the layout the installer ships.
param(
    [ValidateSet('win-x64', 'win-arm64')]
    [string] $Rid = 'win-x64',
    [string] $Configuration = 'Release'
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

dotnet publish "$root/src/NerdLaunch.Agent/NerdLaunch.Agent.csproj" -c $Configuration -r $Rid -o $out
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

dotnet publish "$root/src/NerdLaunch.Settings/NerdLaunch.Settings.csproj" -c $Configuration -r $Rid -p:Platform=$platform -o $out
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$agentBytes = (Get-Item (Join-Path $out 'NerdLaunch.exe')).Length
Write-Host ('NerdLaunch.exe is {0:N2} MB (budget {1:N0} MB)' -f ($agentBytes / 1MB), ($agentMaxBytes / 1MB))
if ($agentBytes -gt $agentMaxBytes) {
    Write-Error 'The agent is over its disk budget.'
}

Write-Host "Published to $out"
