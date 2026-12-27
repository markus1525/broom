// The user's apps: which ones there are, who made them, what they leave behind, which ones start by themselves, and newer versions.
import AppKit
import Security

struct AppItem: Identifiable, Hashable {
    let path: String, name: String, bundle: String, version: String; var company = "", store = false, keep = ""
    var id: String { path }
}

// Why Broom warns before an app goes, or leaves it alone.
enum Keep {
    private static let protects = ["bitdefender", "malwarebytes", "norton", "mcafee", "avast", "kaspersky", "eset", "sophos", "crowdstrike", "sentinelone", "intego", "clamxav", "little snitch", "littlesnitch", "obdev", "lulu", "trend micro", "trendmicro", "jamf", "avira", "f-secure"]
    private static let devices = ["logi", "logitech", "logi options", "elgato", "wacom", "karabiner", "pqrs", "displaylink", "corsair", "razer", "steelseries", "focusrite", "hp", "epson", "canon", "brother", "paragon", "tuxera", "macfuse", "betterdisplay", "linearmouse", "steermouse", "nvidia", "asus", "samsung"]
    private static let everyday = ["google chrome", "zoom", "canva", "claude", "onedrive", "google drive", "microsoft word", "microsoft excel", "microsoft powerpoint", "microsoft outlook", "microsoft teams", "microsoft onenote"]

    private static func any(_ list: [String], _ words: String) -> Bool { list.contains { words.contains(" " + $0 + " ") } }

    static func why(name: String, id: String, running: Bool = false) -> String {
        let words = " " + (name + " " + id).lowercased().replacingOccurrences(of: ".us", with: "").components(separatedBy: CharacterSet(charactersIn: "./-_ ")).joined(separator: " ") + " "
        if id == "com.apple.Safari" || (running && id.hasPrefix("com.apple.")) { return "part of macOS" }
        if any(protects, words) { return "protects the Mac" }
        if any(devices, words) { return "runs a device or its driver" }
        return !running && any(everyday, words) ? "an everyday app" : ""
    }
}

enum Apps {
    static func all() -> [AppItem] {
        var l: [AppItem] = []
        for top in Place.appFolders {
            var dirs = [(top, 0)]
            while let (dir, deep) = dirs.popLast() {
                for e in (try? Item.inside(dir)) ?? [] where e.folder && !e.link && !e.name.hasPrefix(".") {
                    if e.ext == "app" { if e.path != Bundle.main.bundlePath, let a = read(e.path) { l.append(a) } } else if deep < 1 && e.ext == "" { dirs.append((e.path, deep + 1)) } // such as "Utilities" or a folder of one company
                }
            }
        }
        return l.sorted { $0.name.localizedStandardCompare($1.name) == .orderedAscending }
    }

    static func read(_ path: String) -> AppItem? {
        var inner = path // apps made for the iPhone sit one level deeper
        if !FileManager.default.fileExists(atPath: path + "/Contents"), let w = try? FileManager.default.contentsOfDirectory(atPath: path + "/Wrapper").first(where: { $0.hasSuffix(".app") }) { inner = path + "/Wrapper/" + w }
        let info = (inner == path ? NSDictionary(contentsOfFile: path + "/Contents/Info.plist") : NSDictionary(contentsOfFile: inner + "/Info.plist")) ?? [:]
        let id = info["CFBundleIdentifier"] as? String ?? "", name = String((path as NSString).lastPathComponent.dropLast(4))
        var a = AppItem(path: path, name: name, bundle: id, version: info["CFBundleShortVersionString"] as? String ?? ""); a.store = inner != path || FileManager.default.fileExists(atPath: path + "/Contents/_MASReceipt/receipt")
        a.company = company(path); a.keep = Keep.why(name: name, id: id)
        if a.keep == "", FileManager.default.fileExists(atPath: path + "/Contents/Library/SystemExtensions") { a.keep = "has a part inside macOS" }
        return a
    }

    private static let icons = NSCache<NSString, NSImage>() // long lists are drawn again every few seconds
    static func icon(_ path: String) -> NSImage { if let i = icons.object(forKey: path as NSString) { return i }; let i = NSWorkspace.shared.icon(forFile: path); icons.setObject(i, forKey: path as NSString); return i }

    // ---- companies

    private static func code(_ path: String) -> SecStaticCode? { var c: SecStaticCode?; return SecStaticCodeCreateWithPath(URL(fileURLWithPath: path) as CFURL, [], &c) == errSecSuccess ? c : nil }

