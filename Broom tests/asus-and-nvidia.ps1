# Checks which apps Broom protects, and that the tips fit the maker of the device. Opens no window and changes nothing.
# Run prepare.ps1 first. "-Exe" tests another Broom.exe.
param([string]$Exe = "$PSScriptRoot\dark\Broom.exe")
$bad = 0
function Test-Same([string]$n, $is, $want) { if ($is -eq $want) { "pass  $n" } else { $script:bad++; "FAIL  $n : '$is', expected '$want'" } }
$all = [Reflection.Assembly]::LoadFrom((Resolve-Path $Exe).Path)
$catalog = $all.GetType('Catalog'); $probe = $all.GetType('Probe'); $pc = $all.GetType('ThisPc'); $updates = $all.GetType('Updates')
$hidden = [Reflection.BindingFlags]'NonPublic,Static'
$made = 'Made for this device'; $part = 'Sound, screen or driver'; $cool = 'Runs the cooling'

# name, publisher, Store package, expected reason
foreach ($x in @(
    @('ARMOURY CRATE Service', 'ASUSTeK COMPUTER INC.', '', $made), @('Armoury Crate', '', 'B9ECED6F.ArmouryCrate', $made), @('MyASUS', '', 'B9ECED6F.ASUSPCAssistant', $made),
    @('ROG Live Service', 'ASUSTeK COMPUTER INC.', '', $made), @('AURA Service', '', '', $made), @('ASUS Framework Service', 'ASUSTeK COMPUTER INC.', '', $made), @('ASUS Smart Display Driver', 'ASUS', '', $made),
    @('ASUS GPU TweakII', 'ASUSTek COMPUTER INC.', '', $made), @('Asus Sonic Suite Plugins', 'ASUSTeKcomputer.Inc', '', $made), @('SonicRadarSetup', 'ASUSTeKcomputer.Inc', '', $made), @('NahimicSettingsConfigurator', 'ASUSTeKcomputer.Inc', '', $made),
    @('AURA lighting effect add-on x64', 'ASUS', '', $made), @('AURA Creator', '', 'B9ECED6F.AURACreator', $made), @('NVIDIA FrameView SDK 1.5.11504.36206172', 'NVIDIA Corporation', '', $part), @('NVIDIA HD Audio Driver 1.4.5.7', 'NVIDIA Corporation', '', $part), @('NVIDIA PhysX System Software 9.23.1019', 'NVIDIA Corporation', '', $part),
    @('Corsair iCUE5 Software', 'Corsair', '', $cool), @('Corsair USBXp Drivers v3.3.0.15 for iCUE 5', 'Corsair Memory', '', $cool), @('FanControl', 'Remi Mercier Software Inc.', '', $cool), @('PawnIO', 'namazso', '', $cool), @('Corsairs Legacy', 'Mauris', '', ''),
    @('HP Support Assistant', 'HP Inc.', '', $made), @('NVIDIA App 11.0.5', 'NVIDIA Corporation', '', $part), @('NVIDIA Graphics Driver 591.00', 'NVIDIA Corporation', '', $part), @('NVIDIA Control Panel', '', 'NVIDIACorp.NVIDIAControlPanel', $part),
    @('SVLoadSense', 'SAVITECH', '', $made), @('Savitech Player', 'SAVITECH', '', ''),
    @('Bitdefender Total Security', 'Bitdefender', '', 'Protects the device'), @('McAfee', 'McAfee, LLC', '', 'Protects the device'), @('ESET Security', 'ESET, spol. s r.o.', '', 'Protects the device'), @('Resetter', 'Reset Ltd', '', ''),
    @('Dell SupportAssist', 'Dell Inc.', '', $made), @('Alienware Command Center', '', 'DellInc.AlienwareCommandCenter', $made), @('Lenovo Vantage', '', 'E046963F.LenovoCompanion', $made), @('Lenovo System Update', 'Lenovo', '', $made),
    @('PredatorSense', 'Acer Incorporated', '', $made), @('Acer Care Center', 'Acer Incorporated', '', $made), @('MSI Center', '', '9426MICRO-STARINTERNATION.MSICenter', $made), @('Dragon Center', 'Micro-Star International Co., Ltd.', '', $made),
    @('Gigabyte Control Center', 'GIGABYTE', '', $made), @('Samsung Update', '', 'SAMSUNGELECTRONICSCO.LTD.SamsungUpdate', $made), @('Razer Synapse', 'Razer Inc.', '', $made), @('LG Control Center', 'LG Electronics Inc.', '', $made),
    @('MSI Afterburner 4.6.6', 'MSI Co., LTD', '', $cool), @('RivaTuner Statistics Server 7.3.7', 'Unwinder', '', $cool), @('NZXT CAM', 'NZXT, Inc.', '', $cool),
    @('AMD Software', 'Advanced Micro Devices, Inc.', '', $part), @('AMD Radeon Software', '', 'AdvancedMicroDevicesInc-2.AMDRadeonSoftware', $part), @('Intel Graphics Command Center', '', 'AppUp.IntelGraphicsExperience', $part), @('Intel Arc Control', 'Intel Corporation', '', $part),
    @('Macerator', 'Macer', '', ''), @('Samsung Notes', '', 'SAMSUNGELECTRONICSCoLtd.SamsungNotes', ''), @('MSI Package Tool', 'Example', '', ''), @('Medal of Honor', 'Electronic Arts', '', ''),
    @('Skype', 'Skype', 'Microsoft.SkypeApp', ''),
    @('Solitaire & Casual Games', 'Microsoft Corporation', 'Microsoft.MicrosoftSolitaireCollection', ''),
    @('Paint 3D', 'Microsoft Corporation', 'Microsoft.MSPaint', ''),
    @('Print 3D', 'Microsoft Corporation', 'Microsoft.Print3D', ''),
    @('3D Viewer', 'Microsoft Corporation', 'Microsoft.Microsoft3DViewer', ''),
    @('Mixed Reality Portal', 'Microsoft Corporation', 'Microsoft.MixedReality.Portal', ''),
    @('Mobile Plans', 'Microsoft Corporation', 'Microsoft.OneConnect', ''),
    @('OneNote for Windows 10', 'Microsoft Corporation', 'Microsoft.Office.OneNote', ''),
    @('Xbox Console Companion', 'Microsoft Corporation', 'Microsoft.XboxApp', ''),
    @('Tips', 'Microsoft Corporation', 'Microsoft.Getstarted', ''),
    @('Films & TV', 'Microsoft Corporation', 'Microsoft.ZuneVideo', ''),
    @('Microsoft Store', 'Microsoft Corporation', 'Microsoft.WindowsStore', 'Part of Windows'), @('Photos', 'Microsoft Corporation', 'Microsoft.Windows.Photos', 'Part of Windows'),
    @('Pegasus Mail', 'David Harris', '', ''), @('Discord', 'Discord Inc.', '', ''), @('Aurora', 'Aurora', '', ''), @('VLC media player', 'VideoLAN', '', '')
)) { Test-Same "app: $($x[0])" ($catalog.GetMethod('LockReason').Invoke($null, [object[]]@($x[0], $x[1], $x[2]))) $x[3] }

