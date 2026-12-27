// Three parts of the page Safety: weak spots (old apps, missing updates, unsafe settings), the Wi-Fi check, and help against trackers.
// All of them only look. Windows has the same in Weak.cs, with the same words.
import AppKit
import CoreWLAN

enum Weak {
    static let settings = "Unsafe settings", missing = "Missing updates", old = "Old apps"

    // Apps whose maker stopped fixing them. Only well-known ones, so an app that isn't here can be old too.
    private static let ended = [
        (#"^Adobe Flash Player"#, "Adobe ended it in 2020"), (#"^(Adobe )?Shockwave Player"#, "Adobe ended it in 2019"), (#"^Microsoft Silverlight"#, "Microsoft ended it in 2021"), (#"^QuickTime( Player)? 7"#, "Apple ended it years ago"),
        (#"^Java(\(TM\))?( SE)?( Runtime Environment)? [67]\b"#, "This Java gets no free fixes any more"), (#"^Python 2\."#, "Python 2 ended in 2020"), (#"^Adobe (Reader|Acrobat)( Reader)? (8|9|X|XI)\b"#, "Adobe ended this version years ago"),
        (#"^Microsoft Office (Professional|Standard|Home|Personal|Ultimate|Enterprise|Small Business|Starter)\b.*\b(2007|2010|2013|2016|2019)\b"#, "Microsoft ended this version")]
    static func over(_ name: String) -> String { ended.first { name.range(of: $0.0, options: [.regularExpression, .caseInsensitive]) != nil }?.1 ?? "" }

    private static func some(_ l: [String]) -> String { l.prefix(3).joined(separator: ", ") + (l.count > 3 ? " and \(l.count - 3) more" : "") }

    // What macOS itself found the last time it looked. Broom doesn't go online for this.
    private static func system() -> Sure {
#if TEST
        let at = Place.home + "/updates.plist"
#else
        let at = "/Library/Preferences/com.apple.SoftwareUpdate.plist"
#endif
        let pane = "com.apple.Software-Update-Settings.extension"; guard let p = NSDictionary(contentsOfFile: at), let n = p["LastRecommendedUpdatesAvailable"] as? Int else { return Sure(part: missing, title: "macOS didn't say if an update is waiting", note: "Look in System Settings", pane: pane) }
        if n > 0 { return Sure(part: missing, title: n == 1 ? "1 update for macOS is waiting" : "\(n) updates for macOS are waiting", note: "Updates close gaps that viruses use", level: 1, pane: pane) }
        guard let d = p["LastSuccessfulDate"] as? Date else { return Sure(part: missing, title: "No update for macOS is waiting", level: 0) }
        if Date().timeIntervalSince(d) > 30 * 86400 { return Sure(part: missing, title: "macOS hasn't looked for updates lately", note: "The last time was \(Say.date(d))", level: 1, pane: pane) }
        return Sure(part: missing, title: "No update for macOS is waiting", note: "macOS looked on \(Say.date(d))", level: 0)
    }

    private static func apps(_ l: [Newer]?) -> Sure {
        guard let l = l else { return Updates.brew == nil ? Sure(part: missing, title: "Broom can't see newer versions of your apps", note: "It needs Homebrew for that. The App Store shows its own, and many apps update by themselves") : Sure(part: missing, title: "Broom couldn't look for newer versions of your apps", note: "Homebrew didn't answer. Check the internet connection") }
        let no = "Homebrew only knows the apps it installed"
        return l.isEmpty ? Sure(part: missing, title: "No newer version of your apps found", note: no, level: 0) : Sure(part: missing, title: Say.count(l.count, "app has a newer version", "apps have a newer version"), note: "\(some(l.map(\.id))). \(no)", level: 1, page: "updates")
    }

    private static func aged() -> [Sure] {
        var l: [Sure] = [], old: [(Date, Sure)] = [], looked = 0; let limit = Calendar.current.date(byAdding: .year, value: -3, to: Date())!, first = Date(timeIntervalSince1970: 788_918_400) // 1995: some files have no real date
        for a in Apps.all() where a.company != "Apple" {
            let why = over(a.name); if why != "" { l.append(Sure(part: self.old, title: a.name, note: "\(why), so new gaps stay open. Remove it if you don't need it", level: 1, app: a.path, page: "apps")); continue }
            guard a.keep == "", let run = Bundle(path: a.path)?.executablePath, let d = Item(run)?.changed else { continue }; looked += 1
            if d > first && d < limit { old.append((d, Sure(part: self.old, title: a.name, note: "Not changed since \(Say.date(d)). That can be fine, but look if there's a newer one", app: a.path))) }
        }
        l += old.sorted { $0.0 < $1.0 }.map(\.1); return l.isEmpty ? [Sure(part: self.old, title: "No old app found", note: "Broom looked at \(Say.count(looked, "app", "apps"))", level: 0)] : l
    }

    static func look(_ t: Tell) throws -> (list: [Sure], newer: [Newer]?) {
        try t(3); var l = Safe.protection().filter { ($0.level ?? 0) > 0 }.map { s -> Sure in var s = s; s.part = settings; return s }; if l.isEmpty { l.append(Sure(part: settings, title: "No unsafe setting found", note: "In macOS' own protection", level: 0)) }
        try t(20); l.append(system()); try t(30); let newer = try Updates.look(t); l.append(apps(newer)); try t(85); l += aged(); try t(100); return (l, newer)
    }
}

enum Wifi {
    static let part = "Wi-Fi"

    // macOS tells the kind of protection without its permission for Location. Only the name of the network needs that, so Broom doesn't show it.
    static func kind(_ s: CWSecurity) -> String {
        switch s {
        case .none: return "open"; case .WEP, .dynamicWEP: return "wep"; case .wpaPersonal, .wpaEnterprise: return "wpa"; case .wpaPersonalMixed, .wpaEnterpriseMixed: return "mixed"
        case .wpa2Personal, .wpa2Enterprise: return "wpa2"; case .wpa3Personal, .wpa3Enterprise, .wpa3Transition: return "wpa3"; case .OWE: return "owe"; default: return ""
        }
    }
    private static func now() -> String {
#if TEST
        return (try? String(contentsOfFile: Place.home + "/wifi.txt", encoding: .utf8)) ?? "none"
#else
        guard let i = CWWiFiClient.shared().interface(), i.powerOn(), i.transmitRate() > 0 else { return "none" }; return kind(i.security()) // no speed: not on a network
#endif
    }

    static func say(_ kind: String) -> Sure {
        func s(_ level: Int?, _ title: String, _ note: String, _ open: Bool = true) -> Sure { Sure(part: part, title: title, note: note, sign: "wifi", level: level, pane: open ? "com.apple.wifi-settings-extension" : "") }
        switch kind {
        case "open": return s(1, "This Wi-Fi has no password", "Others nearby can read what a website or app doesn't lock itself. Leave banking for another network")
        case "wep": return s(2, "This Wi-Fi is badly protected", "It uses WEP, which can be broken in minutes. If it's yours, choose WPA2 or WPA3 in the router")
        case "wpa": return s(1, "This Wi-Fi uses an old protection", "The first WPA has known gaps. If it's yours, choose WPA2 or WPA3 in the router")
        case "mixed": return s(nil, "This Wi-Fi also lets old devices in", "It takes the first WPA too, which has known gaps. If it's yours, choose WPA2 or WPA3 in the router")
        case "wpa2": return s(0, "This Wi-Fi is well protected", "With WPA2. WPA3 is newer, if your router has it", false)
        case "wpa3": return s(0, "This Wi-Fi is well protected", "With WPA3, the newest kind", false)
        case "owe": return s(0, "This Wi-Fi has no password, but it's locked", "Others nearby can't read along. It doesn't prove whose network it is", false)
        case "none": return s(nil, "You're not on Wi-Fi now", "Connect to a network, then check again. A cable isn't checked")
        default: return s(nil, "Broom doesn't know this kind of protection", "Look in the Wi-Fi settings")
        }
    }
    static func look(_ t: Tell) throws -> [Sure] {
        let k = now(); return [say(k)] + (k == "none" ? [] : [Sure(part: part, title: "What Broom can't see", note: "How good the password is, who else is on the network, and if someone copied its name. It only looks at the network you're on now", sign: "questionmark.circle")])
    }
}

enum Trackers {
    static let part = "Tracker help"
    static func list() -> [Sure] { Extensions.all.filter(Extensions.installed).map { b in Sure(part: part, title: b.name, note: (b.privacy == "" || b.privacy.hasPrefix("about:") ? "" : "Broom copies the address. If a new tab opens, press Command+V and Return there. ") + b.hint, sign: "globe", app: NSWorkspace.shared.urlForApplication(withBundleIdentifier: b.bundle)?.path ?? "", from: b.bundle) } }
}