    // The name in the app's signature. It isn't checked here, only read.
    static func company(_ path: String) -> String {
        guard let c = code(path) else { return "" }; var info: CFDictionary?
        guard SecCodeCopySigningInformation(c, SecCSFlags(rawValue: kSecCSSigningInformation), &info) == errSecSuccess, let first = ((info as? [String: Any])?[kSecCodeInfoCertificates as String] as? [SecCertificate])?.first else { return "" }
        let s = SecCertificateCopySubjectSummary(first) as String? ?? ""
        if s == "Software Signing" { return "Apple" }; if s.hasPrefix("Apple Mac OS Application") || s.hasPrefix("Apple iPhone OS Application") || s.hasPrefix("TestFlight") { return "" }
        guard let colon = s.range(of: ": ") else { return s }
        return String(s[colon.upperBound...]).replacingOccurrences(of: #" \([A-Z0-9]{10}\)$"#, with: "", options: .regularExpression)
    }

    enum Seal { case confirmed, unknown, suspicious }

    // Looks at every file of the app, so a big one takes a while.
    static func check(_ path: String) -> (seal: Seal, note: String) {
        guard let c = code(path) else { return (.unknown, "It has no signature Broom can read") }
        // A small app that only links to a program kept elsewhere: the seal belongs to that program, so it can't match.
        if let run = Bundle(path: path)?.executablePath, !(run as NSString).resolvingSymlinksInPath.hasPrefix((path as NSString).resolvingSymlinksInPath + "/") { return (.unknown, "It only opens a program kept somewhere else") }
        var rule: SecRequirement?; SecRequirementCreateWithString("anchor apple generic" as CFString, [], &rule)
        switch SecStaticCodeCheckValidity(c, SecCSFlags(rawValue: kSecCSCheckAllArchitectures | kSecCSCheckNestedCode), nil) {
        case errSecSuccess: return SecStaticCodeCheckValidity(c, SecCSFlags(rawValue: kSecCSBasicValidateOnly), rule) == errSecSuccess ? (.confirmed, "Apple knows this maker, and nothing was changed") : (.unknown, "No proof of who made it. Common for small free apps")
        case errSecCSUnsigned: return (.unknown, "It isn't signed, so there's no proof of who made it")
        case -67030, -67061, -67054, -67056, -67023, -67068, -67021: return (.suspicious, "Something in it was changed after it was signed")
        case -2147409652: return (.suspicious, "Apple took back its approval")
        case -67009, -67022: return (.unknown, "One of its parts doesn't match its seal. Often harmless, a new download fixes it")
        default: return (.unknown, "macOS couldn't check it")
        }
    }

    // ---- what an app leaves behind

    private static let spots = [("Application Support", "Its own files and settings"), ("Caches", "Saved pieces, made again when needed"), ("Preferences", "Settings"), ("Logs", "Reports"), ("Saved Application State", "Which windows were open"),
                                ("HTTPStorages", "Website data"), ("WebKit", "Website data"), ("LaunchAgents", "Starts by itself"), ("Application Scripts", "Scripts"), ("Containers", "Its own files and settings"), ("Group Containers", "Files it shares with its other apps")]

    // Matches the app's own code name, and never one of another app that is still there, such as Chrome Canary next to Chrome.
    static func leftovers(_ a: AppItem, others: [AppItem]) -> [Choice] {
        guard a.bundle.split(separator: ".").count >= 2 else { return [] }
        let id = a.bundle.lowercased(), rest = Set(others.filter { $0.path != a.path }.map { $0.bundle.lowercased() }), names = Set(others.filter { $0.path != a.path }.map { $0.name.lowercased() }); if rest.contains(id) { return [] } // a second copy still needs them
        func below(_ x: String, _ of: String) -> Bool { x == of || x.hasPrefix(of + ".") }
        var l: [Choice] = []
        for (spot, note) in spots {
            for e in (try? Item.inside(Place.library + "/" + spot)) ?? [] where !e.link {
                var n = e.name.lowercased(); for end in [".plist", ".savedstate", ".binarycookies"] where n.hasSuffix(end) { n = String(n.dropLast(end.count)) }
                if spot == "Group Containers" { n = n.replacingOccurrences(of: #"^(group\.|[a-z0-9]{10}\.)"#, with: "", options: .regularExpression) }
                let mine = below(n, id) && !rest.contains { $0.count > id.count && below($0, id) && below(n, $0) }, named = !mine && ["Application Support", "Caches", "Logs"].contains(spot) && a.name.count > 2 && n == a.name.lowercased() && !names.contains(n)
                guard mine || named else { continue }
                let shut = spot.hasSuffix("Containers") // macOS guards these, so their size stays unknown
                l.append(Choice(path: e.path, name: e.name, note: "\(note). In Library/\(spot)", group: mine ? "Named after the app's code name" : "Only the name is the same, so look closely", bytes: shut ? 0 : e.folder ? folderSize(e.path) : e.bytes, folder: e.folder, sized: !shut, when: e.changed))
            }
        }
        return l.sorted { $0.group != $1.group ? $0.group.hasPrefix("Named") : $0.bytes > $1.bytes }
    }

    // Only a real app, right in one of the Applications folders.
    static func mayRemove(_ a: AppItem) -> Bool { Place.appFolders.contains { a.path.hasPrefix($0 + "/") } && a.path.hasSuffix(".app") && !a.path.contains("/../") && a.bundle != "com.apple.Safari" && Item(a.path)?.folder == true }
}

// ---- what macOS itself has to allow

enum Allow {
    // Full Disk Access is one switch for every folder. An app can't turn it on or ask for it. This file opens only when it's on, and is closed unread.
    static func disk() -> Bool {
#if TEST
        return Prefs.on("disk")
#else
        return read(Place.library + "/Application Support/com.apple.TCC/TCC.db")
#endif
    }
    static func read(_ file: String) -> Bool { let f = Darwin.open(file, O_RDONLY | O_NOFOLLOW); if f >= 0 { close(f) }; return f >= 0 }

    // There is no way to ask for App Management either. Opening a file inside another app to write, and closing it untouched,
    // makes macOS put Broom in its list and tells if it's allowed. nil: there was nothing to try it on.
    static func manage() -> Bool? {
#if TEST
        return Prefs.on("manage")
#else
        for top in Place.appFolders { for e in (try? Item.inside(top)) ?? [] where e.ext == "app" && !e.link {
            if let a = Apps.read(e.path), a.company != "", a.bundle != Bundle.main.bundleIdentifier, let ok = write(a.path + "/Contents/Info.plist") { return ok }
        } }
        return nil
#endif
    }
    static func write(_ file: String) -> Bool? {
        guard let i = Item(file), !i.folder else { return nil }; let f = Darwin.open(file, O_WRONLY | O_NOFOLLOW); if f >= 0 { close(f); return true }; return errno == EPERM ? false : nil
    }
}

// ---- what starts by itself

struct Starter: Identifiable, Hashable { let label: String, name: String, company: String, file: String, program: String, icon: String; var on: Bool, lock: String; var id: String { file }
    // What an unknown name is for, in a few words, and its group on the page Startup. The same list is in Broom for Windows (Health.cs).
    var does: String { known?.does ?? "" }
    var bunch: Int { known?.bunch ?? Self.bunches.count - 1 }
    private var known: (words: [String], does: String, bunch: Int)? { let n = (name + " " + label).lowercased(); return Self.known.first { $0.words.contains(where: n.contains) } }
    private static let known: [(words: [String], does: String, bunch: Int)] = [
        (["steamclean"], "Tidies up after Steam, the games shop", 1), (["safeq"], "Sends print jobs to office or school printers", 4),
        (["update", "keystone"], "Looks for updates", 2),
        (["creative cloud", "ccxprocess", "adobe desktop service", "com.adobe."], "Part of Adobe's apps", 5),
        (["onedrive", "dropbox", "google drive", "googledrive", "netdisk"], "Keeps cloud files up to date", 3),
        (["teams", "zoom", "slack", "discord", "whatsapp", "telegram"], "Opens the app so messages and calls come in", 0),
        (["steam", "epic games", "epicgames"], "Opens a games shop", 1)]
    static let bunches: [(name: String, note: String)] = [ // the first two can be off without a loss
        ("Open chat apps", "Off: messages wait until you open the app"), ("Open games shops", "Off: they open when you want to play"),
        ("Look for updates", "Off: these apps may stay old, and that's less safe"), ("Keep cloud files up to date", "Off: files don't sync until you open the app"),
        ("Print at school or the office", "Off: that printer may not get your pages"), ("Belong to Adobe's apps", "Off: some extras of Adobe's apps may be missing"),
        ("Other helpers", "Broom doesn't know what these are for. Keep on what you need")]
}

enum Startup {
    private static var domain: String { "gui/\(getuid())" }

    private static func off() -> Set<String> {
#if TEST
        return Set(((try? String(contentsOfFile: Place.data + "/off.txt", encoding: .utf8)) ?? "").split(separator: "\n").map(String.init))
#else
        return parse(tool("/bin/launchctl", ["print-disabled", domain]).text)
#endif
    }
    static func parse(_ said: String) -> Set<String> { Set(said.split(separator: "\n").filter { $0.hasSuffix("=> disabled") || $0.hasSuffix("=> true") }.compactMap { $0.split(separator: "\"").dropFirst().first.map(String.init) }) }

    static func all() -> [Starter] {
        let off = off(); var l: [Starter] = []
        for dir in [Place.library + "/LaunchAgents"] + Place.sharedAgents {
            for e in (try? Item.inside(dir)) ?? [] where e.ext == "plist" && !e.folder {
                guard let p = NSDictionary(contentsOfFile: e.path), let label = p["Label"] as? String, !l.contains(where: { $0.label == label }) else { continue } // macOS turns both off by this name
                let starts = p["RunAtLoad"] as? Bool ?? false || p["KeepAlive"] as? Bool ?? (p["KeepAlive"] != nil) || p["StartInterval"] != nil || p["StartCalendarInterval"] != nil; if !starts { continue } // only runs when something asks for it
                let program = p["Program"] as? String ?? (p["ProgramArguments"] as? [String])?.first ?? "", app = Probe.owner(program), isApp = app.hasSuffix(".app"); var name = isApp ? String((app as NSString).lastPathComponent.dropLast(4)) : "", icon = isApp ? app : ""
                if !isApp, let id = (p["AssociatedBundleIdentifiers"] as? [String])?.first ?? p["AssociatedBundleIdentifiers"] as? String, let u = NSWorkspace.shared.urlForApplication(withBundleIdentifier: id) { name = String(u.lastPathComponent.dropLast(4)); icon = u.path }
                if name == "" { name = label.split(separator: ".").last.map(String.init) ?? label; if name.count < 4 || ["agent", "helper", "daemon", "plist", "service"].contains(name.lowercased()) { let l = label.split(separator: ".").map(String.init); name = l.count > 2 ? l.dropFirst().joined(separator: " ") : label } }
                var lock = Keep.why(name: name, id: label, running: true); if let j = Job.allCases.first(where: { $0.label == label }) { name = "Broom"; lock = j == .daily ? "its daily look, see Settings" : "its RAM notes, see Health" }; if lock == "" && dir.hasSuffix("LaunchDaemons") { lock = "starts for everyone, only an administrator can change it" }
                l.append(Starter(label: label, name: name, company: Probe.partOfSystem(program) ? "" : Apps.company(isApp ? app : program), file: e.path, program: program, icon: icon, on: !(off.contains(label) || p["Disabled"] as? Bool == true), lock: lock))
            }
        }
        return l.sorted { $0.name.localizedStandardCompare($1.name) == .orderedAscending }
    }

    // Counts from the next login. What runs now keeps running, and the file of the app isn't touched.
    static func turn(_ s: Starter, on: Bool) -> Bool {
        guard s.lock == "" else { return false }
#if TEST
        var o = off(); if on { o.remove(s.label) } else { o.insert(s.label) }
        try? FileManager.default.createDirectory(atPath: Place.data, withIntermediateDirectories: true); return (try? o.joined(separator: "\n").write(toFile: Place.data + "/off.txt", atomically: true, encoding: .utf8)) != nil
#else
        return tool("/bin/launchctl", [on ? "enable" : "disable", domain + "/" + s.label]).ok && off().contains(s.label) != on
#endif
    }
}

// ---- newer versions, through Homebrew if the user has it

struct Newer: Identifiable { let id: String, have: String, new: String }

enum Updates {
    static var brew: String? {
#if TEST
        let at = [Place.home + "/brew"]
#else
        let at = ["/opt/homebrew/bin/brew", "/usr/local/bin/brew"]
#endif
        return at.first { FileManager.default.isExecutableFile(atPath: $0) }
    }
    static func parse(_ json: String) -> [Newer]? {
        guard let at = json.firstIndex(of: "{"), let o = try? JSONSerialization.jsonObject(with: Data(json[at...].utf8)) as? [String: Any], let casks = o["casks"] as? [[String: Any]] else { return nil }
        return casks.compactMap { c in guard let n = c["name"] as? String, let v = c["current_version"] as? String else { return nil }; return Newer(id: n, have: (c["installed_versions"] as? [String])?.last ?? c["installed_versions"] as? String ?? "?", new: v) }
    }
    static func getScanner() -> String { guard let b = brew else { return "" }; return tool(b, ["install", "clamav"], seconds: 1800, errors: true).text }
    static func look(_ t: Tell = Tell()) throws -> [Newer]? { guard let b = brew else { return nil }; _ = try tool(b, ["update", "--quiet"], t) { _ in }; let l = parse(tool(b, ["outdated", "--cask", "--json=v2"], seconds: 120).text); try t(-1); return l }
    static func update(_ n: Newer) -> (ok: Bool, text: String) { guard let b = brew, n.id.range(of: #"^[a-z0-9@._+/-]+$"#, options: .regularExpression) != nil, !n.id.hasPrefix("-") else { return (false, "") }; return tool(b, ["upgrade", "--cask", n.id], seconds: 1800, errors: true) }
}
