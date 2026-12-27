// Looks through the user's own folders: big files, Downloads, copies, screenshots, similar photos, empty folders, and what fills the storage.
// Everything here only looks. Files.trash moves things, after the user ticked them and said yes.
// Files that are only in iCloud are left out everywhere: they take no space here, and opening one would download it.
import AppKit
import CryptoKit
import ImageIO

// One file or folder the user may choose to remove. Always goes to the Trash.
struct Choice: Identifiable, Hashable {
    var path: String, name: String, note = "", group = ""
    var keep = ""                       // one of everything with the same "keep" always stays
    var bytes: Int64 = 0
    var folder = false, empty = false   // empty: only offered because nothing is in it
    var sized = true                    // false: macOS doesn't let Broom see how big it is
    var needed = false                  // looks like a part of a project: listed, but last and with a warning
    var when = Date.distantPast         // last changed, to notice a change after the look
    var id: String { path }
}

struct Slice: Identifiable { let name: String, note: String, colour: Int; var bytes: Int64; var id: String { name } }

final class Files {
    let roots: [String], downloads: String, tell: Tell
    private let lock = NSLock()
    private(set) var closed = 0 // how many folders macOS kept closed, so the page can say that something is missing
    init(roots: [String] = Place.own, downloads: String = Place.downloads, tell: Tell = Tell()) { self.roots = roots; self.downloads = downloads; self.tell = tell }

    static let photos: Set = ["jpg", "jpeg", "png", "gif", "bmp", "webp", "heic", "heif", "tif", "tiff", "raw", "dng", "cr2", "cr3", "nef", "arw"]
    static let videos: Set = ["mp4", "mov", "mkv", "avi", "wmv", "webm", "m4v", "3gp", "mpg", "mpeg", "mts", "m2ts"]
    static let music: Set = ["mp3", "wav", "m4a", "flac", "aac", "ogg", "wma", "opus", "aif", "aiff"]
    static let documents: Set = ["pdf", "doc", "docx", "xls", "xlsx", "ppt", "pptx", "txt", "md", "rtf", "csv", "odt", "odp", "ods", "epub", "pages", "key", "numbers"]
    static let archives: Set = ["zip", "rar", "7z", "iso", "dmg", "pkg", "xip"]
    static let unfinished: Set = ["crdownload", "part", "partial", "download", "tmp"]

    // Folders that belong to an app, a library or a project. What's in them is needed there, even when it's a copy of something.
    // What Apple's Photos, Music and TV apps look after. Opening it makes macOS ask for Photos or Apple Music, which Broom doesn't need. Some are ordinary folders.
    static func library(_ d: Item) -> Bool { ["Pictures/Photo Booth Library", "Music/Music", "Music/iTunes", "Movies/TV"].contains { d.path == Place.home + "/" + $0 } || ["photoslibrary", "photolibrary", "migratedphotolibrary", "aplibrary", "musiclibrary", "tvlibrary", "imovielibrary", "fcpbundle"].contains(d.ext) }
    private func passed(_ d: Item) -> Bool { Self.library(d) || d.hidden || d.link || d.cloudOnly || d.name == "node_modules" || (d.ext != "" && NSWorkspace.shared.isFilePackage(atPath: d.path)) }

    // A project that Git looks after needs every file, also a second copy, a picture or an empty folder. Only Big files and Storage use still count them.
    private lazy var projects = Dictionary(roots.map { (($0 as NSString).deletingLastPathComponent, false) } + [("/", false)]) { a, _ in a } // a home folder that is itself in Git doesn't hide everything
    private func git(_ dir: String) -> Bool { FileManager.default.fileExists(atPath: dir + "/.git") }
    private func inProject(_ dir: String) -> Bool { if let k = projects[dir] { return k }; let yes = git(dir) || inProject((dir as NSString).deletingLastPathComponent); projects[dir] = yes; return yes }

