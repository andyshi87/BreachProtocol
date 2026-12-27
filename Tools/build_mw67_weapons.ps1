param(
    [string]$Blender = "G:\AI work\GAME\tools\blender-4.5.18\blender-4.5.18-windows-x64\blender.exe",
    [switch]$RefreshTextures
)

$ErrorActionPreference = "Stop"
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$blenderScript = Join-Path $projectRoot "Tools\blender\build_mw67_weapon_assets.py"
$textureScript = Join-Path $projectRoot "Tools\art\prepare_mw67_weapon_textures.py"

if (-not (Test-Path -LiteralPath $Blender)) {
    throw "找不到 Blender：$Blender"
}

$blenderArgs = @(
    "--background",
    "--factory-startup",
    "--python",
    $blenderScript,
    "--",
    "--install"
)
if ($RefreshTextures) {
    $blenderArgs += "--refresh-textures"
}

& $Blender @blenderArgs
if ($LASTEXITCODE -ne 0) {
    throw "MW67 枪械模型生成失败，Blender 退出码 $LASTEXITCODE"
}

& python $textureScript
if ($LASTEXITCODE -ne 0) {
    throw "MW67 枪械贴图整理失败，Python 退出码 $LASTEXITCODE"
}

Write-Output "MW67 五把武器已写入 Assets/Resources/Models 与 Assets/Resources/Art/Textures/MW67/Weapons。"
