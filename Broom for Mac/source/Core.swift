// Small things every other file uses: where the user's folders are, sizes as text, the Trash, settings and history.
import AppKit
import Foundation

struct Stopped: Error {}

// Passed to everything that takes a while. It shows how far the work is, and stops it when the user presses Stop.
final class Tell: @unchecked Sendable {
    private let lock = NSLock(); private var stop = false, last = 0.0
    private let show: (Double) -> Void
    private var whole: Tell?, from = 0.0, to = 100.0
    init(_ show: @escaping (Double) -> Void = { _ in }) { self.show = show }
    func part(_ from: Double, _ to: Double) -> Tell { let t = Tell(); t.whole = self; t.from = from; t.to = to; return t } // one step of a longer task
    func cancel() { lock.lock(); stop = true; lock.unlock() }
    func callAsFunction(_ percent: Double) throws {
        if let w = whole { try w(percent < 0 ? percent : from + min(100, percent) / 100 * (to - from)); return }
        lock.lock(); let now = Date().timeIntervalSinceReferenceDate, stopped = stop, due = percent >= 0 && (now - last > 0.08 || percent >= 100) // below 0: only asks if it should stop
        if due { last = now }
        lock.unlock()
        if stopped { throw Stopped() }
        if due { let s = show; DispatchQueue.main.async { s(min(100, max(0, percent))) } }
    }
}

enum Place {
#if TEST
    // The test copy only ever sees made-up files, in the folder it is told about.
    static let home: String = {
        guard let h = ProcessInfo.processInfo.environment["BROOM_HOME"], h.contains("broom-test") else { fatalError("The test copy needs BROOM_HOME, a folder with broom-test in its name") }
        return URL(fileURLWithPath: h).resolvingSymlinksInPath().path
    }()
    static var temp: String { home + "/Temp" }
    static var data: String { home + "/Broom data" }
    static var appFolders: [String] { [home + "/Applications"] }
    static var sharedAgents: [String] { [] }
#else
    static let home = FileManager.default.homeDirectoryForCurrentUser.path
    static var temp: String { URL(fileURLWithPath: NSTemporaryDirectory()).resolvingSymlinksInPath().path }
    static var data: String { home + "/Library/Application Support/Broom" }
    static var appFolders: [String] { ["/Applications", home + "/Applications"] }
    static var sharedAgents: [String] { ["/Library/LaunchAgents", "/Library/LaunchDaemons"] }
#endif
    static var library: String { home + "/Library" }
    static var downloads: String { home + "/Downloads" }
    static var own: [String] { ["Documents", "Desktop", "Pictures", "Music", "Movies", "Downloads"].map { home + "/" + $0 }.filter { FileManager.default.fileExists(atPath: $0) } }
    // "Downloads/school" instead of the whole path.
    static func short(_ path: String) -> String { path.hasPrefix(home + "/") ? String(path.dropFirst(home.count + 1)) : path }
}

// What lstat knows about a file. A link is never followed.
struct Item {
    let path: String, bytes: Int64, folder: Bool, link: Bool, flags: UInt32, inode: UInt64, device: Int32, links: Int
    let changed: Date, made: Date, touched: Date // touched: the newest of every date, also when it was last opened
    var name: String { (path as NSString).lastPathComponent }
    var ext: String { (path as NSString).pathExtension.lowercased() }
    var parent: String { (path as NSString).deletingLastPathComponent }
    var hidden: Bool { name.hasPrefix(".") || flags & UInt32(UF_HIDDEN) != 0 }
    var cloudOnly: Bool { flags & 0x4000_0000 != 0 } // only in iCloud. Reading it would download it
    var newest: Date { max(changed, made) }

    init?(_ path: String) {
        var s = stat(); guard lstat(path, &s) == 0 else { return nil }
        func date(_ t: timespec) -> Date { Date(timeIntervalSince1970: Double(t.tv_sec) + Double(t.tv_nsec) / 1e9) }
        let kind = s.st_mode & S_IFMT; guard kind == S_IFREG || kind == S_IFDIR || kind == S_IFLNK else { return nil } // no sockets or devices
        self.path = path; folder = kind == S_IFDIR; link = kind == S_IFLNK; bytes = folder ? 0 : Int64(s.st_size); flags = s.st_flags; inode = s.st_ino; device = s.st_dev; links = Int(s.st_nlink)
        changed = date(s.st_mtimespec); made = date(s.st_birthtimespec); let read = max(max(changed, made), date(s.st_atimespec))
#if TEST
        touched = read // nobody can make this last date older, so the made-up old files would all look new
#else
        touched = max(read, date(s.st_ctimespec))
#endif
    }
    // Throws when macOS keeps the folder closed.
    static func inside(_ dir: String) throws -> [Item] { try FileManager.default.contentsOfDirectory(atPath: dir).compactMap { Item(dir + "/" + $0) } }
}

enum Say {
    static func size(_ bytes: Int64) -> String {
        let f = ByteCountFormatter(); f.countStyle = .file; f.allowsNonnumericFormatting = false; return f.string(fromByteCount: max(0, bytes)) // the same numbers as Finder
    }
    static func ram(_ bytes: Int64) -> String { let f = ByteCountFormatter(); f.countStyle = .memory; f.allowsNonnumericFormatting = false; return f.string(fromByteCount: max(0, bytes)) }
    private static let day: DateFormatter = { let d = DateFormatter(); d.locale = Locale(identifier: "en_GB"); d.dateFormat = "d MMM yyyy"; return d }()
    static func date(_ d: Date) -> String { day.string(from: d) }
    static func day(_ t: String) -> Date? { day.date(from: t) }
    static func time(_ d: Date) -> String { let f = DateFormatter(); f.dateFormat = "HH:mm"; return f.string(from: d) }
    static func count(_ n: Int, _ one: String, _ many: String) -> String { "\(n) " + (n == 1 ? one : many) }
}

