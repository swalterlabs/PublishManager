param(
    [switch]$SkipAppLauncherUpdate
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$configPath = Join-Path $PSScriptRoot "publish.json"
if (!(Test-Path -LiteralPath $configPath -PathType Leaf)) {
    throw "Could not find configuration at $configPath."
}

try {
    $config = Get-Content -Raw -LiteralPath $configPath | ConvertFrom-Json -ErrorAction Stop
}
catch {
    throw "Could not read publish configuration at $configPath`: $($_.Exception.Message)"
}

if ([string]::IsNullOrWhiteSpace($config.appsDirectory)) {
    throw "The publish configuration must define appsDirectory."
}

$appsDirectory = [System.IO.Path]::GetFullPath($config.appsDirectory)
$cert = Get-ChildItem Cert:\CurrentUser\My -ErrorAction SilentlyContinue |
Where-Object {
    $_.Subject -match "CN\s*=\s*SWalter Labs" -and $_.HasPrivateKey
} |
Select-Object -First 1

function Invoke-DotNet {
    param(
        [Parameter(Mandatory)]
        [string[]]$Arguments
    )

    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($Arguments -join ' ') failed with exit code $LASTEXITCODE."
    }
}

function Remove-ItemWithRetry {
    param(
        [Parameter(Mandatory)]
        [string]$LiteralPath,
        [int]$RetryCount = 3,
        [int]$DelaySeconds = 1
    )

    for ($attempt = 0; $attempt -le $RetryCount; $attempt++) {
        try {
            Remove-Item -LiteralPath $LiteralPath -Recurse -Force -ErrorAction Stop
            return
        }
        catch {
            if ($attempt -eq $RetryCount) {
                throw
            }

            Write-Warning "Could not remove $LiteralPath. Retrying in $DelaySeconds second(s) (retry $($attempt + 1) of $RetryCount)..."
            Start-Sleep -Seconds $DelaySeconds
        }
    }
}

foreach ($publishItem in $config.profiles) {
    if ($publishItem.withAppLauncher -and
        !$SkipAppLauncherUpdate -and
        $publishItem.appLauncherSignerThumbprint -notmatch '\A[0-9A-Fa-f]{40}\z') {
        throw "Profile '$($publishItem.project)' must define a trusted 40-character appLauncherSignerThumbprint before publishing."
    }
}

