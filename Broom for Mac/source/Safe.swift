// Safety: gaps in macOS' own protection, odd things that start by themselves, changed internet settings, and a virus scan with ClamAV if the user has it.
// Everything here only looks. Broom doesn't watch in the background: only an app Apple approved for that can, and macOS' own XProtect already does.
import AppKit

struct Sure: Identifiable { let id = UUID(); var part: String; let title: String; var note = "", sign = "checkmark.shield", level: Int? = nil, pane = "", file = "", app = "", from = "", page = "" } // pane: a page of System Settings that helps. file: what to show in Finder. app: whose picture. from: the browser it belongs to. page: "apps" or "updates", a page of Broom that helps

// The one status on top of Safety, and the next step. The same words as Overview in Safe.cs for Windows.
enum Overview {
    enum Scan { case fine, never, old, found }
    enum Next { case none, check, scan, weak, extensions, uses, wifi }

    // The saved line of the last scan starts with its day, as "26 Dec 2026, 1,234 files, no virus found".
    static func lastScan(_ line: String, _ now: Date = Date()) -> Scan {
        if line == "" { return .never }; if !line.contains("no virus found") { return .found }
        guard let d = Say.day(String(line.prefix { $0 != "," })) else { return .old }; return now.timeIntervalSince(d) <= 31 * 86400 ? .fine : .old
    }

    // "last" is the day of the last safety check, "check" says if there was one since Broom was opened.
    static func of(dangerous: Int, all: [Sure], check: Bool, last: String, scan: Scan, clam: Bool, done: [Next]) -> (level: Int?, title: String, note: String, next: Next) {
        var seen = Set<String>(); let odd = all.filter { ($0.level ?? 0) > 0 && seen.insert($0.title + "|" + $0.note).inserted }.compactMap(\.level), soFar = "Nothing to worry about so far"
        if dangerous > 0 { return (2, Say.count(dangerous, "file looks dangerous", "files look dangerous"), "Next: don't open what the scan found. It's listed further down", .none) }
        if let worst = odd.max() { return (worst, Say.count(odd.count, "thing needs a look", "things need a look"), "Next: read the coloured lines further down", .none) }
        if scan == .found { return (1, "The last virus scan found something", "Next: scan again to see if it's still there", .scan) }
        if !check { return (nil, last == "" ? "Not checked yet" : "Last checked on \(last)", "Next: start the safety check. It only looks", .check) }
        if scan != .fine { return (0, soFar, !clam ? "Next: get ClamAV, a free scanner, to look for viruses" : scan == .old ? "Next: scan for viruses again. The last scan is over a month old" : "Next: scan for viruses", .scan) }
        let steps: [(Next, String)] = [(.weak, "Next: look for weak spots, such as old apps and missing updates"), (.extensions, "Next: look at your browser extensions"), (.uses, "Next: see which apps may use the camera, microphone and screen"), (.wifi, "Next: check how your Wi-Fi is protected")]
        if let s = steps.first(where: { !done.contains($0.0) }) { return (0, soFar, s.1, s.0) }
        return (0, "Broom found nothing to worry about", "That's no promise. Keep your antivirus on, and check again in a week", .none)
    }
}

enum Safe {
    static let guarding = "macOS protection", starting = "What starts by itself", net = "Internet settings"

    static func check(_ t: Tell) throws -> [Sure] {
        try t(5); var l = protection(); try t(30); let s = Startup.all()
        for (i, x) in s.enumerated() { try t(30 + 60 * Double(i) / Double(s.count)); if let f = odd(x) { l.append(f) } }
        if !l.contains(where: { $0.part == starting && $0.level != nil }) { l.append(Sure(part: starting, title: "Nothing looks dangerous", note: "Broom looked at \(Say.count(s.count, "helper", "helpers"))", level: 0)) }
        try t(92); l += internet(); try t(100); return l.enumerated().sorted { ($1.element.level ?? -1, $0.offset) < ($0.element.level ?? -1, $1.offset) }.map(\.element) // what needs a look comes first
    }

