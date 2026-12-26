$ErrorActionPreference = 'Stop'
$launcherDir = $PSScriptRoot
$repoRoot = Split-Path -Parent $launcherDir
$artifacts = Join-Path $launcherDir 'artifacts\tests'
New-Item -ItemType Directory -Path $artifacts -Force | Out-Null

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    throw '未找到 .NET Framework 4.x C# 编译器。'
}

$sourceDir = Join-Path $launcherDir 'src'
$resourceDir = Join-Path $launcherDir 'resources'
$testDir = Join-Path $launcherDir 'tests'
$librarySources = Get-ChildItem -LiteralPath $sourceDir -Filter '*.cs' |
    Where-Object { $_.Name -ne 'Program.cs' } |
    Sort-Object Name |
    ForEach-Object { $_.FullName }

foreach ($testSource in Get-ChildItem -LiteralPath $testDir -Filter '*.cs' | Sort-Object Name) {
    $name = $testSource.BaseName
    $output = Join-Path $artifacts ($name + '.exe')
    $arguments = @(
        '/nologo',
        '/target:exe',
        '/optimize+',
        '/codepage:65001',
        "/out:$output",
        "/win32manifest:$(Join-Path $sourceDir 'app.manifest')",
        "/resource:$(Join-Path $resourceDir 'ui-reference-cropped-nobutton.png'),WorkBuddyPortable.Resources.ui.png",
        "/resource:$(Join-Path $resourceDir 'ui-maintenance-reference-cropped.png'),WorkBuddyPortable.Resources.maintenance.png",
        "/resource:$(Join-Path $resourceDir 'NotoSansSC-VF.ttf'),WorkBuddyPortable.Resources.NotoSansSC.ttf",
        "/resource:$(Join-Path $resourceDir 'workbuddy-logo-black-hires.png'),WorkBuddyPortable.Resources.logo.png",
        '/reference:System.Windows.Forms.dll',
        '/reference:System.Drawing.dll',
        '/reference:System.Web.Extensions.dll',
        '/reference:System.Core.dll',
        $testSource.FullName
    ) + $librarySources

    & $csc @arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$($testSource.Name) 编译失败。"
    }

    & $output
    if ($LASTEXITCODE -ne 0) {
        throw "$($testSource.Name) 运行失败，退出码 $LASTEXITCODE。"
    }
    Write-Host "test-ok $($testSource.Name)"
}
