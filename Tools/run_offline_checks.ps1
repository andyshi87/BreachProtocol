param(
    [string]$UnityEditorData = "G:\Unity\2022.3.62f3c1\Editor\Data"
)

$ErrorActionPreference = "Stop"
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$outDir = Join-Path $projectRoot "TestResults\OfflineCore"
$binDir = Join-Path $outDir "bin"
New-Item -ItemType Directory -Force -Path $binDir | Out-Null

$csc = Join-Path $UnityEditorData "DotNetSdkRoslyn\csc.dll"
$netstandard = Join-Path $UnityEditorData "NetStandard\ref\2.1.0\netstandard.dll"
if (-not (Test-Path -LiteralPath $csc)) { throw "找不到 Roslyn 编译器：$csc" }
if (-not (Test-Path -LiteralPath $netstandard)) { throw "找不到 netstandard 2.1 引用：$netstandard" }

$coreDir = Join-Path $projectRoot "Assets\BreachProtocol\Core"
$coreOut = Join-Path $binDir "BreachProtocol.Core.dll"
$coreRsp = Join-Path $binDir "core.rsp"
$lines = @(
    "-nologo",
    "-target:library",
    "-langversion:9.0",
    "-out:`"$coreOut`"",
    "-r:`"$netstandard`""
)
$lines += Get-ChildItem -LiteralPath $coreDir -Filter "*.cs" | Sort-Object Name | ForEach-Object {
    "`"$($_.FullName)`""
}
Set-Content -LiteralPath $coreRsp -Value $lines -Encoding UTF8
& dotnet $csc "@$coreRsp"
if ($LASTEXITCODE -ne 0) { throw "核心程序集编译失败，退出码 $LASTEXITCODE" }

$testOut = Join-Path $binDir "BreachProtocol.OfflineCoreTests.dll"
$testRsp = Join-Path $binDir "tests.rsp"
$lines = @(
    "-nologo",
    "-target:exe",
    "-langversion:9.0",
    "-out:`"$testOut`"",
    "-r:`"$netstandard`"",
    "-r:`"$coreOut`"",
    "`"$(Join-Path $PSScriptRoot 'OfflineCoreTests.cs')`""
)
Set-Content -LiteralPath $testRsp -Value $lines -Encoding UTF8
& dotnet $csc "@$testRsp"
if ($LASTEXITCODE -ne 0) { throw "离线核心测试编译失败，退出码 $LASTEXITCODE" }

Copy-Item -LiteralPath (Join-Path $PSScriptRoot "BreachCoreTests.runtimeconfig.json") `
    -Destination (Join-Path $binDir "BreachProtocol.OfflineCoreTests.runtimeconfig.json") -Force
$xmlPath = Join-Path $outDir "OfflineCoreTests.xml"
& dotnet $testOut $xmlPath
if ($LASTEXITCODE -ne 0) { throw "离线核心测试存在失败项，退出码 $LASTEXITCODE" }

$document = New-Object System.Xml.XmlDocument
$document.Load($xmlPath)
$run = $document.SelectSingleNode("/test-run")
$total = [int]$run.GetAttribute("total")
$passed = [int]$run.GetAttribute("passed")
$failed = [int]$run.GetAttribute("failed")
$result = $run.GetAttribute("result")
Write-Output "离线核心测试：$passed/$total 通过，失败 $failed，NUnit XML：$xmlPath"
if ($result -ne "Passed" -or $failed -ne 0) { throw "离线核心测试 XML 未通过：$result" }
