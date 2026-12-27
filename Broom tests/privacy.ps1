# Browser extensions, and the apps that may use the camera, microphone and screen: made-up browsers and a made-up list of Windows. Run prepare.ps1 first.
$t0 = Get-Date; . "$PSScriptRoot\common.ps1"
function Test-That([string]$n, $ok) { "$(if ($ok) { 'pass' } else { 'FAIL' })  $n" }
function Wait-Until($what, [int]$seconds = 30) { for ($i = 0; $i -lt $seconds * 4; $i++) { if (& $what) { return $true }; Start-Sleep -Milliseconds 250 }; $false }
function Scroll-More([double]$to) { $s = (Find-Id 'More').GetCurrentPattern([Windows.Automation.ScrollPattern]::Pattern); if ($s.Current.VerticallyScrollable) { $s.SetScrollPercent(-1, $to); Start-Sleep -Milliseconds 400 } }
function Read-Texts { @($root.FindAll($TS::Descendants, (New-Object Windows.Automation.PropertyCondition ($A::ControlTypeProperty, [Windows.Automation.ControlType]::Text))) | ForEach-Object { $_.Current.Name }) }
# The line below a title.
function Read-Below([string]$title) { $l = Read-Texts; $i = [array]::IndexOf($l, $title); if ($i -ge 0) { $l[$i + 1] } else { '(not shown)' } }
$utf8 = New-Object Text.UTF8Encoding $false
function Write-Made([string]$path, [string]$text) { New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null; [IO.File]::WriteAllText($path, $text, $utf8) }

"--- the rules, without a window"
$b = [Reflection.Assembly]::LoadFrom("$PSScriptRoot\dark\Broom.exe"); $ext = $b.GetType('Extensions')
foreach ($x in @(
    @('', '', 'Asks for nothing special'), @('', '<all_urls>', 'Can read and change every website'), @('', 'https://*/*', 'Can read and change every website'), @('', '*://*.com/*', 'Can read and change every website'), @('tabs', '*://*/*', 'Can read and change every website'),
    @('', 'https://*.a.example/* https://a.example/b* https://www.a.example/', 'Can read and change a.example'), @('cookies', 'https://a.example/* https://b.example/* https://c.example/* https://d.example/*', 'Can read and change a.example, b.example and 2 more. Sees cookies'),
    @('cookies storage', '', 'Asks for nothing special'), @('tabs', '', 'Sees which pages are open'), @('history bookmarks clipboardRead', '', 'Sees your history, bookmarks and what you copy'), @('', 'chrome://favicon/ file:///*', 'Asks for nothing special'),
    @('debugger nativeMessaging', '', 'Can control the whole browser. Talks to an app on this device'))) {
    $got = $ext.GetMethod('Can').Invoke($null, @([string[]]@($x[0].Split(' ')), [string[]]@($x[1].Split(' ')))); Test-That "[$($x[0])] [$($x[1])]: $got" ($got -eq $x[2])
}

"--- this machine's own browsers and list, with the real build"
$real = [Reflection.Assembly]::LoadFrom("$(Split-Path $PSScriptRoot)\Broom\Broom.exe"); $tell = [Action[double]] { }
foreach ($x in @($real.GetType('Extensions').GetMethod('Look').Invoke($null, @($tell))) + @($real.GetType('Uses').GetMethod('Look').Invoke($null, @([Activator]::CreateInstance([Collections.Generic.List``1].MakeGenericType($real.GetType('AppItem'))), $tell)))) { "  $($x.Level) $($x.Part) | $($x.Title) | $($x.Note)" }

