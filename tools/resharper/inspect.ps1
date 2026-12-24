[CmdletBinding()]
param(
    [string]$OutputPath = "artifacts/resharper/inspectcode.sarif",
    [ValidateSet("INFO", "HINT", "SUGGESTION", "WARNING", "ERROR")]
    [string]$Severity = "WARNING",
    [string]$DotnetPath = "dotnet",
    [string]$ToolPath,
    [switch]$Check,
    [string]$LedgerPath = "tools/resharper/ledger.json"
)

$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "../..")).Path
$solution = Join-Path $repoRoot "ProjectAegis.sln"
$toolHome = $env:JETBRAINS_RESHARPER_CLT_HOME

if ([string]::IsNullOrWhiteSpace($toolHome)) {
    $toolHome = [Environment]::GetEnvironmentVariable("JETBRAINS_RESHARPER_CLT_HOME", "User")
}

$inspectCode = if ($ToolPath) { $ToolPath } elseif ($toolHome) { Join-Path $toolHome "inspectcode.exe" } else { $null }
if ($ToolPath -and -not (Test-Path -LiteralPath $ToolPath)) {
    throw "The requested ReSharper executable does not exist: $ToolPath"
}
if (-not $inspectCode -or -not (Test-Path -LiteralPath $inspectCode)) {
    $command = Get-Command inspectcode.exe -ErrorAction SilentlyContinue
    if (-not $command) {
        throw "inspectcode.exe was not found. Install ReSharper Command Line Tools or set JETBRAINS_RESHARPER_CLT_HOME."
    }
    $inspectCode = $command.Source
}
[string[]]$toolPrefix = if ([System.IO.Path]::GetFileNameWithoutExtension($inspectCode) -eq 'jb') { 'inspectcode' } else { @() }

$resolvedOutput = if ([System.IO.Path]::IsPathRooted($OutputPath)) {
    $OutputPath
} else {
    Join-Path $repoRoot $OutputPath
}

$outputDirectory = Split-Path -Parent $resolvedOutput
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null

Push-Location $repoRoot
try {
    if ($Check -and $Severity -ne "WARNING") {
        throw "The regression gate requires WARNING severity so findings cannot be hidden."
    }
    $requiredSdk = (Get-Content -Raw -LiteralPath (Join-Path $repoRoot 'global.json') | ConvertFrom-Json).sdk.version
    if ([string]::IsNullOrWhiteSpace($requiredSdk)) { throw "Missing sdk.version in global.json." }
    $sdkVersion = (& $DotnetPath --version | Out-String).Trim()
    if ($LASTEXITCODE -ne 0 -or $sdkVersion -ne $requiredSdk) {
        throw "Inspection requires SDK $requiredSdk; selected '$sdkVersion'. Pass -DotnetPath to an isolated $requiredSdk installation."
    }
    $toolVersion = (& $inspectCode @toolPrefix --version | Out-String).Trim()
    # NuGet package 2026.3.0 banners as "2026.3" (no patch) or "2026.3.0"; reject 2026.3.x≠0.
    if ($LASTEXITCODE -ne 0 -or $toolVersion -notmatch '\b2026\.3(?:\.0)?(?!\.\d)') {
        throw "Inspection requires ReSharper CLI 2026.3.0; selected '$toolVersion'."
    }
    & $DotnetPath build $solution
    if ($LASTEXITCODE -ne 0) { throw "Build failed; inspection was not run." }

    $dotnetExe = (Get-Command $DotnetPath -ErrorAction Stop).Source
    $temporaryReport = "$resolvedOutput.$([guid]::NewGuid().ToString('N')).tmp.sarif"
    $arguments = @(
        $solution, "--output=$temporaryReport", "--format=Sarif", "--severity=$Severity",
        "--swea", "--disable-settings-layers=GlobalAll;GlobalPerProduct;SolutionPersonal;ProjectPersonal",
        "--dotnetcore=$dotnetExe", "--dotnetcoresdk=$requiredSdk",
        "--caches-home=$(Join-Path $repoRoot 'artifacts/resharper/cache')", "--no-build", "--no-updates"
    )
    & $inspectCode @toolPrefix @arguments
    $inspectionExitCode = $LASTEXITCODE
    $metadata = [ordered]@{
        sourceRevision = (& git rev-parse HEAD | Out-String).Trim()
        sourceStatus = @(& git status --porcelain=v1)
        sdkVersion = $sdkVersion
        toolVersion = $toolVersion
        arguments = $arguments
        exitCode = $inspectionExitCode
        targetFrameworks = "all (InspectCode default)"
    }
    $metadata | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath "$resolvedOutput.run.json" -Encoding utf8
    if ($inspectionExitCode -ne 0) { throw "InspectCode failed with exit code $inspectionExitCode." }
    if (-not (Test-Path -LiteralPath $temporaryReport) -or (Get-Item -LiteralPath $temporaryReport).Length -eq 0) {
        throw "InspectCode did not produce a non-empty report."
    }
    Move-Item -LiteralPath $temporaryReport -Destination $resolvedOutput -Force
    Write-Host "ReSharper inspection report: $resolvedOutput"
    if ($Check) {
        & python (Join-Path $PSScriptRoot 'sarif_gate.py') check --report $resolvedOutput --ledger $LedgerPath --output "$resolvedOutput.comparison.json"
        if ($LASTEXITCODE -ne 0) { throw "ReSharper regression comparison failed (exit $LASTEXITCODE)." }
    }
}
finally {
    Pop-Location
}
