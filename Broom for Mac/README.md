# Broom for Mac

Broom 1.7 for Mac, the sister of Broom for Windows. It needs macOS 13 or newer, and works on Macs with an Apple or an Intel chip (tried on Apple only).

## Open it

Double-click `Broom.app`. You can drag it to your Applications folder first. The first time, it asks if it may look at this Mac. Nothing is read before you agree.

- **On the Mac where it was built** it opens right away.
- **On another Mac**, after a download or AirDrop, macOS says that Apple couldn't check it. Press Done, open System Settings, Privacy & Security, scroll down and choose Open Anyway. That happens once. Only a paid Apple developer account takes the message away.

Right after you agree, Broom shows two switches of macOS and opens System Settings for them. Only you can turn them on:

- **Full Disk Access**: one switch for all your folders. It also opens Mail, Messages and more. Broom doesn't read those. If you leave it off, macOS asks about Desktop, Documents and Downloads one by one, when Broom needs them.
- **App Management**: to remove and update apps.

Broom looks at both each time it opens, and asks first when one is off. "Not now" is fine, then it asks again the next time.

macOS may close Broom and open it again after you turn one on.

You can see and change them later in Settings, What macOS allows.

After a new build macOS may ask again, because it sees a new app.

## What it does

- **Two styles**: Classic has cards and a menu at the side. House has a room for each part, a cat that rests, sleeps, looks around and cleans, and borders and tooltips on everything you can click. You choose at the first start, and any time in Settings. Both do the same.
- **Health check**: speed, storage, startup, heat, battery and temporary files, with the moving picture.
- **Storage**: temporary files not used for 7 days, crash reports, browser and app caches. Then old downloads, duplicates, screenshots, similar photos, big files, empty folders, and what fills the storage.
- **Apps**: size, RAM, company, and a check if the company is real. Removes an app and shows what it left behind. Updates through Homebrew, if you have it.
- **Startup**: turns helpers off and on, with Undo.
- **Safety**: checks macOS' own protection, what starts by itself, and internet settings that viruses change. A virus scan of downloads, documents, apps and helpers with ClamAV, a free scanner that Broom can get through Homebrew. It gets its virus list from the internet, at most once a day. Your files stay on the Mac. A scan can take 10 minutes or more.
- **Safety overview**, on top of Safety: one line that says how things look, and the one thing to do next.
- **Weak spots**: unsafe settings, missing updates and old apps in one list. It reads what macOS found the last time it looked for updates. Newer versions of apps come from Homebrew, which only knows the apps it installed. The App Store shows its own.
- **Wi-Fi check**: red for WEP, yellow for no password or the first WPA, green for WPA2 and WPA3. It needs no permission, because it doesn't read the name of the network. It can't see how good the password is or who else is there.
- **Tracker help**: lists your browsers with the choice to look for, and opens the right privacy setting. It changes nothing itself. The address is copied too, because Chrome doesn't let another app open its settings.
- **Scan one file**: drop a download anywhere on the window, or press "Choose a file" on Safety. ClamAV reads it, and Broom asks first. It never says that a file is safe, only that nothing was found. A file with a password, over 2 GB, or one that couldn't be finished is called "Not checked". Without ClamAV, Broom says that no scanner is ready.
- **Browser extensions** and **Camera, microphone and screen**, also on Safety: what each extension can read, and which apps may use them. Broom only looks. A button leads to the browser or to System Settings.
- **Reminders**: a weekly reminder to clean, and one for the safety check. Both are off until you turn them on, in Settings. They come when you open Broom, one at a time.
- **Notices**: once a day Broom can look for new apps, new helpers, full storage and many temporary files, and send a notification. Also off at first. macOS then starts Broom for a moment at 19:00, without a window.
- **RAM this week**, on Health: notes every 30 minutes which apps use the most RAM, if you turn it on. The battery's health gets one line a month.
- **Health, History, This Mac, Account, Settings**: with light mode, bigger text and no animations.

Your own files and apps only go to the Trash. Temporary files and caches are deleted right away. One of each set of copies always stays. Broom never touches browser passwords, history or cookies.

## Not in this version

- Watching for viruses all the time. Only an app with Apple's approval can do that, and it needs a paid developer account. macOS' own XProtect does it already, so Broom isn't a replacement for an antivirus
- Finding an app that hangs
- Dropping a file on Broom's icon. Broom would then show up under "Open with" for every file
- Updating Broom itself
- Apps in macOS' own Login Items list, Low Power Mode and emptying the Trash: Broom opens the right place, and you do it there
- Safari's cache, which macOS keeps closed

## Build and test

Only Apple's free Command Line Tools are needed. The letters come from the `Broom` folder next to this one, so keep them together. The health check picture shows the inside of a Mac. `picture/make.sh` draws it.

```
./build.sh                       makes Broom.app
./build.sh test                  runs the checks on made-up files
tests/run.sh shots FOLDER        saves a picture of every page (also while the Mac is locked)
```

Broom keeps its settings and history in `~/Library/Application Support/Broom`. If the daily look or RAM this week is on, there is one small file for each in `~/Library/LaunchAgents`. Turning it off removes the file.

Not tried yet in the real app: the daily look and RAM this week through macOS itself, a real notification, dropping a file with the mouse, and the camera list.

![Cleaning, the boxes in Storage, Safety, and one app on the shelves](Preview.png)
