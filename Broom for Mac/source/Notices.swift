// What Broom does while its window is closed. Everything here is off until the user turns it on, and only looks.
// 1. A short look once a day: what is new since last time.
// 2. "RAM this week": every 30 minutes a note of which apps use the most RAM.
// macOS' own launchd starts Broom for a moment, without a window, and it ends by itself.
import AppKit
import UserNotifications

enum Job: String, CaseIterable {
    case daily, ram
    var label: String { "com.markus1525.broom." + rawValue }
    var word: String { self == .daily ? "--check" : "--note" }
    var file: String { Place.library + "/LaunchAgents/" + label + ".plist" }
    var on: Bool { FileManager.default.fileExists(atPath: file) }

    func plist(_ program: String) -> [String: Any] {
        var p: [String: Any] = ["Label": label, "ProgramArguments": [program, word], "ProcessType": "Background", "AssociatedBundleIdentifiers": "com.markus1525.broom"]
        if self == .daily { p["StartCalendarInterval"] = ["Hour": 19, "Minute": 0] } else { p["StartInterval"] = 1800 }; return p
    }
    // Returns what went wrong, or "".
    func turn(_ on: Bool, program: String = Bundle.main.executablePath ?? "") -> String {
        if on && program.contains("/AppTranslocation/") { return "Move Broom to the Applications folder first, and open it there." } // macOS runs it from a place that is gone later
        launchd(["bootout", "gui/\(getuid())/" + label]) // also before a new file, or the old one would stay
        do {
            if !on { if self.on { try FileManager.default.removeItem(atPath: file) }; return "" }
            try FileManager.default.createDirectory(atPath: (file as NSString).deletingLastPathComponent, withIntermediateDirectories: true)
            try PropertyListSerialization.data(fromPropertyList: plist(program), format: .xml, options: 0).write(to: URL(fileURLWithPath: file), options: .atomic)
        } catch { return error.localizedDescription }
        launchd(["enable", "gui/\(getuid())/" + label]); if launchd(["bootstrap", "gui/\(getuid())", file]) { return "" }
        try? FileManager.default.removeItem(atPath: file); return "macOS didn't take it."
    }
    // Broom was moved: the file still names the old place.
    func renew() { if on, let p = (NSDictionary(contentsOfFile: file)?["ProgramArguments"] as? [String])?.first, !FileManager.default.fileExists(atPath: p) { _ = turn(true) } }
    @discardableResult private func launchd(_ a: [String]) -> Bool {
#if TEST
        return true // the test copy only writes the file, in its own folder
#else
        return tool("/bin/launchctl", a).ok
#endif
    }
}

struct Notice: Codable, Identifiable { var id = UUID(); var when = Date(); var title: String; var text: String; var page: String } // page: storage, apps, startup or safety

enum Notices {
    private static var file: String { Place.data + "/notices.json" }
    private static var known: String { Place.data + "/seen.json" }
    static func all() -> [Notice] { let d = JSONDecoder(); d.dateDecodingStrategy = .iso8601; return (try? d.decode([Notice].self, from: Data(contentsOf: URL(fileURLWithPath: file)))) ?? [] } // newest first
    static func unread() -> Int { let seen = Double(Prefs.get("read")) ?? 0; return all().filter { $0.when.timeIntervalSince1970 > seen }.count }
    static func markRead() { Prefs.set("read", "\(Date().timeIntervalSince1970)") }

    // Compares with last time and looks at the free space.
    @discardableResult static func look() -> [Notice] {
        var found: [Notice] = []; let past = all(), apps = Apps.all(), starts = Startup.all().filter { s in s.on && !Job.allCases.contains { $0.label == s.label } }
        func add(_ title: String, _ text: String, _ page: String, _ days: Double) { if !past.contains(where: { $0.title == title && Date().timeIntervalSince($0.when) < days * 86400 }) { found.append(Notice(title: title, text: text, page: page)) } }
        let seen = Set((try? JSONDecoder().decode([String].self, from: Data(contentsOf: URL(fileURLWithPath: known)))) ?? [])
        if !seen.isEmpty { // the first look only remembers what is here now
            for a in apps.filter({ !seen.contains("app " + $0.name) }).prefix(5) {
                let s = Apps.check(a.path).seal
                if s == .suspicious { add("\(a.name) looks suspicious", "It's new, and something about its company doesn't add up.", "apps", 1) }
                else { add("New app: \(a.name)", "Made by \(a.company == "" ? "an unnamed company" : a.company)\(s == .confirmed ? ", confirmed." : ", not confirmed.") If you didn't install it, take a look.", "apps", 1) }
            }
            for s in starts.filter({ !seen.contains("start " + $0.label) }).prefix(5) { add("\(s.name) now starts by itself", "Turn it off if you don't need it right after you log in.", "startup", 1) }
        }
        _ = Store.write(Set(apps.map { "app " + $0.name } + starts.map { "start " + $0.label }).sorted(), known)
        let d = Probe.disk(); if d.total > 0, d.free * 10 < d.total { add("Storage is nearly full", "\(Say.size(d.free)) is left. Broom can show you what to clear.", "storage", 7) }
        let junk = ((try? Clean.scan(apps, Tell())) ?? []).reduce(0) { $0 + $1.bytes }; if junk > 5_000_000_000 { add("There are many temporary files", "\(Say.size(junk)) can be cleaned.", "storage", 7) } // caches grow back, so a few GB are normal on a Mac
        if Weekly.safety.due { add("Time for the weekly safety check", "It takes a few seconds, and only looks.", "safety", 7) }
        if !found.isEmpty { _ = Store.write(Array((found + past).prefix(50)), file) }; return found
    }

