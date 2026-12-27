# Checks how Broom moves what an app left behind: what the part with an administrator's rights accepts, and that everything lands in this person's own Recycle Bin.
# Run prepare.ps1 first. Opens no window. It makes its own small folders in ProgramData and takes them away again, also from the bin. Other files are only looked at, never moved.
param([string]$Exe = "$PSScriptRoot\dark\Broom.exe")
$bad = 0; function Test-That([string]$n, $ok) { if ($ok) { "pass  $n" } else { $script:bad++; "FAIL  $n" } }
$all = [Reflection.Assembly]::LoadFrom((Resolve-Path $Exe).Path); $hidden = [Reflection.BindingFlags]'NonPublic,Public,Static'
$look = $all.GetType('Leftovers').GetMethod('Safe', $hidden); $do = $all.GetType('Once').GetMethod('Do', $hidden); $move = $all.GetType('Bin').GetMethod('Move', $hidden)
Add-Type 'public static class Quiet { public static void Hear(double x) { } public static System.Action<double> Ear { get { return Hear; } } }'
$me = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value; $id = [Guid]::NewGuid().ToString('N').Substring(0, 8)
$base = "$env:ProgramData\Broom test $id"; $kept = "$env:TEMP\Broom test $id"; $key = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Broom test $id"
function New-Folder([string]$p) { [void][IO.Directory]::CreateDirectory($p); [IO.File]::WriteAllText("$p\note.txt", 'made for a test') }
# Only looks. "held" keeps the folders above open, so it's let go at once.
function Test-Path2([string]$p) { $held = [Collections.Generic.List[IDisposable]]::new(); try { $look.Invoke($null, [object[]]@($p, $held)) } finally { foreach ($h in $held) { $h.Dispose() } } }
function Invoke-Helper([string]$p, [string]$who = $me) { $do.Invoke($null, [object[]]@(, [string[]]@('bin', $who, '0', $p))) }
function Get-Binned { @((New-Object -ComObject Shell.Application).NameSpace(10).Items() | Where-Object { $_.ExtendedProperty('System.Recycle.DeletedFrom') -like "$base*" }) }
try {
    foreach ($n in 'One', 'Two', 'Three', 'Used', 'Real', 'Busy', 'Free') { New-Folder "$base\$n" }; New-Folder $kept; New-Folder "$kept\inner"
    cmd /c mklink /J "$base\One\way out" "$kept" | Out-Null; cmd /c mklink /J "$base\Link" "$kept" | Out-Null
    Test-That 'the links are there' ((Test-Path "$base\One\way out\note.txt") -and (Test-Path "$base\Link\inner\note.txt"))

    'what the helper accepts'
    Test-That 'a folder below ProgramData' (Test-Path2 "$base\One")
    Test-That 'not a link' (-not (Test-Path2 "$base\Link")); Test-That 'not a folder behind a link' (-not (Test-Path2 "$base\Link\inner"))
    foreach ($p in $env:ProgramData, $env:ProgramFiles, "$env:ProgramData\Microsoft", "$env:ProgramFiles\Common Files", "$env:ProgramFiles\WindowsApps", $env:SystemRoot, "$env:SystemRoot\System32", $env:USERPROFILE, $kept, "$base\Two\..\One", "$base\One\", "$base\One\note.txt", "$base\Nowhere", '', 'One') { Test-That "not '$($p.Replace($env:USERPROFILE, '~'))'" (-not (Test-Path2 $p)) }
    [void](New-Item $key -Force); Set-ItemProperty $key DisplayName "Broom test $id"; Set-ItemProperty $key UninstallString 'C:\nowhere.exe'; Set-ItemProperty $key InstallLocation "$base\Used"
    Test-That 'not the folder of an app that is still there' (-not (Test-Path2 "$base\Used")); Test-That 'nor the one above it' (-not (Test-Path2 $base)); Remove-Item $key; Test-That 'fine once that app is gone' (Test-Path2 "$base\Used")

    'the helper moves'
    Test-That 'nothing for another account' ((Invoke-Helper "$base\One" 'S-1-5-21-1-2-3-500') -eq 2 -and (Test-Path "$base\One")); Test-That 'nothing behind a link' ((Invoke-Helper "$base\Link\inner") -eq 2 -and (Test-Path "$kept\inner\note.txt"))
    Test-That 'a folder' ((Invoke-Helper "$base\One") -eq 0 -and -not (Test-Path "$base\One")); Test-That 'what a link in it leads to stays' ((Test-Path "$kept\note.txt") -and (Test-Path "$kept\inner\note.txt"))
    $b = @(Get-Binned); Test-That "it's in this person's Recycle Bin: $($b.Count)" ($b.Count -eq 1 -and $b[0].Name -eq 'One' -and (Test-Path "$($b[0].Path)\note.txt"))

    'without the helper'
    $list = [Collections.Generic.List[string]]::new(); foreach ($n in 'Two', 'Nowhere', 'Three') { $list.Add("$base\$n") }; $words = [object[]]::new(5); $words[0] = $list; $words[1] = [IntPtr]::Zero; $words[3] = [Quiet]::Ear; $words[4] = $true; $t = $move.Invoke($null, $words)
    Test-That "two folders in one go, and the missing one isn't counted: $($t.Result.Count)" ($t.Result.Count -eq 2 -and -not (Test-Path "$base\Two") -and -not (Test-Path "$base\Three")); Test-That 'the others stay' ((Test-Path "$base\Used") -and (Test-Path "$base\Real")); Test-That 'both are in the bin' (@(Get-Binned).Count -eq 3)

    'a leftover that is in use'
    $open = [IO.File]::Open("$base\Busy\note.txt", 'Open', 'Read', 'None')
    try {
        $list = [Collections.Generic.List[string]]::new(); foreach ($n in 'Busy', 'Free') { $list.Add("$base\$n") }; $words[0] = $list; $t = $move.Invoke($null, $words)
        Test-That 'Windows shows no window of its own, so it ends by itself' ($t.Wait(20000)); Test-That "only the free one counts: $(if ($t.IsCompleted) { $t.Result -join ', ' })" ($t.IsCompleted -and $t.Result.Count -eq 1 -and $t.Result[0] -eq "$base\Free")
        Test-That 'the one in use stays, and the other is gone' ((Test-Path "$base\Busy\note.txt") -and -not (Test-Path "$base\Free"))
        if ($t.IsCompleted) { Test-That 'the helper says it too' ((Invoke-Helper "$base\Busy") -eq 1 -and (Test-Path "$base\Busy\note.txt")) }
    } finally { $open.Dispose() }
} finally {
    Remove-Item $key -ErrorAction Ignore
    foreach ($b in Get-Binned) { $f = $b.Path; if ((Split-Path $f -Leaf) -like '$R*') { if (Test-Path "$f\way out") { [IO.Directory]::Delete("$f\way out") }; Remove-Item $f -Recurse -Force; Remove-Item (Join-Path (Split-Path $f) ('$I' + (Split-Path $f -Leaf).Substring(2))) -Force -ErrorAction Ignore } }
    foreach ($l in "$base\Link", "$base\One\way out") { if (Test-Path $l) { [IO.Directory]::Delete($l) } } # the link itself, never what it leads to
    Remove-Item $base, $kept -Recurse -Force -ErrorAction Ignore
}
if ($bad) { "$bad wrong"; exit 1 } else { 'All right' }
