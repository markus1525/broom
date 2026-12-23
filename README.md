# Broom

A small, free laptop care app for Windows 11. Developed by Markus with love. The look is based on Microsoft PC Manager.

![Broom's Home page in dark mode](Pictures/dark/home.png)

| Health check, dark | Health check, light |
|---|---|
| ![Health check in dark mode](Pictures/dark/check.png) | ![Health check in light mode](Pictures/light/check.png) |

| | |
|---|---|
| Version | 1.7 |
| Works on | Windows 11. It doesn't run on a Mac |
| Size | About 2 MB, nothing to install |
| Internet | Only used by the App updates page |
| Account, ads, tracking | None |

## Start it

1. Download this repository (Code > Download ZIP) and unpack it
2. Keep `Broom.exe` and `Quicksand.otf` from the `Broom` folder together, in a folder of your own
3. Open `Broom.exe`

Broom makes a `data` folder next to itself for its settings and history. That folder is personal, so don't share it.

Broom was first made for an HP laptop, so some tips mention HP Support Assistant.

## What's in this repository

| Folder or file | What it is |
|---|---|
| `Broom` | Version 1.7: the app, its font and the source code |
| `Broom tests` | Test scripts. Read their `README.md` first |
| `Older versions` | 1.1 to 1.6, each with its source code |
| `Pictures` | How 1.7 looks, dark and light |
| `checksums.txt` | To check that every file was copied well |

## Pages

| Page | What it's for |
|---|---|
| Home | Health check, search, and a tile for every tool |
| Storage | Clean temporary files, and find your own files to clear |
| Apps | See, sort and remove apps |
| Startup | Choose which apps open with Windows |
| Health | RAM, processor, heat, storage and battery |
| History | What was removed, and which leftovers went or stayed |
| This PC | Facts about the laptop. The serial number is hidden until you press Show |
| Notices | What the daily look found |
| Account | The Windows account. Broom has no account of its own |
| Settings | Light mode, animations, bigger text, daily look, shortcuts, About |

## Home

- **Start health check** looks at the parts of the laptop and marks what needs a look. Choose a marked part to see what helps
- **Last check:** Home shows when the last check was and how it ended
- **Search:** type a tool, a setting or an app, such as "slow", "duplicate" or "zoom"
- **How is it doing?** Storage, Speed, Heat or a loud fan, Battery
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

### Cleaning

| Row | What goes | What it means for you |
|---|---|---|
| Temporary files | Only files older than 7 days | Nothing you saved is lost. Apps make new ones |
| Crash reports | Old reports from apps that crashed | Nothing changes |
| Chrome, Edge and Brave cache | Saved pieces of websites | Websites may open slower the first time. Passwords, history and cookies stay |
| Recycle Bin | Everything in it | Can't be undone |

1. Scan. This only looks
2. Press **See files** to see exactly what would go. **Open full list** shows every file in Notepad
3. Tick rows yourself, or press **Tick the safe ones**. That ticks everything except the Recycle Bin and browsers that are open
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
| Big files | Files over 100 MB, the biggest first |
| Empty folders | Only tidying, it frees almost no space |
| Storage use | One picture of what fills the storage |

Files that are only in the cloud, such as online-only OneDrive files, are skipped. Hidden folders are skipped too.

## Apps

- Every installed app with its icon, company and size. RAM and processor use show for apps that are running
- Sort by name, size, RAM, processor or company
- **Removing an app:** Broom starts the app's own uninstaller, then looks for leftover folders and registry entries. You choose which ones go. Folders go to the Recycle Bin, and registry entries are saved in `data\backups` first
- **Better to keep:** some apps can only be removed after a clear warning. These are Bitdefender, HP tools, drivers (Intel, Realtek and others), parts of Windows, parts other apps need (such as .NET and Visual C++), and everyday apps such as Chrome, Zoom, Canva, Claude, OneDrive, Google Drive and Office

### App companies

Windows apps can carry a digital signature, a seal that shows which company made them. Broom reads it on the laptop and doesn't go online for it.

| Result | Meaning |
|---|---|
| Confirmed | The company name is real. It doesn't promise that the app is good |
| Unknown | No proof of the name. Common for small free apps |
| Suspicious | Something doesn't add up: a famous name without its seal, a file changed after it was signed, a seal Windows doesn't trust, or an app that runs from the temporary folder |

### App updates

Shows apps with a newer version, with the old and new number side by side. It uses winget, Windows' own app installer, and needs the internet. Nothing updates until you press Update on one app. HP apps and drivers have no Update button, because HP Support Assistant takes care of them.

## Startup

- Apps you can turn off come first, then the ones Broom leaves alone, then the ones that are off
- After a change, an **Undo** button shows at the bottom
- Turning an app off doesn't remove it. It just doesn't open by itself any more
- Protection, HP tools and drivers have no switch

## Health

- **RAM and processor:** which apps use the most right now
- **Close** is the same as clicking an app's X, so the app can still ask you to save
- **End** is for apps with no window. It stops them right away, and anything unsaved is lost
- **Heat:** whether Windows noted slowdowns from heat in the last 14 days
- **Battery health:** how much the battery holds compared to new, noted once a month. A few percent under 100% is common for a new battery. Ask HP if it falls below 80% in the first year
- **RAM this week:** the biggest apps over 7 days. Off until you turn it on. Windows then starts Broom for a moment every 30 minutes, and turning it off removes that task
- **Quiet mode:** uses less power, so the laptop stays cooler, but apps run a bit slower. "Back to Balanced" turns it off

## Reminders

| Reminder | What it does | At first |
|---|---|---|
| Look once a day | At about 19:00 Broom looks for new apps, new startup apps, less than 10% free storage, and more than 1 GB of temporary files. It only notifies when there's something new | Off |
| Weekly reminder | When you open Broom and a week has passed, it offers to look for things to clean | Off |
| RAM this week | Notes RAM use every 30 minutes | Off |

None of them cleans anything without asking.

## Settings and shortcuts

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

## Rules it follows

- A notice before every check or cleaning says what will change
- Nothing is ticked for you. You pick
- Your own files only go to the Recycle Bin, and one of each set of copies always stays
- Temporary files, caches and crash reports are deleted right away, so look at **See files** first if you're not sure
- It never deletes browser passwords, history or cookies. For history, it opens the browser and you choose there
- Nothing about the laptop is sent anywhere
- No fan control, RAM booster or temperature reading, because Windows has no reliable way to do those

## Colours

- Lavender is the main colour: buttons, bars, menu and switches
- Green means fine, yellow means be careful, red means a real problem. These three are only used for results

## How it's built

- C# and WPF on .NET Framework 4.8, which is already part of Windows 11
- Built with the compiler that comes with Windows, so nothing has to be downloaded
- Font: Quicksand by Andrew Paglinawan
- It runs without administrator rights. Windows asks when an uninstaller needs them

Build it again (PowerShell on Windows, in this folder, with Broom closed):

```powershell
powershell -ExecutionPolicy Bypass -File "Broom\source\build.ps1"
```

Adding `-Test` makes a copy for testing that only sees made-up files in a `test-files` folder. Copy `source` to another folder first, because the build replaces the `Broom.exe` next to it. The Recycle Bin row is the real one even in a test copy.

| File in `source` | What's in it |
|---|---|
| `Broom.xaml` | The window, styles and dark colours |
| `Broom.cs` | The main window, app list, removing apps and leftovers |
| `Home.cs`, `Tiles.cs`, `Find.cs` | Home, the health check, cleaning, the tiles, search |
| `Files.cs`, `Tidy.cs`, `Bin.cs` | Finding your own files, their pages, moving to the Recycle Bin |
| `Health.cs`, `RamLog.cs` | Health and Startup pages, RAM this week |
| `Makers.cs`, `Updates.cs` | App companies, app updates |
| `Notices.cs`, `Pages.cs` | Notifications and the daily look, the smaller pages |
| `Extras.cs`, `Glide.cs`, `Scene.cs` | Light colours and helpers, smooth scrolling, the health check picture |
| `build.ps1`, `art` | The build script, the pictures |

### Go back to an older version

1. Close Broom
2. Open `Older versions\Broom-1.6`
3. Copy its `Broom.exe` over the one you use
4. Keep the `data` folder, so settings and history stay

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

## Good to know

- Broom isn't signed, so Windows or your antivirus may warn about it. Don't turn your protection off for it. You can read the source and build it yourself
- An app can close while it updates, so don't update during a call
- Some apps aren't in winget's list, such as Bitdefender. They update by themselves or in the Microsoft Store

## Not tested yet

- [ ] Removing a real app
- [ ] Updating a real app from the App updates page
- [ ] A notification showing on screen
- [ ] Scrolling and tapping with a finger
- [ ] Undo with a real startup app (it worked with a made-up one)
- [ ] The back button of a mouse
- [ ] The "Open Recycle Bin" button after moving real files

## Changing Broom

1. Copy `source` to a new folder and change it there
2. Raise the version number: `AssemblyVersion` and "New in this version" on the About page
3. Run `Broom tests\prepare.ps1` and the tests. It takes its source from the `Broom` folder next to it
4. Build without `-Test`
5. Keep the old version as a spare, then replace `Broom.exe` and `source`. Keep `data`

### Good to know about the code

- C# 5 only, because it's built with the compiler that comes with Windows. No `$"..."` strings, no `?.`
- A new `.cs` file has to be added to the last line of `build.ps1`
- Colours have names in `Broom.xaml` (dark) and `Extras.cs` (light). Use the names, never a fixed colour, or light mode breaks
- Text sizes: 12, 14, 16, 20 and 24
- Save files as UTF-8 without BOM

## Rules for the design

- Short, plain words. Small descriptions under labels
- Microsoft PC Manager is the example for the look
- Lavender is the main colour. Green is fine, yellow is be careful, red is a real problem, and only for results
- Home tiles name a part, such as "Battery", never a problem the laptop may not have
- Rows that explain something look different from rows you can use
- An app icon in every list, and a progress % for every task

## Rules for safety

- A notice before every check or cleaning says what it affects
- Nothing is ticked for the user
- Never delete browser passwords, history or cookies
- The user's own files only go to the Recycle Bin, and one of each set of copies always stays
- Keep the warning before removing drivers, HP tools, Bitdefender, parts of Windows and everyday apps
- Never turn the antivirus off or add an exception for Broom. If it flags Broom, stop and find out why

## Font

Quicksand, copyright 2011 Andrew Paglinawan, under the [SIL Open Font License 1.1](https://scripts.sil.org/OFL).