$key = 'Software\Broom test'; $cu = [Microsoft.Win32.Registry]::CurrentUser
foreach ($look in 'dark', 'light') {
    $dir = "$PSScriptRoot\$look"; $made = "$dir\test-files"; "--- $look"; [IO.File]::WriteAllText("$dir\data\prefs.txt", "agreed=yes`nadmin=each")
    $chrome = "$made\Local\Google\Chrome\User Data"; $fox = "$made\Roaming\Mozilla\Firefox"
    try {
        $s = @{}; $all = @{ api = @('storage'); explicit_host = @('<all_urls>'); scriptable_host = @() }; $web = 'https://clients2.google.com/service/update2/crx'
        function Add-Made([string]$id, [hashtable]$v, [bool]$there = $true) { if (-not $v.path) { $v.path = "$id\1.0_0" }; $s[$id] = $v; if ($there) { New-Item -ItemType Directory -Force "$chrome\Default\Extensions\$id\1.0_0" | Out-Null } }
        Add-Made 'aa' @{ location = 1; from_webstore = $true; disable_reasons = @(); active_permissions = $all; manifest = @{ name = '__MSG_appName__'; default_locale = 'de'; update_url = $web } }
        Write-Made "$chrome\Default\Extensions\aa\1.0_0\_locales\de\messages.json" '{"appname":{"message":"Quiet Blocker"}}'
        Add-Made 'bb' @{ location = 1; from_webstore = $true; disable_reasons = 1; active_permissions = @{ api = @('history'); explicit_host = @() }; manifest = @{ name = 'Old Notes'; update_url = $web } }
        Add-Made 'cc' @{ location = 1; from_webstore = $true; disable_reasons = @(); blacklist_state = 1; active_permissions = $all; manifest = @{ name = 'Free Coupons'; update_url = $web } }
        New-Item -ItemType Directory -Force "$made\my tool" | Out-Null; Write-Made "$made\my tool\manifest.json" '{"name":"My Tool","manifest_version":3,"permissions":["tabs","https://one.example/*"],"content_scripts":[{"matches":["https://two.example/*"]}]}'
        Add-Made 'dd' @{ location = 4; path = "$made\my tool" } $false
        Add-Made 'ee' @{ location = 1; from_webstore = $false; disable_reasons = @(); active_permissions = @{ api = @(); explicit_host = @() }; manifest = @{ name = 'Side Door' } }
        Add-Made 'ff' @{ location = 9; from_webstore = $true; active_permissions = $all; manifest = @{ name = 'School Rules'; update_url = $web } }
        Add-Made 'gg' @{ location = 5; path = 'C:\Windows'; manifest = @{ name = 'Part of Chrome' } } $false; Add-Made 'hh' @{ location = 1; from_webstore = $true; manifest = @{ name = 'Removed one'; update_url = $web } } $false; Add-Made 'ii' @{ location = 1; from_webstore = $true; manifest = @{ name = 'A Theme'; theme = @{ x = 1 }; update_url = $web } }; Add-Made 'jj' @{ disable_reasons = @(1) }
        foreach ($i in 1..24) { Add-Made "x$i" @{ location = 1; from_webstore = $true; active_permissions = @{ api = @(); explicit_host = @("https://site$i.example/*") }; manifest = @{ name = "Helper $i"; update_url = $web } } }
        Write-Made "$chrome\Default\Secure Preferences" (ConvertTo-Json @{ extensions = @{ settings = $s } } -Depth 9); Write-Made "$chrome\Default\Preferences" '{"extensions":{"settings":{"aa":{"location":5}}}}'
        New-Item -ItemType Directory -Force "$chrome\Profile 1\Extensions\aa\1.0_0" | Out-Null; Write-Made "$chrome\Profile 1\Secure Preferences" (ConvertTo-Json @{ extensions = @{ settings = @{ aa = $s.aa } } } -Depth 9)
        Write-Made "$made\Local\BraveSoftware\Brave-Browser\User Data\Default\Secure Preferences" '{ broken'
        Write-Made "$fox\Profiles\x.default\extensions.json" '{"addons":[{"id":"a@b","type":"extension","location":"app-profile","active":true,"signedState":2,"blocklistState":0,"defaultLocale":{"name":"Fox Reader"},"userPermissions":{"permissions":["bookmarks"],"origins":["https://read.example/*"]}},{"id":"c@d","type":"extension","location":"app-profile","active":true,"signedState":0,"defaultLocale":{"name":"Unknown Fox"},"userPermissions":null},{"id":"e@f","type":"extension","location":"app-builtin","active":true,"defaultLocale":{"name":"Part of Firefox"}}]}'
        Open-Copy; Start-Sleep -Milliseconds 2000; Test-That 'Home has both tiles' ((Find-Name 'Browser extensions') -and (Find-Name 'Camera and microphone')); Use-Tab 'TabSafety'; Save-View 'p-empty'
        Push-Button (Find-Name 'Look at browser extensions'); Test-That "it asks first: $(Read-Id 'SheetTitle')" ((Read-Id 'SheetTitle') -eq 'Look at your browser extensions?'); Save-View 'p-ask'; Push-Button (Find-Id 'SheetYes'); [void](Wait-Until { (Read-Id 'Status') -match '^Broom (found|couldn)' })
        Test-That "status: $(Read-Id 'Status')" ((Read-Id 'Status') -eq 'Broom found 32 extensions. 5 need a look.'); Save-View 'p-ext'; Show-All; $texts = Read-Texts
        Test-That "Chrome in one line: $($texts | Where-Object { $_ -match ' on, ' })" ($texts -contains '28 on, 2 off'); Test-That "and what that means: $(Read-Below '28 on, 2 off')" ((Read-Below '28 on, 2 off') -match '^2 of them can read every website')
        foreach ($x in @('Free Coupons', '^Off\. Your browser calls it harmful and blocked it\. Remove it there\. Can read and change every website$'), @('My Tool', '^It comes from a folder on this device.*Can read and change one\.example and two\.example\. Sees which pages are open$'), @('Side Door', "^It isn't from the browser's store\. Asks for nothing special$"), @('School Rules', '^A rule put it there'), @('Quiet Blocker', '^Can read and change every website\. In 2 profiles$'), @('Unknown Fox', "^Mozilla didn't check it"), @('Fox Reader', '^Can read and change read\.example\. Sees bookmarks$')) { Test-That "$($x[0]): $(Read-Below $x[0])" ((Read-Below $x[0]) -match $x[1]) }
        Test-That 'the worst comes first' ([array]::IndexOf($texts, 'Free Coupons') -lt [array]::IndexOf($texts, 'My Tool') -and [array]::IndexOf($texts, 'My Tool') -lt [array]::IndexOf($texts, 'Quiet Blocker'))
        Test-That 'parts of the browser, themes and removed ones are left out' (-not ($texts -match 'Part of|A Theme|Removed one')); Test-That "a list that can't be read isn't called empty" ($texts -contains "Broom couldn't read its list"); Test-That 'Edge has none' ($texts -contains 'No extensions')
        Test-That 'a button opens the browser' (Find-Name 'Open the extensions of Chrome'); Test-That 'not all at once' ($texts -notcontains 'Old Notes'); Push-Button (Find-Name 'Show more: Chrome'); $texts = Read-Texts; Test-That "Show more: $(Read-Below 'Old Notes')" ((Read-Below 'Old Notes') -eq 'Off. Sees your history'); Scroll-More 50; Save-View 'p-ext2'; Scroll-More 0

        "camera, microphone and screen"
        $gone = 'C:#Nowhere#gone.exe'; $note = "$env:SystemRoot\System32\notepad.exe".Replace('\', '#'); $odd = "$env:PUBLIC\broom made up.exe"; [IO.File]::WriteAllText($odd, 'x'); $day = (Get-Date '2026-12-03 12:00').ToFileTimeUtc()
        foreach ($x in @('webcam', 'Allow', 0, 0), @('webcam\Made.PhotoBooth_abc', 'Allow', $day, $day), @('webcam\Made.Chat_abc', 'Deny', 0, 0), @('webcam\Made.Never_abc', 'Prompt', 0, 0), @('webcam\NonPackaged', 'Allow', 0, 0), @("webcam\NonPackaged\$note", '', $day, 0), @("webcam\NonPackaged\$gone", '', $day, $day), @("webcam\NonPackaged\$($odd.Replace('\', '#'))", '', $day, $day), @('microphone', 'Deny', 0, 0), @('microphone\Made.Chat_abc', 'Allow', 0, 0)) {
            $k = $cu.CreateSubKey("$key\ConsentStore\$($x[0])"); if ($x[1]) { $k.SetValue('Value', $x[1]) }; if ($x[0] -match '\\.+(_abc|\.exe)$') { $k.SetValue('LastUsedTimeStart', [long]$x[2], 'QWord'); $k.SetValue('LastUsedTimeStop', [long]$x[3], 'QWord') }; $k.Close()
        }
        function Start-Uses { Use-Tab 'TabHome'; Push-Button (Find-Name 'Camera and microphone'); Push-Button (Find-Id 'SheetYes'); Start-Sleep -Milliseconds 1500; [void](Wait-Until { (Read-Id 'Status') -match '^(Here is|Broom couldn)' }); Show-All }
        Start-Uses; Test-That "status: $(Read-Id 'Status')" ((Read-Id 'Status') -match '^Here is.* 1 needs a look\.$'); Save-View 'p-uses'; $texts = Read-Texts
        Test-That "camera: $(Read-Below '4 apps may use the camera')" ((Read-Below '4 apps may use the camera') -match '^Not allowed: Chat\. Windows lists a desktop app only after'); Test-That 'an app that never asked is left out' (-not ($texts -match 'Never'))
        foreach ($x in @('Photo Booth', '^Last used on 3 Dec 2026$'), @('gone', '^Last used on 3 Dec 2026\. Its program is gone$'), @('Notepad', '^In use now$'), @('broom made up', 'It runs from a folder where nothing should start from$'), @("It's off for every app", '^Windows lists'), @('Windows keeps no list for the screen here', '^Any app you open')) { Test-That "$($x[0]): $(Read-Below $x[0])" ((Read-Below $x[0]) -match $x[1]) }
        Test-That 'the newest look is on top' ([array]::IndexOf($texts, 'Camera') -lt [array]::IndexOf($texts, 'Chrome')); Test-That 'it leads to Windows'' settings' ((Find-Name 'Open in Windows: Camera') -and (Find-Name 'Open in Windows: Microphone'))
        $k = $cu.CreateSubKey("$key\ConsentStore\webcam\NonPackaged"); $k.SetValue('Value', 'Deny'); $k.Close(); $k = $cu.CreateSubKey("$key\ConsentStore\graphicsCaptureProgrammatic"); $k.SetValue('Value', 'Allow'); $k.Close(); Start-Uses; $texts = Read-Texts
        Test-That "desktop apps off: $(Read-Below '1 app may use the camera')" ((Read-Below '1 app may use the camera') -match '^Not allowed: .*Notepad'); Test-That "screen, on Windows 11: $(Read-Below 'No app has asked for the screen yet')" ((Read-Below 'No app has asked for the screen yet') -match '^Older ways')
        if ($look -eq 'dark') { Use-Tab 'TabHome'; (Find-Id 'HomeSearch').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue('webcam'); Start-Sleep -Milliseconds 500; Test-That 'the search knows "webcam"' (Find-Name 'Camera and microphone'); Save-View 'p-find' }
    } finally { if ($p -and -not $p.HasExited) { $p.Kill(); [void]$p.WaitForExit(5000) }; $cu.DeleteSubKeyTree($key, $false); Remove-Item "$env:PUBLIC\broom made up.exe", $chrome, "$made\my tool", "$made\Roaming", "$made\Local\BraveSoftware\Brave-Browser\User Data\Default\Secure Preferences" -Recurse -Force -ErrorAction Ignore }
}
"took $([int]((Get-Date) - $t0).TotalSeconds) s"
