# Run on a GitHub-hosted Windows runner with the standalone Unity Editor.
$ErrorActionPreference = 'Stop'
$editor = Join-Path $env:RUNNER_TEMP 'Unity\Editor\Unity.exe'

function Invoke-UnityEditor([string[]] $Arguments) {
    $start = [System.Diagnostics.ProcessStartInfo]::new($editor)
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    foreach ($arg in @('-batchmode', '-nographics', '-quit', '-silent-crashes') + $Arguments) {
        $start.ArgumentList.Add($arg)
    }
    $process = [System.Diagnostics.Process]::Start($start)
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) { throw "Unity exited with $($process.ExitCode)" }
}

# Use the existing GameCI license format. DeveloperData has a four-byte header.
if (!$env:UNITY_EMAIL -or !$env:UNITY_PASSWORD -or $env:UNITY_LICENSE -notmatch '<DeveloperData Value="([^"]+)"') {
    throw 'The Unity license or credentials are missing or invalid.'
}
$serial = [Text.Encoding]::ASCII.GetString([Convert]::FromBase64String($Matches[1])).Substring(4)
Write-Output "::add-mask::$serial"
$login = @('-username', $env:UNITY_EMAIL, '-password', $env:UNITY_PASSWORD)
# Keep credentials out of the project build and its logs.
$env:UNITY_LICENSE = $env:UNITY_EMAIL = $env:UNITY_PASSWORD = $null
Write-Output 'Activating Unity'
Invoke-UnityEditor ($login + @('-serial', $serial, '-createProject', "$env:RUNNER_TEMP\Activation",
    '-logFile', "$env:RUNNER_TEMP\activation.log"))
try {
    Invoke-UnityEditor @('-projectPath', $env:GITHUB_WORKSPACE, '-buildTarget', 'Win64',
        '-executeMethod', 'BuildScript.BuildWindowsMonoFromCommandLine',
        '-pcrBuildTarget', 'windows', '-pcrOutputRoot', 'Builds', '--burst-disable-compilation',
        '-logFile', '-')
}
finally {
    Write-Output 'Returning Unity license'
    Invoke-UnityEditor ($login + @('-returnlicense', '-logFile', "$env:RUNNER_TEMP\return-license.log"))
}
