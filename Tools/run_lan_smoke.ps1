param(
    [string]$ExePath = "",
    [int]$TimeoutSeconds = 150,
    [int]$Port = 0
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "unity_common.ps1")
$projectRoot = Get-ProjectRoot
if ([string]::IsNullOrWhiteSpace($ExePath)) {
    $ExePath = Join-Path $projectRoot "Builds\Windows\BreachProtocol.exe"
}
if (-not (Test-Path -LiteralPath $ExePath)) { throw "找不到构建程序：$ExePath" }
if ($Port -le 0) {
    $probe = [System.Net.Sockets.UdpClient]::new([System.Net.IPEndPoint]::new(
        [System.Net.IPAddress]::Loopback, 0))
    try {
        $Port = ([System.Net.IPEndPoint]$probe.Client.LocalEndPoint).Port
    }
    finally {
        $probe.Dispose()
    }
}

$resultDir = Join-Path $projectRoot "TestResults\LanSmoke"
New-Item -ItemType Directory -Force -Path $resultDir | Out-Null
$hostReport = Join-Path $resultDir "host-report.txt"
$clientReport = Join-Path $resultDir "client-report.txt"
$hostLog = Join-Path $resultDir "host.log"
$clientLog = Join-Path $resultDir "client.log"
foreach ($path in @($hostReport, $clientReport, $hostLog, $clientLog)) {
    if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force }
}

$common = "-screen-fullscreen 0 -screen-width 960 -screen-height 540 -bpLanSmoke "
$hostArgs = $common + "host -bpLanPort $Port -bpSmokeReport `"$hostReport`" -logFile `"$hostLog`""
$clientArgs = $common + "client -bpLanPort $Port -bpLanPeer 127.0.0.1 -bpSmokeReport `"$clientReport`" -logFile `"$clientLog`""
$hostProcess = $null
$clientProcess = $null
try {
    $hostProcess = Start-Process -FilePath $ExePath -ArgumentList $hostArgs -WindowStyle Hidden -PassThru
    Start-Sleep -Milliseconds 500
    $clientProcess = Start-Process -FilePath $ExePath -ArgumentList $clientArgs -WindowStyle Hidden -PassThru

    $deadline = [DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
    while ([DateTime]::UtcNow -lt $deadline) {
        if ($hostProcess.HasExited -and $clientProcess.HasExited) { break }
        Start-Sleep -Milliseconds 200
    }
    if (-not $hostProcess.HasExited -or -not $clientProcess.HasExited) {
        throw "联机冒烟在 $TimeoutSeconds 秒内未完成（主机退出=$($hostProcess.HasExited)，客户端退出=$($clientProcess.HasExited)）"
    }
}
finally {
    if ($hostProcess -and -not $hostProcess.HasExited) {
        Stop-Process -Id $hostProcess.Id -Force -ErrorAction SilentlyContinue
    }
    if ($clientProcess -and -not $clientProcess.HasExited) {
        Stop-Process -Id $clientProcess.Id -Force -ErrorAction SilentlyContinue
    }
}

$hostLines = if (Test-Path -LiteralPath $hostReport) { Get-Content -LiteralPath $hostReport -Encoding UTF8 } else { @() }
$clientLines = if (Test-Path -LiteralPath $clientReport) { Get-Content -LiteralPath $clientReport -Encoding UTF8 } else { @() }
Write-Output "---- 主机报告 ----"
$hostLines | Write-Output
Write-Output "---- 客户端报告 ----"
$clientLines | Write-Output

$ok = $hostProcess.ExitCode -eq 0 -and $clientProcess.ExitCode -eq 0 -and
    $hostLines.Count -gt 0 -and $hostLines[0] -eq "PASSED" -and
    $clientLines.Count -gt 0 -and $clientLines[0] -eq "PASSED"
if (-not $ok) {
    Write-Output "主机退出码：$($hostProcess.ExitCode)，客户端退出码：$($clientProcess.ExitCode)"
    Show-UnityLogTail -LogPath $hostLog
    Show-UnityLogTail -LogPath $clientLog
    throw "双进程联机冒烟未通过"
}
Write-Output "双进程联机冒烟通过（端口 $Port）：$resultDir"
