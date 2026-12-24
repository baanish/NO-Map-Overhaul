[CmdletBinding()]
param(
    [string]$GameDir,
    # Package a beta: 1 names the files v<version>-beta-1 and writes no catalog listing.
    [ValidateRange(1, 99)][int]$Beta,
    # Package a dirty working tree for a local check. The output is labelled as not releasable.
    [switch]$AllowDirty
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Assert-ReleasePlugin.ps1')
Add-Type -AssemblyName System.IO.Compression.FileSystem

$root = [IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot))
$project = Join-Path $root 'src\NoMapOverhaul\NoMapOverhaul.csproj'
$tests = Join-Path $root 'tests\NoMapOverhaul.Tests'
$pluginSource = Join-Path $root 'src\NoMapOverhaul\Plugin.cs'
$artifacts = Join-Path $root 'artifacts'
$staging = Join-Path $artifacts 'release-staging'
$nommStage = Join-Path $staging 'nomm'
$pluginStage = Join-Path $staging 'plugin-only'
$safeRoot = $root.Replace('\', '/')

$gitStatus = @(& git -C $root -c "safe.directory=$safeRoot" status --porcelain --untracked-files=all)
if ($LASTEXITCODE -ne 0) { throw 'Unable to read the Git working-tree status.' }
if ($gitStatus.Count -ne 0 -and -not $AllowDirty) {
    throw 'The release must be built from a clean Git working tree. Pass -AllowDirty for a local packaging check.'
}

[xml]$projectXml = Get-Content -LiteralPath $project
$version = [string]$projectXml.SelectSingleNode('/Project/PropertyGroup/Version').InnerText
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw "Invalid project version '$version'." }
$gameVersion = [string]$projectXml.SelectSingleNode('/Project/PropertyGroup/GameVersion').InnerText
if ($gameVersion -notmatch '^\d+\.\d+(\.\d+)?$') { throw "Invalid project game version '$gameVersion'." }
$release = if ($Beta) { "$version-beta-$Beta" } else { $version }

$pluginVersion = [regex]::Match([IO.File]::ReadAllText($pluginSource), 'const\s+string\s+PluginVersion\s*=\s*"(?<version>[^"]+)"')
if (-not $pluginVersion.Success) { throw 'Plugin.PluginVersion was not found.' }
if ($pluginVersion.Groups['version'].Value -ne $version) {
    throw "Plugin.PluginVersion '$($pluginVersion.Groups['version'].Value)' does not match project version '$version'."
}
if (-not (Select-String -LiteralPath (Join-Path $root 'CHANGELOG.md') -Pattern "^## $([regex]::Escape($version))\b" -Quiet)) {
    throw "CHANGELOG.md has no entry for $version."
}
if (-not (Test-Path -LiteralPath (Join-Path $root "docs\release-notes\v$release.md"))) {
    throw "docs/release-notes/v$release.md is missing."
}

$game = & (Join-Path $PSScriptRoot 'Find-NuclearOption.ps1') -GameDir $GameDir
# Unity stores the game's Application.version in globalgamemanagers as a string with a 4-byte length before it: 0.34.6,
# then 0.35 from Unity 6. Taking whole length-prefixed strings that start with 0.x or 0.x.y keeps a suffix such as -beta in
# the version; the file's other version strings are the Unity editor version, such as 6000.3.28f1, and two platform
# bundle versions of 1.0, so a game that reaches 1.0 needs this pattern looked at again.
$gameSettings = Join-Path $game 'NuclearOption_Data\globalgamemanagers'
if (-not (Test-Path -LiteralPath $gameSettings -PathType Leaf)) { throw "Cannot read the installed game version: $gameSettings is missing." }
$gameSettingsBytes = [IO.File]::ReadAllBytes($gameSettings)
$gameSettingsText = [Text.Encoding]::Latin1.GetString($gameSettingsBytes)
$installedGameVersions = @([regex]::Matches($gameSettingsText, '(?<![\x21-\x7e])0\.\d+(\.\d+)?') | Where-Object Index -ge 4 |
    ForEach-Object {
        $length = [BitConverter]::ToInt32($gameSettingsBytes, $_.Index - 4)
        if ($length -ge $_.Length -and $_.Index + $length -le $gameSettingsText.Length) { $gameSettingsText.Substring($_.Index, $length) }
    } |
    Where-Object { $_ -match '^0\.\d+(\.\d+)?[\x21-\x7e]*$' } | Select-Object -Unique)
if ($installedGameVersions.Count -ne 1) {
    throw "Cannot read the installed game version: expected one version in $gameSettings, found $(if ($installedGameVersions) { $installedGameVersions -join ', ' } else { 'none' })."
}
if ($installedGameVersions[0] -ne $gameVersion) {
    throw "GameVersion $gameVersion in NoMapOverhaul.csproj does not match the installed game at $game, which is $($installedGameVersions[0]). Update GameVersion, or pass -GameDir for the game this release targets."
}

function Invoke-DotNet([string[]]$Arguments) {
    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) { throw "dotnet $($Arguments -join ' ') failed with exit code $LASTEXITCODE." }
}

