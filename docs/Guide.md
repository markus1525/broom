# Broom guide

What every page and button in Broom does. This guide is about the Windows version. The [Mac version](../Broom%20for%20Mac/README.md) has the same pages. New here? Start with the [README](../README.md).

## Pages

| Page | What it's for |
|---|---|
| Home | Health check, search, and a tile for every tool |
| Storage | Clean temporary files, and find your own files to clear |
| Apps | See, sort and remove apps |
| Startup | Choose which apps open with Windows |
| Health | RAM, processor, heat, storage and battery |
| Safety | Safety check, virus scan, scan of one file, weak spots, Wi-Fi, browser extensions, camera and microphone, tracker help |
| History | What was removed, and which leftovers went or stayed |
| This Device | The real details of your device: name, model or main board, processor, RAM, graphics, drives, Windows. The serial number is hidden until you press Show |
| Notices | What the daily look found |
| Account | The Windows account and the details of your device. Broom has no account of its own |
| Settings | The style, light mode, animations, bigger text, daily look, shortcuts, About |

## Two styles

**Classic** has cards and a menu at the side. It's the default, and every page below is described as it is there. **House** has the same functions in five rooms. You choose at the first start, and any time in Settings, under Appearance. It changes right away. Your settings, history and results stay.

In House:

- A light goes on in a room where something needs you. Click a room once to see more at the right, and again to go in
- **Storage** has a box for each tool. A bigger box takes more space. **Startup** has a block for each app. Click one to put it to sleep. **Apps** are on shelves, a bigger picture takes more space. **Health** and **Safety** have a board with parts to click
- **Check everything**, at the top, looks into every room. The cat shows where Broom is. It only looks
- The book at the top is the diary, with History and Notices. The gear has Settings, This Device, Account and About
- What you can click shows a border when the pointer is on it. A thicker one shows what is chosen, and the keyboard has its own. Pictures and icons have a tooltip

## First start

Broom asks for permission before it reads anything. The screen says what Broom reads and what it can change. "Not now" explains what doesn't work without it, and Broom closes. The report for testers (`--report`), the daily look and the RAM notes refuse too until then. A yes is remembered. It can be taken back in Settings, under "Your permission". Health and Startup don't ask again after that.

Right after the yes comes one page, **Allow all**. It asks for everything Windows lets an app ask for:

1. Administrator. Windows shows its own question. One Yes covers every step that needs it until you close Broom
2. Notifications. A test one appears. If they are off in Windows, Broom opens the setting, because only you can turn them on
3. Your folders, only if Windows' protection against ransomware is on and doesn't know Broom yet. Broom says where to allow it and never turns the protection off

**Ask me each time** keeps Windows' question for each step. A no is kept, and Broom still works. Someone who agreed in an older version sees this page once. Settings has the switch "One yes for administrator steps".

### Why not one yes forever

Later, Broom opens without a question, and Windows asks once when you first do such a step. An app could keep the yes for good with a task of Windows. But then every program on the device could start that task and use the rights too, to remove or install apps without a question. So the yes ends when Broom closes.

How it works: the yes starts a small helper without a window. Only the open Broom can talk to it, it only does the steps in the table below, and it ends with Broom.

## When Windows asks

Broom's window never runs as administrator. These steps need Windows' permission:

| Step | What Windows asks |
|---|---|
| Removing or updating some apps, and clearing what they leave behind | Administrator |
| Turning a startup app on or off that starts for everyone on the device | Administrator |
| Closing or ending a program that runs as administrator | Administrator |
| Getting the virus scanner | Administrator |
| Reminders and "a long task is done" | Notifications, asked on the first start |
| Moving your own files while the protection against ransomware is on | Allow Broom in Windows Security |

At a later start Broom asks first if a permission is missing: Windows got a No the last time, notifications are off in Windows, or a protected folder doesn't know Broom. If nothing is missing, it opens without a question.

If you choose No, that step isn't done and Broom says so. If Windows keeps a folder closed, Broom says how many were left out. If Broom can't save in its own folder, it says so on the first start.

## New versions of Broom

Settings has **Check for updates**. Broom asks GitHub for the newest version, and only when you press the button. **Check by itself** does it once a day when you open Broom. It's off until you turn it on.

If there's a newer version, Broom shows what's new. After you press **Update** it:

1. downloads the file from the releases of `github.com/markus1525/broom`
2. compares its SHA-256 with the one GitHub shows. This finds a damaged download. It can't show whether someone took over the GitHub account
3. keeps the old version, starts the new one, and closes when the new window is there
4. brings the old version back if the new one doesn't open

