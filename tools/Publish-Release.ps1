#Requires -Version 7.0
param([string]$OutputDirectory = (Join-Path $PSScriptRoot '../work/release-output'))
$ErrorActionPreference = 'Stop'
$repository = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$version = Get-Content -LiteralPath (Join-Path $repository 'version.json') -Raw | ConvertFrom-Json
$outputPath = [IO.Path]::GetFullPath($OutputDirectory)
$name = "DungeonMarketplace-$($version.version)-nekolib$($version.nekoLibVersion)-win-x64"
$package = Join-Path $outputPath $name
if (Test-Path -LiteralPath $package) { throw 'Publication requires a new package directory; existing outputs are preserved.' }
[IO.Directory]::CreateDirectory($outputPath) | Out-Null
$profile = Join-Path $repository 'src/DungeonMarketplace.Desktop/Properties/PublishProfiles/Compact.pubxml'
& dotnet publish (Join-Path $repository 'src/DungeonMarketplace.Desktop/DungeonMarketplace.Desktop.csproj') -c Release -r win-x64 --self-contained false "-p:PublishProfileFullPath=$profile" "-p:Version=$($version.version)" -o $package -v minimal
if ($LASTEXITCODE -ne 0) { throw 'Compact publication failed.' }
$emulator = & (Join-Path $PSScriptRoot 'Get-ReleaseEmulator.ps1') -Destination (Join-Path $outputPath 'dependencies')
Copy-Item -LiteralPath (Split-Path $emulator) -Destination (Join-Path $package 'Emulator') -Recurse
Copy-Item -LiteralPath (Join-Path $repository 'docs') -Destination (Join-Path $package 'docs') -Recurse
Copy-Item -LiteralPath (Join-Path $repository 'contracts') -Destination (Join-Path $package 'contracts') -Recurse
Copy-Item -LiteralPath (Join-Path $repository 'README.md') -Destination (Join-Path $package 'README.md')
Copy-Item -Path (Join-Path $PSScriptRoot 'distribution/*.cmd') -Destination $package
$commit = (& git -C $repository rev-parse HEAD).Trim()
[IO.File]::WriteAllText((Join-Path $package 'BUILD-COMMIT.txt'), $commit + "`n")
[IO.File]::WriteAllText((Join-Path $package 'VERSION.txt'), $version.version + "`n")
$notices = @'
# Third-party components

The application uses the published NuGet packages recorded in licenses/PACKAGES.json. Available license and notice files from those exact packages are copied alongside that inventory. NekoLib is consumed from NuGet.org; no library implementation source is bundled here.

The official NekoPcbEmulator 1.2.1 self-contained Windows x64 release is copied unchanged into Emulator, including its README, protocols, TestClient, version and source-commit record: https://github.com/Sakamoto0110/NekoPcbEmulator/releases/tag/v1.2.1 . Its embedded .NET runtime is part of that upstream release.

The supplied Idle video is a project asset distributed through Git LFS in the source repository. Historical walkthroughs preserve their original dependency attributions, package metadata and license files. Runtime .NET/ACE and SQL Server are installed separately and are not included as installers in this package.
'@
[IO.File]::WriteAllText((Join-Path $package 'THIRD-PARTY-NOTICES.md'), $notices)
$assets = Get-Content -LiteralPath (Join-Path $repository 'src/DungeonMarketplace.Desktop/obj/project.assets.json') -Raw | ConvertFrom-Json -AsHashtable
$cache = @($assets.packageFolders.Keys)[0]
$inventory = foreach ($key in $assets.libraries.Keys | Sort-Object) {
    $library = $assets.libraries[$key]
    if ($library.type -ne 'package') { continue }
    $folder = Join-Path $cache $library.path
    $parts = $key.Split('/')
    $licenseFiles = @(Get-ChildItem -LiteralPath $folder -File | Where-Object Name -match '^(LICENSE|LICENCE|NOTICE|THIRD-PARTY-NOTICES)([.-]|$)')
    $target = Join-Path $package ('licenses/' + $parts[0] + '/' + $parts[1])
    if ($licenseFiles.Count -gt 0) { [IO.Directory]::CreateDirectory($target) | Out-Null; $licenseFiles | Copy-Item -Destination $target }
    $nuspec = @(Get-ChildItem -LiteralPath $folder -File -Filter '*.nuspec')[0]
    [xml]$metadata = Get-Content -LiteralPath $nuspec.FullName -Raw
    [ordered]@{ Package = $parts[0]; Version = $parts[1]; License = [string]$metadata.package.metadata.license.InnerText; LicenseUrl = [string]$metadata.package.metadata.licenseUrl; IncludedLicenseFiles = @($licenseFiles.Name) }
}
[IO.Directory]::CreateDirectory((Join-Path $package 'licenses')) | Out-Null
$inventory | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $package 'licenses/PACKAGES.json')
& (Join-Path $PSScriptRoot 'Test-ReleasePackage.ps1') -Package $package
$manifest = Get-ChildItem -LiteralPath $package -Recurse -File | Sort-Object FullName | ForEach-Object {
    [ordered]@{ Path = [IO.Path]::GetRelativePath($package, $_.FullName).Replace('\','/'); Bytes = $_.Length; SHA256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash }
}
$manifest | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $package 'FILES.json')
$archive = Join-Path $outputPath ($name + '.zip')
[IO.Compression.ZipFile]::CreateFromDirectory($package, $archive, [IO.Compression.CompressionLevel]::Optimal, $false)
((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + [IO.Path]::GetFileName($archive)) | Set-Content -LiteralPath (Join-Path $outputPath 'SHA256SUMS.txt')
Copy-Item -LiteralPath (Join-Path $repository ('docs/releases/' + $version.version + '.md')) -Destination (Join-Path $outputPath 'RELEASE-NOTES.md')
Write-Output "RELEASE_PACKAGE_READY: $archive"