    // A project without Git. This is only a guess from the files next to it, so what's in there is still listed.
    private static let code: Set = ["xcodeproj", "py", "ipynb", "ps1", "sh", "bat", "cmd", "command", "js", "mjs", "tsx", "jsx", "css", "cs", "swift", "java", "kt", "c", "cpp", "m", "h", "go", "rs", "php", "rb", "lua", "sql", "dylib", "sln", "csproj"]
    private static let work: Set = ["package.json", "requirements.txt", "docker-compose.yml", "docker-compose.yaml", "dockerfile", "makefile", "cmakelists.txt", "cargo.toml", "pyproject.toml", "pom.xml", "pubspec.yaml", "package.swift", "index.html"]
    func mark(_ l: [Choice]) -> [Choice] {
        var known = Dictionary(roots.map { ($0, false) } + [("/", false)]) { a, _ in a } // a loose script in Downloads says nothing about the rest
        func inside(_ dir: String) -> Bool {
            if let k = known[dir] { return k }
            let yes = ((try? FileManager.default.contentsOfDirectory(atPath: dir)) ?? []).contains { n in let f = n.lowercased(), s = f as NSString; return Self.code.contains(s.pathExtension) || Self.work.contains(f) || f.hasPrefix(".git") || ["readme", "license", "licence", "changelog"].contains(s.deletingPathExtension) } || inside((dir as NSString).deletingLastPathComponent)
            known[dir] = yes; return yes
        }
        let all = l.map { c -> Choice in var c = c; if inside(c.folder ? c.path : (c.path as NSString).deletingLastPathComponent) { c.needed = true; c.note = "Part of a project, better leave it. " + c.note }; return c }
        guard all.allSatisfy({ $0.keep != "" }) else { return all }
        var order: [String] = [], sets: [String: [Choice]] = [:]; for c in all { if sets[c.keep] == nil { order.append(c.keep) }; sets[c.keep, default: []].append(c) }
        return order.flatMap { k in sets[k]!.filter { !$0.needed } + sets[k]!.filter(\.needed) }
    }

    // Every file "want" says yes to.
    private func walk(_ upTo: Double, _ want: (Item) -> Bool) throws -> [Item] {
        var found: [Item] = [], seen = Set<String>()
        for (at, root) in roots.enumerated() {
            var stack = [root]
            while let dir = stack.popLast() {
                try tell(upTo * Double(at) / Double(roots.count)); guard seen.insert(dir).inserted else { continue }
                guard let items = try? Item.inside(dir) else { closed += 1; continue }
                for e in items { if e.folder { if !passed(e) { stack.append(e.path) } } else if !e.hidden && !e.link && !e.cloudOnly && want(e) { found.append(e) } }
            }
        }
        try tell(upTo); return found
    }

    private func make(_ f: Item, _ group: String, _ note: String, keep: String = "") -> Choice { Choice(path: f.path, name: f.name, note: note, group: group, keep: keep, bytes: f.bytes, when: f.changed) }
    private func age(_ d: Date) -> Double { Date().timeIntervalSince(d) / 86400 }

    // ---- big files

    func big(_ atLeast: Int64) throws -> [Choice] {
        try walk(100) { $0.bytes >= atLeast }.sorted { $0.bytes > $1.bytes }.map { make($0, "Biggest first", "In \(Place.short($0.parent)), last changed \(Say.date($0.changed))") }
    }

    // One colour of the bar in Storage, with the same numbers as in "use". Only the biggest: nobody goes through ten thousand rows.
    func kind(_ colour: Int) throws -> [Choice] {
        let all = try walk(100) { Self.colour($0.ext) == colour }.sorted { $0.bytes > $1.bytes }; return all.prefix(300).map { make($0, all.count > 300 ? "The 300 biggest" : "Biggest first", "In \(Place.short($0.parent)), last changed \(Say.date($0.changed))") }
    }
    static func colour(_ ext: String) -> Int { videos.contains(ext) ? 1 : photos.contains(ext) ? 2 : documents.contains(ext) ? 3 : 4 }

    // ---- Downloads

    static let installers = "Installers over a week old", zips = "Zip files that are already unpacked", old = "Not changed for 3 months", rest = "Everything else"

