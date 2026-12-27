# Broom tests

Scripts that open a test copy of Broom, press its buttons and check what happens. Windows only.

The `Broom` folder has to sit next to this one, because `prepare.ps1` builds the test copies from `Broom\source`.

## How to run

1. Run `prepare.ps1` first. It builds two test copies here, `dark` and `light`, with made-up files. No window opens
2. Run a test. A window opens on the screen and takes over for up to a minute, so not during a class or a call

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
| `first-start.ps1` | The question on the first start: a no, a yes, the questions for Windows after it, and taking it back | both |
| `older-open.ps1` | Starting Broom while 1.7 is open. Downloads 1.7 from the public releases | both |
| `safety.ps1` | The safety check with made-up startup apps, and the virus scan with a pretend scanner: no internet, a crash, stop, results. No real virus is in it | both |
| `weak.ps1` | Weak spots, the Wi-Fi check and tracker help, with a made-up Wi-Fi and the made-up list of winget. It reads the real settings and waiting updates of this computer, changes nothing, and opens no browser | both |
| `privacy.ps1` | What browser extensions may do, and who may use the camera, microphone and screen, with made-up browsers and a made-up list of Windows. It also prints the real lists of this computer, and changes nothing there | both |
| `scan-one.ps1` | Scan one file and the weekly safety reminder: a pretend Defender and a pretend ClamAV, nothing found, a threat, a locked file, no scanner, more than one file, and a file dropped on the icon. At the end the real Defender looks at one harmless text file. No real virus is in it | both |
| `leftovers.ps1` | What the part with an administrator's rights may move after the removal of an app: no links, no app that is still there, nothing for another account, and all of it to the own Recycle Bin. A leftover in use stays, is reported, and stops nothing else. Uses its own small folders in ProgramData. Opens no window | dark |
| `big-files.ps1` | Big files over 100 MB, 1 GB and 10 GB, with files just under and over each size. Long lists show the rest, and Health lists every app | both |
| `self-update.ps1` | Broom updating itself: a full update to a made-up 9.9, and every way it can fail. A small web server on the same machine plays GitHub | both |
| `permissions.ps1` | Steps that need a yes in Windows, a closed folder, notifications that are off, and a folder Broom can't save in. The answer of Windows is made up | both |
| `house.ps1` | The style House: every room, borders and tooltips, the keyboard, a small window, the check of everything, and the way back to Classic | both |
| `overview.ps1` | The rules behind the one status on top of Safety, short names, and extended updates of Windows 10. Opens no window | dark |
| `both-looks.ps1` | Home, the health check, Power or Battery, Health and the file pages, as a desktop and as a pretended laptop | both |
| `pictures-dark.ps1`, `pictures-light.ps1` | Takes a picture of every page | both |

`common.ps1` holds the shared helpers. `join.ps1` puts pictures side by side.

## The report

`Broom.exe --report "C:\some folder\report.txt"` writes what Broom would do for every app and startup entry. It changes nothing. Like everything else it refuses before the yes of the first start, writes only that in the file, and ends with exit code 5. A test that needs it earlier adds `--agreed` at the end. That counts as the permission for that one report and isn't kept.

## Be careful

- The **Recycle Bin row is the real one**, also in a test copy. Never tick it in a test
- Don't make fake uninstallers. Bitdefender blocked a test build while such tests were running
- If two test windows are open, put them side by side. A covered window gives a black picture
- `clicks.ps1` looks for the text "Broom 2.5". Change it for a new version

## State on 27 Dec 2026, version 2.5

Ran on GitHub's Windows Server 2022 and 2025, on a temporary branch of the public repo. Not on a real PC. In the last run every check passed on both, 1,604 in all. `both-looks.ps1` ran from drive C, because the bar in Storage only counts files on the Windows drive. `house.ps1` turns animations on there, so its pictures show the cat resting, asleep, looking and cleaning. It also checks that the search in the bar looks through the shelves of Apps, and takes a picture after a real mouse click on Settings: no border may stay.

## State on 27 Dec 2026, version 2.4

Ran on GitHub's Windows Server 2022 and 2025, on a temporary branch of the public repo. Not on a real PC. Animations are off on those machines, so the moving cat was only seen standing still.

## State on 27 Dec 2026, version 2.3

Ran on a real PC with Windows 10, with no FAIL line. `weak` had 67 passes, and the Wi-Fi check, Windows Update and the missing winget are reported correctly. `safety` was left out, because it writes a command that looks like a virus. So the rules of the safety overview haven't been checked on Windows yet. "Open" under Tracker help shows only a new tab in Chrome and Edge. The address is copied.

## State on 26 Dec 2026, version 2.2

The first run on the PC found a file dropped on the icon that waited until the next start, when Broom was already in front. The second start now sends the open window a message. Leftovers in use no longer bring up a window of Windows. Both fixes build, but haven't run on Windows yet. Start with `scan-one`, `leftovers`, `safety` and `clicks`. The last part of `scan-one` prints what the real Defender answers. Broom only says "Nothing found" if that text has "found no threats" in it, so check those words, also on a Windows in another language.

## State on 26 Dec 2026, version 2.1

GitHub's machines don't start for the private repo at the moment, so 2.1 is tested on a real PC with Windows 10. Only scripts that change nothing real run there: `privacy`, `leftovers`, `clicks`, `cancel-and-pages` and the pictures. `cancel button on Home: False` in `cancel-and-pages` is right: that button belongs to the health check, and a storage check goes on while you look at other pages.

## State on 26 Dec 2026, version 2.0

Every script passed on GitHub's Windows Server 2022 and 2025. `.github/real-clam.ps1` also uses the real build there: Allow all, getting the real ClamAV with winget, the real virus list and a real scan of about 50 files in 2 to 4 minutes. It finds a harmless file that only our own list calls bad. Neither ClamAV nor Defender minds `Broom.exe`.

- **Not tested there:** Windows' own question for an administrator (those computers never show it), a removal or an update through the helper, and the list of other antivirus apps, which Windows Server doesn't have

## State on 24 Dec 2026, version 1.9

Run on GitHub's own Windows computers (Windows Server 2022 and 2025, the families of Windows 10 and 11) by `.github/workflows/windows.yml`, on every push. The made-up apps there are only on those computers.

- **Passed on both:** every script above, and `.github/asus-window.ps1` for the warnings, startup and running tools
- **Looked at:** every page in dark and light, bigger text, and the laptop look. The laptop was only pretended, because those computers have no battery
- **Only tested by name:** the tools of Dell, Lenovo, Acer, MSI, AMD, Intel and the other makers. None of the real apps was installed
- **Not tested:** a real rename of the device, removing a real app, Windows' own question for an administrator (those computers never show it, so there only the step behind it and a made-up No were tested), the smooth scrolling in `scroll-and-tips` (Windows Server has animations off)
- **On a real PC:** a self-built desktop with Windows 10. Every page, the first-start question, a full update with `self-update.ps1`, and turning a startup app off and on through Windows' question for an administrator
