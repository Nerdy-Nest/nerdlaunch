# Fails if anything in the build could connect to the network. Run after
# `dotnet restore`, because it also reads the restored package list.
#
# 1. Source (C#, XAML, project files) must not mention networking APIs or WebView2.
#    src/NerdLaunch.Settings/LeaveOutWebBrowser.targets is skipped: it names
#    WebView2's files only to leave them out of the publish folder.
# 2. Only the packages listed in $allowedPackages may be referenced directly,
#    and the agent may not reference any.
# 3. No package restored for the shipped programs (src/, including indirect
#    packages) may be a networking or telemetry package.
#    The one exception is Microsoft.Web.WebView2: the WinUI package depends on it
#    so that apps *can* host a WebView2 control. NerdLaunch never creates one,
#    which check 1 enforces, and its files are left out of the publish folder.
#    The test project isn't shipped and is left out of this check: xunit.v3
#    depends on the test platform's telemetry extension. CI turns that off with
#    TESTINGPLATFORM_TELEMETRY_OPTOUT.
$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
$failures = @()

$forbiddenSource = 'System\.Net\.Http|System\.Net\.Sockets|System\.Net\.WebSockets|HttpClient|WebClient|TcpClient|UdpClient|WebView2|WebView'
$allowedPackages = @(
    'Microsoft.WindowsAppSDK.WinUI',
    'CommunityToolkit.Mvvm',
    'xunit.v3'
)
$forbiddenPackage = '^(System\.Net\.|Microsoft\.Extensions\.Http|.*HttpClient|.*WebSocket|.*Telemetry|.*ApplicationInsights|.*Sentry|.*AppCenter)'
$allowedIndirectPackages = @('Microsoft.Web.WebView2')

# Names WebView2's files only to leave them out of the publish folder.
$webViewExclusion = (Get-Item (Join-Path $root 'src/NerdLaunch.Settings/LeaveOutWebBrowser.targets')).FullName

$codeFolders = @('src', 'tests') | ForEach-Object { Join-Path $root $_ }
$sourceFiles = Get-ChildItem $codeFolders -Recurse -File -Include *.cs, *.xaml, *.csproj, *.props, *.targets |
    Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' -and $_.FullName -ne $webViewExclusion }
$sourceFiles += Get-Item (Join-Path $root 'Directory.Build.props')

# 1. Source
foreach ($hit in $sourceFiles | Select-String -Pattern $forbiddenSource) {
    $failures += "Networking or WebView reference in $($hit.Path):$($hit.LineNumber): $($hit.Line.Trim())"
}

# 2. Direct package references
[xml] $packageVersions = Get-Content (Join-Path $root 'Directory.Packages.props')
foreach ($package in $packageVersions.Project.ItemGroup.PackageVersion.Include) {
    if ($allowedPackages -notcontains $package) {
        $failures += "Package $package isn't on the allow-list in scripts/check-no-network.ps1"
    }
}

[xml] $agentProject = Get-Content (Join-Path $root 'src/NerdLaunch.Agent/NerdLaunch.Agent.csproj')
if ($agentProject.SelectNodes('//PackageReference').Count -gt 0) {
    $failures += 'The agent must not reference any packages.'
}

# 3. All restored packages, direct and indirect
$assetFiles = Get-ChildItem (Join-Path $root 'src') -Recurse -File -Filter project.assets.json
if ($assetFiles.Count -eq 0) {
    $failures += 'No project.assets.json found. Run dotnet restore first.'
}
foreach ($assetFile in $assetFiles) {
    $assets = Get-Content $assetFile.FullName -Raw | ConvertFrom-Json
    foreach ($library in $assets.libraries.PSObject.Properties) {
        if ($library.Value.type -ne 'package') { continue }
        $name = $library.Name.Split('/')[0]
        if ($name -match $forbiddenPackage -and $allowedIndirectPackages -notcontains $name) {
            $failures += "Networking package $name restored for $($assetFile.Directory.Parent.Name)"
        }
    }
}

if ($failures.Count -gt 0) {
    $failures | Sort-Object -Unique | ForEach-Object { Write-Host "FAIL: $_" }
    exit 1
}

Write-Host 'No-network check passed.'