function Copy-PackageFiles([string]$Destination, [string]$PluginDll) {
    Assert-ReleasePlugin $PluginDll
    New-Item -ItemType Directory -Force -Path $Destination | Out-Null
    Copy-Item -LiteralPath $PluginDll -Destination (Join-Path $Destination 'NoMapOverhaul.dll')
    Copy-Item -LiteralPath (Join-Path (Split-Path $PluginDll) 'nomapoverhaul-shaders.bundle') -Destination $Destination
    $readme = [IO.File]::ReadAllText((Join-Path $root 'packaging\README.txt'))
    if ($readme -notlike '*@VERSION@*') { throw 'packaging/README.txt does not contain its @VERSION@ token.' }
    [IO.File]::WriteAllText((Join-Path $Destination 'README.txt'), $readme.Replace('@VERSION@', $release).Replace('@GAME_VERSION@', $gameVersion), [Text.UTF8Encoding]::new($false))
    Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination (Join-Path $Destination 'LICENSE.txt')
    Copy-Item -LiteralPath (Join-Path $root 'THIRD_PARTY_NOTICES.md') -Destination (Join-Path $Destination 'THIRD_PARTY_NOTICES.txt')
}

# Fixed entry order, and every entry stamped with the release commit's time, so the same commit always produces the same
# archive bytes. The time must change between releases: BepInEx caches each plugin's name and version by its DLL's path
# and last write time, and a DLL extracted over the old one with the same time keeps showing the old version.
$entryTime = [DateTimeOffset]::FromUnixTimeSeconds([long](& git -C $root -c "safe.directory=$safeRoot" log -1 --format=%ct).Trim())