# running program, expected group, expected lock
$id = 9000000
foreach ($x in @(
    @('C:\Program Files\ASUS\Armoury Crate Service\ArmouryCrate.Service.exe', 'ASUS tools', 'Needed'), @('C:\Program Files (x86)\LightingService\LightingService.exe', 'ASUS tools', 'Needed'),
    @('C:\Program Files\WindowsApps\B9ECED6F.ArmouryCrate_6.5.7.0_x64__qmba6cd70vzyy\ArmouryCrate.exe', 'ASUS tools', 'Needed'), @('C:\Program Files\NVIDIA Corporation\NVIDIA App\CEF\NVIDIA App.exe', 'NVIDIA tools', 'Needed'),
    @('C:\Program Files\ASUSTeKcomputer.Inc\SS2\UserInterface\SS2UILauncher.exe', 'ASUS tools', 'Needed'), @('C:\Program Files (x86)\SAVITECH\SVLoadSense\SVLoadSense.exe', 'ASUS tools', 'Needed'), @('C:\Program Files\Corsair\Corsair iCUE5 Software\iCUE.exe', 'Cooling tools', 'Needed'), @('C:\Program Files (x86)\FanControl\FanControl.exe', 'Cooling tools', 'Needed'),
    @('C:\Program Files\HP\Tool\tool.exe', 'HP tools', 'Needed'), @('C:\Users\ASUS\AppData\Local\Discord\Discord.exe', 'Discord', ''), @('C:\Users\nvidia\AppData\Local\Discord\Discord.exe', 'Discord', '')
)) { $r = $probe.GetMethod('Identify', $hidden).Invoke($null, [object[]]@($x[0], [IO.Path]::GetFileNameWithoutExtension($x[0]), $id)); Test-Same "running: $($x[0])" ($r -join '|') ($x[1] + '|' + $x[2]) }

