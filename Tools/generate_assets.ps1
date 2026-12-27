param(
    [string]$UnityEditor = "",
    [switch]$Reset
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "unity_common.ps1")
$editor = Resolve-UnityEditor -ExplicitPath $UnityEditor
$projectRoot = Get-ProjectRoot
$logDir = Join-Path $projectRoot "TestResults\UnityLogs"
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$logPath = Join-Path $logDir $(if ($Reset) { "reset-assets.log" } else { "generate-assets.log" })
$method = if ($Reset) { "BreachProtocol.EditorTools.BreachDefaultContent.ResetToCatalogDefaults" } else { "BreachProtocol.EditorTools.BreachDefaultContent.GenerateAll" }

$unityArgs = @(
    "-batchmode",
    "-quit",
    "-projectPath", $projectRoot,
    "-executeMethod", $method,
    "-logFile", $logPath
)
$exitCode = Invoke-UnityEditor -Editor $editor -EditorArgs $unityArgs -LogPath $logPath

if ($exitCode -ne 0) {
    Show-UnityLogTail -LogPath $logPath
    throw $(if ($Reset) { "Unity 重置默认资产失败，退出码 $exitCode" } else { "Unity 补缺省资产失败，退出码 $exitCode" })
}
$configPath = Join-Path $projectRoot "Assets\Resources\GameConfig.asset"
if (-not (Test-Path -LiteralPath $configPath)) {
    Show-UnityLogTail -LogPath $logPath
    throw "Unity 已退出，但没有生成 $configPath"
}
Write-Output $(if ($Reset) { "默认资产已按代码目录重置：$configPath" } else { "默认资产补缺省完成（保留手工调表）：$configPath" })