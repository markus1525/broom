// Two lists on the page Safety: what the extensions of each browser may do, and which apps may use the camera, the microphone and the screen.
// Both only look. From a browser Broom takes the names and permissions of its extensions, never history, cookies or passwords. Changes are made in the browser or in System Settings.
import AppKit

struct Browser { let name: String, bundle: String, page: String, folder: String, privacy: String, hint: String }

enum Extensions {
    static let all = [Browser(name: "Safari", bundle: "com.apple.Safari", page: "", folder: "", privacy: "", hint: "Turn on Prevent cross-site tracking"), Browser(name: "Chrome", bundle: "com.google.Chrome", page: "chrome://extensions", folder: "Google/Chrome", privacy: "chrome://settings/cookies", hint: "Choose Block third-party cookies"), Browser(name: "Edge", bundle: "com.microsoft.edgemac", page: "edge://extensions", folder: "Microsoft Edge", privacy: "edge://settings/privacy", hint: "Under Tracking prevention, choose Balanced or Strict"),
                      Browser(name: "Brave", bundle: "com.brave.Browser", page: "brave://extensions", folder: "BraveSoftware/Brave-Browser", privacy: "brave://settings/shields", hint: "Under Trackers & ads blocking, choose Standard or Aggressive"), Browser(name: "Arc", bundle: "company.thebrowser.Browser", page: "arc://extensions", folder: "Arc/User Data", privacy: "arc://settings/cookies", hint: "Choose Block third-party cookies"), Browser(name: "Vivaldi", bundle: "com.vivaldi.Vivaldi", page: "vivaldi://extensions", folder: "Vivaldi", privacy: "vivaldi://settings/privacy", hint: "Under Tracker and Ad Blocking, choose Block Trackers"),
                      Browser(name: "Opera", bundle: "com.operasoftware.Opera", page: "opera://extensions", folder: "com.operasoftware.Opera", privacy: "opera://settings/privacy", hint: "Turn on Block trackers"), Browser(name: "Firefox", bundle: "org.mozilla.firefox", page: "about:addons", folder: "Firefox/Profiles", privacy: "about:preferences#privacy", hint: "Under Enhanced Tracking Protection, choose Standard or Strict")]
    typealias Map = [String: Any]
    private struct One { var name = "", why = "", level: Int?, profiles = 0, on = false, may = Set<String>(), sites = Set<String>() }

    // ---- what the permissions mean

