#Requires -Version 7.0
param([Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$destinationPath = [IO.Path]::GetFullPath($Destination)
[IO.Directory]::CreateDirectory($destinationPath) | Out-Null
$archive = Join-Path $destinationPath 'NekoPcbEmulator-1.2.1-win-x64-self-contained.zip'
$archiveHash = '0A50E2F11C5014AA49D5859F8E6FF0023796BD9191BA8DFCF4CC7E6BA39CDB39'
if (-not (Test-Path -LiteralPath $archive)) {
    Invoke-WebRequest -Uri 'https://github.com/Sakamoto0110/NekoPcbEmulator/releases/download/v1.2.1/NekoPcbEmulator-1.2.1-win-x64-self-contained.zip' -OutFile $archive
}
if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $archiveHash) { throw 'Emulator archive SHA256 does not match the pinned official release.' }
$folder = Join-Path $destinationPath 'Emulator'
[IO.Directory]::CreateDirectory($folder) | Out-Null
$zip = [IO.Compression.ZipFile]::OpenRead($archive)
try {
    foreach ($entry in $zip.Entries) {
        $target = [IO.Path]::GetFullPath((Join-Path $folder $entry.FullName))
        if (-not $target.StartsWith($folder + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Archive entry escapes its destination.' }
        [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
        [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $target, $true)
    }
} finally { $zip.Dispose() }
$executable = Join-Path $folder 'NekoPcbEmulator.App.exe'
if ((Get-FileHash -LiteralPath $executable -Algorithm SHA256).Hash -ne '6B84A438463833AD76438AC0F63C675B8F6F2945AD9DA16C8B64E922638C5477') { throw 'Emulator executable SHA256 does not match the consumer contract.' }
Write-Output $executable
