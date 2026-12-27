param(
    [string]$ExePath = "",
    [int]$TimeoutSeconds = 180,
    [ValidateRange(640, 7680)]
    [int]$Width = 1920,
    [ValidateRange(360, 4320)]
    [int]$Height = 1080,
    [string]$ResultFolder = "UiShots"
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
$reportPath = Join-Path $resultDir "ui_capture_report.txt"
$logPath = Join-Path $resultDir "ui_capture.log"
if (Test-Path -LiteralPath $reportPath) { Remove-Item -LiteralPath $reportPath -Force }
$requiredShots = @(
    "01_main_menu.png",
    "01b_menu_ammo_infinite_mag.png",
    "02b_campaign_terminal.png",
    "02c_campaign_terminal_stage16.png",
    "02c_campaign_terminal_stage17.png",
    "02c_campaign_terminal_stage18.png",
    "02c_campaign_terminal_stage19.png",
    "02c_campaign_terminal_stage20.png",
    "02_menu_hunter.png",
    "03_menu_settings.png",
    "03d_menu_audio_mix.png",
    "03b_menu_key_bindings.png",
    "03c_menu_gamepad_bindings.png",
    "04_lan_panel.png",
    "05_arena_hunter.png",
    "05_arena_hunter_ads.png",
    "05ab_arena_pistol.png",
    "05ab_arena_pistol_ads.png",
    "05a_arena_shotgun.png",
    "05a_arena_shotgun_ads.png",
    "05aa_arena_railgun.png",
    "05aa_arena_railgun_ads.png",
    "05an_arena_awm.png",
    "05an_arena_awm_ads.png",
    "05ao_arena_grenade_flight.png",
    "05ao_arena_grenade_explosion.png",
    "05b_arena_enemies.png",
    "05c_cover_blender.png",
    "05d_door_blender.png",
    "05e_art_details.png",
    "05f_art_corner.png",
    "05g_supply_locker.png",
    "05h2_weapon_pickups.png",
    "06_pause.png",
    "07_arena_settings.png",
    "08_result_victory.png",
    "09_result_defeat.png",
    "09b_campaign_defeat_adjust.png",
    "10_boss_arena.png",
    "11_final_boss_arena.png",
    "12f_stage_02_coolant_pump.png",
    "12g_stage_03_freight_aisles.png",
    "12h_stage_04_reactor_ring.png",
    "12i_stage_05_breacher_gate.png",
    "12j_stage_08_magnetic_dock.png",
    "12a_stage_11_broken_rail_hub.png",
    "12b_stage_12_cryo_pump_ring.png",
    "12c_stage_13_radar_well.png",
    "12d_stage_14_outer_command_gallery.png",
    "12e_stage_15_storm_corridor.png",
    "12_stage_16_split_bridge.png",
    "13_stage_17_corner_foundry.png",
    "14_stage_18_service_trench.png",
    "15_stage_19_aegis_ring.png",
    "16_stage_20_eclipse_gate.png",
    "17_boss_rush_arena.png",
    "18_training_range.png",
    "18b_training_pause.png",
    "18c_training_report.png",
    "19_endless_wave.png",
    "20_endless_upgrade.png",
    "20b_endless_elite.png",
    "20c_endless_elite_feedback.png",
    "21_element_melee.png",
    "22_player_frying_pan.png"
)
$oldShots = @(Get-ChildItem -LiteralPath $resultDir -Filter "*.png" -File -ErrorAction SilentlyContinue)
foreach ($oldShot in $oldShots) { Remove-Item -LiteralPath $oldShot.FullName -Force }

$argLine = "-screen-fullscreen 0 -screen-width $Width -screen-height $Height -bpUiCapture " +
    "-bpUiCaptureDir `"$resultDir`" -logFile `"$logPath`""
$process = Start-Process -FilePath $ExePath -ArgumentList $argLine -PassThru
try {
    if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
        Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
        throw "界面巡检在 $TimeoutSeconds 秒内未结束"
    }
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $reportPath)) {
        Show-UnityLogTail -LogPath $logPath
        throw "界面巡检失败，退出码 $($process.ExitCode)"
    }
    $lines = @(Get-Content -LiteralPath $reportPath -Encoding UTF8)
    if ($lines.Count -eq 0 -or $lines[0] -ne "PASSED") {
        $lines | Write-Output
        Show-UnityLogTail -LogPath $logPath
        throw "界面巡检报告不是 PASSED"
    }
    $shots = @($lines | Where-Object { $_ -like "SHOT=*" } | ForEach-Object { $_.Substring(5) })
    $missing = @($requiredShots | Where-Object {
        -not (Test-Path -LiteralPath (Join-Path $resultDir $_))
    })
    if ($shots.Count -lt $requiredShots.Count -or $missing.Count -gt 0) {
        throw "界面截图不完整：期望至少 $($requiredShots.Count) 张，实际 $($shots.Count) 张，缺失：$($missing -join '、')"
    }
    Write-Output "界面巡检通过：$($shots.Count) 张 ${Width}x${Height} 截图，报告 $reportPath"
}
finally {
    if ($process -and -not $process.HasExited) {
        Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
    }
}