    // The websites as short names. "*" stands for every website.
    static func places(_ sites: Set<String>) -> [String] {
        Set(sites.compactMap { s -> String? in
            if s == "<all_urls>" { return "*" }; guard let r = s.range(of: #"^(\*|https?|wss?)://"#, options: [.regularExpression, .caseInsensitive]) else { return nil } // its own pages and files on the Mac
            var h = s[r.upperBound...].prefix { $0 != "/" }.lowercased(); for p in ["*.", "www."] where h.hasPrefix(p) { h = String(h.dropFirst(p.count)) }
            return h.contains(".") || h.hasPrefix("localhost") ? h : "*" // "*.com" is as good as every website
        }).sorted()
    }
    private static func and(_ l: [String]) -> String { l.count < 2 ? l.joined() : l.dropLast().joined(separator: ", ") + " and " + l.last! }

    static func can(_ may: Set<String>, _ sites: Set<String>) -> String {
        let p = places(sites), all = p.contains("*"); var l: [String] = [], sees: [String] = []
        if all { l.append("Can read and change every website") } else if !p.isEmpty { l.append("Can read and change " + (p.count <= 2 ? and(p) : "\(p[0]), \(p[1]) and \(p.count - 2) more")) }
        if may.contains("history") { sees.append("your history") } else if !all && (may.contains("tabs") || may.contains("webNavigation")) { sees.append("which pages are open") }
        for (k, v) in [("cookies", "cookies"), ("bookmarks", "bookmarks"), ("downloads", "downloads"), ("clipboardRead", "what you copy")] where may.contains(k) && (k != "cookies" || !p.isEmpty) { sees.append(v) }
        if !sees.isEmpty { l.append("Sees " + and(sees)) }
        for (k, v) in [("debugger", "Can control the whole browser"), ("proxy", "Can send your internet another way"), ("management", "Can turn other extensions off"), ("nativeMessaging", "Talks to an app on this Mac")] where may.contains(k) { l.append(v) }
        return l.isEmpty ? "Asks for nothing special" : l.joined(separator: ". ")
    }

    // ---- reading

    // Nil when the file isn't there. Throws when it can't be read.
    private static func json(_ file: String) throws -> Map? { FileManager.default.fileExists(atPath: file) ? try JSONSerialization.jsonObject(with: Data(contentsOf: URL(fileURLWithPath: file)), options: .json5Allowed) as? Map : nil }
    private static func words(_ o: Any?) -> Set<String> { Set((o as? [Any] ?? []).flatMap { ($0 as? String).map { [$0] } ?? ($0 as? Map).map { Array($0.keys) } ?? [] }) }
    private static func asks(_ m: Map) -> (may: Set<String>, sites: Set<String>) { let p = words(m["permissions"]); return (p, p.union(words(m["host_permissions"])).union((m["content_scripts"] as? [Map] ?? []).flatMap { words($0["matches"]) })) }

    // Many extensions keep their name in a file for each language.
    private static func name(_ m: Map, _ folder: String) -> String {
        let n = (m["name"] as? String ?? "").trimmingCharacters(in: .whitespacesAndNewlines); guard n.hasPrefix("__MSG_"), n.hasSuffix("__") else { return n }; let key = n.dropFirst(6).dropLast(2).lowercased()
        for lang in ["en", "en_US", "en_GB", m["default_locale"] as? String ?? ""] where lang != "" && !lang.contains("/") && !lang.contains(".") {
            if let d = try? json("\(folder)/_locales/\(lang)/messages.json"), let t = (d.first { $0.key.lowercased() == key }?.value as? Map)?["message"] as? String, t != "" { return t.trimmingCharacters(in: .whitespacesAndNewlines) }
        }
        return ""
    }
    private static func add(_ all: inout [String: One], _ id: String, _ name: String, _ on: Bool, _ level: Int?, _ why: String, _ may: Set<String>, _ sites: Set<String>) {
        var o = all[id] ?? One(); if o.name == "" { o.name = name }; o.profiles += 1; o.on = o.on || on; if (level ?? -1) > (o.level ?? -1) { o.level = level; o.why = why } else if o.why == "" { o.why = why }; o.may.formUnion(may); o.sites.formUnion(sites); all[id] = o
    }

    // Chrome and its relatives. False when a list was there, but couldn't be read.
    private static func chrome(_ top: String, _ all: inout [String: One]) -> Bool {
        guard let inside = try? Item.inside(top) else { return false }; var ok = true
        for dir in [top] + inside.filter({ $0.folder && !["System Profile", "Guest Profile"].contains($0.name) }).map(\.path) {
            var found: [String: Map] = [:]
            for f in ["Secure Preferences", "Preferences"] { do { for (id, v) in (try json(dir + "/" + f)?["extensions"] as? Map)?["settings"] as? Map ?? [:] { if let v = v as? Map { found[id] = (found[id] ?? [:]).merging(v) { a, _ in a } } } } catch { ok = false } }
            for (id, v) in found {
                let from = v["location"] as? Int ?? 0, path = v["path"] as? String ?? ""; if [0, 5, 10].contains(from) || path == "" { continue } // 5 and 10 are parts of the browser itself, and 0 was removed
                let folder = path.hasPrefix("/") ? path : dir + "/Extensions/" + path; guard FileManager.default.fileExists(atPath: folder), let m = v["manifest"] as? Map ?? (try? json(folder + "/manifest.json")), m["theme"] == nil, m["app"] == nil else { continue }
                var on = v["state"] as? Int != 0 && (v["disable_reasons"] as? [Any])?.isEmpty ?? (v["disable_reasons"] as? Int ?? 0 == 0), bad = v["blacklist_state"] as? Int ?? 0, more = v["omaha_blocklist_state"] as? Int ?? 0
                let store = v["from_webstore"] as? Bool == true || ["https://clients2.google.com/", "https://edge.microsoft.com/", "https://extension-updates.opera.com/"].contains { (m["update_url"] as? String ?? "").hasPrefix($0) }; var level: Int?, note = ""
                if bad == 1 || more & 1 != 0 { level = 2; on = false; note = "Your browser calls it harmful and blocked it. Remove it there" } else if (2...4).contains(bad) || more & 14 != 0 { level = 1; note = "Your browser warns about it" }
                else if [4, 8].contains(from) { level = 1; note = "It comes from a folder on this Mac, not from a store. Normal if you or an app of yours put it there" }
                else if [7, 9].contains(from) { level = 1; note = "A rule put it there and keeps it on. Normal for work or school. If this Mac is only yours, look into it" }
                else if !store { level = 1; note = "It isn't from the browser's store" } else if from != 1 && v["was_installed_by_default"] as? Bool != true { note = "Another app added it" }
                var a = asks(m); if let now = v["active_permissions"] as? Map { a = (words(now["api"]), words(now["explicit_host"]).union(words(now["scriptable_host"]))) } // what it may do now. Without that, what it asks for
                add(&all, id, name(m, folder), on, on || level == 2 ? level : nil, note, a.may, a.sites)
            }
        }
        return ok
    }
    private static func firefox(_ top: String, _ all: inout [String: One]) -> Bool {
        guard let inside = try? Item.inside(top) else { return false }; var ok = true
        for dir in inside where dir.folder {
            do { for x in try json(dir.path + "/extensions.json")?["addons"] as? [Map] ?? [] {
                let place = x["location"] as? String ?? ""; if x["type"] as? String != "extension" || x["hidden"] as? Bool == true || place.hasPrefix("app-builtin") || place.hasPrefix("app-system") { continue } // parts of Firefox itself
                var on = x["active"] as? Bool == true; let bad = x["blocklistState"] as? Int ?? 0, p = x["userPermissions"] as? Map ?? [:]; var level: Int?, note = ""
                if bad == 2 { level = 2; on = false; note = "Firefox calls it harmful and blocked it. Remove it there" } else if bad != 0 { level = 1; note = "Firefox warns about it" } else if let s = x["signedState"] as? Int, s <= 0 { level = 1; note = "Mozilla didn't check it" } else if x["foreignInstall"] as? Bool == true { note = "Another app added it" }
                add(&all, x["id"] as? String ?? "", (x["defaultLocale"] as? Map)?["name"] as? String ?? "", on, on || level == 2 ? level : nil, note, words(p["permissions"]), words(p["origins"]))
            } } catch { ok = false }
        }
        return ok
    }
    // macOS knows the extensions for Safari, because each belongs to an app. Only Safari knows which are on.
    private static func safari() -> [Sure] {
#if TEST
        let ask = Place.home + "/pluginkit"
#else
        let ask = "/usr/bin/pluginkit"
#endif
        var l: [Sure] = []
        for kind in ["com.apple.Safari.web-extension", "com.apple.Safari.extension", "com.apple.Safari.content-blocker"] {
            var path = "", name = ""
            for line in tool(ask, ["-mvvv", "-p", kind]).text.split(separator: "\n") {
                let p = line.components(separatedBy: " = ").map { $0.trimmingCharacters(in: .whitespaces) }; guard p.count == 2 else { continue }
                if p[0] == "Path" { path = p[1]; name = "" } else if p[0] == "Display Name" { name = p[1] } else if p[0] == "Parent Name", path != "" {
                    let m = try? json(path + "/Contents/Resources/manifest.json"), a = m.map(asks)
                    let what = a.map { can($0.may, $0.sites) } ?? (kind.hasSuffix("blocker") ? "Blocks parts of websites, and can't read them" : "Safari shows what it can read")
                    if !l.contains(where: { $0.title == name && $0.note.contains("Part of \(p[1])") }) { l.append(Sure(part: "Safari", title: name, note: what + ". Part of \(p[1])", sign: "puzzlepiece.extension", app: Probe.owner(path))) }; path = ""
                }
            }
        }
        l.sort { $0.title.localizedCaseInsensitiveCompare($1.title) == .orderedAscending }
        return [Sure(part: "Safari", title: l.isEmpty ? "No extensions" : Say.count(l.count, "extension", "extensions"), note: l.isEmpty ? "Apps can bring some along" : "Only Safari knows which are on. You turn them on or off in its Settings, under Extensions", sign: "globe", from: "com.apple.Safari")] + l
    }

    // What needs a look comes first, then what is on, then what reads every website.
    private static func rank(_ x: One) -> Int { (x.level ?? -1) * 4 + (x.on ? 2 : 0) + (places(x.sites).contains("*") ? 1 : 0) }

    // For each browser one line that sums it up, then its extensions: what needs a look first, and the ones that are off last.
    static func look(_ t: Tell) throws -> [Sure] {
        var l: [Sure] = []
        for (i, b) in all.enumerated() {
            try t(100 * Double(i) / Double(all.count)); if b.folder == "" { l += safari(); continue }
            let top = Place.library + "/Application Support/" + b.folder; guard FileManager.default.fileExists(atPath: top) else { continue }
            var found: [String: One] = [:]; let ok = b.name == "Firefox" ? firefox(top, &found) : chrome(top, &found); if found.isEmpty && ok && !installed(b) { continue } // some apps leave an empty folder for a browser that isn't here
            let n = found.count, on = found.values.filter(\.on).count, wide = found.values.filter { $0.on && places($0.sites).contains("*") }.count
            l.append(Sure(part: b.name, title: n == 0 ? (ok ? "No extensions" : "Broom couldn't read its list") : "\(on) on" + (n > on ? ", \(n - on) off" : ""),
                          note: (n == 0 ? "" : wide == 0 ? "None of them can read every website. " : "\(wide) of them can read every website. Ad blockers and translators need that, but keep only what you use. ") + (n > 0 && !ok ? "Broom couldn't read all of them. " : "") + "You turn them off or remove them in \(b.name)", sign: "globe", from: b.bundle))
            l += found.values.sorted { a, z in let r = rank(a), t = rank(z); return r != t ? r > t : a.name.localizedCaseInsensitiveCompare(z.name) == .orderedAscending }.map { x in
                Sure(part: b.name, title: x.name == "" ? "An extension without a name" : x.name, note: (x.on ? "" : "Off. ") + (x.why == "" ? "" : x.why + ". ") + can(x.may, x.sites) + (x.profiles > 1 ? ". In \(x.profiles) profiles" : ""), sign: "puzzlepiece.extension", level: x.level) }
        }
        try t(100); return l
    }
    static func installed(_ b: Browser) -> Bool {
#if TEST
        return true
#else
        return NSWorkspace.shared.urlForApplication(withBundleIdentifier: b.bundle) != nil
#endif
    }
}

enum Uses {
    // macOS keeps the answers for the camera and the microphone for each user, and the ones for the screen for the whole Mac. Both files open only with Full Disk Access.
    private static var lists: [String] {
#if TEST
        return [Place.home + "/uses.db", Place.home + "/screen.db"]
#else
        return [Place.library + "/Application Support/com.apple.TCC/TCC.db", "/Library/Application Support/com.apple.TCC/TCC.db"]
#endif
    }
    // Who asked, and if it may. Nil when macOS didn't let Broom read it.
    static func read(_ what: String) -> [(who: String, may: Bool)]? {
        let r = tool("/usr/bin/sqlite3", ["-init", "/dev/null", "-readonly", "-batch", "-separator", "\t", lists[what == "ScreenCapture" ? 1 : 0], "select client, max(auth_value) from access where service = 'kTCCService\(what)' group by client order by client"])
        return r.ok ? r.text.split(separator: "\n").compactMap { let p = $0.split(separator: "\t"); return p.count == 2 && ["0", "2", "3"].contains(p[1]) ? (String(p[0]), p[1] != "0") : nil } : nil
    }

