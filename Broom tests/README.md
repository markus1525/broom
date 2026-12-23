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
| `ram-task.ps1` | The Windows task for RAM this week. Uses the test name "Broom test RAM notes" | dark |
| `pictures-dark.ps1`, `pictures-light.ps1` | Takes a picture of every page | both |

`common.ps1` holds the shared helpers. `join.ps1` puts pictures side by side.

## Be careful

- The **Recycle Bin row is the real one**, also in a test copy. Never tick it in a test
- Don't make fake uninstallers. Bitdefender blocked a test build while such tests were running
- If two test windows are open, put them side by side. A covered window gives a black picture
- `clicks.ps1` looks for the text "Broom 1.7". Change it for a new version

## State on 23 Dec 2026

The first three, `resize-and-cancel` and the pictures passed with version 1.7. The other five were last run with 1.5 or 1.6, so a changed name can make them stop.

The scripts were then moved here from a temporary folder and their paths changed. `prepare.ps1` was run here. The tests themselves haven't been run from this folder yet.
