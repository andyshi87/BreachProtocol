param(
    [string]$UnityEditor = ""
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "unity_common.ps1")
$editor = Resolve-UnityEditor -ExplicitPath $UnityEditor
$projectRoot = Get-ProjectRoot
$logDir = Join-Path $projectRoot "TestResults\UnityLogs"
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$logPath = Join-Path $logDir "reimport-art.log"
$unityArgs = @(
    "-batchmode",
    "-quit",
    "-projectPath", $projectRoot,
    "-executeMethod", "BreachProtocol.EditorTools.BreachArtImporter.ApplyAll",
    "-logFile", $logPath
)
$exitCode = Invoke-UnityEditor -Editor $editor -EditorArgs $unityArgs -LogPath $logPath
if ($exitCode -ne 0) {
    Show-UnityLogTail -LogPath $logPath
    throw "美术资源重新导入失败，退出码 $exitCode"
}
$logText = Get-Content -LiteralPath $logPath -Raw -Encoding UTF8
if ($logText -match "error CS|Shader error") {
    Show-UnityLogTail -LogPath $logPath
    throw "美术资源重新导入日志中出现编译错误"
}
Write-Output "美术资源导入设置已应用：$logPath"
