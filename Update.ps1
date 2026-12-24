$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$root = $PSScriptRoot
$headers = @{ 'User-Agent' = 'StageTourDrumsBridge'; Accept = 'application/vnd.github+json' }
$api = 'https://api.github.com/repos/unreal3r/StageTourDrumsBridge'
$files = @('StageTourBridge.ps1','Start.cmd','Update.ps1','README.md')
$sha = (Invoke-RestMethod -Uri "$api/commits/main" -Headers $headers -TimeoutSec 15).sha
if (($sha.Length -ne 40) -or ($sha -match '[^0-9a-f]')) { throw 'Invalid commit identifier' }
$marker = Join-Path $root '.installed-commit'
if ((Test-Path $marker) -and ((Get-Content $marker -Raw).Trim() -eq $sha)) { Write-Host 'Already up to date.'; return }
Write-Host "Latest GitHub commit: $sha"
if ((Read-Host 'Install this development snapshot? [y/N]') -ne 'y') { return }
$stage = Join-Path $root ('.update-' + [Guid]::NewGuid().ToString('N'))
$backup = Join-Path $root ('.backup-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Path $stage,$backup | Out-Null
$changed = @()
try {
 foreach ($file in $files) {
   $meta = Invoke-RestMethod -Uri "$api/contents/${file}?ref=$sha" -Headers $headers -TimeoutSec 30
   if ($meta.type -ne 'file' -or $meta.encoding -ne 'base64') { throw "Unexpected content for $file" }
   $bytes = [Convert]::FromBase64String($meta.content)
   $prefix = [Text.Encoding]::ASCII.GetBytes("blob $($bytes.Length)`0")
   $hash = [Security.Cryptography.SHA1]::Create()
   try { $actual = ([BitConverter]::ToString($hash.ComputeHash([byte[]]($prefix + $bytes)))).Replace('-','').ToLowerInvariant() } finally { $hash.Dispose() }
   if ($actual -ne $meta.sha) { throw "Integrity check failed: $file" }
   [IO.File]::WriteAllBytes((Join-Path $stage $file),$bytes)
   if ($file.EndsWith('.ps1')) {
     $tokens = $null; $errors = $null
     [System.Management.Automation.Language.Parser]::ParseFile((Join-Path $stage $file),[ref]$tokens,[ref]$errors) | Out-Null
     if ($errors.Count) { throw "PowerShell syntax check failed: $file" }
   }
 }
 foreach ($file in $files) {
   $dest = Join-Path $root $file
   if (Test-Path $dest) { Copy-Item $dest (Join-Path $backup $file) -ErrorAction Stop }
   $changed += $file
   Copy-Item (Join-Path $stage $file) $dest -Force
 }
 [IO.File]::WriteAllText($marker,$sha)
 Write-Host "Updated. Backup: $backup"
 Write-Host 'Restart the bridge with Start.cmd.'
} catch {
 foreach ($file in $changed) {
   $old = Join-Path $backup $file
   $dest = Join-Path $root $file
   if (Test-Path $old) { Copy-Item $old $dest -Force } else { Remove-Item $dest -Force -ErrorAction SilentlyContinue }
 }
 throw
} finally { Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue }

) { throw 'Invalid commit identifier' }
$marker = Join-Path $root '.installed-commit'
if ((Test-Path $marker) -and ((Get-Content $marker -Raw).Trim() -eq $sha)) { Write-Host 'Already up to date.'; return }
Write-Host "Latest GitHub commit: $sha"
if ((Read-Host 'Install this development snapshot? [y/N]') -ne 'y') { return }
$stage = Join-Path $root ('.update-' + [Guid]::NewGuid().ToString('N'))
$backup = Join-Path $root ('.backup-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Path $stage,$backup | Out-Null
$changed = @()
try {
 foreach ($file in $files) {
   $meta = Invoke-RestMethod -Uri "$api/contents/${file}?ref=$sha" -Headers $headers -TimeoutSec 30
   if ($meta.type -ne 'file' -or $meta.encoding -ne 'base64') { throw "Unexpected content for $file" }
   $bytes = [Convert]::FromBase64String($meta.content)
   $prefix = [Text.Encoding]::ASCII.GetBytes("blob $($bytes.Length)`0")
   $hash = [Security.Cryptography.SHA1]::Create()
   try { $actual = ([BitConverter]::ToString($hash.ComputeHash([byte[]]($prefix + $bytes)))).Replace('-','').ToLowerInvariant() } finally { $hash.Dispose() }
   if ($actual -ne $meta.sha) { throw "Integrity check failed: $file" }
   [IO.File]::WriteAllBytes((Join-Path $stage $file),$bytes)
   if ($file.EndsWith('.ps1')) {
     $tokens = $null; $errors = $null
     [System.Management.Automation.Language.Parser]::ParseFile((Join-Path $stage $file),[ref]$tokens,[ref]$errors) | Out-Null
     if ($errors.Count) { throw "PowerShell syntax check failed: $file" }
   }
 }
 foreach ($file in $files) {
   $dest = Join-Path $root $file
   if (Test-Path $dest) { Copy-Item $dest (Join-Path $backup $file) -ErrorAction Stop }
   $changed += $file
   Copy-Item (Join-Path $stage $file) $dest -Force
 }
 [IO.File]::WriteAllText($marker,$sha)
 Write-Host "Updated. Backup: $backup"
 Write-Host 'Restart the bridge with Start.cmd.'
} catch {
 foreach ($file in $changed) {
   $old = Join-Path $backup $file
   $dest = Join-Path $root $file
   if (Test-Path $old) { Copy-Item $old $dest -Force } else { Remove-Item $dest -Force -ErrorAction SilentlyContinue }
 }
 throw
} finally { Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue }

