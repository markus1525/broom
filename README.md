<p align="center">
  <img src="Pictures/logo.svg" width="128" height="128" alt="Broom logo, a cream cat face on night blue">
</p>

<h1 align="center">Broom</h1>

<p align="center">
  A small, free care app for Windows 10 and 11, and for the Mac.<br>
  It checks your device, clears old files and removes apps. It always asks first.<br>
  <b>Your data stays on your device, in your hands.</b>
</p>

<p align="center">
  <a href="https://github.com/markus1525/broom/releases/latest"><img src="https://img.shields.io/github/v/release/markus1525/broom?label=version&color=B79CFF" alt="Latest version"></a>
  <img src="https://img.shields.io/badge/Windows-10%20and%2011-2B3C8F" alt="Made for Windows 10 and 11">
  <img src="https://img.shields.io/badge/macOS-13%20or%20newer-2B3C8F" alt="Made for macOS 13 or newer">
  <a href="LICENSE"><img src="https://img.shields.io/badge/licence-MIT-2B3C8F" alt="MIT licence"></a>
</p>

<p align="center">
  <a href="https://github.com/markus1525/broom/releases/latest"><b>Download</b></a> ·
  <a href="#install">Install on Windows</a> ·
  <a href="#install-on-a-mac">Install on a Mac</a> ·
  <a href="#features">Features</a> ·
  <a href="#your-privacy">Privacy</a> ·
  <a href="docs/Guide.md">Full guide</a>
</p>

![Broom in the style House: a house with a room for each part, and a cat](Pictures/dark/house.png)

## Two styles

You choose at the first start, and any time in Settings. Both do the same.

| Classic | House |
|---|---|
| ![The style Classic, with cards and a menu at the side](Pictures/dark/home.png) | ![The style House in light mode](Pictures/light/house.png) |
| Cards and a menu at the side | A room for each part, and a cat that cleans |

In House a light goes on where something needs you. Everything you can click shows a border when the pointer is on it, and pictures and icons say what a click does.

## How it can help you

| When this happens | Broom can help you |
|---|---|
| Your device feels slow | See which apps use the most RAM and processor, and close them |
| Windows takes long to start | Turn off apps that open by themselves |
| Storage is getting full | Find temporary files, big files, old downloads and duplicates |
| An app leaves things behind | Remove the app, then choose which leftovers go too |
| You don't know an app | Check if its company name is real |
| You worry about viruses | See gaps in Windows' protection, and scan with ClamAV, a free scanner |
| The fan is loud or the device is hot | See if heat slowed it down, and turn on Quiet mode |
| You wonder about the battery | See how much it still holds compared to new |
| You want to know what is inside | See the real model, processor, RAM, graphics and drives |

You don't need to know much about computers. Broom uses short, plain words and tells you what each step changes before you say yes.

## Your privacy

**Your privacy is in your hands, not mine.** Broom works on your device and sends me nothing. I can't see your files, your apps or anything you do in it.

- **It asks first:** on the first start Broom says what it reads and what it can change. It reads nothing before you agree
- **No account:** there is nothing to sign up for
- **No ads and no tracking:** Broom doesn't count or report what you do
- **No server:** Broom has no place to send your data to
- **Your notes stay with you:** settings, history and app notes are plain files in the `data` folder next to `Broom.exe`. You can open or delete them at any time
- **Open source:** anyone can read the [code](Broom/source) and check this

### What Broom reads

| What | Why |
|---|---|
| Your device: name, maker, model, main board, processor, RAM, graphics, screen, drives, battery, BIOS and Windows version | To show them on This Device and Account, and to give tips that fit |
| The serial number | Only when you press **Show**. It isn't copied or saved |
| Your Windows account name and picture | For the Account page |
| Your apps, their companies, what is running and what starts with Windows | For Apps, Startup and Health |
| How Windows' protection is set, the whole command of each startup app, the hosts file, the proxy, and if work or school manages the device | Only when you start a **Safety check** |
| Your browsers' extensions and what they may do, the apps that may use the camera, microphone and screen, and how your Wi-Fi is protected | Only when you start one of those checks. It never reads your history, cookies or passwords |
| Your files in Downloads, Desktop and Documents, and your programs | Only when you start a **Virus scan**. ClamAV, a free scanner you can get, looks inside them on your device |
| Names, sizes and dates of files | To find what can be cleaned. It looks inside your own files only to find copies and similar photos, when you ask |

Names are read fresh from Windows each time, so a new device or account name shows up by itself. Broom doesn't keep a copy of them.

You can say no. Broom then explains what won't work, closes, and has read nothing. You can also take your yes back later, in Settings under **Your permission**.

![The question on the first start, with what Broom reads and what it can change](Pictures/dark/first.png)

**When is the internet used?** Only for these three, and only after you press a button:

- **App updates.** Broom asks winget, the app installer from Microsoft that comes with Windows. Winget downloads a public list of app versions, and downloads an update if you choose one. 
- **Virus scan.** Broom gets ClamAV with winget and its list of viruses from ClamAV, after it asks you. Your files are never sent
- **Check for updates**, for Broom itself. Broom asks GitHub for the newest version and downloads it if you choose Update. GitHub sees your internet address, like any website you visit. I get nothing