$noUser = $catalog.GetMethod('NoUser')
foreach ($x in @(@('C:\Users\ASUS\AppData\Local\Discord\Update.exe', ''), @('C:\Program Files (x86)\ASUS\ArmouryDevice\asus_framework.exe', $made), @('C:\Program Files\ASUSTeKcomputer.Inc\SS2\UserInterface\SS2UILauncher.exe', $made), @('C:\Program Files (x86)\SAVITECH\SVLoadSense\SVLoadSense.exe', $made), @('C:\Program Files\Corsair\Corsair iCUE5 Software\iCUE Launcher.exe', $cool), @('C:\Program Files\NVIDIA Corporation\NvContainer\nvcontainer.exe', $part))) {
    Test-Same "startup: $($x[0])" ($catalog.GetMethod('LockReason').Invoke($null, [object[]]@('Program', $noUser.Invoke($null, [object[]]@($x[0])), ''))) $x[1]
}

# Windows' own tools that only run something else, and names a maker forgot to fill in
$sys = "$env:windir\System32"
foreach ($x in @(@("$sys\rundll32.exe", "$sys\shell32.dll,Test", "$sys\shell32.dll"), @("$sys\rundll32.exe", 'shell32.dll,Test', "$sys\shell32.dll"), @('powershell.exe', '-enc AAAA', ''), @("$sys\cmd.exe", '/c "C:\not-there\a.cmd"', ''), @('C:\Games\rundll32.exe', "$sys\shell32.dll,Test", 'C:\Games\rundll32.exe'))) {
    Test-Same "really runs: $($x[0]) $($x[1])" ($catalog.GetMethod('Runs').Invoke($null, [object[]]@($x[0], $x[1]))) $x[2]
}
foreach ($x in @(@('TODO: <File description>', ''), @('<Company>', ''), @(' Todoist ', 'Todoist'), @('Todo Backup', 'Todo Backup'), @('Microsoft OneDrive', 'Microsoft OneDrive'))) { Test-Same "name: '$($x[0])'" ($catalog.GetMethod('Named').Invoke($null, [object[]]@($x[0]))) $x[1] }

foreach ($x in @(@('ASUSTeK COMPUTER INC.', 'ASUS'), @('ASUS', 'ASUS'), @('HP', 'HP'), @('Hewlett-Packard', 'HP'), @('LENOVO', 'Lenovo'), @('Dell Inc.', 'Dell'), @('Alienware', 'Dell'), @('Micro-Star International Co., Ltd.', 'MSI'), @('Acer', 'Acer'), @('SAMSUNG ELECTRONICS CO., LTD.', 'Samsung'), @('System manufacturer', ''), @('', ''))) { Test-Same "maker: '$($x[0])'" ($pc.GetMethod('Known').Invoke($null, [object[]]@($x[0]))) $x[1] }

