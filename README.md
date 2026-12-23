<p align="center">
  <img src="Pictures/logo.svg" width="128" height="128" alt="Broom logo, a cream cat face on night blue">
</p>

<h1 align="center">Broom</h1>

<p align="center">
  A small, free laptop care app for Windows 11.<br>
  It checks your laptop, clears old files and removes apps. It always asks first.<br>
  <b>Your data stays on your laptop, in your hands.</b>
</p>

<p align="center">
  <a href="https://github.com/markus1525/broom/releases/latest"><img src="https://img.shields.io/github/v/release/markus1525/broom?label=version&color=B79CFF" alt="Latest version"></a>
  <img src="https://img.shields.io/badge/Windows-11-2B3C8F" alt="Made for Windows 11">
  <a href="LICENSE"><img src="https://img.shields.io/badge/licence-MIT-2B3C8F" alt="MIT licence"></a>
</p>

<p align="center">
  <a href="https://github.com/markus1525/broom/releases/latest"><b>Download</b></a> ·
  <a href="#install">Install</a> ·
  <a href="#features">Features</a> ·
  <a href="#your-privacy">Privacy</a> ·
  <a href="docs/Guide.md">Full guide</a>
</p>

![Broom's Home page in dark mode, with the health check button and tools](Pictures/dark/home.png)

## How it can help you

| When this happens | Broom can help you |
|---|---|
| The laptop feels slow | See which apps use the most RAM and processor, and close them |
| Windows takes long to start | Turn off apps that open by themselves |
| Storage is getting full | Find temporary files, big files, old downloads and duplicates |
| An app leaves things behind | Remove the app, then choose which leftovers go too |
| You don't know an app | Check if its company name is real |
| The fan is loud or the laptop is hot | See if heat slowed it down, and turn on Quiet mode |
| You wonder about the battery | See how much it still holds compared to new |

You don't need to know much about computers. Broom uses short, plain words and tells you what each step changes before you say yes.

## Your privacy

**Your privacy is in your hands, not mine.** Broom works on your laptop and sends me nothing. I can't see your files, your apps or anything you do in it.

- **No account:** there is nothing to sign up for
- **No ads and no tracking:** Broom doesn't count or report what you do
- **No server:** Broom has no place to send your data to
- **Your notes stay with you:** settings, history and app notes are plain files in the `data` folder next to `Broom.exe`. You can open or delete them at any time
- **Open source:** anyone can read the [code](Broom/source) and check this

**When is the internet used?** Only for app updates, and only after you press a button. Broom then asks winget, the app installer from Microsoft that comes with Windows. Winget downloads a public list of app versions, and downloads an update if you choose one. If you never use App updates, Broom never asks for the internet.

Other companies' programs follow their own rules. When you remove an app, Broom opens that app's own uninstaller, and some uninstallers go online by themselves.

## Features

### Health check

One button looks at speed, heat, storage, battery, startup apps and temporary files. Green means fine, yellow means be careful, and red means a real problem.

| Dark | Light |
|---|---|
| ![Health check result in dark mode](Pictures/dark/check.png) | ![Health check result in light mode](Pictures/light/check.png) |

### Cleaning

- Clears temporary files, crash reports and browser caches
- Shows the exact files before anything goes
- Finds duplicates, similar photos, old screenshots, big files and empty folders
- Moves your own files to the Recycle Bin, so you can get them back

![Storage page in dark mode](Pictures/dark/storage.png)

### Apps

- Lists every app with its size, company, RAM and processor use
- Removes apps and looks for what they leave behind
- Warns you before you remove something important, such as a driver
- Shows which apps have a newer version, and updates one when you ask

### Startup and speed

- Turns startup apps on or off, with an Undo button
- Shows the biggest apps over the last 7 days, if you turn that on
- Has a Quiet mode that uses less power

### Easy to use

- Light and dark mode
- Bigger text
- Search for any tool, setting or app from Home
- An optional daily look and weekly reminder, both off at first

The [full guide](docs/Guide.md) explains every page.

## Install

You need Windows 11. There is no setup program, and Broom doesn't need administrator rights.

1. Open the [latest release](https://github.com/markus1525/broom/releases/latest) and download the file that starts with `Broom` and ends with `.zip`
2. Right-click the file and choose **Extract All**
3. Move the `Broom` folder to a place where it can stay, such as a folder called `Apps` in your user folder. Don't use `Program Files`, because Broom keeps its settings next to itself
4. Open `Broom.exe`
5. To find it easily, right-click Broom on the taskbar and choose **Pin to taskbar**

> [!NOTE]
> Broom isn't signed, because a signing certificate costs money. Windows may say "Windows protected your PC". If you downloaded Broom from this page and trust it, choose **More info**, then **Run anyway**. Never turn off your antivirus for Broom. You can also read the source code and [build it yourself](CONTRIBUTING.md).

### First steps

1. Press **Start health check** on Home
2. Choose a marked part to see what helps
3. Open **Storage** and press **Scan** to see what can be cleaned. Scanning only looks

### Update

1. Close Broom
2. Download the new version and copy its files over the old ones
3. Keep the `data` folder. It holds your settings and history

### Uninstall

1. In Broom, turn off **Look once a day** in Settings and **RAM this week** on the Health page. This removes their Windows tasks
2. Close Broom and delete its folder

## Safe to use

- Nothing is ticked for you. You choose what goes
- Your own files only go to the Recycle Bin, and one of each set of copies always stays
- Temporary files, caches and crash reports are deleted right away. Press **See files** first if you're not sure
- It never deletes browser passwords, history or cookies

## Questions

**Does it work on a Mac or Windows 10?**
Not on a Mac. It was made for Windows 11 and hasn't been tested on Windows 10.

**Does it only work on HP laptops?**
It was first made for an HP laptop, so some tips mention HP Support Assistant. It hasn't been tested on other brands yet.

**Does it make the laptop faster by itself?**
No. It has no RAM booster. It shows you what slows the laptop down, and you decide what to change.

**Has everything been tested?**
Not yet. [This list](CONTRIBUTING.md#not-tested-yet) shows what still needs a real test, such as removing a real app.

**Something is wrong. Where can I say so?**
Open an [issue](https://github.com/markus1525/broom/issues). Check your screenshots for personal details first.

## For developers

Broom is written in C# and WPF on .NET Framework 4.8. It builds with the compiler that comes with Windows, so there is nothing to download. See [CONTRIBUTING.md](CONTRIBUTING.md).

| Folder or file | What it is |
|---|---|
| `Broom` | Version 1.7: the app, its font and the source code |
| `Broom tests` | Test scripts. Read their `README.md` first |
| `Older versions` | 1.1 to 1.6, each with its source code |
| `Pictures` | The logo and how 1.7 looks |
| `docs` | The full guide |
| `checksums.txt` | To check that every file was copied well |

## Licence

Broom is free to use, change and share under the [MIT licence](LICENSE).

The Quicksand font by Andrew Paglinawan has its own licence, the [SIL Open Font License 1.1](LICENSE-Quicksand.txt). The layout is inspired by Microsoft PC Manager. Broom isn't made by Microsoft or HP.

<p align="center">Developed by Markus with love 💜</p>