// Runs one of macOS' own tools and gives back what it said.
@discardableResult
func tool(_ path: String, _ args: [String], seconds: Double = 30, errors: Bool = false) -> (ok: Bool, text: String) {
    guard FileManager.default.isExecutableFile(atPath: path) else { return (false, "") }
    let p = Process(), pipe = Pipe(); p.executableURL = URL(fileURLWithPath: path); p.arguments = args; p.standardOutput = pipe
    p.standardError = errors ? pipe : FileHandle.nullDevice; p.standardInput = FileHandle.nullDevice
    do { try p.run() } catch { return (false, "") }
    let late = DispatchWorkItem { if p.isRunning { p.terminate() } }; DispatchQueue.global().asyncAfter(deadline: .now() + seconds, execute: late)
    let d = pipe.fileHandleForReading.readDataToEndOfFile(); p.waitUntilExit(); late.cancel()
    return (p.terminationStatus == 0 && p.terminationReason == .exit, String(decoding: d, as: UTF8.self))
}

// For a tool that takes long: hands over each line as it comes, and ends the tool when the user presses Stop.
// It gets a pretend Terminal to write to. With a pipe, tools save up their lines, and the percentage would stand still for minutes.
func tool(_ path: String, _ args: [String], _ tell: Tell, _ line: @escaping (String) -> Void) throws -> Int32 {
    var from: Int32 = 0, to: Int32 = 0, plain = termios(); cfmakeraw(&plain); try tell(-1); guard openpty(&from, &to, nil, &plain, nil) == 0 else { return -1 }; defer { close(from) }
    let p = Process(), lines = DispatchQueue(label: "lines"), end = from; p.executableURL = URL(fileURLWithPath: path); p.arguments = args; p.standardOutput = FileHandle(fileDescriptor: to); p.standardError = FileHandle.nullDevice; p.standardInput = FileHandle.nullDevice
    do { try p.run() } catch { close(to); return -1 }; close(to)
    lines.async {
        var rest = Data(), some = [UInt8](repeating: 0, count: 65536)
        while case let n = read(end, &some, some.count), n > 0 || (n < 0 && errno == EINTR) { if n < 0 { continue }; rest += some[0..<n]; while let n = rest.firstIndex(of: 10) { line(String(String(decoding: rest[rest.startIndex..<n], as: UTF8.self).split(separator: "\r").last ?? "")); rest = Data(rest[(n + 1)...]) } }
    }
    defer { lines.sync {} } // the last lines, before the pretend Terminal is closed
    while p.isRunning { do { try tell(-1) } catch { p.terminate(); p.waitUntilExit(); throw error }; Thread.sleep(forTimeInterval: 0.1) }
    lines.sync {}; return p.terminationStatus
}

enum Bin {
    static func move(_ path: String) throws {
#if TEST
        // The test copy has a Trash of its own.
        let bin = Place.home + "/.Trash"; try FileManager.default.createDirectory(atPath: bin, withIntermediateDirectories: true)
        try FileManager.default.moveItem(atPath: path, toPath: bin + "/" + UUID().uuidString.prefix(4) + " " + (path as NSString).lastPathComponent)
#else
        try FileManager.default.trashItem(at: URL(fileURLWithPath: path), resultingItemURL: nil)
#endif
    }
    static func open() { NSWorkspace.shared.open(URL(fileURLWithPath: Place.home + "/.Trash")) }
}

// Settings: a plain file the user can open or delete.
enum Prefs {
    private static var file: String { Place.data + "/settings.json" }
    private static var all: [String: String] = { (try? JSONDecoder().decode([String: String].self, from: Data(contentsOf: URL(fileURLWithPath: file)))) ?? [:] }()
    static func get(_ k: String, _ or: String = "") -> String { all[k] ?? or }
    static func on(_ k: String, _ or: Bool = false) -> Bool { get(k, or ? "on" : "off") == "on" }
    @discardableResult static func set(_ k: String, _ v: String) -> Bool { all[k] = v; return Store.write(all, file) }
    static func set(_ k: String, _ v: Bool) { set(k, v ? "on" : "off") }
}

enum Store {
    static func write<T: Encodable>(_ v: T, _ file: String) -> Bool {
        do {
            try FileManager.default.createDirectory(atPath: Place.data, withIntermediateDirectories: true)
            let e = JSONEncoder(); e.outputFormatting = [.prettyPrinted, .sortedKeys]; e.dateEncodingStrategy = .iso8601
            try e.encode(v).write(to: URL(fileURLWithPath: file), options: .atomic); return true
        } catch { return false }
    }
}

struct Past: Codable, Identifiable { var id = UUID(); var when = Date(); var title: String; var note: String; var symbol = "trash" }

enum History {
    private static var file: String { Place.data + "/history.json" }
    static func all() -> [Past] { let d = JSONDecoder(); d.dateDecodingStrategy = .iso8601; return (try? d.decode([Past].self, from: Data(contentsOf: URL(fileURLWithPath: file)))) ?? [] }
    static func add(_ title: String, _ note: String, _ symbol: String = "trash") { _ = Store.write(Array(([Past(title: title, note: note, symbol: symbol)] + all()).prefix(500)), file) }
    static func clear() { _ = Store.write([Past](), file) }
}