Your settings and history stay. GitHub sees your internet address, like any website you visit. The maker of Broom gets nothing. Versions before 1.9 don't have this button, so they need one last update by hand.

## One Broom at a time

A second start of the same copy brings the open one to the front. If a Broom from another folder is open, such as an older version, 1.9 says which one and waits until you close it. It never closes it itself. Versions before 1.9 don't know this, so an old one opened after 1.9 still opens beside it.

## Names

The device name, account name and account picture are read from Windows each time a page opens, and again when you come back to Broom's window. Broom keeps no copy. A new device name counts after a restart, so until then Broom shows it as "after a restart".

## Without a battery

On a desktop, Battery is called Power. It says there is no battery, and shows the power mode and sleep settings. The pictures show a monitor and a power supply. Laptops look the same as before.

## Home

- **Start health check** looks at the parts of your device and marks what needs a look. Choose a marked part to see what helps
- **Last check:** Home shows when the last check was and how it ended
- **Search:** type a tool, a setting or an app, such as "slow", "duplicate" or "zoom"
- **How is it doing?** Storage, Speed, Heat or a loud fan, Battery (or Power without a battery)
- **Free up space:** Temporary files, Storage use, Downloads, Duplicate files, Screenshots, Similar photos, Big files, Empty folders, Browser history
- **Your apps:** Remove an app, App companies, App updates, Startup apps
- **Health and upkeep:** What's running, RAM this week, Quiet mode, Weekly reminder

### When a result changes colour

| Part | Green (fine) | Yellow (be careful) | Red (real problem) |
|---|---|---|---|
| RAM in use | Under 85% | 85% or more | 95% or more, or an app isn't responding |
| Free storage | 15% or more | Under 15% | Under 5% |
| Battery health | 60% or more | 40 to 59% | Under 40% |

## Storage

The page starts with one bar. **Show what fills it** adds up apps, videos, photos, documents, other files and the Recycle Bin. A click on one of them shows its files, the 300 biggest.

### Cleaning

| Row | What goes | What it means for you |
|---|---|---|
| Temporary files | Only files older than 7 days | Nothing you saved is lost. Apps make new ones |
| Crash reports | Old reports from apps that crashed | Nothing changes |
| Chrome, Edge and Brave cache | Saved pieces of websites | Websites may open slower the first time. Passwords, history and cookies stay |
| Recycle Bin | Everything in it | Can't be undone |

1. Scan. This only looks
2. Press **See files** to see exactly what would go. **Open full list** shows every file in Notepad
3. What is safe to clean is ticked already, but not the Recycle Bin and browsers that are open. Take a tick away to keep something
4. Broom shows a notice, then cleans after you say yes

Files that appear after the scan are left alone. A browser has to be closed before its cache can be cleaned.

### Your own files

These tools look in Documents, Desktop, Pictures, Music, Videos and Downloads. What you tick goes to the Recycle Bin.

| Tool | What it finds |
|---|---|
| Downloads | Installers over a week old, zip files that are already unpacked, things not changed for 3 months, then everything else |
| Duplicate files | Exact copies, even with different names. It compares the whole content. One always stays |
| Screenshots | Small pictures, oldest first |
| Similar photos | Photos that look almost the same, such as five of one pose. Broom can be wrong here, so look closely. One always stays |
| Big files | Files over 100 MB, 1 GB or 10 GB, the biggest first. You choose the size on the page |
| Empty folders | Only tidying, it frees almost no space |
| Storage use | One picture of what fills the storage |

Files that are only in the cloud, such as online-only OneDrive files, are skipped. Hidden folders are skipped too. Duplicate files, Screenshots, Similar photos and Empty folders leave out projects that Git looks after, because a project needs every file. Without Git, Broom can only guess from the files next to it, such as scripts, a readme or program parts. Those files are still listed, but last and with a warning, and no button ticks them. Long lists show the first part, and **Show more** shows the rest.

## Apps

- Every installed app with its icon, company and size. RAM and processor use show for apps that are running
- Sort by name, size, RAM, processor or company
- **Removing an app:** Broom starts the app's own uninstaller, then looks for leftover folders and registry entries. You choose which ones go. Folders go to the Recycle Bin, and registry entries are saved in `data\backups` first
- **Better to keep:** some apps can only be removed after a clear warning. These are virus scanners (such as Bitdefender), the tools of PC makers (HP, ASUS, Dell, Lenovo, Acer, MSI, Gigabyte, ASRock, Samsung, Razer, Huawei, Honor, LG, Dynabook, Fujitsu and VAIO), NVIDIA, AMD and Intel graphics apps, cooling apps (such as Corsair iCUE, FanControl and MSI Afterburner), drivers (Intel, Realtek and others), parts of Windows, parts other apps need (such as .NET and Visual C++), and everyday apps such as Chrome, Zoom, Canva, Claude, OneDrive, Google Drive and Office

### App companies

Windows apps can carry a digital signature, a seal that shows which company made them. Broom reads it on your device and doesn't go online for it.

| Result | Meaning |
|---|---|
| Confirmed | The company name is real. It doesn't promise that the app is good |
| Unknown | No proof of the name. Common for small free apps |
| Suspicious | Something doesn't add up: a famous name without its seal, a file changed after it was signed, a seal Windows doesn't trust, or an app that runs from the temporary folder |

### App updates

Shows apps with a newer version, with the old and new number side by side. It uses winget, Windows' own app installer, and needs the internet. Nothing updates until you press Update on one app. Tools of PC makers, graphics and cooling apps and drivers have no Update button, because their own apps take care of them.

## Startup

- Apps that belong together are one group, such as chat apps or game shops. Each group says what happens if you turn it off, and has one switch. Open a group for the single apps
- What Broom leaves alone is one line at the end
- After a change, an **Undo** button shows at the bottom
- Turning an app off doesn't remove it. It just doesn't open by itself any more
- Protection, tools of PC makers, graphics and cooling tools and drivers have no switch

## Health

- **RAM and processor:** every app that runs, the biggest first. Scroll down to see them all
- **Close** is the same as clicking an app's X, so the app can still ask you to save
- **End** is for apps with no window. It stops them right away, and anything unsaved is lost
- **Heat:** whether Windows noted slowdowns from heat in the last 14 days
- **Battery health:** how much the battery holds compared to new, noted once a month. A few percent under 100% is common for a new battery. Ask the maker if it falls below 80% in the first year
- **RAM this week:** the biggest apps over 7 days. Off until you turn it on. Windows then starts Broom for a moment every 30 minutes, and turning it off removes that task
- **Quiet mode:** uses less power, so the device stays cooler, but apps run a bit slower. "Back to Balanced" turns it off

## Safety

Broom only looks when you ask. It doesn't watch in the background and doesn't replace an antivirus.

### Safety check

It only looks. Nothing is changed, and nothing leaves the device. It also looks at weak spots, the Wi-Fi, browser extensions, camera and microphone in one go. Each thing that needs a look is a card, the most important first, and a button opens the right page of Windows. What looks fine is one line that opens.

| Part | Red | Yellow | Grey, only information |
|---|---|---|---|
| Windows' protection | No virus protection is on, or new apps aren't checked by SmartScreen | Old virus list, updates paused, files not locked with BitLocker, firewall off, Secure Boot or Core isolation off | |
| What starts by itself | It downloads something and runs it, hides what it runs, or runs from Temp, Downloads or the Public folder. Or its file was changed after its company signed it | The same, but turned off | Its program is gone, or it doesn't say who made it |
| Internet settings | A well-known website is sent somewhere else in the file "hosts" | A proxy is on, or work or school manages the device | Other websites in "hosts" |

With Bitdefender or another antivirus on, Defender is off. That's fine and shows green. A part that Windows only shows to an administrator is left out.

### Virus scan

- It uses **ClamAV**, a free scanner by Cisco with an open list of known viruses. Broom asks before it gets it with winget, about 220 MB. Windows asks for an administrator. You can remove it under Apps
- The list of viruses is about 110 MB. Broom gets the newest one at most once a day, only when you scan
- It looks at programs, installers, zip files and documents up to 100 MB in Downloads, Desktop and Documents, the main program of each app, and what starts by itself. docx, xlsx and pptx are left out, because they can't hold a program
- Files that are only in the cloud are skipped, and so is what programming tools make by themselves
- Your own files can go to the Recycle Bin, one by one. For a virus in an app, Broom offers to remove the app
- It uses 1 to 3 GB of RAM meanwhile. You can stop it any time
- ClamAV can be wrong. Let your antivirus look at the file too before you remove an app
- If ClamAV fails, Broom says so. It never calls that clean

### Scan one file

Drop a file on Broom's window or icon, or press **Choose a file**. Microsoft Defender or ClamAV looks inside it before you open it. Broom never says that a file is safe, only that nothing was found.

### Weak spots

