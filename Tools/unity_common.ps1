function Resolve-UnityEditor {
    param([string]$ExplicitPath)

    $candidates = New-Object System.Collections.Generic.List[string]
    if (-not [string]::IsNullOrWhiteSpace($ExplicitPath)) { $candidates.Add($ExplicitPath) }
    if (-not [string]::IsNullOrWhiteSpace($env:UNITY_EDITOR)) { $candidates.Add($env:UNITY_EDITOR) }
    $candidates.Add("G:\Unity\2022.3.62f3c1\Editor\Unity.exe")
    $candidates.Add("C:\Program Files\Unity\Hub\Editor\2022.3.62f3c1\Editor\Unity.exe")

    foreach ($candidate in $candidates) {
        if (Test-Path -LiteralPath $candidate) { return (Resolve-Path -LiteralPath $candidate).Path }
    }
    throw "找不到 Unity.exe。请用 -UnityEditor 指定编辑器，或设置环境变量 UNITY_EDITOR。"
}

function Get-ProjectRoot {
    return (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
}

function Show-UnityLogTail {
    param(
        [string]$LogPath,
        [int]$Tail = 80
    )
    if (Test-Path -LiteralPath $LogPath) {
        Write-Output "---- Unity 日志末尾：$LogPath ----"
        Get-Content -LiteralPath $LogPath -Encoding UTF8 -Tail $Tail | Write-Output
    }
}

function Invoke-UnityEditor {
    param(
        [string]$Editor,
        [string[]]$EditorArgs,
        [string]$LogPath,
        [int]$LogQuitGraceSeconds = 10,
        [int]$TimeoutSeconds = 1800
    )

    if (Test-Path -LiteralPath $LogPath) { Remove-Item -LiteralPath $LogPath -Force }
    $quotedArgs = @()
    foreach ($argument in $EditorArgs) {
        if ($argument -match '[\s"]') {
            $quotedArgs += "`"$($argument.Replace('"', '\"'))`""
        } else {
            $quotedArgs += $argument
        }
    }
    $process = Start-Process -FilePath $Editor -ArgumentList ($quotedArgs -join " ") `
        -WindowStyle Hidden -PassThru
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $quitSeenAt = $null
    while (-not $process.HasExited) {
        if ((Get-Date) -gt $deadline) {
            Stop-UnityProcessTree -RootProcessId $process.Id
            throw "Unity 在 $TimeoutSeconds 秒内未退出，已终止进程树。日志：$LogPath"
        }
        if (Test-Path -LiteralPath $LogPath) {
            $tail = @(Get-Content -LiteralPath $LogPath -Encoding UTF8 -Tail 40 -ErrorAction SilentlyContinue)
            if ($tail -match 'Batchmode quit successfully invoked') {
                if ($null -eq $quitSeenAt) { $quitSeenAt = Get-Date }
                elseif (((Get-Date) - $quitSeenAt).TotalSeconds -ge $LogQuitGraceSeconds) {
                    Stop-UnityProcessTree -RootProcessId $process.Id
                    Write-Host "Unity 日志已记录批处理退出，但进程未结束，已清理残留进程树。"
                    return 0
                }
            }
        }
        Start-Sleep -Milliseconds 400
    }
    return $process.ExitCode
}

function Stop-UnityProcessTree {
    param([int]$RootProcessId)

    $processes = Get-CimInstance Win32_Process | Select-Object ProcessId, ParentProcessId
    $pending = New-Object System.Collections.Queue
    $ids = New-Object System.Collections.Generic.List[int]
    $pending.Enqueue($RootProcessId)
    while ($pending.Count -gt 0) {
        $parent = [int]$pending.Dequeue()
        if (-not $ids.Contains($parent)) { $ids.Add($parent) }
        foreach ($child in $processes) {
            if ([int]$child.ParentProcessId -eq $parent -and -not $ids.Contains([int]$child.ProcessId)) {
                $pending.Enqueue([int]$child.ProcessId)
            }
        }
    }
    for ($i = $ids.Count - 1; $i -ge 0; $i--) {
        $process = Get-Process -Id $ids[$i] -ErrorAction SilentlyContinue
        if ($process) { Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue }
    }
}

function Invoke-UnityTestEditor {
    param(
        [string]$Editor,
        [string[]]$EditorArgs,
        [string]$LogPath,
        [string]$XmlPath,
        [int]$TimeoutSeconds = 600
    )

    if (Test-Path -LiteralPath $LogPath) { Remove-Item -LiteralPath $LogPath -Force }
    $quotedArgs = @()
    foreach ($argument in $EditorArgs) {
        if ($argument -match '[\s"]') {
            $quotedArgs += "`"$($argument.Replace('"', '\"'))`""
        } else {
            $quotedArgs += $argument
        }
    }
    $process = Start-Process -FilePath $Editor -ArgumentList ($quotedArgs -join " ") `
        -WindowStyle Hidden -PassThru
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $xmlReadyAt = $null

    while (-not $process.HasExited) {
        if (Test-Path -LiteralPath $XmlPath) {
            try {
                [xml]$document = Get-Content -LiteralPath $XmlPath -Raw -Encoding UTF8
                $run = $document.SelectSingleNode("/test-run")
                if ($null -ne $run -and -not [string]::IsNullOrEmpty($run.GetAttribute("result"))) {
                    if ($null -eq $xmlReadyAt) { $xmlReadyAt = Get-Date }
                    if (((Get-Date) - $xmlReadyAt).TotalSeconds -ge 10) {
                        Stop-UnityProcessTree -RootProcessId $process.Id
                        return [pscustomobject]@{ ExitCode = -1; ForcedCleanup = $true }
                    }
                }
            }
            catch {
                $xmlReadyAt = $null
            }
        }
        if ((Get-Date) -gt $deadline) {
            Stop-UnityProcessTree -RootProcessId $process.Id
            throw "Unity 测试超过 $TimeoutSeconds 秒仍未结束，已终止进程树。"
        }
        Start-Sleep -Milliseconds 500
    }
    return [pscustomobject]@{ ExitCode = $process.ExitCode; ForcedCleanup = $false }
}

function Read-NUnitResult {
    param([string]$XmlPath)

    if (-not (Test-Path -LiteralPath $XmlPath)) { throw "找不到 NUnit XML：$XmlPath" }
    $document = New-Object System.Xml.XmlDocument
    $document.Load($XmlPath)
    $run = $document.SelectSingleNode("/test-run")
    if ($null -eq $run) { $run = $document.DocumentElement }
    $cases = $document.SelectNodes("//test-case")
    $failedCases = @()
    foreach ($case in $cases) {
        if ($case.GetAttribute("result") -notin @("Passed", "Skipped")) {
            $failedCases += $case.GetAttribute("fullname")
        }
    }

    $total = 0
    $passed = 0
    $failed = 0
    $skipped = 0
    if (-not [int]::TryParse($run.GetAttribute("total"), [ref]$total)) { $total = $cases.Count }
    if (-not [int]::TryParse($run.GetAttribute("passed"), [ref]$passed)) {
        $passed = @($cases | Where-Object { $_.GetAttribute("result") -eq "Passed" }).Count
    }
    if (-not [int]::TryParse($run.GetAttribute("failed"), [ref]$failed)) { $failed = $failedCases.Count }
    if (-not [int]::TryParse($run.GetAttribute("skipped"), [ref]$skipped)) {
        $skipped = @($cases | Where-Object { $_.GetAttribute("result") -eq "Skipped" }).Count
    }
    return [pscustomobject]@{
        Result = $run.GetAttribute("result")
        Total = $total
        Passed = $passed
        Failed = $failed
        Skipped = $skipped
        FailedCases = $failedCases
    }
}

function Assert-NUnitPassed {
    param(
        [string]$XmlPath,
        [string]$Label
    )

    $summary = Read-NUnitResult -XmlPath $XmlPath
    Write-Host ("{0}：{1}/{2} 通过，失败 {3}，跳过 {4}，结果 {5}" -f `
        $Label, $summary.Passed, $summary.Total, $summary.Failed, $summary.Skipped, $summary.Result)
    if ($summary.FailedCases.Count -gt 0) {
        Write-Host ("失败用例：" + ($summary.FailedCases -join "；"))
    }
    $isPassed = $summary.Result -eq "Passed"
    $isSkippedOnly = $summary.Result -match "^Skipped" -and $summary.Failed -eq 0 -and $summary.Passed -gt 0
    if ((-not $isPassed -and -not $isSkippedOnly) -or $summary.Failed -gt 0) {
        throw "$Label 未通过，详见 $XmlPath"
    }
    return $summary
}