Push-Location $repoRoot
try {
    Write-Output "Starting build process in $repoRoot..."
    Invoke-DotNet -Arguments @("clean")
    Invoke-DotNet -Arguments @("restore")
    Invoke-DotNet -Arguments @("build")

    foreach ($publishItem in $config.profiles) {
        $project = $publishItem.project
        $targetFramework = $publishItem.targetFramework
        $selfContained = if ($publishItem.selfContained) {
            "--self-contained"
        }
        else {
            "--no-self-contained"
        }

        $projectPath = Join-Path $repoRoot (Join-Path "src\$project" "$project.csproj")
        if (!(Test-Path -LiteralPath $projectPath -PathType Leaf)) {
            throw "Project file not found: $projectPath."
        }

        $outputBase = Join-Path $appsDirectory $project
        New-Item -ItemType Directory -Path $outputBase -Force | Out-Null

        foreach ($runtime in $publishItem.runtimes) {
            $outputPath = Join-Path $outputBase $runtime
            $stagingPath = Join-Path $outputBase "$runtime.staging.$([guid]::NewGuid().ToString('N'))"
            $backupPath = Join-Path $outputBase "$runtime.backup.$([guid]::NewGuid().ToString('N'))"

            try {
                Write-Output "Publishing $project for $runtime to staging..."
                Invoke-DotNet -Arguments @(
                    "publish",
                    $projectPath,
                    "-c", "Release",
                    "-o", $stagingPath,
                    "-r", $runtime,
                    "-f", $targetFramework,
                    $selfContained,
                    "-p:DebugType=none"
                )

                $applicationPath = Join-Path $stagingPath "$project.exe"
                if (!(Test-Path -LiteralPath $applicationPath -PathType Leaf)) {
                    throw "Published application not found at $applicationPath."
                }

                Get-ChildItem -LiteralPath $stagingPath -Filter *.pdb -File -Recurse |
                Remove-Item -Force

                if ($cert) {
                    Write-Output "Signing binaries for $runtime..."
                    Get-ChildItem -LiteralPath $stagingPath -File -Recurse |
                    Where-Object { $_.Extension -in ".exe", ".dll" } |
                    ForEach-Object {
                        $signature = Set-AuthenticodeSignature `
                            -FilePath $_.FullName `
                            -Certificate $cert `
                            -HashAlgorithm SHA256 `
                            -ErrorAction Stop
                        if ($signature.Status -ne "Valid") {
                            throw "Failed to sign $($_.FullName): $($signature.StatusMessage)"
                        }
                    }
                }
                else {
                    Write-Warning "No matching code-signing certificate found. Binaries will not be signed."
                }

                if (Test-Path -LiteralPath $outputPath) {
                    Move-Item -LiteralPath $outputPath -Destination $backupPath -ErrorAction Stop
                }

                try {
                    Move-Item -LiteralPath $stagingPath -Destination $outputPath -ErrorAction Stop
                }
                catch {
                    if (!(Test-Path -LiteralPath $outputPath) -and
                        (Test-Path -LiteralPath $backupPath)) {
                        Move-Item -LiteralPath $backupPath -Destination $outputPath -ErrorAction Stop
                    }

                    throw
                }

                if (Test-Path -LiteralPath $backupPath) {
                    try {
                        Remove-ItemWithRetry -LiteralPath $backupPath
                    }
                    catch {
                        Write-Warning "Published $runtime successfully, but could not remove backup $backupPath."
                    }
                }
            }
            finally {
                if (Test-Path -LiteralPath $stagingPath) {
                    Remove-ItemWithRetry -LiteralPath $stagingPath
                }
            }
        }

        if ($publishItem.withAppLauncher -and !$SkipAppLauncherUpdate) {
            $appLauncherSource = Join-Path $appsDirectory "AppLauncher\win-x64\AppLauncher.exe"
            $appLauncherTarget = Join-Path $outputBase "$project.exe"

            if (!(Test-Path -LiteralPath $appLauncherSource -PathType Leaf)) {
                throw "AppLauncher not found at $appLauncherSource."
            }

            Write-Output "Verifying and copying AppLauncher to $appLauncherTarget..."
            $appLauncherTemp = "$appLauncherTarget.$([guid]::NewGuid().ToString('N')).tmp"
            try {
                Copy-Item -LiteralPath $appLauncherSource -Destination $appLauncherTemp -ErrorAction Stop
                $launcherSignature = Get-AuthenticodeSignature -LiteralPath $appLauncherTemp
                if ($launcherSignature.Status -ne "Valid") {
                    throw "AppLauncher signature is not valid: $($launcherSignature.StatusMessage)"
                }

                if ($launcherSignature.SignerCertificate.Thumbprint -ine $publishItem.appLauncherSignerThumbprint) {
                    throw "AppLauncher signer thumbprint mismatch."
                }

                Move-Item -LiteralPath $appLauncherTemp -Destination $appLauncherTarget -Force -ErrorAction Stop
            }
            finally {
                if (Test-Path -LiteralPath $appLauncherTemp) {
                    Remove-Item -LiteralPath $appLauncherTemp -Force -ErrorAction Stop
                }
            }

            if ($cert) {
                Write-Output "Signing AppLauncher at $appLauncherTarget..."
                $signature = Set-AuthenticodeSignature `
                    -FilePath $appLauncherTarget `
                    -Certificate $cert `
                    -HashAlgorithm SHA256 `
                    -ErrorAction Stop
                if ($signature.Status -ne "Valid") {
                    throw "Failed to sign $appLauncherTarget`: $($signature.StatusMessage)"
                }
            }

            Write-Output "Launcher ready: $appLauncherTarget"
        }
    }
}
finally {
    Pop-Location
}
