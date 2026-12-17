# Builds HardwareHub for MonsterASP and creates HardwareHub-upload.zip, ready to upload
# in the MonsterASP File Manager (upload the zip into wwwroot, then Extract).
# Usage:  powershell -ExecutionPolicy Bypass -File .\package.ps1
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$out = Join-Path $root 'publish'
$zip = Join-Path $root 'HardwareHub-upload.zip'

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
if (Test-Path $zip) { Remove-Item $zip -Force }

dotnet publish (Join-Path $root 'HardwareHub\HardwareHub.csproj') -c Release -r win-x64 --self-contained false -p:PublishReadyToRun=true -o $out
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }

# Local-only settings never go to the server; the template does, to copy on the server
Remove-Item (Join-Path $out 'appsettings.Development.json') -ErrorAction SilentlyContinue
Copy-Item (Join-Path $root 'HardwareHub\appsettings.Production.json.example') $out
New-Item -ItemType Directory -Force (Join-Path $out 'logs') | Out-Null
Set-Content (Join-Path $out 'logs\README.txt') 'IIS writes stdout logs here when stdoutLogEnabled="true" in web.config.'

Compress-Archive -Path (Join-Path $out '*') -DestinationPath $zip
$size = [math]::Round((Get-Item $zip).Length / 1MB, 1)
Write-Host "Ready: $zip ($size MB)"
Write-Host 'Next: upload it to the site''s wwwroot in MonsterASP File Manager, Extract, then create appsettings.Production.json.'
