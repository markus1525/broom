# Big files: over 100 MB, 1 GB and 10 GB, with files just under and just over each size. They are sparse, so they take almost no space. Run prepare.ps1 first.
. "$PSScriptRoot\common.ps1"
function Test-That([string]$n, $ok) { "$(if ($ok) { 'pass' } else { 'FAIL' })  $n" }
function New-Sparse([string]$path, [long]$bytes) { [IO.File]::WriteAllBytes($path, (New-Object byte[] 0)); fsutil sparse setflag $path | Out-Null; $s = [IO.File]::Open($path, 'Open', 'Write'); $s.SetLength($bytes); $s.Close() }
function Test-Shown([string]$size, $names) { foreach ($n in 'under 100 MB', 'over 100 MB', 'under 1 GB', 'over 1 GB', 'under 10 GB', 'over 10 GB') { $is = [bool](Get-Row $n); Test-That "over ${size}: '$n' is $(if ($names -contains $n) { 'shown' } else { 'not shown' })" ($is -eq ($names -contains $n)) } }
function Get-Size([string]$n) { (Find-Name $n).GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern) }
function Set-Size([string]$n) { (Get-Size $n).Select(); Start-Sleep -Milliseconds 700 }
function Test-Size([string]$n) { (Get-Size $n).Current.IsSelected }
function Get-Row([string]$n) { Find-Name "Show $n.bin in its folder" }
foreach ($look in 'dark', 'light') {
    $dir = "$PSScriptRoot\$look"; "--- $look"; $made = "$dir\test-files\Documents\sizes"; New-Item -ItemType Directory -Force $made | Out-Null
    foreach ($x in @('100 MB', 100MB), @('1 GB', 1GB), @('10 GB', 10GB)) { New-Sparse "$made\under $($x[0]).bin" ($x[1] - 1); New-Sparse "$made\over $($x[0]).bin" ($x[1] + 1) }
    try {
        Open-Copy; Start-Sleep -Milliseconds 3500; Use-Tab 'TabStorage'; Push-Button (Find-Name 'Look: Big files'); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 3000
        Test-That 'starts at 100 MB' (Test-Size 'Over 100 MB'); Test-Shown '100 MB' @('over 100 MB', 'under 1 GB', 'over 1 GB', 'under 10 GB', 'over 10 GB'); Save-View 'big-100MB'
        New-Sparse "$made\added later.bin" 11GB
        Set-Size 'Over 1 GB'; Test-Shown '1 GB' @('over 1 GB', 'under 10 GB', 'over 10 GB'); Test-That 'the keyboard stays on the choice' ($A::FocusedElement.Current.Name -eq 'Over 1 GB'); Save-View 'big-1GB'
        Set-Size 'Over 10 GB'; Test-Shown '10 GB' @('over 10 GB'); Test-That 'it did not look again' (-not (Get-Row 'added later')); Save-View 'big-10GB'
        Set-Size 'Over 100 MB'; Test-Shown '100 MB again' @('over 100 MB', 'under 1 GB', 'over 1 GB', 'under 10 GB', 'over 10 GB')
        Remove-Item "$made\over 10 GB.bin", "$made\added later.bin"; Push-Button (Find-Id 'PageBack'); Push-Button (Find-Name 'Look: Big files'); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 3000
        Set-Size 'Over 10 GB'; Test-That "nothing that big: $(Read-Id 'PageNote')" ((Read-Id 'PageNote') -match 'no files over 10 GB'); Test-That 'the sizes stay' ([bool](Find-Name 'Over 1 GB')); Test-That 'no move button without files' (-not (Find-Id 'PickMove')); Save-View 'big-none'
    } finally { if ($p -and -not $p.HasExited) { $p.Kill(); [void]$p.WaitForExit(5000) }; Remove-Item $made -Recurse -Force -ErrorAction Ignore }
}
