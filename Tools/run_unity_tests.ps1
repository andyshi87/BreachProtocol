param(
    [ValidateSet("EditMode", "PlayMode")]
    [string]$Mode = "EditMode",
    [string]$UnityEditor = "",
    [string]$TestFilter = "",
    [switch]$NoGraphics
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "unity_common.ps1")
$editor = Resolve-UnityEditor -ExplicitPath $UnityEditor
$projectRoot = Get-ProjectRoot
$resultDir = Join-Path $projectRoot "TestResults\Unity"
$logDir = Join-Path $projectRoot "TestResults\UnityLogs"
New-Item -ItemType Directory -Force -Path $resultDir, $logDir | Out-Null
$xmlPath = Join-Path $resultDir ("{0}.xml" -f $Mode)
$logPath = Join-Path $logDir ("{0}.log" -f $Mode)
if (Test-Path -LiteralPath $xmlPath) { Remove-Item -LiteralPath $xmlPath -Force }

$unityArgs = @(
    "-batchmode",
    "-projectPath", $projectRoot,
    "-runTests",
    "-testPlatform", $Mode,
    "-testResults", $xmlPath,
    "-logFile", $logPath
)
if (-not [string]::IsNullOrWhiteSpace($TestFilter)) {
    $unityArgs += @("-testFilter", $TestFilter)
}
if ($NoGraphics) { $unityArgs += "-nographics" }
$result = Invoke-UnityTestEditor -Editor $editor -EditorArgs $unityArgs -LogPath $logPath -XmlPath $xmlPath

if (-not (Test-Path -LiteralPath $xmlPath)) {
    Show-UnityLogTail -LogPath $logPath
    throw "Unity 测试未生成 XML，退出码 $($result.ExitCode)"
}
Assert-NUnitPassed -XmlPath $xmlPath -Label ("Unity {0} 测试" -f $Mode) | Out-Null
if ($result.ForcedCleanup) {
    Write-Output "Unity 已写完测试 XML，但关闭进程时挂起，已清理残留进程树。"
    if ($Mode -eq "PlayMode") {
        $staleScenes = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot "Assets") `
            -Filter "InitTestScene*.unity*" -File -ErrorAction SilentlyContinue)
        foreach ($stale in $staleScenes) { Remove-Item -LiteralPath $stale.FullName -Force }
        if ($staleScenes.Count -gt 0) {
            Write-Output "已清理 PlayMode 测试残留的 InitTestScene 文件：$($staleScenes.Count) 个。"
        }
    }
}
elseif ($result.ExitCode -ne 0) {
    Show-UnityLogTail -LogPath $logPath
    throw "Unity $Mode 测试进程退出码为 $($result.ExitCode)"
}
Write-Output "NUnit XML 已读取：$xmlPath"
