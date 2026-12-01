param([string]$Executable)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$updater = Join-Path (Split-Path -Parent $PSScriptRoot) 'Atualizar-BC.ps1'
$tokens = $null
$parseErrors = $null
$ast = [Management.Automation.Language.Parser]::ParseFile($updater, [ref]$tokens, [ref]$parseErrors)
if ($parseErrors.Count) { throw 'Atualizador contém erro de sintaxe.' }
foreach ($function in $ast.FindAll({ param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] }, $false)) {
    . ([scriptblock]::Create($function.Extent.Text))
}

$repo = 'rafaelcairess/BC-Monitoramento'
$exeName = 'BCThermal.exe'
$Version = ''
$IncludePrerelease = $false
$digest = 'sha256:' + ('a' * 64)
$releases = @(
    [pscustomobject]@{ tag_name = 'v1.0.1'; prerelease = $true; draft = $false; assets = @([pscustomobject]@{
        name = 'BC-Monitoramento-1.0.1-win-x64.zip'; state = 'uploaded'; digest = $digest
        browser_download_url = 'https://github.com/rafaelcairess/BC-Monitoramento/releases/download/v1.0.1/BC-Monitoramento-1.0.1-win-x64.zip'
    }) },
    [pscustomobject]@{ tag_name = 'v1.0.0'; prerelease = $false; draft = $false; assets = @([pscustomobject]@{
        name = 'BC-Monitoramento-1.0.0-win-x64.zip'; state = 'uploaded'; digest = $digest
        browser_download_url = 'https://github.com/rafaelcairess/BC-Monitoramento/releases/download/v1.0.0/BC-Monitoramento-1.0.0-win-x64.zip'
    }) }
)
function Invoke-RestMethod { return ,$releases }
if ((Get-Release).Number -ne [version]'1.0.0') { throw 'Seleção estável incorreta.' }
$IncludePrerelease = $true
if ((Get-Release).Number -ne [version]'1.0.1') { throw 'Seleção da pré-release incorreta.' }
$IncludePrerelease = $false
$Version = '1.0.1'
if ((Get-Release).Number -ne [version]'1.0.1') { throw 'Seleção da versão explícita incorreta.' }
$Version = ''
$releases[1].assets[0].digest = 'sha256:inválido'
try { [void](Get-Release); throw 'Digest inválido aceito.' }
catch { if ($_.Exception.Message -eq 'Digest inválido aceito.') { throw } }

$scratch = Join-Path ([IO.Path]::GetTempPath()) ('BC-updater-test-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch | Out-Null
try {
    try { Download-OfficialAsset 'https://example.com/pacote.zip' (Join-Path $scratch 'fora.zip'); throw 'Host externo aceito.' }
    catch { if ($_.Exception.Message -eq 'Host externo aceito.') { throw } }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    Add-Type -AssemblyName System.IO.Compression
    $malicious = Join-Path $scratch 'malicious.zip'
    $archive = [IO.Compression.ZipFile]::Open($malicious, [IO.Compression.ZipArchiveMode]::Create)
    try {
        [void]$archive.CreateEntry('BCThermal.exe')
        [void]$archive.CreateEntry('../escape.txt')
    }
    finally { $archive.Dispose() }
    $staging = Join-Path $scratch 'staging'
    New-Item -ItemType Directory -Path $staging | Out-Null
    try { [void](Expand-CheckedPackage $malicious $staging ([version]'1.0.1')); throw 'ZIP com travessia aceito.' }
    catch { if ($_.Exception.Message -eq 'ZIP com travessia aceito.') { throw } }
    if (Test-Path -LiteralPath (Join-Path $scratch 'escape.txt')) { throw 'Arquivo escapou do staging.' }

    if ($Executable) {
        $valid = Join-Path $scratch 'valid.zip'
        $archive = [IO.Compression.ZipFile]::Open($valid, [IO.Compression.ZipArchiveMode]::Create)
        try {
            $entry = $archive.CreateEntry('BCThermal.exe')
            $source = [IO.File]::OpenRead($Executable)
            $target = $entry.Open()
            try { $source.CopyTo($target) } finally { $source.Dispose(); $target.Dispose() }
        }
        finally { $archive.Dispose() }
        $version = [version](Get-Item -LiteralPath $Executable).VersionInfo.ProductVersion.Split('+')[0]
        $validStaging = Join-Path $scratch 'valid-staging'
        New-Item -ItemType Directory -Path $validStaging | Out-Null
        $files = @(Expand-CheckedPackage $valid $validStaging $version)
        if ($files.Count -ne 1 -or $files[0] -ne 'BCThermal.exe') { throw 'Pacote válido não foi reconhecido.' }
    }
    Write-Host 'Atualizador: seleção estável/pré-release, digest, host, ZIP e versão verificados.'
}
finally { Remove-Item -LiteralPath $scratch -Recurse -Force }