    static func look(_ t: Tell) throws -> [Sure] {
        let apps = Apps.all(); var l: [Sure] = [], seals: [String: (seal: Apps.Seal, note: String)] = [:]
        func find(_ who: String) -> (name: String, path: String) {
            if who.hasPrefix("/") { let p = Probe.owner(who); return ((p as NSString).lastPathComponent.replacingOccurrences(of: ".app", with: ""), FileManager.default.fileExists(atPath: p) ? p : "") }
            if let a = apps.first(where: { $0.bundle == who }) { return (a.name, a.path) }
#if !TEST
            if let u = NSWorkspace.shared.urlForApplication(withBundleIdentifier: who) { return (FileManager.default.displayName(atPath: u.path).replacingOccurrences(of: ".app", with: ""), u.path) }
#endif
            return (who, "")
        }
        for (i, x) in [("Camera", "the camera", "Camera", "video"), ("Microphone", "the microphone", "Microphone", "mic"), ("Screen", "the screen", "ScreenCapture", "display")].enumerated() {
            try t(33 * Double(i)); let pane = "com.apple.preference.security?Privacy_" + x.2
            guard let all = read(x.2) else { l.append(Sure(part: x.0, title: "macOS didn't let Broom read this list", note: "Look in System Settings", sign: x.3, pane: pane)); continue }
            let may = all.filter(\.may).map { ($0.who, find($0.who)) }, not = Set(all.filter { !$0.may }.map { find($0.who).name }).sorted()
            l.append(Sure(part: x.0, title: !may.isEmpty ? "\(Say.count(may.count, "app", "apps")) may use \(x.1)" : not.isEmpty ? "No app has asked for \(x.1) yet" : "No app may use \(x.1)", note: (not.isEmpty ? "" : "Not allowed: \(not.joined(separator: ", ")). ") + "Apple's own apps don't need to ask", sign: x.3, pane: pane))
            var rows: [Sure] = []
            for (n, (who, a)) in may.enumerated() {
                try t(33 * (Double(i) + Double(n) / Double(may.count)))
                if a.path == "" { rows.append(Sure(part: x.0, title: a.name, note: "Broom can't find it. It may be gone, or a part of another app", sign: "questionmark.circle")); continue }
                let s = seals[a.path] ?? Apps.check(a.path); seals[a.path] = s; let company = apps.first { $0.path == a.path }?.company ?? ""
                rows.append(Sure(part: x.0, title: a.name, note: s.seal == .suspicious ? s.note : who.hasPrefix("/") && !a.path.hasSuffix(".app") ? "A program, not an app. It's in \(Place.short((a.path as NSString).deletingLastPathComponent))" : company == "" ? s.note : "From \(company)", level: s.seal == .suspicious ? 2 : nil, file: a.path, app: a.path))
            }
            l += rows.sorted { ($0.level ?? -1) != ($1.level ?? -1) ? ($0.level ?? -1) > ($1.level ?? -1) : $0.title.localizedCaseInsensitiveCompare($1.title) == .orderedAscending }
        }
        try t(100); return l
    }
}
