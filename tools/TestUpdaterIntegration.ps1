param(
    [Parameter(Mandatory = $true)][string]$OldExecutable,
    [Parameter(Mandatory = $true)][string]$NewZip,
    [string]$NewVersion = '1.0.1',
    [string]$OldZip,
    [switch]$StartOldApp
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$scratch = Join-Path ([IO.Path]::GetTempPath()) ('BC-updater-integration-' + [guid]::NewGuid().ToString('N'))
$originalLocalAppData = $env:LOCALAPPDATA
New-Item -ItemType Directory -Path $scratch | Out-Null
try {
    $data = Join-Path $scratch 'data\BCThermal'
    New-Item -ItemType Directory -Path $data | Out-Null
    '{"SimulationEnabled":true,"Scenario":0,"TrayHintShown":true}' |
        Set-Content -LiteralPath (Join-Path $data 'settings.json') -Encoding UTF8
    $env:LOCALAPPDATA = Split-Path -Parent $data
    $dataHash = (Get-FileHash -LiteralPath (Join-Path $data 'settings.json') -Algorithm SHA256).Hash
    $historyFile = Join-Path $data 'history.sqlite'
    [IO.File]::WriteAllBytes($historyFile, [byte[]](1..64))
    $historyHash = (Get-FileHash -LiteralPath $historyFile -Algorithm SHA256).Hash
    $zipHash = (Get-FileHash -LiteralPath $NewZip -Algorithm SHA256).Hash.ToLowerInvariant()
    $oldVersion = (Get-Item -LiteralPath $OldExecutable).VersionInfo.ProductVersion
    if ([version]$oldVersion -ge [version]$NewVersion) { throw 'A versão anterior deve ser menor que a nova.' }

    foreach ($scenario in @('success', 'rollback')) {
        $install = Join-Path $scratch "install-$scenario"
        New-Item -ItemType Directory -Path $install | Out-Null
        if ($OldZip) { Expand-Archive -LiteralPath $OldZip -DestinationPath $install }
        else { Copy-Item -LiteralPath $OldExecutable -Destination (Join-Path $install 'BCThermal.exe') }
        $oldHash = (Get-FileHash -LiteralPath (Join-Path $install 'BCThermal.exe') -Algorithm SHA256).Hash
        if ($scenario -eq 'success' -and $StartOldApp) {
            $oldProcess = Start-Process -FilePath (Join-Path $install 'BCThermal.exe') -WorkingDirectory $install -PassThru
            Start-Sleep -Seconds 3
            $oldProcess.Refresh()
            if ($oldProcess.HasExited) { throw 'Versão anterior de teste não iniciou.' }
        }
        $override = @'
function Get-Release {
    return [pscustomobject]@{
        Number = [version]'__VERSION__'
        Asset = [pscustomobject]@{ name = 'BC-Monitoramento-__VERSION__-win-x64.zip'; browser_download_url = 'https://github.com/rafaelcairess/BC-Monitoramento/releases/download/v__VERSION__/BC-Monitoramento-__VERSION__-win-x64.zip' }
        Sha256 = '__HASH__'
    }
}
function Download-OfficialAsset([string]$url, [string]$destination) { Copy-Item -LiteralPath '__ZIP__' -Destination $destination }
'@
        $override = $override.Replace('__HASH__', $zipHash).Replace('__ZIP__', $NewZip.Replace("'", "''")).Replace('__VERSION__', $NewVersion)
        if ($scenario -eq 'rollback') { $override += "`nfunction Start-Process { throw 'Falha simulada ao iniciar nova versão.' }`n" }
        $source = [IO.File]::ReadAllText((Join-Path $root 'Atualizar-BC.ps1'))
        $marker = '$workspace = $null'
        if (-not $source.Contains($marker)) { throw 'Ponto de injeção do teste indisponível.' }
        $testScript = Join-Path $scratch "update-$scenario.ps1"
        [IO.File]::WriteAllText($testScript, $source.Replace($marker, "$override`n$marker"), [Text.UTF8Encoding]::new($true))
        & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $testScript -InstallDir $install -Yes
        $exitCode = $LASTEXITCODE
        $installedHash = (Get-FileHash -LiteralPath (Join-Path $install 'BCThermal.exe') -Algorithm SHA256).Hash
        if ($scenario -eq 'success') {
            if ($exitCode -ne 0 -or (Get-Item -LiteralPath (Join-Path $install 'BCThermal.exe')).VersionInfo.ProductVersion -ne $NewVersion) {
                throw 'Atualização completa falhou.'
            }
            if ($StartOldApp) {
                $running = @(Get-CimInstance Win32_Process -Filter "Name='BCThermal.exe'" |
                    Where-Object { $_.ExecutablePath -ieq (Join-Path $install 'BCThermal.exe') })
                if ($running.Count -ne 1) { throw 'A nova versão não reabriu após atualizar a instância antiga.' }
                $session = (Get-Process -Id $running[0].ProcessId).SessionId
                $pipeName = 'BCMonitoramento-' + [Security.Principal.WindowsIdentity]::GetCurrent().User.Value + '-' + $session
                $pipe = New-Object IO.Pipes.NamedPipeClientStream('.', $pipeName, [IO.Pipes.PipeDirection]::InOut)
                try {
                    $pipe.Connect(3000)
                    $writer = New-Object IO.StreamWriter($pipe, (New-Object Text.UTF8Encoding($false)), 1024, $true)
                    $reader = New-Object IO.StreamReader($pipe, (New-Object Text.UTF8Encoding($false)), $false, 1024, $true)
                    $writer.AutoFlush = $true
                    $writer.WriteLine('EXIT_FOR_UPDATE')
                    if ($reader.ReadLine() -ne 'OK') { throw 'Instância de teste não confirmou o encerramento.' }
                }
                finally { $pipe.Dispose() }
                $newProcess = Get-Process -Id $running[0].ProcessId -ErrorAction SilentlyContinue
                if ($newProcess -and -not $newProcess.WaitForExit(10000)) { throw 'Instância de teste não encerrou.' }
            }
        }
        elseif ($exitCode -ne 1 -or $installedHash -ne $oldHash) { throw 'Rollback não restaurou o executável anterior.' }
        if ((Get-FileHash -LiteralPath (Join-Path $data 'settings.json') -Algorithm SHA256).Hash -ne $dataHash) {
            throw 'A atualização alterou dados locais.'
        }
        if ((Get-FileHash -LiteralPath $historyFile -Algorithm SHA256).Hash -ne $historyHash) {
            throw 'A atualização alterou o histórico.'
        }
    }
    Write-Host 'Atualizador: substituição, inicialização, backup, rollback e preservação de dados verificados.'
}
finally {
    $env:LOCALAPPDATA = $originalLocalAppData
    $tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\') + '\'
    $scratchFull = [IO.Path]::GetFullPath($scratch)
    if ($scratchFull.StartsWith($tempRoot + 'BC-updater-integration-', [StringComparison]::OrdinalIgnoreCase) -and
        (Test-Path -LiteralPath $scratchFull)) {
        Remove-Item -LiteralPath $scratchFull -Recurse -Force
    }
}
