[CmdletBinding()]
param(
    [switch]$Publish,
    [switch]$Test
)

$ErrorActionPreference = 'Stop'
$launcherDir = $PSScriptRoot
$repoRoot = Split-Path -Parent $launcherDir
$artifacts = Join-Path $launcherDir 'artifacts'
New-Item -ItemType Directory -Path $artifacts -Force | Out-Null

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    throw '未找到 .NET Framework 4.x C# 编译器。'
}

$sourceDir = Join-Path $launcherDir 'src'
$resourceDir = Join-Path $launcherDir 'resources'
$output = Join-Path $artifacts 'WorkBuddy便携版.exe'
$sources = Get-ChildItem -LiteralPath $sourceDir -Filter '*.cs' |
    Sort-Object Name |
    ForEach-Object { $_.FullName }

$arguments = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    '/codepage:65001',
    "/out:$output",
    "/win32manifest:$(Join-Path $sourceDir 'app.manifest')",
    "/win32icon:$(Join-Path $resourceDir 'workbuddy-black-taskbar.ico')",
    "/resource:$(Join-Path $resourceDir 'ui-reference-cropped-nobutton.png'),WorkBuddyPortable.Resources.ui.png",
    "/resource:$(Join-Path $resourceDir 'ui-maintenance-reference-cropped.png'),WorkBuddyPortable.Resources.maintenance.png",
    "/resource:$(Join-Path $resourceDir 'NotoSansSC-VF.ttf'),WorkBuddyPortable.Resources.NotoSansSC.ttf",
    "/resource:$(Join-Path $resourceDir 'workbuddy-logo-black-hires.png'),WorkBuddyPortable.Resources.logo.png",
    '/reference:System.Windows.Forms.dll',
    '/reference:System.Drawing.dll',
    '/reference:System.Web.Extensions.dll',
    '/reference:System.Core.dll'
) + $sources

& $csc @arguments
if ($LASTEXITCODE -ne 0) {
    throw "启动器编译失败，退出码 $LASTEXITCODE。"
}

if ($Publish) {
    Copy-Item -LiteralPath $output -Destination (Join-Path $repoRoot 'WorkBuddy便携版.exe') -Force
}

if ($Test) {
    & (Join-Path $launcherDir 'test.ps1')
    if ($LASTEXITCODE -ne 0) {
        throw "自动测试失败，退出码 $LASTEXITCODE。"
    }
}

Write-Host "build-ok $output"
