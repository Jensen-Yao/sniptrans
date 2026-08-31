[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src\SnipTrans.App\SnipTrans.App.csproj'
$publishDir = Join-Path $root 'artifacts\publish'
$packageDir = Join-Path $root 'artifacts\package'
$exePath = Join-Path $publishDir 'SnipTrans.exe'
$rootExePath = Join-Path $root 'SnipTrans.exe'
$archivePath = Join-Path $root 'artifacts\SnipTrans-win-x64.zip'

Push-Location $root
try {
    Write-Host "Restoring win-x64 dependencies..."
    dotnet restore .\SnipTrans.slnx --runtime win-x64

    if (-not $SkipTests) {
        Write-Host "Running tests..."
        dotnet test .\SnipTrans.slnx -c $Configuration --no-restore
    }

    if (Test-Path -LiteralPath $publishDir) {
        Remove-Item -LiteralPath $publishDir -Recurse -Force
    }
    if (Test-Path -LiteralPath $packageDir) {
        Remove-Item -LiteralPath $packageDir -Recurse -Force
    }

    Write-Host "Publishing single-file executable..."
    dotnet publish $project `
        -c $Configuration -r win-x64 --self-contained true --no-restore `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:DebugType=None -p:DebugSymbols=false `
        -o $publishDir

    if (-not (Test-Path -LiteralPath $exePath)) {
        throw "Publish completed but $exePath was not created."
    }

    Copy-Item -LiteralPath $exePath -Destination $rootExePath -Force
    New-Item -ItemType Directory -Path $packageDir -Force | Out-Null
    Copy-Item -LiteralPath $exePath -Destination $packageDir -Force
    Copy-Item -LiteralPath (Join-Path $root 'LICENSE'),
        (Join-Path $root 'LICENSE-NOTICE.md'),
        (Join-Path $root 'README.md'),
        (Join-Path $root 'README_EN.md'),
        (Join-Path $root 'USAGE.md'),
        (Join-Path $root 'THIRD_PARTY_NOTICES.md') -Destination $packageDir -Force
    Compress-Archive -Path (Join-Path $packageDir '*') -DestinationPath $archivePath -Force

    Write-Host "Created: $rootExePath"
    Write-Host "Created: $archivePath"
}
finally {
    Pop-Location
}