You can also let Broom check for its own updates once a day. That is off until you turn it on. If you use none of these, Broom never asks for the internet. Reading who made an app happens on your device.

Other companies' programs follow their own rules. When you remove an app, Broom opens that app's own uninstaller, and some uninstallers go online by themselves.

## Features

### Health check

One button looks at speed, heat, storage, battery, startup apps and temporary files. Green means fine, yellow means be careful, and red means a real problem.

| Dark | Light |
|---|---|
| ![Health check result in dark mode](Pictures/dark/result.png) | ![Health check result in light mode](Pictures/light/result.png) |

### Cleaning

- One bar shows what fills the storage. Click a kind of file to look through it
- Clears temporary files, crash reports and browser caches
- Shows the exact files before anything goes
- Finds duplicates, similar photos, old screenshots, files over 100 MB, 1 GB or 10 GB, and empty folders
- Moves your own files to the Recycle Bin, so you can get them back

![Storage page in dark mode](Pictures/dark/storage.png)

### Apps

- Lists every app with its size, company, RAM and processor use
- Removes apps and looks for what they leave behind
- Warns you before you remove something important, such as a driver, an antivirus, or the tools of your PC's maker
- Shows which apps have a newer version, and updates one when you ask

### Safety

Broom only looks when you ask. It doesn't watch in the background and doesn't replace your antivirus.

- **One status on top:** says how things look, and the one thing to do next
- **Safety check:** looks for gaps in Windows' protection, odd startup apps, changed internet settings, weak spots, the Wi-Fi, browser extensions, camera and microphone in one go
- **Virus scan:** looks at programs, installers, zip files and documents with ClamAV, a free scanner. Broom asks before it gets it, about 220 MB, plus a virus list of about 110 MB
- **Scan one file:** drop a download on Broom before you open it
- **Weak spots:** old apps, missing updates and unsafe settings
- **Wi-Fi check:** warns you if the network you're on is badly protected
- **Browser extensions, camera and microphone:** what each extension can read, and which apps may use the camera, microphone and screen
- **Tracker help:** leads you to the right privacy setting in each browser

| Dark | Light |
|---|---|
| ![Safety page in dark mode, with made-up problems](Pictures/dark/safety.png) | ![Safety page in light mode, with made-up problems](Pictures/light/safety.png) |

### Startup and speed

- Turns startup apps on or off, with an Undo button. Apps that do the same thing are one group with one switch
- Lists every running app, the biggest first
- Shows the biggest apps over the last 7 days, if you turn that on
- Has a Quiet mode that uses less power

### Fits your device

- Shows the real model. On a self-built PC it shows the main board instead
- On a PC without a battery, the battery parts make room for power settings
- Knows the tools of HP, ASUS, Dell, Lenovo, Acer, MSI, Gigabyte, ASRock, Samsung, Razer, Huawei, Honor, LG, Dynabook, Fujitsu and VAIO, and of NVIDIA, AMD and Intel graphics

### Easy to use

- Two styles, Classic and House
- Light and dark mode
- Bigger text
- Search for any tool, setting or app from Home
- An optional daily look and weekly reminder, both off at first

The [full guide](docs/Guide.md) explains every page.

## Install on a Mac

You need macOS 13 or newer, on a Mac with an Apple or an Intel chip.

