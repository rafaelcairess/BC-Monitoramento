param(
    [string]$InstallDir,
    [string]$Version,
    [switch]$IncludePrerelease,
    [switch]$Yes
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$repo = 'rafaelcairess/BC-Monitoramento'
$exeName = 'BCThermal.exe'

function Get-RunningInstallations {
    @(Get-CimInstance Win32_Process -Filter "Name='BCThermal.exe'" -ErrorAction SilentlyContinue |
        Where-Object { $_.ExecutablePath -and (Test-Path -LiteralPath $_.ExecutablePath) })
}

function Test-Installation([string]$directory) {
    if (-not (Test-Path -LiteralPath $directory -PathType Container)) { return $false }
    $exe = Join-Path $directory $exeName
    if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { return $false }
    $info = (Get-Item -LiteralPath $exe).VersionInfo
    return $info.ProductName -eq 'BC Monitoramento' -and $info.FileMajorPart -ge 1
}

function Select-Installation {
    if ($InstallDir) {
        $resolved = (Resolve-Path -LiteralPath $InstallDir).ProviderPath
        if (-not (Test-Installation $resolved)) { throw "Instalação inválida: $resolved" }
        return $resolved
    }
    $candidates = New-Object System.Collections.Generic.List[string]
    foreach ($process in (Get-RunningInstallations)) {
        $candidates.Add((Split-Path -Parent $process.ExecutablePath))
    }
    if (Test-Installation $PSScriptRoot) { $candidates.Add($PSScriptRoot) }
    if (Test-Path -LiteralPath 'C:\Outros' -PathType Container) {
        foreach ($file in (Get-ChildItem -LiteralPath 'C:\Outros' -Filter $exeName -File -Recurse -ErrorAction SilentlyContinue)) {
            if ($file.DirectoryName -notmatch '\.BC-Monitoramento-backup-' -and
                (Test-Installation $file.DirectoryName)) { $candidates.Add($file.DirectoryName) }
        }
    }
    $distinct = @($candidates | Select-Object -Unique)
    if ($distinct.Count -eq 0) { throw 'Instalação não encontrada. Informe -InstallDir.' }
    if ($distinct.Count -eq 1) { return $distinct[0] }
    if ($Yes) { throw 'Há várias instalações. Informe -InstallDir para selecionar uma.' }
    Write-Host 'Instalações encontradas:'
    for ($i = 0; $i -lt $distinct.Count; $i++) { Write-Host "[$($i + 1)] $($distinct[$i])" }
    $selected = 0
    if (-not [int]::TryParse((Read-Host 'Escolha o número'), [ref]$selected) -or
        $selected -lt 1 -or $selected -gt $distinct.Count) { throw 'Seleção inválida.' }
    return $distinct[$selected - 1]
}

function Get-Release {
    $headers = @{ 'User-Agent' = 'BC-Monitoramento-Updater/1.0'; Accept = 'application/vnd.github+json' }
    # Windows PowerShell 5.1 already returns the JSON array as one pipeline object.
    $releases = Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/releases?per_page=100" -Headers $headers -TimeoutSec 20
    $wanted = $Version.TrimStart('v', 'V')
    if ($wanted -and $wanted -notmatch '^\d+\.\d+\.\d+$') { throw 'Use -Version no formato 1.0.1.' }
    $found = @()
    foreach ($release in $releases) {
        if ($release.draft) { continue }
        if ($release.prerelease -and -not $IncludePrerelease -and -not $wanted) { continue }
        if ($release.tag_name -notmatch '^v?(\d+\.\d+\.\d+)$') { continue }
        $number = $Matches[1]
        if ($wanted -and $number -ne $wanted) { continue }
        $expectedName = "BC-Monitoramento-$number-win-x64.zip"
        $asset = @($release.assets | Where-Object { $_.name -eq $expectedName -and $_.state -eq 'uploaded' }) | Select-Object -First 1
        if (-not $asset) { if ($wanted) { throw 'A Release solicitada não possui o pacote Windows x64 esperado.' }; continue }
        $expectedUrl = "https://github.com/$repo/releases/download/$($release.tag_name)/$expectedName"
        if ($asset.browser_download_url -cne $expectedUrl) { throw 'URL do pacote fora da Release oficial.' }
        if ($asset.digest -notmatch '^sha256:([a-fA-F0-9]{64})$') { throw 'A Release não informa um SHA-256 válido para o pacote.' }
        $found += [pscustomobject]@{ Number = [version]$number; Release = $release; Asset = $asset; Sha256 = $Matches[1].ToLowerInvariant() }
    }
    if ($found.Count -eq 0) {
        if ($wanted) { throw 'A versão solicitada não foi encontrada.' }
        return $null
    }
    return ($found | Sort-Object Number -Descending | Select-Object -First 1)
}

function Download-OfficialAsset([string]$url, [string]$destination) {
    $next = [uri]$url
    $allowed = @('github.com', 'release-assets.githubusercontent.com', 'objects.githubusercontent.com')
    for ($redirect = 0; $redirect -le 5; $redirect++) {
        if ($next.Scheme -ne 'https' -or $allowed -cnotcontains $next.Host) { throw 'O download foi redirecionado para um host não autorizado.' }
        $request = [Net.HttpWebRequest][Net.WebRequest]::Create($next)
        $request.AllowAutoRedirect = $false
        $request.UserAgent = 'BC-Monitoramento-Updater/1.0'
        $request.Timeout = 30000
        $request.ReadWriteTimeout = 60000
        $response = $request.GetResponse()
        try {
            if ([int]$response.StatusCode -ge 300 -and [int]$response.StatusCode -lt 400) {
                $location = $response.Headers['Location']
                if (-not $location) { throw 'Redirecionamento sem destino.' }
                $next = [uri]::new($next, $location)
                continue
            }
            if ([int]$response.StatusCode -ne 200) { throw "Falha HTTP $([int]$response.StatusCode)." }
            if ($response.ContentLength -gt 600MB) { throw 'Pacote acima do tamanho permitido.' }
            $inputStream = $response.GetResponseStream()
            $outputStream = [IO.File]::Create($destination)
            try {
                $buffer = New-Object byte[] 65536
                $total = [long]0
                while (($count = $inputStream.Read($buffer, 0, $buffer.Length)) -gt 0) {
                    $total += $count
                    if ($total -gt 600MB) { throw 'Pacote acima do tamanho permitido.' }
                    $outputStream.Write($buffer, 0, $count)
                }
            }
            finally { $outputStream.Dispose(); $inputStream.Dispose() }
            if ((Get-Item -LiteralPath $destination).Length -gt 600MB) { throw 'Pacote acima do tamanho permitido.' }
            return
        }
        finally { $response.Dispose() }
    }
    throw 'O download excedeu o limite de redirecionamentos.'
}

function Expand-CheckedPackage([string]$zipPath, [string]$destination, [version]$expectedVersion) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [IO.Compression.ZipFile]::OpenRead($zipPath)
    try {
        $names = @($zip.Entries | ForEach-Object { $_.FullName })
        if ($names.Count -lt 1 -or $names.Count -gt 3 -or $names -cnotcontains $exeName -or
            @($names | Select-Object -Unique).Count -ne $names.Count) { throw 'Conteúdo inesperado no pacote.' }
        $totalSize = [long]0
        foreach ($entry in $zip.Entries) {
            $totalSize += $entry.Length
            if ($entry.FullName -cnotin @($exeName, 'Atualizar-BC.ps1', 'LEIA-ME.txt') -or
                $entry.FullName -match '[\\/]' -or $entry.Length -gt 600MB -or $totalSize -gt 600MB) { throw 'ZIP contém arquivo não permitido.' }
        }
        [IO.Compression.ZipFile]::ExtractToDirectory($zipPath, $destination)
    }
    finally { $zip.Dispose() }
    $newExe = Join-Path $destination $exeName
    if (-not (Test-Installation $destination)) { throw 'O pacote não contém um executável válido.' }
    $installed = [version](Get-Item -LiteralPath $newExe).VersionInfo.ProductVersion.Split('+')[0]
    if ($installed -ne $expectedVersion) { throw "Versão do executável ($installed) diferente da Release ($expectedVersion)." }
    return $names
}

