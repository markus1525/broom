# Starts Broom while a real older version is open: 1.9 says so, waits, and leaves the older one alone. Run prepare.ps1 first, and close your own Broom. Gets the older one, 1.7, from the public releases.
. "$PSScriptRoot\common.ps1"
function Test-That([string]$n, $ok) { "$(if ($ok) { 'pass' } else { 'FAIL' })  $n" }
$spare = "$PSScriptRoot\older"; $zip = "$env:TEMP\Broom-1.7-for-test.zip"; [Net.ServicePointManager]::SecurityProtocol = 'Tls12'
(New-Object Net.WebClient).DownloadFile('https://github.com/markus1525/broom/releases/download/v1.7/Broom-1.7.zip', $zip)
if ((Get-FileHash $zip -Algorithm SHA256).Hash -ne 'd0b3a815d8bfacdda90d6160ada84842f51cb8d2c3a15fdabe5927e8851e2ed7') { throw 'The download of 1.7 is damaged' }
foreach ($v in @('1.7')) { foreach ($look in 'dark', 'light') {
    "--- $v is open, $look"; $older = $null; $p = $null
    try {
        Expand-Archive $zip "$spare-zip" -Force; New-Item -ItemType Directory -Force $spare | Out-Null; Copy-Item "$spare-zip\Broom\Broom.exe" $spare -Force
        $dir = $spare; Open-Copy; $older = $p; Start-Sleep -Milliseconds 1500; $dir = "$PSScriptRoot\$look"
        Open-Copy; Start-Sleep -Milliseconds 1200; Test-That "it names the older one ($(Read-Id 'SheetTitle'))" ((Read-Id 'SheetTitle') -eq "Broom $v is still open"); Test-That 'Home is not open beside it' (-not (Find-Id 'TabHome')); Save-View "older-$v"
        Push-Button (Find-Id 'SheetYes'); Test-That 'Try again: still waiting' ((Read-Id 'SheetText') -match "hasn't closed yet"); Test-That 'the older one was left alone' (-not $older.HasExited)
        Push-Button (Find-Id 'SheetNo'); Test-That 'Close this one closes only this one' ($p.WaitForExit(5000) -and -not $older.HasExited)
        Open-Copy; Start-Sleep -Milliseconds 800; [void]$older.CloseMainWindow(); [void]$older.WaitForExit(5000); if (-not $older.HasExited) { $older.Kill(); [void]$older.WaitForExit(5000) }
        Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 3500; Find-Window; Test-That 'after closing it, Broom opens' ([bool](Find-Id 'TabHome'))
    } finally { foreach ($x in $p, $older) { if ($x -and -not $x.HasExited) { $x.Kill(); [void]$x.WaitForExit(5000) } }; Remove-Item $spare, "$spare-zip" -Recurse -Force -ErrorAction Ignore }
} }
