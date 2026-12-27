# Changing Broom

This page is about Broom for Windows. For the Mac version, see [its own page](Broom%20for%20Mac/README.md).

You need Windows 10 or 11. Broom uses WPF, so it can't be built or run on a Mac or Linux.

## How it's built

- C# and WPF on .NET Framework 4.8, which is already part of Windows 10 (1903 or newer) and 11
- Built with the compiler that comes with Windows, so nothing has to be downloaded
- Fonts: Quicksand by Andrew Paglinawan, and Caprasimo for the titles in House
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
| `Safe.cs`, `Privacy.cs`, `One.cs`, `Weak.cs` | Safety: the check and ClamAV, extensions and camera, one file, weak spots with Wi-Fi and trackers |
| `Classic.cs` | Storage, Startup and Safety as they look in Classic |
| `House.cs`, `Rooms.cs` | The style House: the drawings, and the rooms with their panels |
| `Once.cs` | One yes for the steps that need an administrator |
| `Notices.cs`, `Pages.cs` | Notifications and the daily look, the smaller pages |
| `Welcome.cs` | The question on the first start |
| `SelfUpdate.cs` | New versions of Broom itself. Its first lines say how a release must look |
| `Extras.cs`, `Glide.cs`, `Scene.cs` | Light colours and helpers, smooth scrolling, the health check picture |
| `build.ps1`, `art` | The build script, the pictures |

## Steps for a new version

1. Copy `source` to a new folder and change it there
2. Raise the version number: `AssemblyVersion` and "New in this version" on the About page
3. Run `Broom tests\prepare.ps1` and the tests. It takes its source from the `Broom` folder next to it
4. Build without `-Test`
5. Keep the old version as a spare, then replace `Broom.exe` and `source`. Keep `data`

## Good to know about the code

- C# 5 only, because it's built with the compiler that comes with Windows. No `$"..."` strings, no `?.`
- A new `.cs` file has to be added to the last line of `build.ps1`
- Colours have names in `Broom.xaml` (dark) and `Extras.cs` (light). Use the names, never a fixed colour, or light mode breaks
- Text sizes: 12, 14, 16, 20 and 24
- Save files as UTF-8 without BOM

## Rules for the design

- Short, plain words. Small descriptions under labels
- Two styles with the same functions and words: Classic, with Microsoft PC Manager as the example, and House. A new function has to work in both
- Lavender is the main colour. Green is fine, yellow is be careful, red is a real problem, and only for results
- Home tiles name a part, such as "Battery", never a problem the device may not have
- Rows that explain something look different from rows you can use
- An app icon in every list, and a progress % for every task

## Rules for safety

- Nothing is read before the user agrees on the first start (`Welcome.cs`). If Broom starts reading or changing something new, add it to that text and to the README
- A notice before every check or cleaning says what it affects
- The user's own files are never ticked for them. Old files that are safe to clean are ticked after a scan, but never the Recycle Bin
- Never delete browser passwords, history or cookies
- The user's own files only go to the Recycle Bin, and one of each set of copies always stays
- Keep the warning before removing drivers, tools of PC makers, graphics and cooling apps, virus scanners, parts of Windows and everyday apps
- Never turn the antivirus off or add an exception for Broom. If it flags Broom, stop and find out why

## Not tested yet

- [ ] Removing a real app
- [ ] Version 2.5 on a real PC, above all the style House. It was tested on Windows Server 2022 and 2025
- [ ] Any version since 2.0 on a laptop, and on Windows 11
- [ ] Broom for Mac on a Mac with an Intel chip
- [ ] The virus scan on a real device. It worked with the real ClamAV on Windows Server
- [ ] The safety check with another antivirus than Microsoft Defender
- [ ] Cleaning real files, and ending a real app
- [ ] The message that an older Broom is still open
- [ ] The real tools of Dell, Lenovo, Acer, MSI, Samsung, AMD, Intel and the other makers. Only their names were tested
- [ ] Renaming a real device while Broom is open
- [ ] Updating a real app from the App updates page
- [ ] A notification showing on screen
- [ ] Scrolling and tapping with a finger
- [ ] Undo with a real startup app (it worked with a made-up one)
- [ ] The back button of a mouse
- [ ] The "Open Recycle Bin" button after moving real files

## Before you share something

Broom's `data` folder and new screenshots can show which apps are on your device. Look through them before you upload anything.