    // ---- macOS' own protection

    static func protection() -> [Sure] {
        func row(_ ok: Bool, _ good: String, _ bad: String, _ why: String, _ level: Int, _ pane: String = "") -> Sure { Sure(part: guarding, title: ok ? good : bad, note: why, level: ok ? 0 : level, pane: ok ? "" : pane) }
        var l: [Sure] = []; let privacy = "com.apple.preference.security?"
        let gate = tool("/usr/sbin/spctl", ["--status"], errors: true).text; if gate.contains("assessments") { l.append(row(gate.contains("enabled"), "New apps are checked", "New apps aren't checked", "Gatekeeper stops apps Apple doesn't know", 2, privacy + "General")) }
        let sip = tool("/usr/bin/csrutil", ["status"]).text; if sip.contains("status:") { l.append(row(sip.contains("status: enabled"), "macOS' own files are locked", "macOS' own files aren't locked", "System Integrity Protection. It's only off if someone turned it off on purpose", 2)) }
        if let d = Item(xprotect)?.changed { let old = Date().timeIntervalSince(d) > 90 * 86400; l.append(row(!old, "macOS' virus list is new", "macOS' virus list is old", "XProtect looks for known viruses by itself. Its list is from \(Say.date(d))", 1, "com.apple.Software-Update-Settings.extension")) }
        let x = tool("/usr/bin/xprotect", ["status"]).text; if x.contains("scans:") { l.append(row(!x.contains("disabled"), "macOS looks for viruses by itself", "macOS doesn't look for viruses by itself", "XProtect, when an app opens and in the background", 2)) } // since macOS 15
        let u = NSDictionary(contentsOfFile: "/Library/Preferences/com.apple.SoftwareUpdate.plist") ?? [:], off = ["CriticalUpdateInstall", "ConfigDataInstall"].contains { u[$0] as? Bool == false }
        l.append(row(!off, "Security updates come by themselves", "Security updates don't come by themselves", "Small fixes against new dangers", 1, "com.apple.Software-Update-Settings.extension"))
        let vault = tool("/usr/bin/fdesetup", ["status"]).text; if vault.contains("FileVault is") { l.append(row(vault.contains("is On"), "Your files are locked with your password", "A thief could read your files", "FileVault " + (vault.contains("is On") ? "is on" : "is off. It locks everything on this Mac with your password"), 1, privacy + "FileVault")) }
        let wall = tool("/usr/libexec/ApplicationFirewall/socketfilterfw", ["--getglobalstate"]).text; if wall.contains("State") { l.append(row(!wall.contains("State = 0"), "The firewall is on", "The firewall is off", "It stops others on the same network from reaching this Mac", 1, "com.apple.Network-Settings.extension?Firewall")) }
        let others = Set(Apps.all().filter { $0.keep == "protects the Mac" && !$0.name.lowercased().contains("vpn") }.map { $0.company == "" ? $0.name : $0.company }).sorted()
        if !others.isEmpty { l.append(Sure(part: guarding, title: "Another protection app is here too", note: "From \(others.joined(separator: ", ")). Such an app can watch all the time, which Broom doesn't do")) }
        return l
    }
    private static let xprotect = ["/private/var/protected/xprotect/XProtect.bundle", "/Library/Apple/System/Library/CoreServices/XProtect.bundle"].map { $0 + "/Contents/Info.plist" }.first { FileManager.default.fileExists(atPath: $0) } ?? ""

    // ---- what starts by itself

