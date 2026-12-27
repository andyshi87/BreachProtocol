param(
    [string]$ExePath = "",
    [int[]]$Seeds = @(11, 29, 47, 83, 131, 257, 521, 1021),
    [int]$AiSoakSteps = 40,
    [int]$TimeoutSeconds = 240
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "unity_common.ps1")

function Get-ReportValue {
    param([string[]]$Report, [string]$Key)
    $line = $Report | Where-Object { $_ -like "$Key=*" } | Select-Object -First 1
    if ($null -eq $line) { return "" }
    return ($line -replace "^$([regex]::Escape($Key))=", "")
}

$projectRoot = Get-ProjectRoot
if ([string]::IsNullOrWhiteSpace($ExePath)) {
    $ExePath = Join-Path $projectRoot "Builds\Windows\BreachProtocol.exe"
}
if (-not (Test-Path -LiteralPath $ExePath)) { throw "找不到构建程序：$ExePath" }
if ($Seeds.Count -lt 2) { throw "多随机种子测试至少需要两个种子" }
if ($AiSoakSteps -lt 1) { throw "AI 浸泡步数必须大于 0" }

$resultDir = Join-Path $projectRoot "TestResults\SeedSoak"
New-Item -ItemType Directory -Force -Path $resultDir | Out-Null
$summary = New-Object System.Collections.Generic.List[string]
$failed = 0

foreach ($seed in $Seeds) {
    $seedDir = Join-Path $resultDir ("seed_" + $seed)
    New-Item -ItemType Directory -Force -Path $seedDir | Out-Null
    $reportPath = Join-Path $seedDir "smoke-report.txt"
    $logPath = Join-Path $seedDir "player.log"
    foreach ($path in @($reportPath, $logPath)) {
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force }
    }

    $argumentLine = "-screen-fullscreen 0 -screen-width 1280 -screen-height 720 " +
        "-bpSmokeTest -bpSeed $seed -bpAiSoakSteps $AiSoakSteps " +
        "-bpSmokeReport `"$reportPath`" -logFile `"$logPath`""
    $process = Start-Process -FilePath $ExePath -ArgumentList $argumentLine -WindowStyle Hidden -PassThru
    $exited = $process.WaitForExit($TimeoutSeconds * 1000)
    if (-not $exited) {
        Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
        $summary.Add("FAILED seed=$seed reason=timeout")
        $failed++
        continue
    }

    if (-not (Test-Path -LiteralPath $reportPath)) {
        $summary.Add("FAILED seed=$seed reason=no_report exit=$($process.ExitCode)")
        $failed++
        continue
    }

    $report = Get-Content -LiteralPath $reportPath -Encoding UTF8
    if ($process.ExitCode -ne 0 -or $report[0] -ne "PASSED") {
        $summary.Add("FAILED seed=$seed reason=runner exit=$($process.ExitCode)")
        $failed++
        continue
    }

    $kills = Get-ReportValue $report "KILLS"
    $boss = Get-ReportValue $report "BOSS_KILLS"
    $reportedSteps = Get-ReportValue $report "AI_SOAK_STEPS"
    $mode = Get-ReportValue $report "BOT_MODE"
    $shots = Get-ReportValue $report "SHOTS_FIRED"
    $hits = Get-ReportValue $report "SHOTS_HIT"
    $weapons = Get-ReportValue $report "WEAPONS_FIRED"
    $reloads = Get-ReportValue $report "RELOADS"
    $pickups = Get-ReportValue $report "PICKUPS_COLLECTED"
    $invulnerable = Get-ReportValue $report "BOT_INVULNERABLE"
    if ($reportedSteps -ne "$AiSoakSteps") {
        $summary.Add("FAILED seed=$seed reason=soak_steps_mismatch value=$reportedSteps")
        $failed++
        continue
    }
    if ($mode -ne "WEAPON_RAYCAST") {
        $summary.Add("FAILED seed=$seed reason=weapon_bot_not_used mode=$mode")
        $failed++
        continue
    }
    $shotCount = 0
    $hitCount = 0
    $reloadCount = 0
    $pickupCount = 0
    $parsed = [int]::TryParse($shots, [ref]$shotCount) -and
        [int]::TryParse($hits, [ref]$hitCount) -and
        [int]::TryParse($reloads, [ref]$reloadCount) -and
        [int]::TryParse($pickups, [ref]$pickupCount)
    if (-not $parsed -or $shotCount -le 0 -or $hitCount -le 0 -or $hitCount -gt $shotCount) {
        $summary.Add("FAILED seed=$seed reason=weapon_stats shots=$shots hits=$hits")
        $failed++
        continue
    }
    if ($weapons -ne "1,2,3,4,5") {
        $summary.Add("FAILED seed=$seed reason=weapons_fired value=$weapons")
        $failed++
        continue
    }
    if ($reloadCount -le 0 -or $pickupCount -lt 2) {
        $summary.Add("FAILED seed=$seed reason=reload_or_pickup reloads=$reloads pickups=$pickups")
        $failed++
        continue
    }
    if ($invulnerable -ne "1") {
        $summary.Add("FAILED seed=$seed reason=missing_bot_boundary_marker value=$invulnerable")
        $failed++
        continue
    }

    $summary.Add("PASSED seed=$seed ai_soak_steps=$AiSoakSteps kills=$kills boss_kills=$boss " +
        "shots=$shots hits=$hits reloads=$reloads weapons=$weapons pickups=$pickups invulnerable=1")
    Write-Output "种子 $seed 通过：真实武器射线开火 $shots 次、命中 $hits 次、换弹 $reloads 次，五把武器均已使用"
}

$summary.Add("TOTAL_SEEDS=$($Seeds.Count)")
$summary.Add("PASSED_SEEDS=$($Seeds.Count - $failed)")
$summary.Add("FAILED_SEEDS=$failed")
$summaryPath = Join-Path $resultDir "summary.txt"
$summary | Set-Content -LiteralPath $summaryPath -Encoding UTF8
$summary | Write-Output

if ($failed -gt 0) {
    throw "多随机种子测试失败 $failed 个，详见 $summaryPath"
}
Write-Output "多随机种子测试全部通过：$summaryPath"
