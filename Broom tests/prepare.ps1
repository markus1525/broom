# Makes two test copies of Broom next to this file: "dark" and "light".
# They only see made-up files in their own "test-files" folder. The installed Broom isn't touched.
# Run it again before each round of tests: some tests clean the made-up files.
$ErrorActionPreference = 'Stop'
$source = Join-Path (Split-Path $PSScriptRoot) 'Broom\source'
if (-not (Test-Path "$source\build.ps1")) { throw "No source found in $source" }

$build = "$PSScriptRoot\build"
New-Item -ItemType Directory -Force "$build\source" | Out-Null
Copy-Item "$source\*" "$build\source" -Recurse -Force
& powershell -NoProfile -ExecutionPolicy Bypass -File "$build\source\build.ps1" -Test
if (-not (Test-Path "$build\Broom.exe")) { throw 'The test build failed.' }

# One made-up file. "days" is how old it looks.
function New-Made([string]$path, [int]$bytes, [int]$days) {
    New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null
    [IO.File]::WriteAllBytes($path, (New-Object byte[] $bytes))
    $when = (Get-Date).AddDays(-$days); [IO.File]::SetCreationTime($path, $when); [IO.File]::SetLastWriteTime($path, $when)
}

foreach ($look in 'dark', 'light') {
    $to = "$PSScriptRoot\$look"; New-Item -ItemType Directory -Force "$to\data" | Out-Null
    Copy-Item "$build\Broom.exe", "$PSScriptRoot\winget.txt", (Join-Path (Split-Path $source) 'Quicksand.otf'), (Join-Path (Split-Path $source) 'Caprasimo.ttf') $to -Force
    [IO.File]::WriteAllText("$to\data\prefs.txt", "agreed=yes`nadmin=each`nstyle=classic") # first-start.ps1 tests the question itself
    Remove-Item "$to\data\ram.txt", "$to\data\window.txt" -ErrorAction Ignore
    [IO.File]::WriteAllText("$to\data\look.txt", $look)

    $made = "$to\test-files"
    foreach ($i in 1..20) { New-Made "$made\Temp\old folder\part $i.tmp" (40960 * $i) (20 + $i) }
    foreach ($i in 21..60) { New-Made "$made\Temp\setup-log-$i.tmp" (40960 * $i) (20 + $i) }
    New-Made "$made\Temp\new file.txt" 3 0          # too new to be cleaned
    New-Made "$made\Downloads\old setup.exe" 5242880 400; New-Made "$made\Downloads\holiday plan.pdf" 734003 200; New-Made "$made\Documents\holiday plan copy.pdf" 734003 100
    New-Made "$made\Documents\big video.mp4" 125829120 50; New-Item -ItemType Directory -Force "$made\Documents\empty one" | Out-Null
    New-Made "$made\Documents\broken photo.jpg" 409600 60
    New-Made "$made\Local\CrashDumps\app.dmp" 2097152 3
    foreach ($browser in 'Microsoft\Edge', 'BraveSoftware\Brave-Browser') {
        $profile1 = "$made\Local\$browser\User Data\Default"
        foreach ($i in 1..8) { New-Made "$profile1\Cache\Cache_Data\f_00$i" (307200 * $i) 2 }
        foreach ($keep in 'Cookies', 'History', 'Login Data') { New-Made "$profile1\$keep" 6 2 } # must still be there after a cleaning
    }
}
"Ready: $PSScriptRoot\dark and $PSScriptRoot\light"
