// Temporary files, crash reports, and what apps and browsers keep to be faster. Nothing here is the user's own.
// Passwords, history and cookies are in other folders, and are never touched.
import AppKit

struct Leaf: Identifiable { let path: String, bytes: Int64, changed: Date; var id: String { path } }

struct Junk: Identifiable {
    let name: String, note: String, effect: String, symbol: String; var icon = "", folders: [String] = [], days = 0.0
    var program = ""          // the browser it belongs to. It has to be closed first
    var files: [Leaf] = []    // exactly what would go
    var id: String { name }
    var bytes: Int64 { files.reduce(0) { $0 + $1.bytes } }
    var blocked: Bool { program != "" && Clean.open(program) }
}

enum Clean {
    static func open(_ bundle: String) -> Bool { !NSRunningApplication.runningApplications(withBundleIdentifier: bundle).isEmpty }

    private static let browsers = [("Chrome", "com.google.Chrome", "Google/Chrome"), ("Edge", "com.microsoft.edgemac", "Microsoft Edge"), ("Brave", "com.brave.Browser", "BraveSoftware/Brave-Browser"), ("Vivaldi", "com.vivaldi.Vivaldi", "Vivaldi")]

    static func scan(_ apps: [AppItem], _ tell: Tell) throws -> [Junk] {
        let caches = Place.library + "/Caches"; var l: [Junk] = []
        l.append(Junk(name: "Temporary files", note: "Not used for 7 days", effect: "Nothing you saved is lost. Apps make new ones.", symbol: "doc", folders: [Place.temp], days: 7))
        l.append(Junk(name: "Crash reports", note: "Reports from apps that crashed", effect: "Nothing changes for you.", symbol: "waveform.path.ecg.rectangle", folders: [Place.library + "/Logs/DiagnosticReports"]))
        for (name, id, dir) in browsers {
            let profiles = ((try? Item.inside(caches + "/" + dir)) ?? []).filter { $0.folder && $0.name.range(of: #"^(Default|Profile \d+|Guest Profile)$"#, options: .regularExpression) != nil }
            l.append(Junk(name: name + " cache", note: "Passwords and history stay", effect: "Websites may open slower the first time.", symbol: "globe", icon: id, folders: profiles.flatMap { [$0.path + "/Cache", $0.path + "/Code Cache"] }, program: id))
        }
        let fox = ((try? Item.inside(caches + "/Firefox/Profiles")) ?? []).filter(\.folder).map { $0.path + "/cache2" }
        l.append(Junk(name: "Firefox cache", note: "Passwords and history stay", effect: "Websites may open slower the first time.", symbol: "globe", icon: "org.mozilla.firefox", folders: fox, program: "org.mozilla.firefox"))
        // Only folders with the code name of an app that is there and closed. Others may hold things that aren't made again by themselves.
        let known = apps.filter { $0.keep == "" && $0.bundle.contains(".") && !$0.bundle.hasPrefix("com.apple.") && !open($0.bundle) }.map(\.bundle)
        l.append(Junk(name: "App caches", note: "Of apps that are closed now", effect: "These apps may open slower the first time.", symbol: "square.grid.2x2", folders: Set(known).sorted().map { caches + "/" + $0 }))
        for i in l.indices {
            l[i].folders = l[i].folders.filter { Item($0).map { $0.folder && !$0.link } ?? false }
            for f in l[i].folders { try walk(f, l[i].days, &l[i].files, tell) }
            try tell(100 * Double(i + 1) / Double(l.count))
        }
        return l.filter { $0.bytes > 0 }
    }

    private static func walk(_ dir: String, _ days: Double, _ files: inout [Leaf], _ tell: Tell) throws {
        try tell(-1); let limit = Date().addingTimeInterval(-days * 86400)
        for e in (try? Item.inside(dir)) ?? [] where !e.link { if e.folder { try walk(e.path, days, &files, tell) } else if days == 0 || e.touched < limit { files.append(Leaf(path: e.path, bytes: e.bytes, changed: e.changed)) } }
    }

    // Deletes the files that were listed, and nothing that is new or changed since. Then the folders that are empty now.
    static func clean(_ items: [Junk], _ tell: Tell) -> (bytes: Int64, left: Int) {
        var gone: Int64 = 0, left = 0, seen: Int64 = 0; let all = Double(max(1, items.reduce(0) { $0 + $1.bytes }))
        for j in items {
            if j.blocked { left += j.files.count; continue }; var dirs = Set<String>()
            for f in j.files {
                do { try tell(100 * Double(seen) / all) } catch { return (gone, left) }; seen += f.bytes
                guard let root = j.folders.first(where: { f.path.hasPrefix($0 + "/") }), let now = Item(f.path), !now.link, !now.folder, now.bytes == f.bytes, now.changed == f.changed, real(f.path, root) else { left += 1; continue }
                if unlink(f.path) == 0 { gone += f.bytes; var d = now.parent; while d.count > root.count { dirs.insert(d); d = (d as NSString).deletingLastPathComponent } } else { left += 1 }
            }
            if j.days == 0 { for d in dirs.sorted(by: { $0.count > $1.count }) { rmdir(d) } } // works only on empty ones. Folders for temporary files stay, an app may still count on them
        }
        return (gone, left)
    }

    // No folder on the way was swapped for a link to somewhere else.
    private static func real(_ path: String, _ root: String) -> Bool { let p = (path as NSString).deletingLastPathComponent; return Item(root).map { !$0.link } ?? false && URL(fileURLWithPath: p).resolvingSymlinksInPath().path == URL(fileURLWithPath: root).resolvingSymlinksInPath().path + p.dropFirst(root.count) }
}