    // What a helper runs says a lot. These are the ways known Mac viruses come back after a restart.
    static func danger(_ words: [String]) -> String? {
        let all = words.joined(separator: " ").lowercased(), at = words.first ?? ""; func has(_ p: String) -> Bool { all.range(of: p, options: .regularExpression) != nil }
        if has(#"\b(curl|wget)\b.*(\|\s*(/\S*/)?(ba|z|da)?sh\b|\|\s*(/\S*/)?(osascript|python|perl)|\beval\b)"#) || has(#"\beval\b.*\b(curl|wget)\b"#) || has(#"(^|[;&|]\s*|-c\s+["']?)(\$\(|`)\s*(/\S*/)?(curl|wget)\b"#) || has(#"\b(curl|wget)\b.*\bchmod\b"#) { return "It downloads something and runs it" }
        if has(#"\bbase64\b.*\s(-d|--decode)\b"#) || has(#"b64decode|frombase64string"#) { return "It hides what it runs" }
        let files = words.filter { $0.hasPrefix("/") }.map { ($0 as NSString).standardizingPath }
        if files.contains(where: { f in ["/tmp/", "/private/tmp/", "/var/tmp/", "/private/var/tmp/", "/Users/Shared/", Place.downloads + "/"].contains { f.hasPrefix($0) } }) { return "It runs from a folder where nothing should start from" }
        if at.hasPrefix(Place.home + "/."), !Place.short(at).contains("/") { return "It runs a hidden file in your home folder" }
        return nil
    }
    private static func odd(_ s: Starter) -> Sure? {
        let p = NSDictionary(contentsOfFile: s.file) ?? [:]; var words = p["ProgramArguments"] as? [String] ?? []; if s.program != "" && words.first != s.program { words.insert(s.program, at: 0) }
        let on = s.on ? "" : ". It's turned off now"
        if let why = danger(words) { return Sure(part: starting, title: s.name, note: why + on + ". If you don't know it, turn it off in Startup", level: s.on ? 2 : 1, file: s.file) }
        if Probe.partOfSystem(s.program) || !s.program.hasPrefix("/") { return words.count > 1 && s.company == "" ? Sure(part: starting, title: s.name, note: "It runs a command of its own. Normal if you set it up yourself", sign: "questionmark.circle", file: s.file) : nil }
        if !FileManager.default.fileExists(atPath: s.program) { return Sure(part: starting, title: s.name, note: "Its program is gone, so it does nothing", sign: "questionmark.circle", file: s.file) }
        let seal = Apps.check(s.program); if seal.seal == .suspicious { return Sure(part: starting, title: s.name, note: seal.note + on, level: 2, file: s.program) }
        return s.company == "" ? Sure(part: starting, title: s.name, note: "It doesn't say who made it. Normal if you set it up yourself", sign: "questionmark.circle", file: s.file) : nil
    }

    // ---- internet settings that some viruses change

    // Names the file "hosts" sends somewhere else.
    static func sent(_ hosts: String) -> [String] {
        hosts.split(whereSeparator: \.isNewline).flatMap { l -> [String] in let w = (l.split(separator: "#", omittingEmptySubsequences: false).first ?? "").split(whereSeparator: \.isWhitespace).map { $0.lowercased() }; return w.count > 1 ? Array(w.dropFirst()) : [] }.filter { !["localhost", "broadcasthost", "local", "kubernetes.docker.internal", "host.docker.internal", "gateway.docker.internal"].contains($0) }
    }
    // Nobody sends these away for a good reason.
    static func serious(_ names: [String]) -> [String] {
        let big = ["apple.com", "icloud.com", "google.com", "microsoft.com", "live.com", "paypal.com", "facebook.com", "instagram.com", "github.com", "virustotal.com", "malwarebytes.com", "bitdefender.com", "norton.com", "clamav.net", "avast.com", "kaspersky.com", "sophos.com"]
        return names.filter { n in big.contains { b in ["", "www.", "accounts.", "login.", "mail.", "appleid.", "swscan.", "swcdn.", "gdmf.", "xp.", "database.", "update."].contains { n == $0 + b } } }
    }
    private static func internet() -> [Sure] {
        var l: [Sure] = []; let network = "com.apple.Network-Settings.extension"
#if TEST
        let hosts = Place.home + "/hosts"
#else
        let hosts = "/etc/hosts"
#endif
        let names = sent((try? String(contentsOfFile: hosts, encoding: .utf8)) ?? ""), bad = serious(names)
        if !bad.isEmpty { l.append(Sure(part: net, title: "Well-known websites are sent somewhere else", note: "\(bad.prefix(5).joined(separator: ", ")). This is in the file “hosts”. If you didn't do this, ask someone who knows Macs", level: 2, file: "/private/etc/hosts")) }
        else if !names.isEmpty { l.append(Sure(part: net, title: "\(Say.count(names.count, "website is", "websites are")) sent somewhere else", note: "\(names.prefix(3).joined(separator: ", "))\(names.count > 3 ? " and more" : ""). Normal if you or an app set it up", sign: "questionmark.circle", file: "/private/etc/hosts")) }
        let p = CFNetworkCopySystemProxySettings()?.takeRetainedValue() as? [String: Any] ?? [:]
        if ["HTTPEnable", "HTTPSEnable", "SOCKSEnable", "ProxyAutoConfigEnable"].contains(where: { p[$0] as? Int == 1 }) { let by = (p["HTTPSProxy"] ?? p["HTTPProxy"] ?? p["SOCKSProxy"] ?? p["ProxyAutoConfigURLString"]) as? String ?? "another computer"; l.append(Sure(part: net, title: "Your internet goes through a proxy", note: "\(by). Normal for work, school or a VPN. If you don't know it, turn it off under Details, Proxies", level: 1, pane: network)) }
        let said = tool("/usr/sbin/system_profiler", ["SPConfigurationProfileDataType", "-json"]).text
        if let o = try? JSONSerialization.jsonObject(with: Data(said.utf8)) as? [String: Any], let a = o["SPConfigurationProfileDataType"] as? [Any], !a.isEmpty { l.append(Sure(part: net, title: "A profile controls some settings", note: "Normal for work or school. If this is only your Mac, look at it and remove what you don't know", level: 1, pane: "com.apple.Profiles-Settings.extension")) }
        if !l.contains(where: { $0.level != nil }) { l.append(Sure(part: net, title: "Nothing sends your internet away", note: "No proxy, no profile, no well-known website changed", level: 0)) }
        return l
    }
}

// ---- the virus scan. ClamAV is a free scanner with an open list of known viruses. It's the user's own copy, Broom only starts it.

struct Verdict: Equatable { var threat = "", trouble = "" } // no threat and no trouble: nothing was found

enum Virus {
    static var scanner: String? {
#if TEST
        let at = [Place.home + "/clam/clamscan"]
#else
        let at = ["/opt/homebrew/bin/clamscan", "/usr/local/bin/clamscan", "/usr/local/clamav/bin/clamscan"]
#endif
        return at.first { FileManager.default.isExecutableFile(atPath: $0) }
    }
    static var folder: String { Place.data + "/Virus list" }
    static var made: Date? { ((try? Item.inside(folder)) ?? []).filter { ["cvd", "cld"].contains($0.ext) }.map(\.changed).max() }
    private static let toolMade: Set = ["node_modules", ".git", ".venv", "venv", "build", "bin", "obj", "intermediates", "DerivedData", "Pods"] // what programming tools make by themselves, thousands of files
    static let limit: Int64 = 100_000_000 // ClamAV leaves bigger files out
    static let risky: Set = ["", "dmg", "pkg", "mpkg", "xip", "iso", "zip", "rar", "7z", "gz", "tgz", "tar", "bz2", "xz", "jar", "exe", "dll", "msi", "scr", "bat", "cmd", "vbs", "ps1", "lnk", "sh", "command", "tool", "scpt", "applescript", "workflow", "terminal", "dylib", "so", "pdf", "doc", "docm", "xls", "xlsm", "ppt", "pptm", "rtf", "crx", "xpi"] // docx, xlsx and pptx can't hold a program, and take ClamAV very long

    // What can carry a virus: downloads and documents of the risky kinds, also inside apps there, the main program of every app, and what starts by itself.
    static func files(_ t: Tell) throws -> (list: [String], closed: Int) {
        var l: [String] = [], seen = Set<String>(), closed = 0; func add(_ i: Item) { if !i.folder && !i.link && !i.cloudOnly && i.bytes > 0 && i.bytes <= limit && !i.path.contains(where: \.isNewline) && seen.insert(i.path).inserted { l.append(i.path) } }
        for a in Apps.all() { if let run = Bundle(path: a.path)?.executablePath, let i = Item(run) { add(i) } }
        for s in Startup.all() { for w in [s.program] + (NSDictionary(contentsOfFile: s.file)?["ProgramArguments"] as? [String] ?? []) where w.hasPrefix("/") && !Probe.partOfSystem(w) { if let i = Item(w) { add(i) } } }
        for i in (try? Item.inside(Place.home)) ?? [] where i.name.hasPrefix(".") { add(i) } // where some viruses hide
        var stack = ["Downloads", "Desktop", "Documents"].map { Place.home + "/" + $0 }.filter { FileManager.default.fileExists(atPath: $0) }
        while let dir = stack.popLast() {
            try t(-1); guard let items = try? Item.inside(dir) else { closed += 1; continue }
            for i in items { if i.folder { if !i.link && !i.cloudOnly && !Files.library(i) && !toolMade.contains(i.name) { stack.append(i.path) } } else if risky.contains(i.ext) && (i.ext != "" || access(i.path, X_OK) == 0) { add(i) } }
        }
        return (l, closed)
    }

    // The newest list, at most once a day. Nothing about the user is sent. Keeps the old one if there's no internet.
    static func refresh(_ t: Tell) throws {
        guard let s = scanner else { return }; if let d = made, Date().timeIntervalSince(d) < 86400, let c = Item(folder + "/checked"), Date().timeIntervalSince(c.changed) < 86400 { return }
        try FileManager.default.createDirectory(atPath: folder, withIntermediateDirectories: true); let set = folder + "/freshclam.conf"; try "DatabaseMirror database.clamav.net\n".write(toFile: set, atomically: true, encoding: .utf8)
        if try tool((s as NSString).deletingLastPathComponent + "/freshclam", ["--config-file=" + set, "--datadir=" + folder], t, { _ in }) == 0 { try Data().write(to: URL(fileURLWithPath: folder + "/checked")) }
    }

    // One line of ClamAV: "/a/b.zip: Name.Of.Virus FOUND"
    static func parse(_ line: String) -> (path: String, name: String)? {
        guard line.hasSuffix(" FOUND"), let r = line.range(of: ": ", options: .backwards) else { return nil }; return (String(line[..<r.lowerBound]), String(line[r.upperBound...].dropLast(6)))
    }

    // Nil when ClamAV couldn't work. A virus inside an app counts for the whole app.
    // ClamAV uses one core and about 1 GB of RAM, so a Mac with enough RAM runs two or more at a time. Small files go first, so the percentage moves from the start.
    // "unsure" is what ClamAV couldn't look inside of. It only says so when it's asked, as for one file.
    static func scan(_ files: [String], _ t: Tell, more: [String] = []) throws -> (bad: [Choice], looked: Int, unsure: String)? {
        guard let s = scanner else { return nil }; let size = Dictionary(files.map { ($0, Double(Item($0)?.bytes ?? 0) + 20_000) }) { a, _ in a }, total = max(1, size.values.reduce(0, +)), many = max(1, min(4, Int(Probe.ramTotal / 8_000_000_000), files.count))
        var parts = [[String]](repeating: [], count: many); for (i, f) in files.sorted(by: { size[$0]! > size[$1]! }).enumerated() { parts[i % many].append(f) }
        var bad: [Choice] = [], looked = 0, unsure = "", done = 0.0, all = Set(files), wrong: Error?, broken = false; let lock = NSLock()
        DispatchQueue.concurrentPerform(iterations: many) { n in
            let names = folder + "/files \(n).txt"; defer { try? FileManager.default.removeItem(atPath: names) }; var mine = 0
            do {
                try parts[n].reversed().joined(separator: "\n").write(toFile: names, atomically: true, encoding: .utf8)
                _ = try tool(s, ["--database=" + folder, "--file-list=" + names, "--no-summary"] + more, t) { l in
                    lock.lock(); defer { lock.unlock() }; let f = parse(l), path = f?.path ?? l.range(of: ": ", options: .backwards).map { String(l[..<$0.lowerBound]) } ?? ""; guard all.remove(path) != nil else { return }
                    mine += 1; done += size[path] ?? 0; if f != nil || l.hasSuffix(": OK") || l.hasSuffix(": Empty file") { looked += 1 }
                    if let f = f, f.name.hasPrefix("Heuristics.Encrypted") || f.name.hasPrefix("Heuristics.Limits") { unsure = f.name } else if let f = f, let i = Item(Probe.owner(path)), !bad.contains(where: { $0.path == i.path }) { bad.append(Choice(path: i.path, name: i.name, note: f.name, bytes: i.bytes, folder: i.folder, when: i.changed)) }
                    try? t(100 * done / total)
                }
            } catch { lock.lock(); wrong = error; lock.unlock() }
            lock.lock(); if mine == 0 && !parts[n].isEmpty { broken = true }; lock.unlock()
        }
        if let e = wrong { throw e }; return broken ? nil : (bad, looked, unsure)
    }

    // ---- one file, such as a download before it's opened

    // Why a file can't be looked at, or "". An app is a folder on a Mac, but one thing for its user.
    static func unfit(_ path: String) -> String {
        guard let i = Item(path) else { return "Broom can't find that file." }
        if i.link { return "That's only a link to another file. Choose the file itself." }
        if i.cloudOnly { return "That file is only in iCloud. Download it first, with the small cloud next to its name in Finder." }
        if i.folder && i.ext != "app" { return "That's a folder. Broom looks at one file at a time." }
        return !i.folder && i.bytes == 0 ? "That file is empty, so there's nothing to scan." : ""
    }
    static func one(_ path: String, _ t: Tell) throws -> Verdict {
        var l: [Item] = [], stack: [String] = [], closed = 0; if let i = Item(path) { if i.folder { stack = [path] } else { l = [i] } }
        while let dir = stack.popLast() { try t(-1); guard let items = try? Item.inside(dir) else { closed += 1; continue }; for i in items where !i.link { if i.folder { stack.append(i.path) } else if i.bytes > 0 { l.append(i) } } }
        let fit = l.filter { $0.bytes <= 2_000_000_000 && !$0.cloudOnly && !$0.path.contains(where: \.isNewline) } // 2 GB is the most ClamAV takes
        if fit.isEmpty { return Verdict(trouble: l.isEmpty ? "macOS didn't let Broom read it." : "It's over 2 GB, which is too big for ClamAV.") }
        try refresh(t); if made == nil { return Verdict(trouble: "The virus list didn't arrive. Check the internet and try again.") }
        guard let r = try scan(fit.map(\.path), t, more: ["--alert-encrypted=yes", "--alert-exceeds-max=yes", "--max-filesize=2000M", "--max-scansize=2000M", "--max-scantime=600000"]) else { return Verdict(trouble: "ClamAV couldn't look at it.") }
        if let b = r.bad.first { return Verdict(threat: b.note) }
        if Item(path) == nil { return Verdict(trouble: "It's gone. Your antivirus may have taken it away already.") }
        if r.unsure.hasPrefix("Heuristics.Encrypted") { return Verdict(trouble: "It's locked with a password, so ClamAV can't look inside. Be careful if a stranger sent you the password.") }
        if r.unsure != "" { return Verdict(trouble: "There's too much in it for ClamAV to look at all of it.") }
        return r.looked < l.count || closed > 0 ? Verdict(trouble: "ClamAV couldn't look at all of it.") : Verdict()
    }
}