function Stop-TargetProcess([string]$exePath) {
    $targets = @(Get-RunningInstallations | Where-Object { $_.ExecutablePath -ieq $exePath })
    if ($targets.Count -eq 0) { return $false }
    if ($targets.Count -gt 1) { throw 'Mais de uma instância usa esta instalação. Encerre as instâncias manualmente.' }
    $target = $targets[0]
    $session = (Get-Process -Id $PID).SessionId
    if ([int]$target.SessionId -ne $session) { throw 'A instância está em outra sessão Windows. Execute o atualizador na sessão e conta do monitoramento.' }
    $sid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
    $pipeName = "BCMonitoramento-$sid-$session"
    $pipe = New-Object IO.Pipes.NamedPipeClientStream('.', $pipeName, [IO.Pipes.PipeDirection]::InOut)
    try {
        $pipe.Connect(3000)
        $encoding = New-Object Text.UTF8Encoding($false)
        $writer = New-Object IO.StreamWriter($pipe, $encoding, 1024, $true)
        $reader = New-Object IO.StreamReader($pipe, $encoding, $false, 1024, $true)
        $writer.AutoFlush = $true
        $writer.WriteLine('EXIT_FOR_UPDATE')
        if ($reader.ReadLine() -ne 'OK') { throw 'A instância não confirmou o encerramento.' }
    }
    catch [TimeoutException] {
        $oldVersion = [version](Get-Item -LiteralPath $exePath).VersionInfo.ProductVersion.Split('+')[0]
        if ($oldVersion -ge [version]'1.0.1') { throw 'Canal local indisponível. Encerre o aplicativo manualmente.' }
        $oldProcess = Get-Process -Id $target.ProcessId -ErrorAction Stop
        if (-not $oldProcess.CloseMainWindow()) {
            throw 'A versão anterior não respondeu ao fechamento da janela. Encerre-a manualmente.'
        }
    }
    finally { $pipe.Dispose() }
    $process = Get-Process -Id $target.ProcessId -ErrorAction SilentlyContinue
    if ($process -and -not $process.WaitForExit(15000)) { throw 'A instância não encerrou em 15 segundos. Atualização cancelada.' }
    return $true
}

