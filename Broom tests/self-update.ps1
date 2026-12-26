# Broom updates itself: a full update to a made-up version 9.9, and the ways it can fail. A small web server on this machine plays GitHub, so nothing is published. Run prepare.ps1 first.
# The last part asks the real GitHub. "version.txt" makes the test copy say it is 1.6.
. "$PSScriptRoot\common.ps1"
function Test-That([string]$n, $ok) { "$(if ($ok) { 'pass' } else { 'FAIL' })  $n" }
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$utf8 = New-Object Text.UTF8Encoding $false; $port = 8123; $feed = "$PSScriptRoot\feed"; $csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
Remove-Item $feed -Recurse -Force -ErrorAction Ignore; New-Item -ItemType Directory -Force "$feed\www" | Out-Null

# Three versions 9.9: one that works, one that closes at once and one that never shows a window.
New-Item -ItemType Directory -Force "$feed\good\source" | Out-Null; Copy-Item "$PSScriptRoot\build\source\*" "$feed\good\source" -Recurse -Force
$t = [IO.File]::ReadAllText("$feed\good\source\Broom.cs"); $t2 = [regex]::Replace($t, 'AssemblyVersion\("[\d.]+"\)', 'AssemblyVersion("9.9.0.0")'); if ($t -eq $t2) { throw 'No version found' }; [IO.File]::WriteAllText("$feed\good\source\Broom.cs", $t2, $utf8)
& powershell -NoProfile -ExecutionPolicy Bypass -File "$feed\good\source\build.ps1" -Test
foreach ($x in @('crash', 'return 3;'), @('hang', 'System.Threading.Thread.Sleep(600000); return 0;')) {
    New-Item -ItemType Directory -Force "$feed\$($x[0])" | Out-Null; [IO.File]::WriteAllText("$feed\$($x[0])\a.cs", "[assembly: System.Reflection.AssemblyVersion(`"9.9.0.0`")] class A { static int Main() { $($x[1]) } }", $utf8)
    & $csc /nologo /target:winexe "/out:$feed\$($x[0])\Broom.exe" "$feed\$($x[0])\a.cs"
}
function New-Zip([string]$exe, [string]$inside = 'Broom/Broom.exe') {
    Remove-Item "$feed\www\Broom-9.9.zip" -ErrorAction Ignore; $z = [IO.Compression.ZipFile]::Open("$feed\www\Broom-9.9.zip", 'Create')
    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, $exe, $inside); $e = $z.CreateEntry('Broom/extra.txt'); $s = $e.Open(); $s.WriteByte(57); $s.Close(); $z.Dispose()
}
# The same names and layout as GitHub's own answer.
function Set-Release([string]$tag, [string]$hash = 'right') {
    $zip = "$feed\www\Broom-9.9.zip"; $a = @{ name = "Broom-$($tag.Substring(1)).zip"; size = $(if (Test-Path $zip) { (Get-Item $zip).Length } else { 5 }); browser_download_url = 'https://example.com/not-used' }
    if ($hash -eq 'right' -and (Test-Path $zip)) { $a.digest = 'sha256:' + (Get-FileHash $zip -Algorithm SHA256).Hash.ToLower() } elseif ($hash -eq 'wrong') { $a.digest = 'sha256:' + ('0' * 64) } elseif ($hash -eq 'none') { $a.digest = $null }
    $body = "Broom is a small app.`r`n`r`n**New in $($tag.Substring(1))**`r`n- A **made-up** change`r`n- Another one, with [a link](https://example.com)`r`n`r`nSome other text."
    [IO.File]::WriteAllText("$feed\www\latest", (ConvertTo-Json @{ tag_name = $tag; draft = $false; prerelease = $false; body = $body; assets = @($a) } -Depth 5), $utf8)
}
# The server also notes every question, so a silent one is seen too. "code.txt" makes it answer with an error.
$server = {
    param($port, $www, $log); $l = New-Object Net.HttpListener; $l.Prefixes.Add("http://localhost:$port/"); $l.Start()
    while ($true) {
        $c = $l.GetContext(); $n = $c.Request.Url.AbsolutePath.Trim('/'); [IO.File]::AppendAllText($log, "$n $($c.Request.UserAgent) headers: $($c.Request.Headers.AllKeys -join ',')`n")
        try {
            if (Test-Path "$www\code.txt") { $c.Response.StatusCode = [int](Get-Content "$www\code.txt") } elseif (Test-Path "$www\$n") {
                $b = [IO.File]::ReadAllBytes("$www\$n"); $c.Response.ContentLength64 = $b.Length
                if ((Test-Path "$www\cut.txt") -and $n -ne 'latest') { $c.Response.OutputStream.Write($b, 0, 1000); $c.Response.Abort(); continue }
                if ((Test-Path "$www\slow.txt") -and $n -ne 'latest') { for ($i = 0; $i -lt $b.Length; $i += 20000) { $c.Response.OutputStream.Write($b, $i, [Math]::Min(20000, $b.Length - $i)); Start-Sleep -Milliseconds 200 } } else { $c.Response.OutputStream.Write($b, 0, $b.Length) }
            } else { $c.Response.StatusCode = 404 }
            $c.Response.Close()
        } catch { }
    }
}
$job = Start-Job $server -ArgumentList $port, "$feed\www", "$feed\log.txt"; Start-Sleep -Seconds 3
function Wait-Until($what, [int]$seconds = 20) { for ($i = 0; $i -lt $seconds * 4; $i++) { if (& $what) { return $true }; Start-Sleep -Milliseconds 250 }; $false }
function Get-Mine { @(Get-Process Broom* -ErrorAction Ignore | Where-Object { try { -not $_.HasExited -and $_.MainModule.FileName -like "$dir\*" } catch { $false } }) }
function Get-Hash { (Get-FileHash "$dir\Broom.exe").Hash }
function Read-Log { if (Test-Path "$feed\log.txt") { @(Get-Content "$feed\log.txt") } else { @() } }
function Push-Check { Use-Tab 'TabSettings'; Push-Button (Find-Name 'Check for a new Broom') }
function Test-Kept([string]$n) { Test-That "${n}: this Broom is unchanged and nothing is left" ((Get-Hash) -eq $before -and -not (Test-Path "$dir\Broom-old.exe") -and -not (Test-Path "$dir\data\update")) }
function Try-Update([string]$n, [string]$say, [int]$seconds = 20) {
    Push-Check; $there = Wait-Until { (Find-Id 'SheetYes') -and (Read-Id 'SheetTitle') -eq 'Broom 9.9 is here' }; if (-not $there) { Test-That "$n (not offered: $(Read-Id 'Status'))" $false; return }
    Push-Button (Find-Id 'SheetYes'); [void](Wait-Until { (Read-Id 'SheetTitle') -eq "Broom wasn't updated" } $seconds); Test-That "${n}: $(Read-Id 'SheetText')" ((Read-Id 'SheetText') -match $say); if ($n -eq 'closes at once') { Save-View 'self-failed' }
    Push-Button (Find-Id 'SheetNo'); Test-Kept $n; Use-Tab 'TabHome'
}
$me = "$env:USERDOMAIN\$env:USERNAME"
try { foreach ($look in 'dark', 'light') {
    $dir = "$PSScriptRoot\$look"; "--- $look"; $before = Get-Hash; Remove-Item "$feed\log.txt", "$feed\www\*" -ErrorAction Ignore; [IO.File]::WriteAllText("$dir\update-from.txt", "http://localhost:$port/"); [IO.File]::WriteAllText("$dir\data\prefs.txt", "agreed=yes`nadmin=each")
    New-Zip "$feed\good\Broom.exe"; Set-Release 'v9.9'
    Open-Copy; Start-Sleep -Seconds 12; Test-That 'it asks nothing by itself' ((Read-Log).Count -eq 0)
    Use-Tab 'TabSettings'; (Find-Id 'SelfSwitch').SetFocus(); Start-Sleep -Milliseconds 400; Save-View 'self-settings'
    if ($look -eq 'dark') {
        foreach ($v in 'v2.0', 'v1.9.1', 'v1.9', 'v1.7', 'v1.8.2', 'nonsense') { Set-Release $v; Push-Check; [void](Wait-Until { (Read-Id 'Status') -match 'newest' }); Test-That "GitHub has ${v}: $(Read-Id 'Status')" ((Read-Id 'Status') -match 'newest'); Use-Tab 'TabHome' }
        # The page stays where it was. It jumped to the top in 1.9. The status line below makes 100% a little less.
        Use-Tab 'TabSettings'; $more = (Find-Id 'More').GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern); $more.SetScrollPercent(-1, 100); Start-Sleep -Milliseconds 400; $was = $more.Current.VerticalScrollPercent; Push-Button (Find-Name 'Check for a new Broom'); Start-Sleep -Seconds 3; $now = (Find-Id 'More').GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern).Current.VerticalScrollPercent
        Test-That "Settings stays where it was ($([int]$was) to $([int]$now))" ($was -gt 50 -and [Math]::Abs($was - $now) -lt 15); Use-Tab 'TabHome'
        foreach ($x in @('403', 'only some checks'), @('429', 'only some checks'), @('500', 'problem right now'), @('404', 'no version')) { [IO.File]::WriteAllText("$feed\www\code.txt", $x[0]); Push-Check; [void](Wait-Until { (Read-Id 'Status') -match $x[1] }); Test-That "error $($x[0]): $(Read-Id 'Status')" ((Read-Id 'Status') -match $x[1]); Use-Tab 'TabHome' }; Remove-Item "$feed\www\code.txt"
        [IO.File]::WriteAllText("$feed\www\latest", '<html>'); Push-Check; [void](Wait-Until { (Read-Id 'Status') -match 'understand' }); Test-That "a strange answer: $(Read-Id 'Status')" ((Read-Id 'Status') -match 'understand'); Use-Tab 'TabHome'
        [IO.File]::WriteAllText("$dir\update-from.txt", 'http://localhost:8199/'); Push-Check; [void](Wait-Until { (Read-Id 'Status') -match 'internet connection' }); Test-That "no connection: $(Read-Id 'Status')" ((Read-Id 'Status') -match 'internet connection'); [IO.File]::WriteAllText("$dir\update-from.txt", "http://localhost:$port/"); Use-Tab 'TabHome'
        # Once a version is found, the row keeps offering it, so each case starts Broom again.
        function Restart-Copy { if (-not $p.HasExited) { $p.Kill(); [void]$p.WaitForExit(5000) }; Open-Copy; Start-Sleep -Milliseconds 2500 }
        Set-Release 'v9.9' 'wrong'; Restart-Copy; Try-Update 'another checksum' 'damaged'
        Set-Release 'v9.9' 'none'; Restart-Copy; Try-Update 'no checksum' 'no checksum'
        Set-Release 'v9.9'; [IO.File]::WriteAllText("$feed\www\cut.txt", ''); Restart-Copy; Try-Update 'cut off' 'stopped|damaged'; Remove-Item "$feed\www\cut.txt"
        New-Zip "$PSScriptRoot\build\Broom.exe"; Set-Release 'v9.9'; Restart-Copy; Try-Update 'another version inside' "isn't the right version"
        New-Zip "$feed\good\Broom.exe" 'Broom/../../../outside.exe'; Set-Release 'v9.9'; Restart-Copy; Try-Update 'a path that leaves the folder' "isn't the right version"; Test-That 'nothing was written outside' (-not (Test-Path "$PSScriptRoot\outside.exe") -and -not (Test-Path "$dir\outside.exe"))
        New-Zip "$feed\good\Broom.exe"; Set-Release 'v9.9'; Restart-Copy; icacls $dir /deny "${me}:(WD)" | Out-Null; Try-Update 'a closed folder' "doesn't let Broom change its own folder"; icacls $dir /remove:d $me | Out-Null
        New-Zip "$feed\crash\Broom.exe"; Set-Release 'v9.9'; Restart-Copy; Try-Update 'closes at once' 'is back'
        New-Zip "$feed\hang\Broom.exe"; Set-Release 'v9.9'; Restart-Copy; Try-Update 'never opens' 'is back' 45; Test-That 'the one that hangs was closed' ((Get-Mine).Count -eq 1)
        New-Zip "$feed\good\Broom.exe"; Set-Release 'v9.9'; [IO.File]::WriteAllText("$feed\www\slow.txt", ''); Restart-Copy; Push-Check; [void](Wait-Until { Find-Id 'SheetYes' }); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 1500; Save-View 'self-loading'; Push-Button (Find-Id 'SheetNo'); [void](Wait-Until { (Read-Id 'Status') -match 'Stopped' }); Test-That "Stop: $(Read-Id 'Status')" ((Read-Id 'Status') -match 'Stopped'); Start-Sleep -Milliseconds 500; Test-Kept 'Stop'; Remove-Item "$feed\www\slow.txt"
        $p.Kill(); [void]$p.WaitForExit(5000); Open-Copy; Start-Sleep -Milliseconds 2500
    } else {
        # By itself, once a day, after a yes.
        (Find-Id 'SelfSwitch').GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Toggle(); Start-Sleep -Milliseconds 500; Save-View 'self-ask'; Push-Button (Find-Id 'SheetNo'); Test-That 'Cancel leaves it off' ((Find-Id 'SelfSwitch').GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern).Current.ToggleState -eq 'Off' -and (Read-Log).Count -eq 0)
        [IO.File]::WriteAllText("$dir\data\prefs.txt", "agreed=yes`r`nadmin=each`r`nselfcheck=on"); $p.Kill(); [void]$p.WaitForExit(5000); Open-Copy; $offered = Wait-Until { (Read-Id 'Status') -match '9\.9 is ready' }; Test-That "by itself: $(Read-Id 'Status')" $offered; Save-View 'self-offer'; Test-That 'only one question' ((Read-Log).Count -eq 1)
        $p.Kill(); [void]$p.WaitForExit(5000); Open-Copy; Start-Sleep -Seconds 8; Test-That 'not again on the same day' ((Read-Log).Count -eq 1)
    }
    # The full update.
    [IO.File]::WriteAllText("$dir\data\ram.txt", 'kept'); $prefs = [IO.File]::ReadAllText("$dir\data\prefs.txt"); $lookAt = [IO.File]::ReadAllText("$dir\data\look.txt"); $first = $p
    Push-Check; [void](Wait-Until { Find-Id 'SheetYes' }); Save-View 'self-news'; $news = Read-Id 'SheetText'; Test-That "it says what's new: $($news.Replace("`n", ' / '))" ($news -match 'A made-up change' -and $news -match 'a link' -and $news -notmatch '\*\*|example|other text')
    Push-Button (Find-Id 'SheetYes'); $gone = Wait-Until { $first.HasExited } 40; Test-That 'the old window closed' $gone
    $now = @(Get-Mine); Test-That 'one Broom runs, from the same place' ($now.Count -eq 1 -and $now[0].MainModule.FileName -eq "$dir\Broom.exe"); Test-That "it is $((Get-Item "$dir\Broom.exe").VersionInfo.FileVersion)" ((Get-Item "$dir\Broom.exe").VersionInfo.FileVersion -eq '9.9.0.0')
    if ($now.Count) { $script:p = $now[0]; Find-Window; [void](Wait-Until { (Read-Id 'Status') -match 'now version 9\.9' }); Test-That "the new one says: $(Read-Id 'Status')" ((Read-Id 'Status') -match 'now version 9\.9'); Save-View 'self-updated' }
    Test-That 'settings and history are still there' ([IO.File]::ReadAllText("$dir\data\prefs.txt").Contains($prefs.Trim()) -and [IO.File]::ReadAllText("$dir\data\look.txt") -eq $lookAt -and [IO.File]::ReadAllText("$dir\data\ram.txt") -match 'kept'); Test-That 'the other files came along' (Test-Path "$dir\extra.txt")
    Test-That 'nothing is left behind' (Wait-Until { -not (Test-Path "$dir\Broom-old.exe") -and -not (Test-Path "$dir\data\update") } 15)
    Start-Process "$dir\Broom.exe"; Start-Sleep -Seconds 4; Test-That 'a second start still brings the open one to the front' ((Get-Mine).Count -eq 1)
    Test-That "it sends nothing about the device: $((Read-Log)[-1])" (-not (Read-Log | Where-Object { $_ -notmatch ' Broom headers: (Connection|Host|User-Agent|,)+$' }))
    Get-Mine | ForEach-Object { $_.Kill(); [void]$_.WaitForExit(5000) }; Copy-Item "$PSScriptRoot\build\Broom.exe" "$dir\Broom.exe" -Force
    # An update that was cut off by a power cut is tidied up at the next start.
    [IO.File]::WriteAllText("$dir\Broom-old.exe", 'x'); New-Item -ItemType Directory -Force "$dir\data\update\Broom" | Out-Null; Open-Copy; Test-That 'the next start tidies up' (Wait-Until { -not (Test-Path "$dir\Broom-old.exe") -and -not (Test-Path "$dir\data\update") } 15)
    if ($look -eq 'dark') {
        # The real GitHub, with a copy that says it is 1.6.
        $p.Kill(); [void]$p.WaitForExit(5000); Remove-Item "$dir\update-from.txt"; Open-Copy; Start-Sleep -Milliseconds 2500; Push-Check; $ok = Wait-Until { (Read-Id 'Status') -match 'newest' -or (Find-Id 'SheetYes') } 30; Test-That "real GitHub, this version: $(Read-Id 'Status')" ($ok -and -not (Find-Id 'SheetYes'))
        [IO.File]::WriteAllText("$dir\version.txt", '1.6'); $p.Kill(); [void]$p.WaitForExit(5000); Open-Copy; Start-Sleep -Milliseconds 2500; Push-Check; $ok = Wait-Until { Find-Id 'SheetYes' } 30; Test-That "real GitHub, for 1.6: $(Read-Id 'SheetTitle')" $ok; Save-View 'self-real'
        if ($ok) {
            # 1.7 can't say that it opened, so there the old one must come back. That also tests the real download. From 1.9 on it's a full update.
            $old17 = (Read-Id 'SheetTitle') -match '1\.7 '; $first = $p; Push-Button (Find-Id 'SheetYes'); [void](Wait-Until { try { $first.HasExited -or (Read-Id 'SheetTitle') -eq "Broom wasn't updated" } catch { $false } } 90) # its window can close while it's being read
            if ($old17) { Test-That "real download: $(Read-Id 'SheetText')" ((Read-Id 'SheetText') -match 'is back'); Test-That 'the old one is back' ((Get-Hash) -eq $before) } else { Test-That 'real update' ($first.HasExited -and (Get-Mine).Count -eq 1) }
        }
    }
    Get-Mine | ForEach-Object { $_.Kill(); [void]$_.WaitForExit(5000) }
} } finally {
    $job | Remove-Job -Force
    foreach ($look in 'dark', 'light') { $dir = "$PSScriptRoot\$look"; icacls $dir /remove:d $me | Out-Null; Get-Mine | ForEach-Object { $_.Kill(); [void]$_.WaitForExit(5000) }; Copy-Item "$PSScriptRoot\build\Broom.exe" "$dir\Broom.exe" -Force; Remove-Item "$dir\update-from.txt", "$dir\version.txt", "$dir\extra.txt", "$dir\Broom-old.exe", "$dir\data\ram.txt" -ErrorAction Ignore; [IO.File]::WriteAllText("$dir\data\prefs.txt", "agreed=yes`nadmin=each") }
    Remove-Item $feed -Recurse -Force -ErrorAction Ignore
}