Unsafe settings, missing updates, and old apps in one list. Newer versions come from winget, which doesn't know every app. On Windows 10 it also says if extended updates have arrived on the device.

### Wi-Fi check

Says how the network you're on is protected: red for WEP, yellow for no password or the first WPA, green for WPA2 and WPA3. Newer versions of Windows 11 count this as location and may ask you once. Broom doesn't read where you are. It can't see how good the password is.

### Browser extensions, camera and microphone

What each extension can read and change, and which apps may use the camera, the microphone and the screen. Broom only looks, and a button leads you to the right place.

### Tracker help

Lists your browsers with the privacy setting to look for. Chrome, Edge and similar browsers don't let another app open their settings, so Broom copies the address. If a new tab opens, press Ctrl+V and Enter there.

## Reminders

| Reminder | What it does | At first |
|---|---|---|
| Look once a day | At about 19:00 Broom looks for new apps, new startup apps, less than 10% free storage, and more than 1 GB of temporary files. It only notifies when there's something new | Off |
| Weekly reminder | When you open Broom and a week has passed, it offers to look for things to clean | Off |
| Weekly safety reminder | When you open Broom and a week has passed, it offers the safety check. The switch is on the page Safety | Off |
| RAM this week | Notes RAM use every 30 minutes | Off |

None of them cleans anything without asking.

## Settings and shortcuts

- **Style:** Classic or House
- **Light mode:** dark is the default
- **Bigger text:** everything 15% bigger, buttons too
- **Animations:** can be turned off

| Key | What it does |
|---|---|
| Ctrl + F | Search |
| Enter | Open the first search result |
| F5 | Refresh the page |
| Esc, Alt + Left, or the back button of a mouse | Go back |

You can click anywhere on a row to open it, not only on its button.

## Go back to an older version

1. Close Broom
2. Download `Broom-1.7.zip` from [the 1.7 release](https://github.com/markus1525/broom/releases/tag/v1.7), unzip it and take its `Broom.exe`
3. Copy it over the one you use
4. Keep the `data` folder, so your settings and history stay

## Versions

| Version | Date | What changed |
|---|---|---|
| 1.0 | 19 Dec 2026 | First version: remove apps and their leftovers |
| 1.1 | 19 Dec 2026 | Laptop health tab |
| 1.2 | 20 Dec 2026 | Home tab, app icons, notices, progress bars, RAM and processor sorting, credit |
| 1.3 | 20 Dec 2026 | Downloads, copies, photos, screenshots, empty folders, startup switches, battery check |
| 1.4 | 20 Dec 2026 | PC Manager look, health check picture, short text, app companies, daily look |
| 1.4 | 21 Dec 2026 | Lavender colours, green, yellow and red only for results |
| 1.5 | 23 Dec 2026 | Smooth scrolling, opening animation, End button for background apps, bug fixes |
| 1.6 | 23 Dec 2026 | See the exact files before cleaning, app updates, RAM this week, search on Home |
| 1.7 | 23 Dec 2026 | Whole rows can be clicked, Undo for startup, Bigger text, Tick the safe ones, last check on Home, clearer names |
| 1.8 | 24 Dec 2026 | ASUS, NVIDIA and cooling apps are protected, tips fit desktops, proper startup names, more Windows 10 apps can be removed. Not released by itself, it is part of 1.9 |
| 1.9 | 24 Dec 2026 | For Windows 10 and 11 laptops and desktops of any maker. Asks for permission on the first start, "This Device" and Account show the real details, Power instead of Battery without one, tools of 16 PC makers protected. Windows asks for permission where a step needs it, Big files over 1 GB and 10 GB, and Broom can update itself |
| 2.0 | 26 Dec 2026 | The new page Safety, with a safety check and a virus scan with ClamAV. One page asks for all permissions, and one yes in Windows counts until Broom closes. Broom asks at the start if a permission is missing. Every running app is in the list on Health, and long file lists have Show more. Files of projects are left out or marked |
| 2.4 | 27 Dec 2026 | The style House next to Classic. Safety got one status on top, weak spots, a Wi-Fi check, tracker help, scan of one file, browser extensions, camera and microphone, and a weekly reminder. The first version for the Mac, 1.6. The versions 2.1 to 2.3 are part of it |
| 2.5 | 27 Dec 2026 | Storage, Startup and Safety look new in Classic: one bar, groups with one switch, and cards. The cat in House is alive in every room, and House is easier to read. The two pictures to choose the style are in Settings too. What is safe to clean is ticked after a scan. For the Mac it's version 1.7 |
