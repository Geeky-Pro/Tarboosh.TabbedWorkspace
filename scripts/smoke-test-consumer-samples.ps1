[CmdletBinding()]
param(
    [string] $Configuration = 'Release',
    [int] $StartupTimeoutSeconds = 15
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$samples = @(
    @{
        Name = 'TabbedWorkspace.ConsumerSample'
        RelativePath = "samples\TabbedWorkspace.ConsumerSample\bin\$Configuration\net10.0-windows\TabbedWorkspace.ConsumerSample.exe"
        WindowTitle = 'TabbedWorkspace — Consumer MVVM Sample'
    },
    @{
        Name = 'TabbedWorkspace.PackageConsumerSample'
        RelativePath = "samples\TabbedWorkspace.PackageConsumerSample\bin\$Configuration\net10.0-windows\TabbedWorkspace.PackageConsumerSample.exe"
        WindowTitle = 'TabbedWorkspace NuGet Consumer'
    }
)

foreach ($sample in $samples) {
    $executablePath = Join-Path $repositoryRoot $sample.RelativePath
    if (-not (Test-Path -LiteralPath $executablePath -PathType Leaf)) {
        throw "Consumer sample executable was not found: $executablePath"
    }

    $process = [System.Diagnostics.Process]::new()
    $process.StartInfo.FileName = $executablePath
    $process.StartInfo.WorkingDirectory = Split-Path -Parent $executablePath
    $process.StartInfo.UseShellExecute = $false
    $started = $false

    try {
        if (-not $process.Start()) {
            throw "Failed to start $($sample.Name)."
        }
        $started = $true

        $deadline = [DateTime]::UtcNow.AddSeconds($StartupTimeoutSeconds)
        $windowCreated = $false
        while ([DateTime]::UtcNow -lt $deadline) {
            $process.Refresh()
            if ($process.HasExited) {
                throw "$($sample.Name) exited during startup with code $($process.ExitCode)."
            }

            if ($process.MainWindowHandle -ne [IntPtr]::Zero -and
                $process.MainWindowTitle -eq $sample.WindowTitle) {
                $windowCreated = $true
                break
            }

            Start-Sleep -Milliseconds 250
        }

        if (-not $windowCreated) {
            throw "$($sample.Name) did not create its expected main window within $StartupTimeoutSeconds seconds."
        }

        Write-Host "PASS: $($sample.Name) created '$($sample.WindowTitle)'."
    }
    finally {
        if ($started -and -not $process.HasExited) {
            Stop-Process -Id $process.Id -Force
            $process.WaitForExit()
        }

        $process.Dispose()
    }
}