function New-DeterministicZip([string]$Source, [string]$Destination) {
    if (Test-Path -LiteralPath $Destination) { Remove-Item -LiteralPath $Destination -Force }
    $archive = [IO.Compression.ZipFile]::Open($Destination, [IO.Compression.ZipArchiveMode]::Create)
    try {
        $sourceRoot = [IO.Path]::GetFullPath($Source).TrimEnd('\', '/') + '\'
        foreach ($file in Get-ChildItem -LiteralPath $Source -Recurse -File | Sort-Object FullName) {
            $entry = $archive.CreateEntry($file.FullName.Substring($sourceRoot.Length).Replace('\', '/'), [IO.Compression.CompressionLevel]::Optimal)
            $entry.LastWriteTime = $entryTime
            $input = [IO.File]::OpenRead($file.FullName)
            try {
                $output = $entry.Open()
                try { $input.CopyTo($output) } finally { $output.Dispose() }
            }
            finally { $input.Dispose() }
        }
    }
    finally { $archive.Dispose() }
}

function Assert-Package([string]$Path, [string[]]$ExpectedEntries) {
    $archive = [IO.Compression.ZipFile]::OpenRead($Path)
    try {
        $actual = @($archive.Entries | Where-Object Name | ForEach-Object FullName | Sort-Object)
        $readme = $archive.Entries | Where-Object { $_.Name -eq 'README.txt' } | Select-Object -First 1
        $reader = [IO.StreamReader]::new($readme.Open(), [Text.Encoding]::UTF8, $true)
        try {
            $readmeText = $reader.ReadToEnd()
            if ($readmeText -match '@VERSION@') { throw "Package '$Path' contains an unresolved version token." }
            if ($readmeText -notmatch "(?m)^- Nuclear Option $([regex]::Escape($gameVersion))\s*$") { throw "Package '$Path' README does not name Nuclear Option $gameVersion." }
        }
        finally { $reader.Dispose() }
        $metadata = $archive.Entries | Where-Object { $_.Name -eq 'meta.json' } | Select-Object -First 1
        if ($metadata) {
            $reader = [IO.StreamReader]::new($metadata.Open(), [Text.Encoding]::UTF8, $true)
            try { $localMod = $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
            $dllEntry = $archive.Entries | Where-Object { $_.Name -eq 'NoMapOverhaul.dll' } | Select-Object -First 1
            $dllStream = $dllEntry.Open()
            try { $dllHash = (Get-FileHash -InputStream $dllStream -Algorithm SHA256).Hash.ToLowerInvariant() } finally { $dllStream.Dispose() }
            if ($localMod.id -ne 'NoMapOverhaul' -or $localMod.artifact.fileName -ne 'NoMapOverhaul.dll' -or
                $localMod.artifact.version -ne $version -or $localMod.artifact.gameVersion -ne $gameVersion -or $localMod.artifact.downloadUrl -ne '' -or
                $localMod.artifact.hash -ne "sha256:$dllHash") { throw "Package '$Path' has invalid local NOMM metadata." }
        }
    }
    finally { $archive.Dispose() }

    if (Compare-Object ($ExpectedEntries | Sort-Object) $actual) {
        throw "Package '$Path' has unexpected contents: $($actual -join ', ')"
    }
}

Invoke-DotNet @('run', '--project', $tests, '-c', 'Release')
& (Join-Path $PSScriptRoot 'Build-Shaders.ps1') -Check
Invoke-DotNet @('clean', $project, '-c', 'Release', '--nologo', '--verbosity', 'minimal', "-p:GameDir=$game", '-p:SharingLoopback=false')
Invoke-DotNet @('build', $project, '-c', 'Release', '--nologo', '--verbosity', 'minimal', "-p:GameDir=$game", '-p:SharingLoopback=false')

$pluginDll = Join-Path $root 'src\NoMapOverhaul\bin\Release\netstandard2.1\NoMapOverhaul.dll'
$assemblyVersion = [Reflection.AssemblyName]::GetAssemblyName($pluginDll).Version.ToString(3)
if ($assemblyVersion -ne $version) { throw "Assembly version '$assemblyVersion' does not match project version '$version'." }
$builtFiles = @(Get-ChildItem -LiteralPath (Split-Path $pluginDll) -Filter *.dll | ForEach-Object Name)
if ($builtFiles.Count -ne 1) { throw "The build output contains copied assemblies: $($builtFiles -join ', ')" }

if (Test-Path -LiteralPath $staging) { Remove-Item -LiteralPath $staging -Recurse -Force }
New-Item -ItemType Directory -Force -Path $nommStage, $pluginStage | Out-Null
Copy-PackageFiles $nommStage $pluginDll
$pluginFolder = Join-Path $pluginStage 'BepInEx\plugins\NoMapOverhaul'
Copy-PackageFiles $pluginFolder $pluginDll
# Folder installs use the same local NOMM record as Build.ps1 -Install.
$pluginHash = (Get-FileHash -LiteralPath $pluginDll -Algorithm SHA256).Hash.ToLowerInvariant()
$localMod = [ordered]@{
    id = 'NoMapOverhaul'
    artifact = [ordered]@{
        fileName = 'NoMapOverhaul.dll'
        version = $version
        category = 'preRelease'
        type = 'plugin'
        gameVersion = $gameVersion
        downloadUrl = ''
        hash = "sha256:$pluginHash"
        dependencies = @()
        incompatibilities = @()
    }
}
[IO.File]::WriteAllText((Join-Path $pluginFolder 'meta.json'), ($localMod | ConvertTo-Json -Depth 4), [Text.UTF8Encoding]::new($false))

$nommZip = Join-Path $artifacts "NoMapOverhaul-v$release-nomm.zip"
$pluginZip = Join-Path $artifacts "NoMapOverhaul-v$release-plugin-only.zip"
New-DeterministicZip $nommStage $nommZip
New-DeterministicZip $pluginStage $pluginZip
Remove-Item -LiteralPath $staging -Recurse -Force

Assert-Package $nommZip @('NoMapOverhaul.dll', 'nomapoverhaul-shaders.bundle', 'LICENSE.txt', 'README.txt', 'THIRD_PARTY_NOTICES.txt')
Assert-Package $pluginZip @(
    'BepInEx/plugins/NoMapOverhaul/NoMapOverhaul.dll',
    'BepInEx/plugins/NoMapOverhaul/nomapoverhaul-shaders.bundle',
    'BepInEx/plugins/NoMapOverhaul/LICENSE.txt',
    'BepInEx/plugins/NoMapOverhaul/meta.json',
    'BepInEx/plugins/NoMapOverhaul/README.txt',
    'BepInEx/plugins/NoMapOverhaul/THIRD_PARTY_NOTICES.txt')

$checksums = @($nommZip, $pluginZip | ForEach-Object { "$((Get-FileHash -LiteralPath $_ -Algorithm SHA256).Hash.ToLowerInvariant())  $(Split-Path -Leaf $_)" })
[IO.File]::WriteAllLines((Join-Path $artifacts 'SHA256SUMS.txt'), [string[]]$checksums, [Text.Encoding]::ASCII)

# The catalog listing for NOMNOM, filled in with this build's version and NOMM archive hash. The catalog lists no betas.
if (-not $Beta) {
    $nommHash = (Get-FileHash -LiteralPath $nommZip -Algorithm SHA256).Hash.ToLowerInvariant()
    $manifest = [IO.File]::ReadAllText((Join-Path $root 'packaging\NOMNOM-MANIFEST.template.json')).Replace('@VERSION@', $version).Replace('@GAME_VERSION@', $gameVersion).Replace('@SHA256@', $nommHash)
    [IO.File]::WriteAllText((Join-Path $artifacts 'NoMapOverhaul.nomnom.json'), $manifest, [Text.UTF8Encoding]::new($false))
    if (@(($manifest | ConvertFrom-Json).artifacts | Where-Object gameVersion -ne $gameVersion).Count) { throw "NoMapOverhaul.nomnom.json does not list game version $gameVersion." }
}

$state = if ($gitStatus.Count -eq 0) { "from commit $((& git -C $root -c "safe.directory=$safeRoot" rev-parse --short HEAD).Trim())" } else { 'from a DIRTY tree (not releasable)' }
Write-Host "v$release $state passed tests, build, and package validation."
Get-Content -LiteralPath (Join-Path $artifacts 'SHA256SUMS.txt')