    // ---- macOS' notifications. The test copy never asks for them.

    static func allow(_ done: @escaping (Bool) -> Void) {
#if TEST
        done(true)
#else
        UNUserNotificationCenter.current().requestAuthorization(options: [.alert]) { ok, _ in DispatchQueue.main.async { done(ok) } }
#endif
    }
    static func pop(_ title: String, _ text: String, _ page: String, _ done: @escaping (Bool) -> Void) {
#if TEST
        done(false)
#else
        let c = UNMutableNotificationContent(); c.title = title; c.body = text; c.userInfo = ["page": page]
        UNUserNotificationCenter.current().getNotificationSettings { s in
            guard s.authorizationStatus == .authorized else { done(false); return }
            UNUserNotificationCenter.current().add(UNNotificationRequest(identifier: UUID().uuidString, content: c, trigger: nil)) { done($0 == nil) }
        }
#endif
    }

    // What launchd starts. No window.
    static func daily() {
        guard Prefs.get("agreed") == "yes", case let l = look(), let f = l.first else { return }; let more = l.count - 1, wait = DispatchSemaphore(value: 0)
        pop(f.title, f.text + (more > 0 ? " And \(more) more in Broom." : ""), f.page) { _ in wait.signal() }; _ = wait.wait(timeout: .now() + 10)
    }
}

// Two reminders, once a week and only when Broom is opened.
enum Weekly {
    case cleaning, safety
    private var key: String { self == .cleaning ? "weekly" : "safety weekly" }
    private var last: String { self == .cleaning ? "cleaned" : "safety checked" }
    var on: Bool { Prefs.on(key) }
    func turn(_ on: Bool) { Prefs.set(key, on) }
    func done() { Prefs.set(last, "\(Date().timeIntervalSince1970)") }
    var when: Double { Double(Prefs.get(last)) ?? 0 } // 0: never
    var due: Bool { on && Date().timeIntervalSince1970 - when >= 7 * 86400 }
}

// Which apps used the most RAM over seven days.
enum RamLog {
    struct Look: Codable { var when = Date(); var apps: [One] }
    struct One: Codable { let name: String, path: String, bytes: Int64 }
    struct Sum: Identifiable { let name: String, path: String; var all: Int64 = 0, most: Int64 = 0, times: Int64 = 0; var id: String { path }; var average: Int64 { all / max(1, times) } }
    private static var file: String { Place.data + "/ram.json" }
    static func looks() -> [Look] { let d = JSONDecoder(); d.dateDecodingStrategy = .iso8601; return ((try? d.decode([Look].self, from: Data(contentsOf: URL(fileURLWithPath: file)))) ?? []).filter { abs($0.when.timeIntervalSinceNow) < 7 * 86400 } } // older ones go with the next note
    // Not more often than every ten minutes.
    static func note() {
        guard Prefs.get("agreed") == "yes", Job.ram.on else { return }; let old = looks(); if let l = old.last, abs(l.when.timeIntervalSinceNow) < 600 { return }
        _ = Store.write(old + [Look(apps: Probe.running().apps.filter { $0.name != "Broom" && $0.memory >= 30_000_000 }.prefix(12).map { One(name: $0.name, path: $0.path, bytes: $0.memory) })], file)
    }
    static func week(_ l: [Look]) -> [Sum] {
        var r: [String: Sum] = [:]; for a in l.flatMap(\.apps) { var s = r[a.path] ?? Sum(name: a.name, path: a.path); s.all += a.bytes; s.most = max(s.most, a.bytes); s.times += 1; r[a.path] = s }
        return r.values.sorted { $0.average > $1.average }
    }
}

// The battery's health once a month, to see if it gets weaker.
enum BatteryLog {
    private static var file: String { Place.data + "/battery.json" }
    static func all() -> [String: Int] { (try? JSONDecoder().decode([String: Int].self, from: Data(contentsOf: URL(fileURLWithPath: file)))) ?? [:] } // "2026-12": 91
    static func add(_ health: Int, _ d: Date = Date()) { let c = Calendar(identifier: .gregorian).dateComponents([.year, .month], from: d), k = String(format: "%04d-%02d", c.year!, c.month!); var l = all(); if health > 0, l[k] == nil { l[k] = health; _ = Store.write(l, file) } }
    static func name(_ month: String) -> String { let p = month.split(separator: "-").compactMap { Int($0) }; return p.count == 2 && (1...12).contains(p[1]) ? ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"][p[1] - 1] + " \(p[0])" : month }
}
