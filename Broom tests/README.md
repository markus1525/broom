# Broom tests

Scripts that open a test copy of Broom, press its buttons and check what happens. Windows only.

The `Broom` folder has to sit next to this one, because `prepare.ps1` builds the test copies from `Broom\source`.

## How to run

1. Run `prepare.ps1` first. It builds two test copies here, `dark` and `light`, with made-up files. No window opens
2. Run a test. A window opens on the screen and takes over for up to a minute, so not during a call

| Script | What it checks | Copy |
|---|---|---|
| `clicks.ps1` | Going back, whole-row clicks, search words. Uses the real mouse | dark |
| `startup-undo.ps1` | Smallest window, Undo, Bigger text | dark |
| `scan-and-tick.ps1` | Scan, Tick the safe ones, last check on Home | light |
| `resize-and-cancel.ps1 dark 1100` | Resizing, cancelling a check. The number is the width to try | either |
| `cancel-and-pages.ps1` | Moving between pages while a check runs | light |
| `scroll-and-tips.ps1` | One window only, tooltips, smooth scrolling | dark |
| `search-and-clean.ps1` | Search, See files, a real cleaning of the made-up files | dark |
| `updates-and-ram.ps1` | App updates and RAM this week, with a made-up answer from winget | light |
| `asus-and-nvidia.ps1` | Which apps are protected, and the tips for each PC maker. Opens no window | dark |
| `ram-task.ps1` | The Windows task for RAM this week. Uses the test name "Broom test RAM notes" | dark |
| `first-start.ps1` | The question on the first start: a no, a yes, the questions for Windows after it, a later start with a permission missing, and taking it back | both |
| `older-open.ps1` | Starting Broom while 1.7 is open. Downloads 1.7 from the public releases | both |
| `safety.ps1` | The safety check with made-up startup apps, and the virus scan with a pretend scanner: no internet, a crash, stop, results. No real virus is in it | both |
| `big-files.ps1` | Big files over 100 MB, 1 GB and 10 GB, with files just under and over each size. Long lists show the rest, and Health lists every app | both |
| `self-update.ps1` | Broom updating itself: a full update to a made-up 9.9, and every way it can fail. A small web server on the same machine plays GitHub | both |
| `permissions.ps1` | Steps that need a yes in Windows, a closed folder, notifications that are off, and a folder Broom can't save in. The answer of Windows is made up | both |
| `both-looks.ps1` | Home, the health check, Power or Battery, Health and the file pages, as a desktop and as a pretended laptop | both |
| `pictures-dark.ps1`, `pictures-light.ps1` | Takes a picture of every page | both |

`common.ps1` holds the shared helpers. `join.ps1` puts pictures side by side.

## The report

`Broom.exe --report "C:\some folder\report.txt"` writes what Broom would do for every app and startup entry. It changes nothing. Like everything else it refuses before the yes of the first start, writes only that in the file, and ends with exit code 5. A test that needs it earlier adds `--agreed` at the end. That counts as the permission for that one report and isn't kept.

## Be careful

- The **Recycle Bin row is the real one**, also in a test copy. Never tick it in a test
- Don't make fake uninstallers. Bitdefender blocked a test build while such tests were running
- If two test windows are open, put them side by side. A covered window gives a black picture
- `clicks.ps1` looks for the text "Broom 2.0". Change it for a new version

## State on 26 Dec 2026, version 2.0

Every script passed on GitHub's Windows Server 2022 and 2025. The real build also got the real ClamAV there with winget and its virus list, and scanned about 50 files in 2 to 4 minutes.

- **Not tested there:** Windows' own question for an administrator (those computers never show it), a removal or an update through the helper, and the list of other antivirus apps, which Windows Server doesn't have
- **On a real PC:** a desktop with Windows 10. A No and a Yes to Windows' question, closing a program that runs as administrator, and the list of running apps

## State on 24 Dec 2026, version 1.9

Run on GitHub's own Windows computers (Windows Server 2022 and 2025, the families of Windows 10 and 11) with made-up apps that are only on those computers.

- **Passed on both:** every script above, and the warnings, startup and running tools with made-up apps
- **Looked at:** every page in dark and light, bigger text, and the laptop look. The laptop was only pretended, because those computers have no battery
- **Only tested by name:** the tools of Dell, Lenovo, Acer, MSI, AMD, Intel and the other makers. None of the real apps was installed
- **Not tested:** a real rename of the device, removing a real app, Windows' own question for an administrator (those computers never show it, so there only the step behind it and a made-up No were tested), the smooth scrolling in `scroll-and-tips` (Windows Server has animations off)
- **On a real PC:** a desktop with Windows 10. The first-start question, This Device, Account, Power, the pages that find files, a full update with `self-update.ps1`, and turning a startup app off and on through Windows' question for an administrator
