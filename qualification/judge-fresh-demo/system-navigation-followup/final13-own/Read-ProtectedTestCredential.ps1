param([Parameter(Mandatory)][string]$Path)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Security
$resolved = (Resolve-Path -LiteralPath $Path).Path
if ([IO.Path]::GetFileName($resolved) -ne 'synthetic-account.dpapi') { throw 'Only the synthetic fixture credential is supported.' }
$plaintext = [Security.Cryptography.ProtectedData]::Unprotect([IO.File]::ReadAllBytes($resolved), $null, [Security.Cryptography.DataProtectionScope]::CurrentUser)
try { [Console]::Write([Convert]::ToBase64String($plaintext)) }
finally { [Array]::Clear($plaintext, 0, $plaintext.Length) }