1. Open the [latest release](https://github.com/markus1525/broom/releases/latest) and download the file that starts with `Broom-for-Mac`
2. Open the file in Downloads. `Broom` appears next to it. Drag it to your **Applications** folder
3. Double-click Broom. macOS says that Apple couldn't check it. Press **Done**, not Move to Trash
4. Open **System Settings**, then **Privacy & Security**, and scroll down. Next to the line about Broom, press **Open Anyway** and confirm
5. Broom opens now, and also every next time

> [!NOTE]
> macOS shows this message because Apple only checks apps of developers who pay for an account. Only do this if you downloaded Broom from this page and trust it. You can read the [source code](Broom%20for%20Mac/source) and [build it yourself](Broom%20for%20Mac/README.md).

Broom for Mac doesn't update itself yet. For a new version, download it again and replace the old one. [More about the Mac version](Broom%20for%20Mac/README.md).

## Install

You need Windows 10 (version 1903 or newer) or Windows 11. There is no setup program, and Broom's window doesn't run as administrator.

1. Open the [latest release](https://github.com/markus1525/broom/releases/latest) and download the file that starts with `Broom` and ends with `.zip`
2. Right-click the file and choose **Extract All**
3. Move the `Broom` folder to a place where it can stay, such as a folder called `Apps` in your user folder. Don't use `Program Files`, because Broom keeps its settings next to itself
4. Open `Broom.exe`
5. To find it easily, right-click Broom on the taskbar and choose **Pin to taskbar**

> [!NOTE]
> Broom isn't signed, because a signing certificate costs money. Windows may say "Windows protected your PC". If you downloaded Broom from this page and trust it, choose **More info**, then **Run anyway**. Never turn off your antivirus for Broom. You can also read the source code and [build it yourself](CONTRIBUTING.md).

### First steps

1. Read what Broom may look at, and choose **Agree and start**
2. Choose **Allow all**, or **Ask me each time** if you want a question for each step
3. Press **Start health check** on Home
4. Choose a marked part to see what helps
5. Open **Storage** and press **Scan** to see what can be cleaned. Scanning only looks

### Update

1. In Broom, open **Settings** and press **Check for updates**
2. Read what's new and press **Update**

Broom downloads the new version from the [releases on this page](https://github.com/markus1525/broom/releases), checks that the download is complete and undamaged, and opens it. Your settings and history stay. If the new version doesn't open, the old one comes back.

The check compares the file with the SHA-256 that GitHub shows. It finds a damaged download. It can't tell whether someone took over my GitHub account.

**From 1.7 or older**, do it by hand once, because those versions don't have the button: close Broom, download the new version, and copy its files over the old ones. Keep the `data` folder, it holds your settings and history.

### When Windows asks for permission

Some steps need an administrator: to remove or update some apps, clear what they leave behind, change a startup app for everyone on the device, get the virus scanner, or close a program that runs as administrator. Windows asks you itself. Right after the first start you can choose:

- **Allow all:** one Yes in Windows covers all these steps until you close Broom. Broom asks about notifications at the same time
- **Ask me each time:** Windows asks for each step

If you choose No, that step isn't done and Broom tells you. Later, Broom opens without a question, unless a permission is missing. You can change your choice in Settings.

### Uninstall

1. In Broom, turn off **Look once a day** in Settings and **RAM this week** on the Health page. This removes their Windows tasks
2. Close Broom and delete its folder

## Safe to use

- Your own files are never ticked for you. You choose what goes
- After a scan, old files of apps and Windows that are safe to clean are ticked already. Nothing goes before you say yes, and the Recycle Bin is never ticked
- Your own files only go to the Recycle Bin, and one of each set of copies always stays
- Temporary files, caches and crash reports are deleted right away. Press **See files** first if you're not sure
- It never deletes browser passwords, history or cookies

## Questions

**Which Windows does it work on?**
Windows 10 and 11. For a Mac there is a version of its own. Broom isn't made for Windows 7 or 8: they miss icons, Store apps and the app installer that Broom uses.

**Does it work on my brand?**
It should work on any brand, and on self-built PCs. This is what was really tried:

| | |
|---|---|
| Worked on a real device | Version 2.3 on a desktop with Windows 10: its new safety checks. Version 2.0 on a desktop with Windows 10: the first start, a No and a Yes when Windows asks for permission, closing a program that runs as administrator, the safety check, the list of running apps, and the main pages. Version 1.9 there: updating Broom itself, and turning a startup app off and on. An older version, 1.7, on an HP laptop with Windows 11 |
| Tested automatically | Version 2.5 with both styles, every page on Windows Server 2022 and 2025, the server versions of Windows 10 and 11. Also a real virus scan with ClamAV there |
| Only expected to work | Devices from Dell, Lenovo, Acer, MSI, Samsung and others, AMD and Intel graphics, tablets, and PCs with an ARM processor. Broom knows the names of their tools, but nobody has tried it there yet |
| Not tried on a real device | Version 2.4 and 2.5 on a real PC. Any version since 2.0 on a laptop or on Windows 11. The virus scan. Really removing, cleaning or updating apps, renaming the device, and the message that an older Broom is still open |

If you try it on one of those, please [tell me how it went](https://github.com/markus1525/broom/issues).

**Does it make my device faster by itself?**
No. It has no RAM booster. It shows you what slows it down, and you decide what to change.

**Has everything been tested?**
Not yet. [This list](CONTRIBUTING.md#not-tested-yet) shows what still needs a real test, such as removing a real app.

**Something is wrong. Where can I say so?**
Open an [issue](https://github.com/markus1525/broom/issues). Check your screenshots for personal details first.

## For developers

Broom for Windows is written in C# and WPF on .NET Framework 4.8. It builds with the compiler that comes with Windows, so there is nothing to download. See [CONTRIBUTING.md](CONTRIBUTING.md). Broom for Mac is written in Swift.

| Folder or file | What it is |
|---|---|
| `Broom` | Version 2.5 for Windows: the app, its fonts and the source code |
| `Broom for Mac` | Version 1.7 for the Mac: the source code. The app itself is in the releases |
| `Broom tests` | Test scripts. Read their `README.md` first |
| `Pictures` | The logo and how Broom looks |
| `docs` | The full guide |
| `checksums.txt` | To check that every file was copied well |

## Licence

Broom is free to use, change and share under the [MIT licence](LICENSE).

The Quicksand font by Andrew Paglinawan has its own licence, the [SIL Open Font License 1.1](LICENSE-Quicksand.txt). So has Caprasimo by the Caprasimo Project Authors, the title font of House ([licence](Broom/LICENSE-Caprasimo.txt)). The layout of Classic is inspired by Microsoft PC Manager. Broom isn't made by Microsoft or by any PC maker. All names belong to their owners.

<p align="center">Developed by Markus with love 💜</p>
