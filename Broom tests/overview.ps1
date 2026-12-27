# The rules behind the one status on top of the page Safety, and the names and numbers under Weak spots. No window opens. Run prepare.ps1 first.
$t0 = Get-Date
function Test-That([string]$n, $ok) { "$(if ($ok) { 'pass' } else { 'FAIL' })  $n" }
$b = [Reflection.Assembly]::LoadFrom("$PSScriptRoot\dark\Broom.exe")
"--- the one status on top"
$over = $b.GetType('Overview'); $made1 = [DateTime]'2026-12-26'; $day = $made1.ToString('d MMM yyyy')
Test-That 'reads the last scan' ((@('', "$day, 2 files, no virus found", "$day, 1,234 files, 2 found") | ForEach-Object { $over.GetMethod('LastScan').Invoke($null, @([string]$_, $made1)) }) -join ',' -eq 'never,,found'); Test-That 'and an old one' ($over.GetMethod('LastScan').Invoke($null, @("$day, 2 files, no virus found", $made1.AddDays(40))) -eq 'old')
function Get-Overview([int]$bad, [int[]]$levels, $check, [string]$last, [string]$scan, [string[]]$done) { $l = [Activator]::CreateInstance([Collections.Generic.List``1].MakeGenericType($b.GetType('Sure'))); foreach ($x in $levels) { $s = [Activator]::CreateInstance($b.GetType('Sure')); $s.Level = $x; $s.Title = "$x"; $l.Add($s) }; $r = $over.GetMethod('Of').Invoke($null, [object[]]($bad, $l.PSObject.BaseObject, $check, $last, $scan, $true, [Collections.Generic.List[string]]$done)); "$($r.Level) $($r.Part) $($r.Title)" }
$no = [int[]]@(); foreach ($x in @(
    @((Get-Overview 0 $no $false '' 'never' @()), '-1 check Not checked yet'), @((Get-Overview 0 $no $true $day 'never' @()), '0 scan Nothing to worry about so far'), @((Get-Overview 0 $no $true $day '' @()), '0 weak Nothing to worry about so far'), @((Get-Overview 0 $no $true $day '' @('weak')), '0 extensions Nothing to worry about so far'),
    @((Get-Overview 0 $no $true $day '' @('weak', 'extensions')), '0 uses Nothing to worry about so far'), @((Get-Overview 0 $no $true $day '' @('weak', 'extensions', 'uses')), '0 wifi Nothing to worry about so far'), @((Get-Overview 0 $no $true $day '' @('weak', 'extensions', 'uses', 'wifi')), '0  Broom found nothing to worry about'), @((Get-Overview 2 @(1) $true $day '' @()), '2  2 files look dangerous'),
    @((Get-Overview 0 @(-1, 0, 1, 2) $true $day '' @()), '2  2 things need a look'), @((Get-Overview 0 $no $false $day 'found' @()), '1 scan The last virus scan found something'), @((Get-Overview 0 $no $false $day '' @()), "-1 check Last checked on $day"))) { Test-That "$($x[0])" ($x[0] -eq $x[1]) }
"--- short names, and the extended updates of Windows 10"
$weak = $b.GetType('Weak'); function Get-Short([string]$n) { $weak.GetMethod('Short').Invoke($null, @($n)) }
Test-That "Visual C++: $(Get-Short 'Microsoft Visual C++ 2015-2022 Redistributable (x64) - 14.44.35211')" ((Get-Short 'Microsoft Visual C++ 2015-2022 Redistributable (x64) - 14.44.35211') -eq 'Visual C++ 2015-2022 (x64)')
Test-That 'a short name stays' ((Get-Short 'Notepad++ (64-bit x64)') -eq 'Notepad++ (64-bit x64)'); Test-That 'a long one is cut' ((Get-Short ('Long name ' * 9)).Length -le 48)
foreach ($x in @(@(6456, $false), @(6466, $false), @(6575, $true), @(0, $false))) { Test-That "build $($x[0]): extended $($x[1])" ($weak.GetMethod('Extended').Invoke($null, @($x[0])) -eq $x[1]) }
"took $([int]((Get-Date) - $t0).TotalSeconds) s"
