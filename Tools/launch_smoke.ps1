param(
    [string]$ExePath = "",
    [int]$TimeoutSeconds = 120
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "unity_common.ps1")
$projectRoot = Get-ProjectRoot
if ([string]::IsNullOrWhiteSpace($ExePath)) {
    $ExePath = Join-Path $projectRoot "Builds\Windows\BreachProtocol.exe"
}
if (-not (Test-Path -LiteralPath $ExePath)) { throw "找不到构建程序：$ExePath" }

$resultDir = Join-Path $projectRoot "TestResults\BuildSmoke"
New-Item -ItemType Directory -Force -Path $resultDir | Out-Null
$reportPath = Join-Path $resultDir "smoke-report.txt"
$logPath = Join-Path $resultDir "player.log"
foreach ($path in @($reportPath, $logPath)) {
    if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force }
}

$argumentLine = "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 " +
    "-bpSmokeTest -bpSmokeReport `"$reportPath`" -logFile `"$logPath`""
$process = Start-Process -FilePath $ExePath -ArgumentList $argumentLine -WindowStyle Hidden -PassThru
$exited = $process.WaitForExit($TimeoutSeconds * 1000)
if (-not $exited) {
    Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
    throw "构建程序在 $TimeoutSeconds 秒内未完成自动冒烟试玩"
}
if (-not (Test-Path -LiteralPath $reportPath)) {
    Show-UnityLogTail -LogPath $logPath
    throw "构建程序未生成冒烟报告，退出码 $($process.ExitCode)"
}
$report = Get-Content -LiteralPath $reportPath -Encoding UTF8
$report | Write-Output
if ($process.ExitCode -ne 0 -or $report[0] -ne "PASSED") {
    Show-UnityLogTail -LogPath $logPath
    throw "构建程序冒烟试玩失败，退出码 $($process.ExitCode)"
}
Write-Output "构建程序冒烟试玩通过：$reportPath"