$workspace = $null
$backup = $null
$replaced = $false
$wasRunning = $false
try {
    $targetDir = Select-Installation
    $targetExe = Join-Path $targetDir $exeName
    $current = [version](Get-Item -LiteralPath $targetExe).VersionInfo.ProductVersion.Split('+')[0]
    $choice = Get-Release
    if (-not $choice) { Write-Host 'Nenhuma versão estável disponível. Use -IncludePrerelease para incluir versões de teste.'; return }
    Write-Host "Instalada: $current  Disponível: $($choice.Number)  Pasta: $targetDir"
    if ($choice.Number -le $current) { Write-Host 'Nenhuma atualização necessária.'; return }
    if (-not $Yes) {
        $answer = Read-Host 'Instalar esta atualização? [s/N]'
        if ($answer -notin @('s', 'S', 'sim', 'SIM')) { Write-Host 'Atualização cancelada.'; return }
    }
    $workspace = Join-Path ([IO.Path]::GetTempPath()) ("BC-Monitoramento-update-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $workspace | Out-Null
    $zipPath = Join-Path $workspace $choice.Asset.name
    Download-OfficialAsset $choice.Asset.browser_download_url $zipPath
    $actualHash = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($actualHash -ne $choice.Sha256) { throw 'SHA-256 do pacote não confere com o digest da Release.' }
    $staging = Join-Path $workspace 'staging'
    New-Item -ItemType Directory -Path $staging | Out-Null
    $files = Expand-CheckedPackage $zipPath $staging $choice.Number
    $wasRunning = Stop-TargetProcess $targetExe
    $backup = Join-Path (Split-Path -Parent $targetDir) (".BC-Monitoramento-backup-" + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $backup | Out-Null
    Get-ChildItem -LiteralPath $targetDir -Force | Copy-Item -Destination $backup -Recurse -Force
    $replaced = $true
    foreach ($file in $files) { Copy-Item -LiteralPath (Join-Path $staging $file) -Destination (Join-Path $targetDir $file) -Force }
    $launched = Start-Process -FilePath $targetExe -WorkingDirectory $targetDir -PassThru
    Start-Sleep -Seconds 4
    $launched.Refresh()
    if ($launched.HasExited) { throw 'A nova versão encerrou logo após a inicialização.' }
    $newVersion = [version](Get-Item -LiteralPath $targetExe).VersionInfo.ProductVersion.Split('+')[0]
    if ($newVersion -ne $choice.Number) { throw 'A versão instalada não corresponde à Release.' }
    if (-not $wasRunning) { [void](Stop-TargetProcess $targetExe) }
    Write-Host "Atualização concluída: $newVersion. Backup: $backup"
}
catch {
    [Console]::Error.WriteLine("Atualização falhou: $($_.Exception.Message)")
    if ($replaced -and $backup -and (Test-Path -LiteralPath $backup)) {
        try {
            [void](Stop-TargetProcess $targetExe)
            foreach ($file in $files) {
                if (-not (Test-Path -LiteralPath (Join-Path $backup $file))) {
                    Remove-Item -LiteralPath (Join-Path $targetDir $file) -Force -ErrorAction SilentlyContinue
                }
            }
            Get-ChildItem -LiteralPath $backup -Force | Copy-Item -Destination $targetDir -Recurse -Force
            Write-Warning "Versão anterior restaurada de $backup"
            if ($wasRunning) { Start-Process -FilePath $targetExe -WorkingDirectory $targetDir | Out-Null }
        }
        catch { Write-Warning "Rollback automático falhou: $($_.Exception.Message). Restaure os arquivos de $backup manualmente." }
    }
    exit 1
}
finally {
    if ($workspace -and (Test-Path -LiteralPath $workspace)) { Remove-Item -LiteralPath $workspace -Recurse -Force }
}