# What the device is called: maker, model, version, maker of the main board, main board
foreach ($x in @(
    @('System manufacturer', 'System Product Name', 'System Version', 'ASUSTeK COMPUTER INC.', 'EXAMPLE BOARD Z1', 'ASUS EXAMPLE BOARD Z1'), @('To be filled by O.E.M.', 'To be filled by O.E.M.', '', 'Micro-Star International Co., Ltd.', 'EXAMPLE (MS-0000)', 'MSI EXAMPLE (MS-0000)'),
    @('ASUS', 'All Series', '', 'ASUSTeK COMPUTER INC.', 'EXAMPLE-A', 'ASUS EXAMPLE-A'), @('Default string', 'Default string', 'Default string', 'Default string', 'Default string', ''), @('', '', '', '', '', ''),
    @('HP', 'HP Example 14', '', 'HP', '0000', 'HP Example 14'), @('LENOVO', '00AB', 'ThinkPad Example Gen 1', 'LENOVO', '00AB', 'Lenovo ThinkPad Example Gen 1'), @('LENOVO', '00AB', 'None', 'LENOVO', '00AB', 'Lenovo 00AB'), @('Dell Inc.', 'Example 15', '', 'Dell Inc.', '000', 'Dell Example 15'), @('Example Devices Co., Ltd.', 'One', '', '', '', 'Example Devices One')
)) { Test-Same "device: '$($x[0])' '$($x[1])'" ($pc.GetMethod('Model').Invoke($null, [object[]]$x[0..4])) $x[5] }

# Every tip and update note, for each maker. HP may only be named on an HP PC, or for an HP app.
$b = [Activator]::CreateInstance($all.GetType('BatteryInfo')); $b.Design = 60000; $b.Full = 50000
$list = [IO.File]::ReadAllText("$PSScriptRoot\winget.txt")
foreach ($maker in 'ASUS', 'HP', 'Dell', 'Lenovo', 'Acer', 'MSI', '') {
    $pc.GetField('Maker').SetValue($null, $maker); $pc.GetField('Desktop').SetValue($null, $true)
    $still = @($pc.GetMethod('HeatTip').Invoke($null, $null), $pc.GetMethod('AirTip').Invoke($null, $null)); "--- desktop, '$maker'"; $still
    Test-Same "no laptop advice on a desktop" ([bool]($still -match 'charger|pillow|HP Support')) $false
    $pc.GetField('Desktop').SetValue($null, $false)
    $tips = @($pc.GetMethod('HeatTip').Invoke($null, $null), $pc.GetMethod('AirTip').Invoke($null, $null)) + (50, 70, 90 | ForEach-Object { $all.GetType('Battery').GetMethod('Explain').Invoke($null, [object[]]@($b, [double]$_)) })
    "--- tips for '$maker'"; $tips
    Test-Same "HP named in tips on '$maker'" ([bool]($tips -cmatch '\bHP\b')) ($maker -eq 'HP')
    $u = $updates.GetMethod('Read').Invoke($null, [object[]]@($list))
    Test-Same "update note for Armoury Crate" (($u | Where-Object { $_.Id -eq 'Asus.ArmouryCrate' }).Lock) 'Armoury Crate or MyASUS takes care of this one'
    Test-Same "update note for the NVIDIA app" (($u | Where-Object { $_.Id -eq 'Nvidia.App' }).Lock) 'Leave it to the NVIDIA app'
    Test-Same "update note for FanControl" (($u | Where-Object { $_.Id -eq 'Rem0o.FanControl' }).Lock) 'It runs the cooling. Update it in the app itself'
    Test-Same "update note for HP" (($u | Where-Object { $_.Id -eq 'HP.ConnectionOptimizer' }).Lock) 'HP Support Assistant takes care of this one'
}
if ($bad) { "$bad FAILED"; exit 1 } else { 'all passed' }
