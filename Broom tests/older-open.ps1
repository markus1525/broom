# Starts Broom while a real older version is open: 1.9 says so, waits, and leaves the older one alone. Run prepare.ps1 first, and close your own Broom.
. "$PSScriptRoot\common.ps1"
function Test-That([string]$n, $ok) { "$(if ($ok) { 'pass' } else { 'FAIL' })  $n" }
$spare = "$PSScriptRoot\older"
foreach ($v in '1.7', '1.5') { foreach ($look in 'dark', 'light') {
    "--- $v is open, $look"; $older = $null; $p = $null
    try {
        New-Item -ItemType Directory -Force $spare | Out-Null; Copy-Item "$(Split-Path $PSScriptRoot)\Older versions\Broom-$v\Broom.exe" $spare -Force
        $dir = $spare; Open-Copy; $older = $p; Start-Sleep -Milliseconds 1500; $dir = "$PSScriptRoot\$look"
        Open-Copy; Start-Sleep -Milliseconds 1200; Test-That "it names the older one ($(Read-Id 'SheetTitle'))" ((Read-Id 'SheetTitle') -eq "Broom $v is still open"); Test-That 'Home is not open beside it' (-not (Find-Id 'TabHome')); Save-View "older-$v"
        Push-Button (Find-Id 'SheetYes'); Test-That 'Try again: still waiting' ((Read-Id 'SheetText') -match "hasn't closed yet"); Test-That 'the older one was left alone' (-not $older.HasExited)
        Push-Button (Find-Id 'SheetNo'); Test-That 'Close this one closes only this one' ($p.WaitForExit(5000) -and -not $older.HasExited)
        Open-Copy; Start-Sleep -Milliseconds 800; [void]$older.CloseMainWindow(); [void]$older.WaitForExit(5000); if (-not $older.HasExited) { $older.Kill(); [void]$older.WaitForExit(5000) }
        Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 3500; Find-Window; Test-That 'after closing it, Broom opens' ([bool](Find-Id 'TabHome'))
    } finally { foreach ($x in $p, $older) { if ($x -and -not $x.HasExited) { $x.Kill(); [void]$x.WaitForExit(5000) } }; Remove-Item $spare -Recurse -Force -ErrorAction Ignore }
} }
