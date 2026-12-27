param(
    [string]$ExePath = "",
    [int]$Runs = 3,
    [int]$WarmupFrames = 180,
    [int]$MeasureFrames = 900,
    [int]$TimeoutSeconds = 90,
    [string]$ExtraArgs = "",
    [string]$ResultFolder = "Perf",
    [switch]$Fullscreen,
    [switch]$Stress,
    [int]$StressStage = 16,
    [double]$MeasureSeconds = 10,
    [ValidateRange(640, 7680)]
    [int]$Width = 1920,
    [ValidateRange(360, 4320)]
    [int]$Height = 1080,
    [ValidateSet("", "low", "medium", "high")]
    [string]$Quality = ""
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "unity_common.ps1")
$projectRoot = Get-ProjectRoot
if ([string]::IsNullOrWhiteSpace($ExePath)) {
    $ExePath = Join-Path $projectRoot "Builds\Windows\BreachProtocol.exe"
}
if (-not (Test-Path -LiteralPath $ExePath)) { throw "找不到构建程序：$ExePath" }

$resultDir = Join-Path $projectRoot ("TestResults\" + $ResultFolder)
New-Item -ItemType Directory -Force -Path $resultDir | Out-Null
$summary = New-Object System.Collections.Generic.List[string]
for ($run = 1; $run -le $Runs; $run++) {
    $reportPath = Join-Path $resultDir ("perf_run{0}.txt" -f $run)
    $logPath = Join-Path $resultDir ("perf_run{0}.log" -f $run)
    $shotPath = Join-Path $resultDir ("arena_run{0}.png" -f $run)
    $menuShotPath = Join-Path $resultDir ("menu_run{0}.png" -f $run)
    foreach ($path in @($reportPath, $logPath, $shotPath, $menuShotPath)) {
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force }
    }

    $fullscreenFlag = if ($Fullscreen) { 1 } else { 0 }
    $arguments = "-screen-fullscreen $fullscreenFlag -screen-width $Width -screen-height $Height " +
        "-bpPerfTest -bpPerfReport `"$reportPath`" -bpPerfFrames $MeasureFrames " +
        "-bpPerfWarmup $WarmupFrames -bpPerfSeconds $MeasureSeconds -logFile `"$logPath`""
    if ($Stress) {
        $arguments += " -bpPerfStress -bpPerfStage $StressStage"
    }
    if (-not [string]::IsNullOrWhiteSpace($Quality)) {
        $arguments += " -bpPerfQuality $Quality"
    }
    if (-not [string]::IsNullOrWhiteSpace($ExtraArgs)) {
        $arguments += " " + $ExtraArgs
    }
    if ($run -eq 1) {
        $arguments += " -bpPerfShot `"$shotPath`" -bpPerfMenuShot `"$menuShotPath`""
    }

    $qualityLabel = if ([string]::IsNullOrWhiteSpace($Quality)) { "当前设置" } else { $Quality }
    Write-Output "开始第 $run/$Runs 次性能采样（${Width}×${Height} 窗口，画质 $qualityLabel，预热 $WarmupFrames 帧，测量 $MeasureFrames 帧）…"
    $process = Start-Process -FilePath $ExePath -ArgumentList $arguments -PassThru
    try {
        if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
            Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
            throw "第 $run 次性能采样在 $TimeoutSeconds 秒内未结束"
        }
        if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $reportPath)) {
            Show-UnityLogTail -LogPath $logPath
            throw "第 $run 次性能采样退出码 $($process.ExitCode)，报告存在=$(Test-Path -LiteralPath $reportPath)"
        }
    }
    finally {
        if ($process -and -not $process.HasExited) {
            Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
        }
    }

    $lines = @(Get-Content -LiteralPath $reportPath -Encoding UTF8)
    if ($lines.Count -lt 3 -or $lines[0] -ne "PASSED") {
        $lines | Write-Output
        Show-UnityLogTail -LogPath $logPath
        throw "第 $run 次性能采样报告不是 PASSED"
    }
    $fields = @{}
    foreach ($line in $lines) {
        $index = $line.IndexOf("=")
        if ($index -gt 0) { $fields[$line.Substring(0, $index)] = $line.Substring($index + 1) }
    }
    if ($fields['VALID_SAMPLE'] -ne '1') {
        $lines | Write-Output
        throw "第 $run 次性能采样 VALID_SAMPLE 不是 1，采样无效"
    }
    $statusLine = "RUN=$run AVG_FPS=$($fields['AVG_FPS']) AVG_MS=$($fields['AVG_MS']) " +
        "P95_MS=$($fields['P95_MS']) P99_MS=$($fields['P99_MS']) MAX_MS=$($fields['MAX_MS']) " +
        "SCREEN=$($fields['SCREEN']) GPU=$($fields['GPU']) CPU=$($fields['CPU']) " +
        "GC_AVG_B=$($fields['GC_ALLOC_AVG_BYTES']) PROF_GC_AVG_B=$($fields['PROFILER_GC_ALLOC_AVG_BYTES']) MAIN_MS=$($fields['PROFILER_MAIN_THREAD_AVG_MS']) " +
        "GPU_MS=$($fields['FRAME_TIMING_GPU_AVG_MS']) DRAWS=$($fields['DRAW_CALLS_AVG']) WALL_S=$($fields['WALL_SECONDS'])"
    $summary.Add($statusLine)
    Write-Output $statusLine
    # Development 包启动时会开启 Profiler UDP 发现，连续紧接启动偶发卡在初始化阶段，轮次间留出端口释放时间。
    if ($run -lt $Runs) {
        Start-Sleep -Seconds 3
    }
}

$summaryPath = Join-Path $resultDir "summary.txt"
$summary | Set-Content -LiteralPath $summaryPath -Encoding UTF8
Write-Output "性能采样完成（$Runs 次）：$summaryPath"
