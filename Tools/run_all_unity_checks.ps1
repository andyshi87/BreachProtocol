param(
    [string]$UnityEditor = "",
    [switch]$NoGraphics
)

$ErrorActionPreference = "Stop"
$common = @{ UnityEditor = $UnityEditor }

& (Join-Path $PSScriptRoot "generate_assets.ps1") @common
& (Join-Path $PSScriptRoot "run_unity_tests.ps1") -Mode EditMode @common -NoGraphics:$NoGraphics
& (Join-Path $PSScriptRoot "run_unity_tests.ps1") -Mode PlayMode @common -NoGraphics:$NoGraphics
& (Join-Path $PSScriptRoot "build_windows.ps1") @common
& (Join-Path $PSScriptRoot "launch_smoke.ps1")
Write-Output "Unity 资产生成、EditMode、PlayMode、Windows 构建与构建程序冒烟试玩均已完成。"