    // The folder a zip was unpacked to. Every file in the zip must be there, with the same size.
    private func unpacked(_ zip: Item) -> String? {
        let said = tool("/usr/bin/zipinfo", ["-l", zip.path], seconds: 20); guard said.ok else { return nil } // locked, damaged or in use: an ordinary file
        let line = try! NSRegularExpression(pattern: #"^[-?a-zA-Z]\S{9}\s+\S+\s+\S+\s+(\d+)\s+\S+\s+\d+\s+\S+\s+\S+\s+\S+ (.+)$"#)
        var files: [(String, Int64)] = []
        for l in said.text.split(separator: "\n").map(String.init) {
            guard let m = line.firstMatch(in: l, range: NSRange(l.startIndex..., in: l)) else { continue }
            let name = String(l[Range(m.range(at: 2), in: l)!]); if name.hasSuffix("/") || name.hasPrefix("__MACOSX/") || name.hasSuffix(".DS_Store") || (name as NSString).lastPathComponent.hasPrefix("._") { continue } // extras a Mac adds to a zip, and takes in again when it unpacks
            if name.hasPrefix("/") || name.split(separator: "/").contains("..") { return nil }
            files.append((name, Int64(l[Range(m.range(at: 1), in: l)!]) ?? -1))
        }
        guard !files.isEmpty else { return nil }
        func there(_ root: String) -> Bool { files.allSatisfy { f in guard let i = Item(root + "/" + f.0) else { return false }; return !i.folder && !i.link && i.bytes == f.1 } }
        let own = (zip.path as NSString).deletingPathExtension
        if let d = Item(own), d.folder, there(own) { return own }
        let tops = Set(files.map { String($0.0.split(separator: "/")[0]) })
        if tops.count == 1, let top = tops.first, let d = Item(zip.parent + "/" + top), d.folder, there(zip.parent) { return d.path }
        return nil
    }

    // A whole folder in Downloads is one thing to choose. Nil when part of it is only in iCloud or can't be read.
    private func whole(_ dir: Item) throws -> (bytes: Int64, files: Int, newest: Date)? {
        var bytes: Int64 = 0, files = 0, newest = dir.newest, stack = [dir.path]
        while let d = stack.popLast() {
            try tell(-1); guard let items = try? Item.inside(d) else { closed += 1; return nil }
            for e in items { if e.cloudOnly { return nil }; if e.folder { stack.append(e.path) } else { bytes += e.bytes; files += 1; if !e.link { newest = max(newest, e.newest) } } }
        }
        return (bytes, files, newest)
    }

    func inDownloads() throws -> [Choice] {
        guard FileManager.default.fileExists(atPath: downloads) else { return [] }
        guard let items = try? Item.inside(downloads) else { closed += 1; return [] }
        var all: [Choice] = []
        for (i, e) in items.enumerated() {
            try tell(100 * Double(i) / Double(items.count)); if e.hidden || e.link || e.cloudOnly || Self.unfinished.contains(e.ext) { continue }
            if e.folder {
                guard let w = try whole(e), w.files > 0 else { continue } // empty ones have their own page
                let what = NSWorkspace.shared.isFilePackage(atPath: e.path) ? (e.ext == "app" ? "App" : "Package") : "Folder with " + Say.count(w.files, "file", "files")
                all.append(Choice(path: e.path, name: e.name, note: "\(what), last changed \(Say.date(w.newest))", group: age(w.newest) >= 90 ? Self.old : Self.rest, bytes: w.bytes, folder: true, when: e.changed)); continue
            }
            let days = age(e.newest), from = "Downloaded \(Say.date(e.newest))"
            if days >= 7 && ["dmg", "pkg", "mpkg", "xip"].contains(e.ext) { all.append(make(e, Self.installers, from + ". Only needed to install again")); continue }
            if e.ext == "zip", let folder = unpacked(e) { all.append(make(e, Self.zips, "The folder “\((folder as NSString).lastPathComponent)” holds the same files", keep: folder)); continue }
            all.append(make(e, days >= 90 ? Self.old : Self.rest, from))
        }
        // A zip and its folder are the same files, so one of the two always stays.
        let pairs = Set(all.map(\.keep)); for i in all.indices where all[i].folder && pairs.contains(all[i].path) { all[i].keep = all[i].path }
        try tell(100); let order = [Self.installers, Self.zips, Self.old, Self.rest]
        return all.sorted { a, b in let x = order.firstIndex(of: a.group)!, y = order.firstIndex(of: b.group)!; return x != y ? x < y : a.bytes > b.bytes }
    }

    // ---- exact copies

    private func hash(_ f: Item, _ atMost: Int64 = .max, _ read: (Int) throws -> Void = { _ in }) throws -> String? {
        guard let h = try? FileHandle(forReadingFrom: URL(fileURLWithPath: f.path)) else { return nil }; defer { try? h.close() }
        var sha = SHA256(), left = min(atMost, f.bytes)
        while left > 0 {
            let part: Int = try autoreleasepool { guard let d = try? h.read(upToCount: Int(min(left, 1 << 20))), !d.isEmpty else { return 0 }; sha.update(data: d); try read(d.count); return d.count }
            if part == 0 { return nil }; left -= Int64(part)
        }
        return sha.finalize().map { String(format: "%02x", $0) }.joined()
    }

    private func isCopyName(_ f: Item) -> Bool { (f.name as NSString).deletingPathExtension.range(of: #"(\(\d+\)|\bcopy\b.*)$"#, options: [.regularExpression, .caseInsensitive]) != nil }

    // Same size first, then the start of the file, then all of it. Only files that match completely are called copies.
    func copies() throws -> [Choice] {
        let kinds = Self.photos.union(Self.videos).union(Self.music).union(Self.documents).union(Self.archives); var names = Set<String>()
        // Two names of one and the same file (a hard link) are not a copy.
        let files = try walk(10) { $0.bytes >= 10240 && kinds.contains($0.ext) && !inProject($0.parent) }.filter { $0.links == 1 || names.insert("\($0.device) \($0.inode)").inserted }
        let likely = Dictionary(grouping: files, by: \.bytes).values.filter { $0.count > 1 }.flatMap { $0 }; var start: [String: [Item]] = [:]
        for (i, f) in likely.enumerated() { try tell(10 + 10 * Double(i) / Double(likely.count)); if let h = try hash(f, 65536) { start["\(f.bytes) \(h)", default: []].append(f) } }
        let close = start.values.filter { $0.count > 1 }.flatMap { $0 }, all = Double(max(1, close.reduce(0) { $0 + $1.bytes })); var done = 0.0, sets: [String: [Item]] = [:]
        for f in close { if let h = try hash(f, .max, { done += Double($0); try tell(20 + 80 * min(done, all) / all) }) { sets["\(f.bytes) \(h)", default: []].append(f) } }
        try tell(100); var l: [Choice] = []
        for (key, g) in sets.filter({ $0.value.count > 1 }).sorted(by: { Int64($0.value.count - 1) * $0.value[0].bytes > Int64($1.value.count - 1) * $1.value[0].bytes }) {
            // The one worth keeping comes first: not in Downloads, not called a copy, and the oldest.
            func rank(_ f: Item) -> (Int, Int, Date) { (f.path.hasPrefix(downloads + "/") ? 1 : 0, isCopyName(f) ? 1 : 0, f.made) }
            let order = g.sorted { rank($0) < rank($1) }
            for f in order { l.append(make(f, order[0].name + "|" + key, "In \(Place.short(f.parent)), last changed \(Say.date(f.changed))", keep: key)) }
        }
        return l
    }

    // ---- screenshots

    // macOS marks its own screenshots, whatever they are called.
    private func isShot(_ f: Item) -> Bool {
        f.name.range(of: #"^(screen ?shot|screen_shot|screencapture|cleanshot)"#, options: [.regularExpression, .caseInsensitive]) != nil || f.path.split(separator: "/").dropLast().contains("Screenshots")
            || getxattr(f.path, "com.apple.metadata:kMDItemIsScreenCapture", nil, 0, 0, XATTR_NOFOLLOW) > 0
    }

    func shots() throws -> [Choice] {
        try walk(100) { ["png", "jpg", "jpeg", "heic", "tiff"].contains($0.ext) && isShot($0) && !inProject($0.parent) }.sorted { $0.made < $1.made }.map { make($0, age($0.made) >= 30 ? "Older than a month" : "From the last month", Say.date($0.made)) }
    }

    // ---- photos that look almost the same

    struct Glance { let file: Item, grey: [Double], r: Double, g: Double, b: Double }

    // A tiny version of the picture, 16 by 16 dots, evened out so that a little more light makes no difference.
    static func see(_ f: Item) -> Glance? {
        let n = 16
        guard let s = CGImageSourceCreateWithURL(URL(fileURLWithPath: f.path) as CFURL, nil), let img = CGImageSourceCreateThumbnailAtIndex(s, 0, [kCGImageSourceCreateThumbnailFromImageAlways: true, kCGImageSourceThumbnailMaxPixelSize: 64] as CFDictionary) else { return nil }
        var p = [UInt8](repeating: 0, count: n * n * 4)
        guard let c = CGContext(data: &p, width: n, height: n, bitsPerComponent: 8, bytesPerRow: n * 4, space: CGColorSpace(name: CGColorSpace.sRGB)!, bitmapInfo: CGImageAlphaInfo.noneSkipLast.rawValue) else { return nil }
        c.interpolationQuality = .high; c.draw(img, in: CGRect(x: 0, y: 0, width: n, height: n))
        var grey: [Double] = [], r = 0.0, g = 0.0, b = 0.0; let all = Double(n * n)
        for i in 0..<n * n { let x = Double(p[i * 4]), y = Double(p[i * 4 + 1]), z = Double(p[i * 4 + 2]); r += x / all; g += y / all; b += z / all; grey.append(0.299 * x + 0.587 * y + 0.114 * z) }
        let mean = grey.reduce(0, +) / all, spread = grey.reduce(0) { $0 + ($1 - mean) * ($1 - mean) }.squareRoot(); if spread < Double(8 * n) { return nil } // almost one flat colour, so nothing to compare
        return Glance(file: f, grey: grey.map { ($0 - mean) / spread }, r: r, g: g, b: b)
    }

    // 1 means the same picture. Photos of the same moment are usually above 0.95.
    static func alike(_ a: Glance, _ b: Glance) -> Double {
        if abs(a.r - b.r) > 30 || abs(a.g - b.g) > 30 || abs(a.b - b.b) > 30 { return 0 }
        var sum = 0.0; for i in a.grey.indices { sum += a.grey[i] * b.grey[i] }; return sum
    }

    func similar() throws -> [Choice] {
        let files = try walk(5) { $0.bytes >= 20480 && ["jpg", "jpeg", "png", "bmp", "webp", "heic", "heif"].contains($0.ext) && !isShot($0) && !inProject($0.parent) }.sorted { $0.changed < $1.changed }
        var seen = [Glance?](repeating: nil, count: files.count), done = 0, stopped = false; let lanes = max(1, ProcessInfo.processInfo.activeProcessorCount / 3)
        DispatchQueue.concurrentPerform(iterations: lanes) { lane in
            for i in stride(from: lane, to: files.count, by: lanes) {
                lock.lock(); let stop = stopped; lock.unlock(); if stop { return }
                let g = autoreleasepool { Self.see(files[i]) }
                lock.lock(); seen[i] = g; done += 1; let d = done; lock.unlock()
                do { try tell(5 + 85 * Double(d) / Double(files.count)) } catch { lock.lock(); stopped = true; lock.unlock() }
            }
        }
        try tell(90); let left = seen.compactMap { $0 }; var used = [Bool](repeating: false, count: left.count), groups: [[Glance]] = []
        // ponytail: compares every photo with every other one, fine for some ten thousand photos
        for i in left.indices {
            if i % 50 == 0 { try tell(90 + 10 * Double(i) / Double(left.count)) }; if used[i] { continue }
            var g = [left[i]] // always compared with the first one, so a group can't drift away
            for j in left.indices.dropFirst(i + 1) where !used[j] && Self.alike(left[i], left[j]) >= 0.95 { used[j] = true; g.append(left[j]) }
            if g.count > 1 { groups.append(g) }
        }
        try tell(100); var l: [Choice] = []
        for (at, g) in groups.sorted(by: { $0.reduce(0) { $0 + $1.file.bytes } > $1.reduce(0) { $0 + $1.file.bytes } }).enumerated() {
            for x in g { l.append(make(x.file, "Set \(at + 1)", "In \(Place.short(x.file.parent)), \(Say.date(x.file.changed))", keep: "similar \(at + 1)")) }
        }
        return l
    }

    // ---- empty folders

    // Finder's own hidden .DS_Store doesn't count as a file.
    static func isEmpty(_ dir: String) -> Bool {
        guard let items = try? Item.inside(dir) else { return false }
        return items.allSatisfy { $0.folder ? !$0.link && isEmpty($0.path) : $0.name == ".DS_Store" }
    }

    // True when there is no file anywhere below. An empty folder inside an empty folder isn't listed by itself.
    private func hollow(_ d: String, _ found: inout [Item], _ at: Double) throws -> Bool {
        try tell(at); if git(d) { return false }; guard let items = try? Item.inside(d) else { closed += 1; return false }
        var all = true, mine: [Item] = []
        for e in items where e.name != ".DS_Store" { if !e.folder || passed(e) { all = false } else if try hollow(e.path, &found, at) { mine.append(e) } else { all = false } }
        if !all || roots.contains(d) { found += mine.filter { age($0.newest) >= 7 } } // a new one may be about to be used
        return all
    }

    func hollows() throws -> [Choice] {
        var found: [Item] = []; for (i, r) in roots.enumerated() { _ = try hollow(r, &found, 100 * Double(i) / Double(roots.count)) }
        try tell(100); return found.sorted { $0.path.localizedStandardCompare($1.path) == .orderedAscending }.map { Choice(path: $0.path, name: $0.name, note: "In \(Place.short($0.parent)), made \(Say.date($0.made))", group: "Nothing is in these", folder: true, empty: true, when: $0.changed) }
    }

    // ---- what fills the storage

    // The bar after these files went to the Trash. A folder can hold every kind, so then only a new look is right: nothing.
    static func less(_ l: [Slice], _ gone: [Choice]) -> [Slice] {
        if gone.contains(where: { $0.folder && !$0.empty }) { return [] }; var l = l
        for c in gone where !c.folder { if let i = l.firstIndex(where: { $0.colour == colour((c.path as NSString).pathExtension.lowercased()) }) { l[i].bytes = max(0, l[i].bytes - c.bytes) } }; return l
    }
    // What isn't listed is what is left, also after a cleaning.
    static func rest(_ l: [Slice], used: Int64) -> [Slice] { let named = l.filter { $0.colour != 5 }.reduce(0) { $0 + $1.bytes }; return l.map { var s = $0; if s.colour == 5 { s.bytes = max(0, used - named) }; return s } }
    func use(appBytes: Int64, usedBytes: Int64) throws -> [Slice] {
        var photos: Int64 = 0, videos: Int64 = 0, docs: Int64 = 0, other: Int64 = 0
        _ = try walk(70) { let e = $0.ext; if Self.photos.contains(e) { photos += $0.bytes } else if Self.videos.contains(e) { videos += $0.bytes } else if Self.documents.contains(e) { docs += $0.bytes } else { other += $0.bytes }; return false }
        try tell(100); let mine = photos + videos + docs + other, apps = min(appBytes, max(0, usedBytes - mine))
        return [Slice(name: "Apps", note: "In the Applications folders", colour: 0, bytes: apps), Slice(name: "Videos", note: "", colour: 1, bytes: videos), Slice(name: "Photos", note: "Also screenshots", colour: 2, bytes: photos),
                Slice(name: "Documents", note: "", colour: 3, bytes: docs), Slice(name: "Music and other files", note: "Also zip files and installers", colour: 4, bytes: other),
                Slice(name: "macOS and the rest", note: "macOS, app data, the Trash, hidden files and the libraries of Photos, Music and TV", colour: 5, bytes: max(0, usedBytes - mine - apps))]
    }

    // ---- the last check before anything moves

    static func same(_ c: Choice) -> Bool {
        if c.empty { return isEmpty(c.path) }
        guard let i = Item(c.path), !i.link, i.folder == c.folder else { return false }
        return c.folder || (i.bytes == c.bytes && i.changed == c.when)
    }

    // Leaves out what changed since the look, and any set where nothing would stay.
    static func ready(_ all: [Choice], _ picked: Set<String>) -> [Choice] {
        let want = all.filter { picked.contains($0.id) }
        let none = Set(want.map(\.keep).filter { $0 != "" }).filter { k in !all.contains { $0.keep == k && !picked.contains($0.id) && same($0) } }
        return want.filter { !none.contains($0.keep) && same($0) }
    }

    // Only things below a folder of the user, never such a folder itself.
    static func allowed(_ path: String) -> Bool {
        let p = URL(fileURLWithPath: path).standardizedFileURL.path; guard p == path, p.hasPrefix(Place.home + "/") else { return false }
        let parts = Place.short(p).split(separator: "/"); return parts[0] == "Library" ? parts.count >= 3 : parts.count >= 2
    }

    // Gives back what went, and what macOS refused.
    static func trash(_ list: [Choice], _ tell: Tell) -> (gone: [Choice], stayed: [Choice]) {
        var gone: [Choice] = [], stayed: [Choice] = []
        for (i, c) in list.enumerated() {
            do { try tell(100 * Double(i) / Double(list.count)) } catch { break }
            if allowed(c.path), (try? Bin.move(c.path)) != nil { gone.append(c) } else { stayed.append(c) }
        }
        return (gone, stayed)
    }
}

// What a folder really takes on the storage.
func folderSize(_ path: String) -> Int64 {
    var total: Int64 = 0; let keys: Set<URLResourceKey> = [.totalFileAllocatedSizeKey, .isRegularFileKey]
    guard let e = FileManager.default.enumerator(at: URL(fileURLWithPath: path), includingPropertiesForKeys: Array(keys), errorHandler: { _, _ in true }) else { return 0 }
    for case let u as URL in e { autoreleasepool { if let v = try? u.resourceValues(forKeys: keys), v.isRegularFile == true { total += Int64(v.totalFileAllocatedSize ?? 0) } } }
    return total
}
