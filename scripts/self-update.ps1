param(
    [Parameter(Mandatory)]
    [string]$RepositoryRoot,

    [Parameter(Mandatory)]
    [int]$WaitForProcessId,

    [Parameter(Mandatory)]
    [long]$WaitForProcessStartTimeTicks,

    [Parameter(Mandatory)]
    [string]$Runtime
)

$ErrorActionPreference = "Stop"
$repositoryRoot = [System.IO.Path]::GetFullPath($RepositoryRoot)
$scriptsDirectory = Join-Path $repositoryRoot "scripts"
$publishScript = Join-Path $scriptsDirectory "publish.ps1"
$configPath = Join-Path $scriptsDirectory "publish.json"
$applicationPath = $null
$updateLogPath = $null

function Write-UpdateLog {
    param(
        [Parameter(Mandatory)]
        [string]$Message,

        [string]$Level = "INFO"
    )

    $timestamp = (Get-Date).ToString(
        "yyyy-MM-dd HH:mm:ss",
        [System.Globalization.CultureInfo]::InvariantCulture)
    $line = "$timestamp [$Level] $($Message -replace '[\r\n]+', ' ')"
    Add-Content -LiteralPath $updateLogPath -Value $line -Encoding utf8
    Write-Host $line
}

try {
    $logDirectory = Join-Path $repositoryRoot "_publish"
    New-Item -ItemType Directory -Path $logDirectory -Force | Out-Null
    $fileTimestamp = (Get-Date).ToString(
        "yyyyMMdd_HHmmss_fff",
        [System.Globalization.CultureInfo]::InvariantCulture)
    $updateLogPath = Join-Path $logDirectory "publish_$fileTimestamp.log"
    Write-UpdateLog "Starting Publish Manager (path: $scriptsDirectory)"

    if (!(Test-Path -LiteralPath $publishScript -PathType Leaf)) {
        throw "Publish script not found: $publishScript."
    }
    if (!(Test-Path -LiteralPath $configPath -PathType Leaf)) {
        throw "Publish configuration not found: $configPath."
    }

    $config = Get-Content -Raw -LiteralPath $configPath | ConvertFrom-Json -ErrorAction Stop
    $profile = $config.profiles |
        Where-Object { $_.project -eq "PublishManager.Avalonia" } |
        Select-Object -First 1
    if (!$profile -or $Runtime -notin $profile.runtimes) {
        throw "Runtime '$Runtime' is not configured for PublishManager.Avalonia."
    }
    if ([string]::IsNullOrWhiteSpace($config.appsDirectory)) {
        throw "The publish configuration must define appsDirectory."
    }

    $appsDirectory = [System.IO.Path]::GetFullPath($config.appsDirectory)
    $applicationPath = Join-Path `
        (Join-Path (Join-Path $appsDirectory $profile.project) $Runtime) `
        "$($profile.project).exe"

    try {
        $applicationProcess = [System.Diagnostics.Process]::GetProcessById($WaitForProcessId)
    }
    catch [System.ArgumentException] {
        $applicationProcess = $null
    }

    if ($applicationProcess) {
        try {
            if ($applicationProcess.StartTime.ToUniversalTime().Ticks -eq $WaitForProcessStartTimeTicks) {
                Write-Host "Waiting for Publish Manager to close..."
                $applicationProcess.WaitForExit()
            }
        }
        finally {
            $applicationProcess.Dispose()
        }
    }

    Write-Host "Publishing Publish Manager for $Runtime..."
    & $publishScript -SkipAppLauncherUpdate
    if ($LASTEXITCODE -ne 0) {
        throw "Publish script failed with exit code $LASTEXITCODE."
    }
    if (!(Test-Path -LiteralPath $applicationPath -PathType Leaf)) {
        throw "Published application not found at $applicationPath."
    }

    Write-Host "Starting the updated application..."
    Start-Process -FilePath $applicationPath
    Write-UpdateLog "SUCCESS: Publish Manager published successfully."
}
catch {
    $errorMessage = $_.Exception.Message -replace '[\r\n]+', ' '
    Write-Host "Self-update failed: $errorMessage" -ForegroundColor Red
    if ($updateLogPath) {
        try {
            Write-UpdateLog "ERROR: Publish Manager update failed: $errorMessage" "ERROR"
        }
        catch {
            Write-Host "Could not write the update log: $($_.Exception.Message)" -ForegroundColor Red
        }
    }
    if ($applicationPath -and (Test-Path -LiteralPath $applicationPath -PathType Leaf)) {
        try {
            Write-Host "Starting the available Publish Manager version..."
            Start-Process -FilePath $applicationPath
        }
        catch {
            Write-Host "Could not restart Publish Manager: $($_.Exception.Message)" -ForegroundColor Red
        }
    }
    Read-Host "Press Enter to close this window"
    exit 1
}

Read-Host "Update complete. Press Enter to close this window"
