param(
    [string]$UnityEditor = "",
    [string]$OutputPath = ""
)

$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "unity_common.ps1")
$editor = Resolve-UnityEditor -ExplicitPath $UnityEditor
$projectRoot = Get-ProjectRoot
$logDir = Join-Path $projectRoot "TestResults\UnityLogs"
New-Item -ItemType Directory -Force -Path $logDir | Out-Null
$logPath = Join-Path $logDir "build-release.log"
$exePath = if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    Join-Path $projectRoot "Builds\WindowsRelease\BreachProtocol.exe"
} else { $OutputPath }

$unityArgs = @(
    "-batchmode",
    "-quit",
    "-projectPath", $projectRoot,
    "-buildTarget", "win64",
    "-executeMethod", "BreachProtocol.EditorTools.BreachBuild.BuildReleaseWindows64",
    "-logFile", $logPath
)
if (-not [string]::IsNullOrWhiteSpace($OutputPath)) {
    $unityArgs += @("-bpBuildOutput", $OutputPath)
}
$exitCode = Invoke-UnityEditor -Editor $editor -EditorArgs $unityArgs -LogPath $logPath
if ($exitCode -ne 0) {
    Show-UnityLogTail -LogPath $logPath
    throw "Windows x64 正式发行包构建失败，退出码 $exitCode"
}
if (-not (Test-Path -LiteralPath $exePath)) {
    Show-UnityLogTail -LogPath $logPath
    throw "构建命令已退出，但没有找到 $exePath"
}
$logText = Get-Content -LiteralPath $logPath -Raw -Encoding UTF8
if ($logText -notmatch "构建结果[^\r\n]*Succeeded") {
    Show-UnityLogTail -LogPath $logPath
    throw "日志中未找到 BuildReport 结果 Succeeded"
}
Write-Output "Windows x64 正式发行包构建成功（不含诊断组件）：$exePath"