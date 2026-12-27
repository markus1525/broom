// What Broom knows and is doing. The pages show it, and every button ends up here.
// Nothing is read before the user agreed. Nothing is changed before a notice says what it changes, and the user says yes.
import SwiftUI

enum Page: Hashable {
    case home, storage, apps, startup, health, history, mac, account, settings, about, updates, browsers, use, list, check, safety, notices, files(String), problem(Part)
    // The place in the side menu it belongs to.
    var tab: Page { switch self { case .list, .use, .files: return .storage; case .about: return .settings; case .updates: return .apps; case .check, .problem, .browsers: return .home; default: return self } }
    // House: where Back goes.
    var up: Page { switch self { case .files, .list, .use: return .storage; case .updates: return .apps; case .problem: return .health; case .browsers: return .safety; default: return .home } }
    static func named(_ s: String) -> Page { ["storage": .storage, "apps": .apps, "startup": .startup, "safety": .safety][s] ?? .home } // what a notice opens
}

struct Ask {
    let title: String, text: String, yes: String, no: String, also: String, extra: () -> Void, go: () -> Void
    init(title: String, text: String, yes: String, also: String = "", no: String = "Cancel", extra: @escaping () -> Void = {}, go: @escaping () -> Void) { self.title = title; self.text = text; self.yes = yes; self.also = also; self.no = no; self.extra = extra; self.go = go }
}

// The tools that look through the user's own files.
enum Tool: String, Identifiable {
    case downloads, copies, shots, similar, big, empty, videos, photos, documents, music
    static let allCases: [Tool] = [.downloads, .copies, .shots, .similar, .big, .empty]
    static let kinds: [Tool] = [.videos, .photos, .documents, .music] // the files behind a colour in the bar of Storage, in the order of its colours
    var id: String { rawValue }
    var name: String { ["Downloads", "Duplicate files", "Screenshots", "Similar photos", "Big files", "Empty folders", "Videos", "Photos", "Documents", "Music and other files"][index] }
    var short: String { ["Old files", "One always stays", "Oldest first", "Almost the same", "You choose the size", "Just tidying", "", "", "", ""][index] }
    var sign: String { ["arrow.down.to.line", "doc.on.doc", "camera.viewfinder", "photo", "doc", "folder", "film", "photo", "doc.text", "music.note"][index] }
    var index: Int { (Self.allCases + Self.kinds).firstIndex(of: self)! }
    var words: String { ["installer dmg zip old", "copies same twice", "captures", "photos pictures alike", "large huge size", "folders tidy", "", "", "", ""][index] }
    var about: String { ["Broom looks in Downloads for installers, unpacked zip files and things you haven't changed for a long time.", "Broom compares your files, also what's inside them, to find exact copies. With many files this can take some minutes.", "Broom looks for screenshots in your own folders.", "Broom makes a tiny version of each photo and compares them. It can be wrong, so look closely before you choose.", "Broom looks for your files over 100 MB.", "Broom looks for folders with nothing in them.", "", "", "", ""][index] }
}

struct Finding: Identifiable { let id = UUID(); var app = "", sign = "info.circle"; let title: String, note: String; var button = "", level: Int? = nil, go: () -> Void = {} }
struct Spot: Identifiable { let sign: String, name: String, about: String, words: String; var app = ""; let go: () -> Void; var id: String { name + about } }

@MainActor final class Model: ObservableObject {
    // ---- where we are
    @Published var agreed = Prefs.get("agreed") == "yes"
    @Published var allowing = false; @Published var asking = false; @Published var full: Bool?; @Published var manage: Bool? // what macOS has to allow, after the user agreed
    @Published var page = Page.home { didSet { if page != oldValue { find = "" } } }
    @Published var ask: Ask? { didSet { if ask != nil && undo == nil && page != .list { said = "" } } } // a new question: the old line goes, unless it has a button or tells about a list
    @Published var said = "" { didSet { undo = nil } } // Undo belongs to one message and goes with it
    @Published var find = ""
    @Published var look = 0 // goes up when the colours or letters change
    @Published var wantsFind = 0
    // ---- what is running
    @Published var busy = ""; @Published var percent = 0.0
    private var tell: Tell?
    // ---- what was found
    @Published var ram = 0.0; @Published var ramLevel = 0; @Published var cpu = 0.0; @Published var disk = 0.0; @Published var diskLevel = 0; @Published var charge: Int?
    @Published var hasBattery = true
    @Published var parts: [Part: PartState] = [:]; @Published var part: Part?; @Published var checked: Date?; @Published var checkText = ""; @Published var checkedNow = false
    @Published var junk: [Junk]?; @Published var junkTime = ""; @Published var ticked = Set<String>()
    @Published var tool: Tool?; @Published var listTitle = ""; @Published var listNote = ""; @Published var list: [Choice] = []; @Published var picked = Set<String>(); @Published var bigSize: Int64 = 100_000_000; @Published var closed = 0
    @Published var slices: [Slice] = []
    @Published var apps: [AppItem] = []; @Published var sizes: [String: Int64] = [:]; @Published var uses: [String: Use] = [:]; @Published var seals: [String: (seal: Apps.Seal, note: String)] = [:]; @Published var sort = "Name"; @Published var appFind = ""; @Published var readingApps = false
    @Published var running: [Use] = []; @Published var system: Int64 = 0; @Published var battery: Battery?; @Published var heat = (text: "Normal", level: 0)
    @Published var starters: [Starter]?; @Published var undo: (() -> Void)?
    @Published var safe: [Sure]?; @Published var added: [Sure]?; @Published var cameras: [Sure]?; @Published var weak: [Sure]?; @Published var wifi: [Sure]?; @Published var trackers: [Sure]?; @Published var newest = "" { didSet { down = newest != "check"; if C.house { guardian = ["weak": .weak, "wifi": .wifi, "extensions": .extensions, "uses": .camera][newest] } } }; @Published var at: Guard?; @Published var down = false; /* down: the page goes to the newest list */ @Published var bad: [Choice]?; @Published var scanned = Prefs.get("virus scan"); @Published var scanner = Virus.scanner != nil
    @Published var one: Sure?; @Published var unread = 0; @Published var toWeek = false // one: what came out for the last single file
    @Published var newer: [Newer]?; @Published var past: [Past] = []

    // ---- the style House: the room that is open, and what its picture shows
    @Published var choosing = Prefs.get("style") == "ask"; @Published var hint = false // the first start asks for a style. Who had Broom before is told once that there are two
    @Published var room = Room.storage; @Published var visiting: Room?; @Published var guardian: Guard?; @Published var chosen: AppItem?
    @Published var boxes: [Tool: (list: [Choice], closed: Int)] = [:]; @Published var cleaning: [Junk] = []; @Published var cleaned: Int64?; @Published var kept = Set(Prefs.get("startup kept").split(separator: "|").map(String.init)); @Published var nap: [Starter] = []

    init() {
        if agreed, Prefs.get("style") == "" { hint = true; Prefs.set("style", "classic") }; C.house = Prefs.get("style") == "house"
        C.light = Prefs.on("light"); C.bigger = Prefs.on("bigger"); C.still = !Prefs.on("animations", true)
        let c = Prefs.get("checked").split(separator: "|", maxSplits: 1).map(String.init); if c.count == 2, let t = Double(c[0]) { checked = Date(timeIntervalSince1970: t); checkText = c[1] }
        if agreed { allowing = off(); begin() }
        NotificationCenter.default.addObserver(forName: NSApplication.didBecomeActiveNotification, object: nil, queue: .main) { [weak self] _ in MainActor.assumeIsolated { if let s = self, s.allowing, !s.asking { s.askMac(open: false) } } }
    }

    func begin() { battery = Probe.battery(); hasBattery = battery != nil; now(); past = History.all(); unread = Notices.unread(); if let b = battery { BatteryLog.add(b.health) }; Job.allCases.forEach { $0.renew() }; readApps() }
    func agree() { guard Prefs.set("agreed", "yes") else { say("Broom can't save in \(Place.data). Your answer is lost when it closes."); agreed = true; begin(); askMac(); return }; agreed = true; begin(); if Prefs.get("style") == "" { Prefs.set("style", "ask"); choosing = true } else { askMac() } }
    func choose(house: Bool) { let first = choosing; choosing = false; hint = false; Prefs.set("style", house ? "house" : "classic"); C.house = house; C.frame(); look += 1; if first { askMac() } } // only the look: nothing else changes with it

    // macOS has no question for these two, so Broom has a page for them. It comes at every start as long as one is off, and before a step that needs one.
    var missing: Bool { full == false || manage == false }
    private var later = false, then: (() -> Void)? // "Not now" counts until Broom closes. "then" is the step that waits for the answer
    private func off() -> Bool { full = Allow.disk(); manage = Allow.manage(); return missing }
    // After the first yes, and from Settings. "open" also opens the page in System Settings, one at a time.
    func askMac(open: Bool = true) {
        allowing = true; guard !asking else { return }; asking = true
        DispatchQueue.global(qos: .userInitiated).async {
            let disk = Allow.disk(), manage = Allow.manage()
            DispatchQueue.main.async { self.full = disk; self.manage = manage; self.asking = false; if open { if !disk { self.openDisk() } else if manage == false { self.openManage() } } }
        }
    }
    // True when a step can go on. Otherwise the page comes first, and the step after it.
    private func may(_ ok: Bool, _ step: @escaping () -> Void) -> Bool { if ok || later { return true }; then = step; askMac(open: false); return false }
    func openDisk() { privacy("AllFiles") }
    func openManage() { privacy("AppBundles") }
    private func privacy(_ page: String) {
#if !TEST
        settings("com.apple.preference.security?Privacy_" + page)
#endif
    }
    func allowDone() { later = missing; allowing = false; let step = then; then = nil; if let s = step { s() } else { remind() } }
    func takeBack() {
        ask = Ask(title: "What you allowed", text: Welcome.what + "\n\nIf you take it back, Broom closes and reads nothing until you agree again. Your settings and history stay.", yes: "Take it back", no: "Close") { Job.allCases.forEach { if $0.on { _ = $0.turn(false) } }; Prefs.set("agreed", "no"); NSApp.terminate(nil) }
    }

    func say(_ t: String) { said = t; if t != "" { NSAccessibility.post(element: NSApp as Any, notification: .announcementRequested, userInfo: [.announcement: t, .priority: NSAccessibilityPriorityLevel.medium.rawValue]) } }
    func go(_ p: Page) {
        guard agreed else { return }; if page == .check && busy != "" && p != .check { stop() }
        said = ""; defer { withAnimation(C.ease(0.18)) { page = p } } // the page comes last, so it starts with what was just read
        switch p { case .startup: readStartup(); case .health: readHealth(); case .history: past = History.all(); case .notices: Notices.markRead(); unread = 0; case .apps: if apps.isEmpty { readApps() } else { readUses() }; case .home: now(); default: break }
    }
    private var left: Bool { page == .list && tool == nil } // what a removed app left behind belongs to Apps
    var tab: Page { left ? .apps : page.tab }; var up: Page { left ? .apps : page.up }
    func back() { if ask != nil { ask = nil; return }; if find != "" { find = ""; return }; if C.house { if page == .check && busy != "" { stop() } else if page != .home { go(up) }; return }; switch page { case .check where busy != "": stop(); case .files, .list, .use: go(tab); case .about: go(.settings); case .updates: go(.apps); case .check, .problem, .browsers: go(.home); default: break } }
    func refresh() {
        guard busy == "" else { return }
        switch page { case .apps: apps = []; readApps(); case .startup: readStartup(); case .health: readHealth(); case .storage: askScan(); case .list: if let t = tool { run(t) }; case .use: askUse(); case .updates: askUpdates(); case .safety: askSafety(); case .notices: askLook(); default: now() }
    }
    func open(_ url: String) { if let u = URL(string: url), NSWorkspace.shared.open(u) { return }; say("macOS didn't open it.") }
    func settings(_ pane: String) { open("x-apple.systempreferences:" + pane) }
    func show(_ path: String) { NSWorkspace.shared.activateFileViewerSelecting([URL(fileURLWithPath: path)]) }
    func set(_ key: String, _ on: Bool) { Prefs.set(key, on); C.light = Prefs.on("light"); C.bigger = Prefs.on("bigger"); C.still = !Prefs.on("animations", true); look += 1 }

    // ---- longer work: one thing at a time, with a percentage and a Stop button

    private var doing: String { busy.prefix(1).lowercased() + busy.dropFirst() }
    var stops: Bool { busy != "Getting ClamAV" && !busy.hasPrefix("Updating ") } // Homebrew isn't stopped halfway through an installation
    private func free() -> Bool { if busy != "" { say("Broom is still busy: \(doing)."); return false }; return true }
    private func work<T>(_ name: String, _ what: @escaping (Tell) throws -> T, stopped: (() -> Void)? = nil, _ done: @escaping (T) -> Void) {
        guard free() else { return }
        busy = name; percent = 0; said = ""; let began = Date(), least = !C.house || !C.moves ? 0 : name == "Cleaning" ? 1.8 : guarded != nil ? 0.9 : 0, t = Tell { [weak self] p in MainActor.assumeIsolated { self?.percent = p } }; tell = t
        DispatchQueue.global(qos: .userInitiated).async {
            let r = Result { let v = try what(t); if least > 0 { Thread.sleep(forTimeInterval: max(0, least - Date().timeIntervalSince(began))) }; return v } // in House, long enough to see where Broom works
            DispatchQueue.main.async { self.busy = ""; self.tell = nil; self.at = nil; self.visiting = nil; self.cleaning = []; switch r { case .success(let v): done(v); self.finished(name, began); case .failure: self.halted(); if let s = stopped { s() } else { self.say("Stopped. Nothing was changed.") } } }
        }
    }
    func stop() { tell?.cancel() }
    // Nothing half done stays on the page after Stop: no part that's still being looked at, and no empty list that looks like a result.
    private func halted() {
        part = nil; parts = parts.filter { $0.value.state != "busy" }
        if page == .check { page = .home } else if page == .list && listTitle == "" || page == .use && slices.isEmpty { page = .storage }
    }
    // Something long is done while another window is in front. Without macOS' yes for notifications, the icon in the Dock jumps once.
    private func finished(_ name: String, _ began: Date) {
        guard busy == "", !NSApp.isActive, Date().timeIntervalSince(began) > 4, Prefs.on("tell", true) else { return }
        Notices.pop("Broom is done", said == "" ? name : said, "") { ok in if !ok { DispatchQueue.main.async { NSApp.requestUserAttention(.informationalRequest) } } }
    }
    // Short things on the side, without a percentage.
    private func aside<T>(_ what: @escaping () -> T, _ done: @escaping (T) -> Void) { DispatchQueue.global(qos: .userInitiated).async { let v = what(); DispatchQueue.main.async { done(v) } } }

    // ---- the numbers on Home

    func now() {
        guard agreed else { return }
        ram = 100 * Double(Probe.ramUsed()) / Double(Probe.ramTotal); ramLevel = Probe.ramLevel(); cpu = Probe.cpu(); let d = Probe.disk(); disk = 100 * Double(d.total - d.free) / Double(d.total); diskLevel = freeLevel(d.free, d.total); charge = Probe.battery()?.charge; heat = Probe.heat()
    }
    private func freeLevel(_ free: Int64, _ total: Int64) -> Int { let p = 100 * Double(free) / Double(max(1, total)); return p < 5 ? 2 : p < 15 ? 1 : 0 }

    // ---- the health check

    func askCheck(then: Page? = nil) {
        if busy != "" { say("Broom is still busy: \(doing)."); return }
        ask = Ask(title: "Start a health check?", text: "Broom looks at:\n•  RAM and processor use\n•  \(hasBattery ? "battery health, " : "")power mode and heat\n•  apps that start by themselves\n•  free space, and the size of temporary files, crash reports and caches\n\nIt only looks. Nothing is changed, and nothing leaves the Mac.", yes: "Start check") { self.check(then) }
    }

    private struct Found { var running: [Use] = [], system: Int64 = 0, starters: [Starter] = [], junk: [Junk] = [], battery: Battery? }

    private func check(_ then: Page?) {
        guard free() else { return }; defer { page = .check }; let look = healthLook()
        work("Checking the Mac", look) { f in self.gotHealth(f); if let t = then { self.go(t) } }
    }
    private func healthLook() -> (Tell) throws -> Found {
        parts = [:]; checkedNow = false; let known = apps, calm = C.moves
        func light(_ p: Part) { DispatchQueue.main.async { withAnimation(C.ease(0.25)) { self.part = p; self.parts[p] = PartState(state: "busy") } } }
        func found(_ p: Part, _ v: String, _ level: Int, _ began: Date) { if calm { Thread.sleep(forTimeInterval: max(0, 0.65 - Date().timeIntervalSince(began))) }; DispatchQueue.main.async { withAnimation(C.ease(0.4)) { self.parts[p] = PartState(state: ["good", "care", "warn"][level], value: v) } } }
        return { t in
            var f = Found(); var at = Date(); let start: (Part) -> Void = { at = Date(); light($0) }
            start(.slow); (f.running, f.system) = Probe.running(); let used = 100 * Double(Probe.ramUsed()) / Double(Probe.ramTotal), rl = Probe.ramLevel(); found(.slow, "RAM \(Int(used))%", rl, at); try t(25)
            DispatchQueue.main.async { self.visiting = .storage }; start(.storage); let d = Probe.disk(); found(.storage, "\(Say.size(d.free)) free", self.level(d), at); try t(35)
            DispatchQueue.main.async { self.visiting = .startup }; start(.start); f.starters = Startup.all(); found(.start, "\(f.starters.filter(\.on).count) on", 0, at); try t(50)
            DispatchQueue.main.async { self.visiting = .health }; start(.heat); let h = Probe.heat(); found(.heat, h.text, h.level, at); try t(65)
            start(.battery); f.battery = Probe.battery(); found(.battery, f.battery.map { "\($0.health)% health" } ?? (Probe.lowPower ? "Low Power Mode" : "Normal"), Probe.batteryLevel(f.battery), at); try t(80)
            DispatchQueue.main.async { self.visiting = .storage }; start(.junk); f.junk = try Clean.scan(known.isEmpty ? Apps.all() : known, t.part(80, 98)); let j = f.junk.reduce(0) { $0 + $1.bytes }; found(.junk, j > 0 ? Say.size(j) : "Clean", self.lot(j) ? 1 : 0, at); try t(100); return f
        }
    }
    private func gotHealth(_ f: Found) {
            self.running = f.running; self.system = f.system; self.starters = f.starters; self.battery = f.battery; self.gotJunk(f.junk); self.part = nil; self.now(); self.checkedNow = true; self.checked = Date()
            for p in [Part.slow, .heat] { let l = self.findings(p).compactMap(\.level).max() ?? 0; if l > 0 { self.parts[p] = PartState(state: ["good", "care", "warn"][l], value: l > 0 && self.parts[p]?.state == "good" ? "Needs a look" : self.parts[p]?.value ?? "") } }
            let n = self.parts.values.filter { $0.state != "good" }.count; self.checkText = n == 0 ? "The Mac looks fine" : n == 1 ? "One thing needs a look" : "\(n) things need a look"
            Prefs.set("checked", "\(Int(Date().timeIntervalSince1970))|\(self.checkText)")
    }
    nonisolated private func level(_ d: (free: Int64, total: Int64)) -> Int { let p = 100 * Double(d.free) / Double(max(1, d.total)); return p < 5 ? 2 : p < 15 ? 1 : 0 }
    nonisolated private func lot(_ bytes: Int64) -> Bool { bytes > 5_000_000_000 } // caches grow back, so a few GB are normal on a Mac

    func result(_ p: Part) { switch p { case .storage, .junk: go(.storage); case .start: go(.startup); default: go(.problem(p)) } }
    func problem(_ p: Part) { if checkedNow { go(.problem(p)) } else { askCheck(then: .problem(p)) } }
    var lastCheck: String {
        guard let c = checked else { return "Start a health check, or pick a tool" }
        let days = Calendar.current.dateComponents([.day], from: Calendar.current.startOfDay(for: c), to: Calendar.current.startOfDay(for: Date())).day ?? 0, t = checkText.replacingOccurrences(of: "The Mac", with: "the Mac").replacingOccurrences(of: "One", with: "one")
        return "Last check " + (days <= 0 ? "today at \(Say.time(c))" : days == 1 ? "yesterday" : "\(days) days ago") + ": " + t
    }

    private func closer(_ u: Use, _ use: String, _ level: Int?) -> Finding {
        Finding(app: u.path.hasSuffix(".app") ? u.path : "", sign: "gearshape", title: "\(u.name): \(use)", note: u.lock != "" ? "Broom leaves it running: \(u.lock)" : u.window ? "Close it if you're not using it" : "Runs in the background. End it if you don't need it", button: u.lock != "" ? "" : u.window ? "Close" : "End", level: level) { self.askClose(u) }
    }

    func findings(_ p: Part) -> [Finding] {
        var l: [Finding] = []; let busyApps = running.filter { $0.cpu >= 25 && $0.lock != "This app" }.sorted { $0.cpu > $1.cpu }.prefix(3)
        switch p {
        case .slow:
            l.append(Finding(sign: "memorychip", title: ramLevel == 2 ? "RAM is full" : ramLevel == 1 ? "RAM is getting full" : "RAM is fine", note: "\(Say.ram(Probe.ramUsed())) of \(Say.ram(Probe.ramTotal)) is in use. A Mac fills its RAM on purpose. " + (ramLevel > 0 ? "Now macOS has to work for more, so apps can get slow. Close a big one below." : "macOS still has enough to give."), level: ramLevel > 0 ? ramLevel : nil))
            for u in busyApps { l.append(closer(u, "\(Int(u.cpu))% of the processor", 1)) }
            for u in running.filter({ $0.lock == "" && $0.cpu < 25 }).prefix(3) { l.append(closer(u, Say.ram(u.memory) + " of RAM", nil)) }
            if busyApps.isEmpty { l.append(Finding(sign: "cpu", title: "The processor is fine", note: "No app is holding it up. Short jumps are normal, such as when an app opens")) }
            let d = Probe.daysOn(); if d >= 30 { l.append(Finding(sign: "arrow.clockwise", title: "It hasn't been restarted for \(d) days", note: "A restart clears out what piled up. macOS updates need one too", level: 1)) }
            if diskLevel > 0 { l.append(Finding(sign: "internaldrive", title: diskLevel == 2 ? "Storage is nearly full" : "Storage is getting full", note: "macOS needs some free space to stay fast", button: "Clean up", level: diskLevel) { self.go(.storage) }) }
            if Probe.lowPower { l.append(Finding(sign: "bolt", title: "Low Power Mode is on", note: "Quieter and longer battery, but apps run a bit slower", button: "Change") { self.settings("com.apple.Battery-Settings.extension") }) }
            l.append(Finding(sign: "power", title: Say.count(starters?.filter(\.on).count ?? 0, "helper starts by itself", "helpers start by themselves"), note: "They use some RAM all day. Turn off what you don't need", button: "Change") { self.go(.startup) })
        case .heat:
            l.append(Finding(sign: "flame", title: heat.level == 0 ? (heat.text == "Normal" ? "The heat is normal" : "It's a bit warm, but fine") : "It's hot, so macOS slows it down", note: heat.level == 0 ? "A Mac that gets too hot slows itself down to cool off. That isn't happening now" : "Give it a few minutes, and close the busy apps below", level: heat.level > 0 ? heat.level : nil))
            for u in running.filter({ $0.cpu >= 15 && $0.lock != "This app" }).sorted(by: { $0.cpu > $1.cpu }).prefix(3) { l.append(closer(u, "\(Int(u.cpu))% of the processor", 1)) }
            l.append(Finding(sign: "bolt", title: Probe.lowPower ? "Low Power Mode is on" : "Low Power Mode is off", note: Probe.lowPower ? "Less heat and noise, but apps run a bit slower" : "Turn it on for less heat and noise. Apps then run a bit slower", button: "Change") { self.settings("com.apple.Battery-Settings.extension") })
            l.append(Finding(sign: "wind", title: "Give it air", note: hasBattery ? "Use it on a table, not on a bed or a blanket. Keep it out of the sun" : "Leave some space around it, and keep dust out of the openings"))
        default:
            if let b = battery {
                let v = Probe.batteryLevel(b); l.append(Finding(sign: "battery.75percent", title: "It holds \(b.health)% of what it held when new", note: v == 0 ? "That's fine. Apple calls 80% or more good" : "Under 80%, so it runs empty sooner. Apple or a repair shop can replace it", level: v > 0 ? v : nil))
                l.append(Finding(sign: "arrow.triangle.2.circlepath", title: Say.count(b.cycles, "charge cycle", "charge cycles"), note: "Most MacBooks are made for 1000"))
                l.append(Finding(sign: b.plugged ? "powerplug" : "battery.50percent", title: "\(b.charge)% charged", note: b.charging ? "Charging now" : b.plugged ? "Plugged in, not charging" : "On battery"))
            } else { l.append(Finding(sign: "powerplug", title: "This Mac has no battery", note: "It always runs on mains power")) }
            l.append(Finding(sign: "bolt", title: Probe.lowPower ? "Low Power Mode is on" : "Low Power Mode is off", note: Probe.lowPower ? "It saves energy, but apps run a bit slower" : "Turn it on to save energy. Apps then run a bit slower", button: "Change") { self.settings("com.apple.Battery-Settings.extension") })
        }
        return l.sorted { ($0.level ?? 0) > ($1.level ?? 0) }
    }

    // ---- closing and ending

    func askClose(_ u: Use) {
        guard u.lock == "" else { return }
        if u.window { ask = Ask(title: "Close \(u.name)?", text: "This is the same as choosing Quit. The app can still ask you to save.", yes: "Close") {
            let asked = NSWorkspace.shared.runningApplications.filter { $0.bundleURL?.path == u.path }.map { $0.terminate() }.contains(true); self.say(asked ? "Asked \(u.name) to close." : "\(u.name) didn't take the request."); self.after(2) { self.readHealth() }
        } } else { ask = Ask(title: "End \(u.name)?", text: (u.pids.count > 1 ? "It runs \(u.pids.count) times, and all of them stop. " : "") + "It has no window, so it stops right away. Anything it was doing is lost. It may start again by itself.", yes: "End") { self.say(Probe.end(u) ? "\(u.name) was ended." : "macOS didn't allow it."); self.after(1.5) { self.readHealth() } } }
    }
    private func after(_ s: Double, _ f: @escaping () -> Void) { DispatchQueue.main.asyncAfter(deadline: .now() + s, execute: f) }

    func readHealth() { now(); aside({ (Probe.running(), Probe.battery()) }) { r in self.running = r.0.apps; self.system = r.0.system; self.battery = r.1; self.uses = Dictionary(r.0.apps.map { ($0.path, $0) }) { a, _ in a } } }

    // ---- cleaning

    func askScan() { guard may(Allow.disk(), { self.askScan() }) else { return }; ask = Ask(title: "Scan for things to clean?", text: "Broom looks for old temporary files, crash reports, and what browsers and apps keep to be faster.\n\nIt only looks. Nothing is removed before you say yes.", yes: "Scan") { self.scan() } }
    // ---- House: the state of each room, for its light and its line
    func state(_ r: Room) -> (lit: Bool, line: String) {
        switch r {
        case .storage: let b = (junk ?? []).reduce(0) { $0 + $1.bytes }; return (diskLevel > 0 || lot(b), b > 0 ? "\(Say.size(b)) of old files" : "\(Say.size(Probe.disk().free)) free")
        case .startup: let n = loose.count, on = (starters ?? []).filter(\.on).count; return (n > 0, starters == nil ? "" : n > 0 ? "\(n) to look at" : on == 0 ? "Nothing extra" : "\(on) at login")
        case .apps: let n = newer?.count ?? 0, bad = seals.values.filter { $0.seal == .suspicious }.count; return (n + bad > 0, bad > 0 ? "\(bad) suspicious" : n > 0 ? "\(Say.count(n, "update", "updates"))" : Say.count(apps.count, "app", "apps"))
        case .health: let b = Probe.batteryLevel(battery), worst = max(ramLevel, heat.level, b, checkedNow && worries.contains { [.slow, .heat, .battery].contains($0) } ? 1 : 0), odd = worries.filter { [.slow, .heat, .battery].contains($0) }; return (worst > 0, worst == 0 ? "RAM \(Int(ram))%" : ramLevel > 0 ? "RAM nearly full" : heat.level > 0 ? "It's hot" : b > 0 ? "The battery is weak" : odd.count == 1 ? "\(odd[0].name(!hasBattery)) needs a look" : "\(odd.count) things need a look")
        case .safety: let n = odds.count, bad = bad?.count ?? 0; return (n + bad > 0, bad > 0 ? Say.count(bad, "dangerous file", "dangerous files") : n > 0 ? "\(n) to look at" : safe != nil ? "Nothing odd" : Weekly.safety.when == 0 ? "Not checked yet" : "Checked \(Say.date(Date(timeIntervalSince1970: Weekly.safety.when)))") }
    }
    func enter(_ r: Room, keep: Bool = false) { guardian = nil; if !keep { chosen = nil }; go(r.page) }
    // What's still there of each kind while Broom cleans: it goes through them in this order.
    var kindsLeft: [Double] { var seen = percent / 100 * Double(cleaning.reduce(0) { $0 + $1.bytes }); return cleaning.map { let b = Double($0.bytes), l = max(0, b - max(0, seen)); seen -= b; return l } }
    var dustLeft: Double { Double((junk ?? []).filter { j in !cleaning.contains { $0.id == j.id } }.reduce(0) { $0 + $1.bytes }) + kindsLeft.reduce(0, +) }
    func openStorage() { if junk == nil { askScan() }; go(.storage) }
    private func scan(_ then: @escaping () -> Void = {}) { guard free() else { return }; defer { if !C.house || page != .home { page = .storage } }; cleaned = nil; let known = apps; work("Scanning", { try Clean.scan(known.isEmpty ? Apps.all() : known, $0) }) { self.gotJunk($0); then() } }
    private func gotJunk(_ j: [Junk]) { junk = j; junkTime = Say.time(Date()); tickSafe() }
    func tickSafe() { ticked = Set((junk ?? []).filter { !$0.blocked }.map(\.id)) }
    func askClean() {
        let l = (junk ?? []).filter { ticked.contains($0.id) }; if let b = l.first(where: \.blocked) { say("Close \(b.name.replacingOccurrences(of: " cache", with: "")) first."); return }; guard !l.isEmpty else { return }
        ask = Ask(title: "Clean \(Say.size(l.reduce(0) { $0 + $1.bytes }))?", text: l.map { "•  \($0.name), \(Say.size($0.bytes)). \($0.effect)" }.joined(separator: "\n") + "\n\nThese files are deleted right away and don't go to the Trash. Your own files aren't touched.", yes: "Clean") {
            guard self.free() else { return }; self.cleaned = nil; self.cleaning = l; self.work("Cleaning", { Clean.clean(l, $0) }) { r in self.cleaned = r.bytes
                let names = l.map(\.name).joined(separator: ", "); History.add("Cleaned \(Say.size(r.bytes))", names, "broom"); Weekly.cleaning.done(); self.past = History.all(); self.now(); let known = self.apps, words = "Cleaned \(Say.size(r.bytes))." + (r.left > 0 ? " \(Say.count(r.left, "file was", "files were")) in use or new, and stayed." : "")
                self.work("Scanning again", { try Clean.scan(known.isEmpty ? Apps.all() : known, $0) }, stopped: { self.junk = nil; self.ticked = []; self.say(words) }) { self.gotJunk($0); self.say(words) } // stopped: the old list is wrong now, the cleaning isn't
            }
        }
    }

    // ---- the user's own files

    func askTool(_ t: Tool) { guard may(Allow.disk(), { self.askTool(t) }) else { return }; ask = Ask(title: "Look for \(t == .downloads ? "old downloads" : t.name.lowercased())?", text: t.about + "\n\nIt only looks. macOS may ask if Broom may open your folders. If you say no, that folder is left out.", yes: "Look") { self.run(t) } }

    func run(_ t: Tool, size: Int64? = nil) {
        if let s = size { bigSize = s; if t == .big, tool == .big, !list.isEmpty || closed > 0 || listTitle != "" { return } } // the list already holds everything over 100 MB
        guard free() else { return }; defer { page = .list }; tool = t; list = []; picked = []; listTitle = ""; listNote = ""; closed = 0
        work("Looking for \(t.name.lowercased())", { try Self.look(t, $0) }) { r in self.list = r.0; self.closed = r.1; self.listTitle = t.name; if Tool.allCases.contains(t) { self.boxes[t] = r } }
    }
    // In House every tool is a box in the Storage room. One that was opened keeps what's in it.
    func openBox(_ t: Tool) { guard let b = boxes[t] else { askTool(t); return }; guard free() else { return }; said = ""; tool = t; list = b.list; closed = b.closed; picked = []; listTitle = t.name; page = .list }
    func askBoxes() {
        guard may(Allow.disk(), { self.askBoxes() }) else { return }
        ask = Ask(title: "Look into every box?", text: "Broom looks for:\n•  temporary files, crash reports and caches\n•  old downloads and big files\n•  duplicate files and similar photos\n•  screenshots and empty folders\n\nIt only looks. With many files this can take some minutes, and you can stop it any time. macOS may ask if Broom may open your folders.", yes: "Look") {
            guard self.free() else { return }; self.page = .storage; self.cleaned = nil; let known = self.apps, all = Tool.allCases
            self.work("Looking into the boxes", { t in
                let j = try Clean.scan(known.isEmpty ? Apps.all() : known, t.part(0, 10)); DispatchQueue.main.async { withAnimation(C.ease(0.4)) { self.gotJunk(j) } }
                for (i, b) in all.enumerated() { let r = try Self.look(b, t.part(10 + 15 * Double(i), 25 + 15 * Double(i))); DispatchQueue.main.async { withAnimation(C.ease(0.4)) { self.boxes[b] = r } } }
            }) { _ in self.say("Every box is open. Click one to see what's in it.") }
        }
    }
    nonisolated private static func look(_ t: Tool, _ tell: Tell) throws -> ([Choice], Int) {
        let x = Files(tell: tell); let l: [Choice]; switch t { case .downloads: l = try x.inDownloads(); case .copies: l = try x.copies(); case .shots: l = try x.shots(); case .similar: l = try x.similar(); case .big: l = try x.big(100_000_000); case .empty: l = try x.hollows(); default: l = try x.kind(t.index - 5) }; return (x.mark(l), x.closed)
    }
    var shown: [Choice] { tool == .big ? list.filter { $0.bytes >= bigSize } : list }
    var pickedBytes: Int64 { shown.reduce(0) { $0 + (picked.contains($1.id) ? $1.bytes : 0) } }

    func pick(_ c: Choice) {
        if picked.remove(c.id) != nil { return }
        if c.keep != "" && !list.contains(where: { $0.keep == c.keep && $0.id != c.id && !picked.contains($0.id) }) { say("One of each set always stays."); return }
        picked.insert(c.id)
    }

    // The same file can be in more than one box. What went, went from all of them, also with its folder.
    private func forget(_ gone: [String]) { for (t, b) in boxes { boxes[t] = (Self.still(b.list, gone, t), b.closed) } }
    static func still(_ l: [Choice], _ gone: [String], _ t: Tool?) -> [Choice] {
        let l = l.filter { c in !gone.contains { c.path == $0 || c.path.hasPrefix($0 + "/") } }; guard t == .copies || t == .similar else { return l }
        let sets = Dictionary(grouping: l, by: \.keep); return l.filter { (sets[$0.keep]?.count ?? 0) > 1 } // nothing left to compare it with
    }

    func askTrash() {
        let want = shown.filter { picked.contains($0.id) }; guard !want.isEmpty else { return }; let cloud = want.contains { FileManager.default.isUbiquitousItem(at: URL(fileURLWithPath: $0.path)) }, all = list
        ask = Ask(title: "Move \(Say.count(want.count, "item", "items")) to the Trash?", text: "\(want.prefix(6).map { "•  " + $0.name }.joined(separator: "\n"))\(want.count > 6 ? "\n•  and \(want.count - 6) more" : "")\n\n\(pickedBytes > 0 ? Say.size(pickedBytes) + " in all. " : "")You can put \(want.count == 1 ? "it" : "them") back from the Trash.\(pickedBytes > 0 ? " The space is free after you empty it." : "")" + (cloud ? want.count == 1 ? "\n\nIt's in iCloud, so it also leaves your other devices." : "\n\nSome of these are in iCloud, so they also leave your other devices." : ""), yes: "Move to Trash") {
            self.work("Moving to the Trash", { t -> (gone: [Choice], stayed: [Choice], changed: Int) in let ok = Files.ready(all, Set(want.map(\.id))), r = Files.trash(ok, t); return (r.gone, r.stayed, want.count - ok.count) }) { r in
                let bytes = r.gone.reduce(0) { $0 + $1.bytes }, gone = r.gone.map(\.path); self.list = Self.still(self.list, gone, self.tool); self.picked = []; self.forget(gone); if !r.gone.isEmpty { self.slices = Files.less(self.slices, r.gone) }
                if !r.gone.isEmpty { History.add("\(Say.count(r.gone.count, "item", "items")) to the Trash\(bytes > 0 ? ", " + Say.size(bytes) : "")", r.gone.prefix(20).map(\.name).joined(separator: ", ") + (r.gone.count > 20 ? " and more" : "")) }
                self.say("\(Say.count(r.gone.count, "item", "items")) moved to the Trash." + (r.changed > 0 ? " \(Say.count(r.changed, "item", "items")) changed meanwhile and stayed." : "") + (r.stayed.isEmpty ? "" : " macOS didn't let go of \(r.stayed.count)."))
            }
        }
    }

    func askUse() {
        guard may(Allow.disk(), { self.askUse() }) else { return }
        ask = Ask(title: "Work out what's using the storage?", text: "Broom adds up the sizes of your files in Documents, Downloads, Desktop, Pictures, Music and Movies, and of your apps.\n\nIt only looks at names and sizes. Nothing is changed. macOS may ask if Broom may open your folders.", yes: "Work it out") {
            guard self.free() else { return }; defer { self.page = C.house ? .use : .storage }; self.slices = []; self.closed = 0; let known = self.apps, sizes = self.sizes
            self.work("Adding up", { t -> ([Slice], Int) in
                let first = t.part(0, 30), f = Files(tell: t.part(30, 100)); var bytes: Int64 = 0; for (i, a) in known.enumerated() { try first(100 * Double(i) / Double(max(1, known.count))); bytes += sizes[a.path] ?? folderSize(a.path) }
                let d = Probe.disk(); return (try f.use(appBytes: bytes, usedBytes: d.total - d.free), f.closed)
            }) { self.slices = $0.0; self.closed = $0.1 }
        }
    }

    // ---- apps

    func readApps() {
        guard !readingApps else { return }; readingApps = true
        aside(Apps.all) { l in self.apps = l; self.readingApps = false; self.readUses(); self.measure(l) }
    }
    private func readUses() { aside(Probe.running) { r in self.uses = Dictionary(r.apps.map { ($0.path, $0) }) { a, _ in a } } }
    private func measure(_ l: [AppItem]) { DispatchQueue.global(qos: .utility).async { for a in l { let s = folderSize(a.path); DispatchQueue.main.async { self.sizes[a.path] = s } } } }

    var sorted: [AppItem] {
        let l = appFind == "" ? apps : apps.filter { ($0.name + " " + $0.company).localizedCaseInsensitiveContains(appFind) }
        switch sort { case "Size": return l.sorted { sizes[$0.path] ?? 0 > sizes[$1.path] ?? 0 }; case "RAM": return l.sorted { uses[$0.path]?.memory ?? 0 > uses[$1.path]?.memory ?? 0 }; case "Processor": return l.sorted { uses[$0.path]?.cpu ?? 0 > uses[$1.path]?.cpu ?? 0 }
        case "Company": return l.sorted { ($0.company == "" ? "\u{FFFF}" : $0.company).localizedStandardCompare($1.company == "" ? "\u{FFFF}" : $1.company) == .orderedAscending }; default: return l }
    }

    func askSeals() {
        ask = Ask(title: "Check the companies?", text: "Every app can carry a signature, a seal that shows who made it. Broom checks if the seals are real and nothing was changed.\n\nIt happens on this Mac and reads every file of every app, so it can take some minutes.", yes: "Check") {
            let l = self.apps; self.work("Checking the companies", { t -> [String: (seal: Apps.Seal, note: String)] in var r: [String: (seal: Apps.Seal, note: String)] = [:]; for (i, a) in l.enumerated() { try t(100 * Double(i) / Double(max(1, l.count))); r[a.path] = Apps.check(a.path) }; return r }) { r in
                self.seals = r; let odd = r.values.filter { $0.seal == .suspicious }.count, not = r.values.filter { $0.seal == .unknown }.count; self.say("\(r.count - odd - not) confirmed, \(not) unknown, \(odd) suspicious.")
            }
        }
    }

    func askRemove(_ a: AppItem) {
        guard may(Allow.manage() != false, { self.askRemove(a) }) else { return }
        guard Apps.mayRemove(a) else { say("Broom doesn't remove this one."); return }; let runs = uses[a.path] != nil || Clean.open(a.bundle)
        ask = Ask(title: a.keep == "" ? "Remove \(a.name)?" : "Remove \(a.name) anyway?", text: (a.keep == "" ? "" : "Better to keep it: \(a.keep)." + (a.keep.hasPrefix("protects") || a.keep.hasPrefix("has a part") || a.keep.hasPrefix("runs a device") ? " Such an app often has its own uninstaller. Use that one if it does, or parts of it stay." : "") + "\n\n") + (runs ? "It's open now, so Broom closes it first. Save your work in it.\n\n" : "") + "The app goes to the Trash, and you can put it back. Then Broom shows what it left behind, and you choose what goes.", yes: a.keep == "" ? "Remove" : "Remove anyway") { self.remove(a) }
    }

    private func remove(_ a: AppItem) {
        let others = apps
        work("Removing \(a.name)", { t -> (state: String, left: [Choice]) in
            let open = NSWorkspace.shared.runningApplications.filter { $0.bundleURL?.path == a.path }; open.forEach { $0.terminate() }
            for _ in 0..<40 where open.contains(where: { !$0.isTerminated }) { try t(20); Thread.sleep(forTimeInterval: 0.25) }
            if open.contains(where: { !$0.isTerminated }) { return ("open", []) }
            try t(40); do { try Bin.move(a.path) } catch { return ("refused", []) }
            return ("gone", Apps.leftovers(a, others: others))
        }) { r in
            if r.state == "open" { self.say("\(a.name) is still open, so it wasn't removed. Close it and try again."); return }
            if r.state == "refused" {
                self.ask = Ask(title: "macOS didn't let Broom remove it", text: "\(a.name) is still there.\n\nmacOS protects apps from each other. You can allow Broom under Privacy & Security, App Management, and try again.\n\nOr drag the app to the Trash in Finder. macOS then asks for an administrator if it needs one.", yes: "Open App Management", also: "Show in Finder", extra: { self.show(a.path) }) { self.settings("com.apple.preference.security?Privacy_AppBundles") }; return
            }
            self.apps.removeAll { $0.path == a.path }; self.uses[a.path] = nil; History.add("Removed \(a.name)", a.version == "" ? "" : "Version \(a.version)", "square.stack.3d.up.slash"); self.past = History.all()
            if r.left.isEmpty { self.say("\(a.name) is in the Trash. Broom found nothing it left behind."); return }
            self.tool = nil; self.list = r.left; self.picked = []; self.closed = 0; self.listTitle = "What \(a.name) left behind"; self.say("\(a.name) is in the Trash."); self.page = .list
        }
    }

    // ---- startup

    // House asks about each helper once: keep it, or turn it off. Then its light goes out.
    var loose: [Starter] { (starters ?? []).filter { $0.on && $0.lock == "" && !kept.contains($0.label) } }
    func keepLoose() { kept.formUnion(loose.map(\.label)); Prefs.set("startup kept", kept.sorted().joined(separator: "|")); say("They stay on. You can turn them off here any time.") }
    func turnAll(_ l: [Starter], _ on: Bool) {
        aside({ l.filter { Startup.turn($0, on: on) } }) { done in
            let ok = Set(done.map(\.label)); self.starters = self.starters?.map { var x = $0; if ok.contains(x.label) { x.on = on }; return x }; self.nap = on ? [] : done
            self.say((on ? "\(Say.count(done.count, "helper starts", "helpers start")) by itself again" : "\(Say.count(done.count, "helper", "helpers")) turned off") + ". It counts from your next login." + (done.count < l.count ? " macOS didn't allow the rest." : "")); if !done.isEmpty { History.add("\(Say.count(done.count, "helper", "helpers")) turned \(on ? "on" : "off")", done.map(\.name).joined(separator: ", "), "power"); if !on { self.undo = { self.turnAll(done, true) } } }
        }
    }
    func readStartup() { aside(Startup.all) { self.starters = $0 } }
    func turn(_ s: Starter, _ on: Bool, undoing: Bool = false) {
        aside({ Startup.turn(s, on: on) }) { ok in
            guard ok else { self.say("macOS didn't allow it."); self.readStartup(); return }
            self.starters = self.starters?.map { var x = $0; if x.label == s.label { x.on = on }; return x } // two files can share one label
            if on { self.nap.removeAll { $0.label == s.label } }; self.say("\(s.name) \(on ? "starts by itself again" : "won't start by itself any more"). It counts from your next login."); if !undoing { self.undo = { self.turn(s, !on, undoing: true) } }; History.add("\(s.name) turned \(on ? "on" : "off")", "Startup", "power")
        }
    }

    // ---- safety

    func askSafety(_ title: String = "Start a safety check?") {
        askGuards(title)
    }
    // The five short checks after each other, for Safety in both styles. The virus scan takes long and needs ClamAV, so it stays on its own.
    private func askGuards(_ title: String) {
        guard may(Allow.disk(), { self.askGuards(title) }) else { return }
        ask = Ask(title: title, text: "Broom looks at:\n•  macOS' protection and what starts by itself\n•  your browser extensions\n•  who may use the camera and the microphone\n•  your Wi-Fi\n•  old apps and missing updates\n\n" + online + "It only looks. Nothing is changed, and your files stay on the Mac.", yes: "Start check") {
            guard self.free() else { return }; self.page = .safety; self.guardian = nil; self.trackers = nil; let look = self.guardLook(); self.work("Checking the safety", look) { self.gotGuards() }
        }
    }
    private var online: String { Updates.brew == nil ? "" : "For the updates, Homebrew gets its public list from the internet. " }
    private func guardLook() -> (Tell) throws -> Void {
        safe = nil; added = nil; cameras = nil; wifi = nil; weak = nil; let calm = C.moves
        return { t in
            DispatchQueue.main.async { self.visiting = .safety }
            func go<T>(_ g: Guard, _ a: Double, _ b: Double, _ look: (Tell) throws -> T, _ done: @escaping (T) -> Void) throws {
                DispatchQueue.main.async { withAnimation(C.ease(0.25)) { self.at = g } }; let began = Date(), r = try look(t.part(a, b)); if calm { Thread.sleep(forTimeInterval: max(0, 0.9 - Date().timeIntervalSince(began))) }
                try t(-1); DispatchQueue.main.async { withAnimation(C.ease(0.4)) { done(r) } }
            }
            try go(.check, 0, 25, Safe.check) { self.safe = $0 }; try go(.extensions, 25, 40, Extensions.look) { self.added = $0 }; try go(.camera, 40, 55, Uses.look) { self.cameras = $0 }; try go(.wifi, 55, 62, Wifi.look) { self.wifi = $0 }
            DispatchQueue.main.async { self.visiting = .apps }; try go(.weak, 62, 100, Weak.look) { self.weak = $0.list; if let n = $0.newer { self.newer = n } }
        }
    }
    private func gotGuards() { newest = "check"; Weekly.safety.done(); let n = odds.count; say(n == 0 ? "Broom found nothing to worry about." : "\(Say.count(n, "thing needs", "things need")) a look.") }
    // Every room of the house in one go. The cat goes to the room that's being looked at.
    func askAll() {
        guard may(Allow.disk(), { self.askAll() }) else { return }
        ask = Ask(title: "Check everything?", text: "Broom looks into every room:\n•  Storage: free space and old files\n•  Startup: what starts by itself\n•  Health: speed, heat\(hasBattery ? " and battery" : "")\n•  Safety: protection, extensions, camera, Wi-Fi\n•  Apps: old ones and missing updates\n\n" + online + "It only looks. Nothing is changed, and your files stay on the Mac.", yes: "Check everything") {
            guard self.free() else { return }; self.page = .home; self.cleaned = nil; let health = self.healthLook(), guards = self.guardLook()
            self.work("Checking everything", { t -> Found in let f = try health(t.part(0, 45)); try guards(t.part(45, 100)); return f }) { f in self.gotHealth(f); self.gotGuards(); let n = Room.allCases.filter { self.state($0).lit }.count; self.say(n == 0 ? "All lights are off. Nothing needs you now." : "A light is on in \(Say.count(n, "room", "rooms")).") }
        }
    }
    // Everything the checks found that needs a look, the worst first. The same thing in two lists counts once.
    var odds: [Sure] {
        var seen = Set<String>(); let all: [Sure] = [safe, added, cameras, wifi, weak].flatMap { $0 ?? [] }
        let odd = all.filter { ($0.level ?? 0) > 0 && seen.insert($0.title + "|" + $0.note).inserted }
        return [2, 1].flatMap { l in odd.filter { $0.level == l } }
    }
    func askExtensions() {
        ask = Ask(title: "Look at your browser extensions?", text: "Broom reads which extensions your browsers have, and what each one may do.\n\nIt doesn't read your history, cookies or passwords. Nothing is changed, and nothing leaves the Mac.", yes: "Look") {
            guard self.free() else { return }; self.page = .safety; self.work("Looking at the extensions", Extensions.look) { l in
                self.added = l; self.newest = "extensions"; let n = l.filter { $0.from == "" }.count; self.say(n == 0 ? "Broom found no extensions." : "Broom found \(Say.count(n, "extension", "extensions")). \(self.odd(l))") }
        }
    }
    func askUses() {
        guard may(Allow.disk(), { self.askUses() }) else { return }
        ask = Ask(title: "Look at who may use the camera?", text: "Broom reads macOS' own list of the apps that may use the camera, the microphone and the screen.\n\nIt only looks. Nothing is changed, and nothing leaves the Mac.", yes: "Look") {
            guard self.free() else { return }; self.page = .safety; self.work("Looking at the apps", Uses.look) { l in self.cameras = l; self.newest = "uses"; self.say("Here is who may use the camera, the microphone and the screen. \(self.odd(l))") }
        }
    }
    func askWeak() {
        ask = Ask(title: "Look for weak spots?", text: "Broom looks at:\n•  unsafe settings of macOS\n•  updates that macOS is waiting with\n•  apps with a newer version, and very old ones\n\n" + (Updates.brew == nil ? "" : "For the newer versions, Homebrew, which you have on this Mac, gets its public list from the internet. It can take a minute or two.\n\n") + "Nothing is changed or updated.", yes: "Look") {
            guard self.free() else { return }; self.page = .safety; self.work("Looking for weak spots", Weak.look) { l in self.weak = l.list; self.newest = "weak"; if let n = l.newer { self.newer = n }; let n = l.list.filter { ($0.level ?? 0) > 0 }.count; self.say(n == 0 ? "Broom found no weak spot." : "\(Say.count(n, "weak spot", "weak spots")). See below.") }
        }
    }
    func askWifi() {
        ask = Ask(title: "Check your Wi-Fi?", text: "Broom reads how the Wi-Fi you're on now is protected. It doesn't read passwords or what goes over the network.\n\nNothing is changed, and nothing leaves the Mac.", yes: "Check") {
            guard self.free() else { return }; self.page = .safety; self.work("Looking at the Wi-Fi", Wifi.look) { l in self.wifi = l; self.newest = "wifi"; self.say("\(l[0].title).") }
        }
    }
    // No question first: this only lists the browsers that are here. Every change is made in the browser, by the user.
    func showTrackers() { guard free() else { return }; page = .safety; trackers = Trackers.list(); newest = "trackers"; say(trackers!.isEmpty ? "Broom found no browser it knows." : "Broom opens the right setting, and you choose.") }
    private func odd(_ l: [Sure]) -> String { let n = l.filter { ($0.level ?? 0) > 0 }.count; return n == 0 ? "Nothing odd." : "\(n) \(n == 1 ? "needs" : "need") a look." }
    func openBrowser(_ bundle: String, privacy: Bool = false) {
        guard let b = Extensions.all.first(where: { $0.bundle == bundle }), let u = NSWorkspace.shared.urlForApplication(withBundleIdentifier: bundle) else { say("Broom can't find that browser."); return }
        let at = privacy ? b.privacy : b.page; if at != "" { NSPasteboard.general.clearContents(); NSPasteboard.general.setString(at, forType: .string) } // some browsers, such as Chrome, don't let another app open their settings and show a new tab
        if let page = URL(string: at), at != "" { NSWorkspace.shared.open([page], withApplicationAt: u, configuration: NSWorkspace.OpenConfiguration()) } else { NSWorkspace.shared.openApplication(at: u, configuration: .init()) }
        say(at == "" ? "In Safari's menu, choose Settings, then \(privacy ? "Privacy" : "Extensions")." : "\(b.name) is open. If you see another page, paste the address that Broom copied in its address bar and press Return.")
    }
    func getScanner() {
        guard Updates.brew != nil else { open("https://www.clamav.net/downloads"); return }
        ask = Ask(title: "Get ClamAV?", text: "ClamAV is a free virus scanner with an open list of known viruses. Homebrew downloads it, and Broom starts it only when you ask for a scan.\n\nWith its virus list it takes a few hundred MB.", yes: "Get it") { self.work("Getting ClamAV", { t in try t(10); return Updates.getScanner() }) { r in
            self.scanner = Virus.scanner != nil; self.say(self.scanner ? "ClamAV is ready. You can scan now." : "Homebrew couldn't get it. \(r.split(separator: "\n").last.map(String.init) ?? "Check the internet connection.")"); if self.scanner { History.add("Got ClamAV", "The virus scanner, through Homebrew", "ladybug") }
        } }
    }
    func askVirus() {
        guard may(Allow.disk(), { self.askVirus() }) else { return }
        ask = Ask(title: "Scan for viruses?", text: "ClamAV looks inside:\n•  installers, zip files, documents and programs in Downloads, Desktop and Documents\n•  the main program of each app\n•  what starts by itself\n\nFirst it gets its newest virus list from the internet. Your files stay on this Mac. It takes 10 minutes or more if you have many zip files, and 1 to 3 GB of RAM while it runs. You can stop it any time.", yes: "Scan") {
            guard self.free() else { return }; self.page = .safety; self.bad = nil
            self.work("Getting the newest virus list", { t in try t(0); try Virus.refresh(t); return Virus.made != nil }) { ok in
                guard ok else { self.say("The virus list didn't arrive. Check the internet connection."); return }
                self.work("Scanning for viruses", { t -> (r: (bad: [Choice], looked: Int, unsure: String)?, closed: Int) in let f = try Virus.files(t); return (try Virus.scan(f.list, t), f.closed) }) { x in
                    guard let r = x.r else { self.say("ClamAV couldn't scan. Try again later."); return }
                    self.bad = r.bad; let n = r.bad.count, files = Say.count(r.looked, "file", "files"); self.scanned = "\(Say.date(Date())), \(files)" + (n == 0 ? ", no virus found" : ", \(n) found"); Prefs.set("virus scan", self.scanned)
                    self.say((n == 0 ? "No known virus in \(files)." : "\(Say.count(n, "file looks", "files look")) dangerous.") + (x.closed > 0 ? " macOS kept \(Say.count(x.closed, "folder", "folders")) closed." : "")); History.add("Scanned for viruses", self.scanned, "ladybug")
                }
            }
        }
    }
    // One file, such as a download before it's opened. It's only read, and Broom never calls it safe.
    func chooseOne() {
        guard free() else { return }; let p = NSOpenPanel(); p.title = "Choose a file to scan"; p.message = "Broom only looks at it. It isn't opened."; p.prompt = "Choose"; p.canChooseFiles = true; p.canChooseDirectories = false; p.resolvesAliases = false; p.directoryURL = URL(fileURLWithPath: Place.downloads)
        if p.runModal() == .OK { askOne(p.urls.map(\.path)) }
    }
    func drop(_ items: [NSItemProvider]) -> Bool {
        guard agreed, !allowing, ask == nil else { return false }; if items.count != 1 { say("Broom looks at one file at a time."); return true }
        _ = items[0].loadObject(ofClass: URL.self) { u, _ in if let u = u, u.isFileURL { DispatchQueue.main.async { NSApp.activate(ignoringOtherApps: true); self.askOne([u.path]) } } }; return true
    }
    func askOne(_ paths: [String]) {
        guard free() else { return }; guard paths.count == 1 else { say("Broom looks at one file at a time."); return }
        let path = paths[0], name = (path as NSString).lastPathComponent, no = Virus.unfit(path); if no != "" { say(no); return }
        said = ""
        if !scanner { ask = Ask(title: "No virus scanner is ready", text: "Broom can't check \(name). It uses ClamAV, which isn't on this Mac. macOS has a scanner of its own, XProtect, but no app can ask it about a file.\n\nIf you have another antivirus, open it and choose its scan for one file.\n\nOr get ClamAV. It's free.", yes: "Get ClamAV") { self.getScanner() }; return }
        ask = Ask(title: "Scan \(name)?", text: "ClamAV looks inside the file, which stays on this Mac. First ClamAV gets its newest virus list from the internet, if the last one is from yesterday or older.\n\nThe file isn't opened or changed. A scan only knows viruses that others found before, so it can't promise that a file is harmless.", yes: "Scan") {
            guard self.free() else { return }; self.one = nil; self.page = .safety; let at = Say.time(Date())
            self.work("Scanning \(name)", { t in do { return try Virus.one(path, t) } catch let e as Stopped { throw e } catch { return Verdict(trouble: "macOS said: \(error.localizedDescription)") } }) { v in
                self.bad?.removeAll { $0.path == path }
                if v.threat != "" { let i = Item(path); self.bad = [Choice(path: path, name: name, note: v.threat, bytes: i?.bytes ?? 0, folder: i?.folder ?? false, when: i?.changed ?? Date())] + (self.bad ?? []); self.say("\(name) looks dangerous. Don't open it.") }
                else if v.trouble != "" { self.one = Sure(part: "", title: "Not checked: \(name)", note: v.trouble, level: 1); self.say("Broom couldn't check \(name). \(v.trouble)") }
                else { self.one = Sure(part: "", title: "Nothing found in \(name)", note: "ClamAV looked at it at \(at). That's no promise, so open it only if you know who it's from", sign: "doc", file: path); self.say("ClamAV found nothing in \(name).") }
            }
        }
    }
    func askBad(_ c: Choice) {
        ask = Ask(title: "Move \(c.name) to the Trash?", text: "The scanner calls it \(c.note). A scanner can be wrong, so think about where you got the file.\n\nIt's in \(Place.short((c.path as NSString).deletingLastPathComponent)). Empty the Trash afterwards, and don't open the file.", yes: "Move to Trash") {
            self.work("Moving to the Trash", { t in !Files.trash(Files.ready([c], [c.id]), t).gone.isEmpty }) { ok in
                if ok { self.bad?.removeAll { $0.id == c.id }; self.forget([c.path]); History.add("\(c.name) to the Trash", c.note, "ladybug") }; self.say(ok ? "\(c.name) is in the Trash. Empty it to be rid of it." : "It wasn't moved. It changed, or macOS didn't let go of it.")
            }
        }
    }

    // ---- notices and reminders

    func askLook() {
        ask = Ask(title: "Look for news now?", text: "Broom compares with last time:\n•  new apps, and which company made them\n•  new helpers that start by themselves\n•  free space and temporary files\n\nIt only looks. Nothing is changed, and nothing leaves the Mac.", yes: "Look now") {
            self.work("Looking for news", { _ in Notices.look().count }) { n in if self.page == .notices { Notices.markRead() }; self.unread = Notices.unread(); self.say(n == 0 ? "Nothing new since last time." : n == 1 ? "One new thing." : "\(n) new things.") }
        }
    }
    func askDaily() {
        let on = !Job.daily.on
        ask = Ask(title: on ? "Look once a day?" : "Stop looking once a day?", text: on ? "Once a day at 19:00, macOS starts Broom for a moment without a window, also when Broom is closed.\n\nIt looks for new apps, new helpers that start by themselves, full storage and many temporary files. If there is something, you get a notification, and it's listed under Notices.\n\nNothing is changed, and nothing leaves the Mac. macOS may say that Broom can run in the background." : "Broom stops looking by itself, and its file for macOS is removed. The notices so far stay.", yes: on ? "Turn on" : "Turn off") {
            self.aside({ () -> String in let bad = Job.daily.turn(on); if on && bad == "" && Notices.all().isEmpty { Notices.look() }; return bad }) { bad in
                self.unread = Notices.unread(); self.say(bad != "" ? "macOS didn't allow it: \(bad)" : on ? "Broom looks once a day." : "Broom no longer looks by itself."); if on && bad == "" { self.askPop() }
            }
        }
    }
    private func askPop() { Notices.allow { if !$0 { self.say("macOS doesn't show Broom's notifications. You still find the news under Notices.") } } }
    func setTell(_ on: Bool) { Prefs.set("tell", on); objectWillChange.send(); if on { Notices.allow { if !$0 { self.say("macOS doesn't show Broom's notifications, so its icon in the Dock jumps instead.") } } } }
    func askWeek() {
        let on = !Job.ram.on
        ask = Ask(title: on ? "Note RAM use this week?" : "Stop noting RAM use?", text: on ? "Every 30 minutes, macOS starts Broom for a moment without a window, also when Broom is closed.\n\nIt notes the names of the apps that use the most RAM, and how much. Notes older than 7 days are removed.\n\nNothing is closed or changed, and the notes stay on this Mac. macOS may say that Broom can run in the background." : "Broom stops noting, and its file for macOS is removed. The numbers so far stay for up to 7 days.", yes: on ? "Turn on" : "Turn off") {
            self.aside({ () -> String in let bad = Job.ram.turn(on); RamLog.note(); return bad }) { self.say($0 != "" ? "macOS didn't allow it: \($0)" : on ? "Broom notes RAM use every 30 minutes." : "Broom no longer notes RAM use.") }
        }
    }
    func setWeekly(_ w: Weekly, _ on: Bool) { w.turn(on); say(on ? "Broom reminds you once a week." : w == .safety ? "The safety reminder is off." : "The weekly reminder is off.") }
    func askWeekly() {
        let on = !Weekly.cleaning.on
        ask = Ask(title: on ? "Remind you once a week?" : "Stop the weekly reminder?", text: on ? "Once a week, when you open Broom, it offers to clean temporary files, crash reports and browser caches. It still asks first." : "Broom stops offering. You can still clean from the Storage page.", yes: on ? "Turn on" : "Turn off") { self.setWeekly(.cleaning, on) }
    }
    // One question each time Broom opens, and only when a reminder is on and due.
    var reminded = false
    func remind() {
        guard agreed, !allowing, !reminded, ask == nil, busy == "", page == .home else { return }; reminded = true
        if Weekly.cleaning.due {
            ask = Ask(title: "Time for the weekly cleaning", text: "Broom looks for old temporary files, crash reports and browser caches.\n\nIt only looks. Nothing is removed before you say yes.", yes: "Scan now") { self.scan {
                self.tickSafe(); if !self.ticked.isEmpty { self.askClean() } else if self.junk?.isEmpty == false { self.say("Close your browsers and other apps first, then scan again.") } else { Weekly.cleaning.done(); self.say("There's nothing to clean this week.") }
            } }
        } else if Weekly.safety.due { askSafety("Time for the weekly safety check") }
    }

    // ---- newer versions

    func askUpdates() {
        guard Updates.brew != nil else { return }
        ask = Ask(title: "Look for newer versions?", text: "Broom asks Homebrew, which you have on this Mac. Homebrew goes online for its public list. Nothing is updated yet.", yes: "Look") { self.work("Asking Homebrew", { t in try t(10); return try Updates.look(t) }) { r in self.newer = r; if r == nil { self.say("Homebrew didn't answer. Check the internet connection.") } } }
    }
    func askUpdate(_ n: Newer) {
        guard may(Allow.manage() != false, { self.askUpdate(n) }) else { return }
        ask = Ask(title: "Update \(n.id)?", text: "Homebrew downloads version \(n.new) and puts it in the place of \(n.have). Close the app first and save your work.", yes: "Update") { self.work("Updating \(n.id)", { t in try t(10); return Updates.update(n) }) { r in
            if r.ok { self.newer?.removeAll { $0.id == n.id }; History.add("Updated \(n.id)", "\(n.have) to \(n.new)", "arrow.up.circle"); self.say("\(n.id) is updated.") }
            else { self.ask = Ask(title: "Homebrew couldn't update it", text: "It may need an administrator password, which only works in Terminal. Run this there:\n\nbrew upgrade --cask \(n.id)\n\nHomebrew said: \(r.text.split(separator: "\n").suffix(3).joined(separator: " ").prefix(300))", yes: "Copy the line", no: "Close") { NSPasteboard.general.clearContents(); NSPasteboard.general.setString("brew upgrade --cask \(n.id)", forType: .string) } }
        } }
    }

    // ---- the board of the Safety room in House

    var overview: (level: Int?, title: String, note: String, next: Overview.Next) {
        Overview.of(dangerous: bad?.count ?? 0, all: [safe, weak, wifi, added, cameras, one.map { [$0] }].compactMap { $0 }.flatMap { $0 }, check: safe != nil, last: Weekly.safety.when == 0 ? "" : Say.date(Date(timeIntervalSince1970: Weekly.safety.when)), scan: Overview.lastScan(scanned), clam: scanner, done: [weak != nil ? .weak : .none, added != nil ? .extensions : .none, cameras != nil ? .uses : .none, wifi != nil ? .wifi : .none])
    }
    func next(_ n: Overview.Next) { switch n { case .none: break; case .check: askSafety(); case .scan: scanner ? askVirus() : getScanner(); case .weak: askWeak(); case .wifi: askWifi(); case .extensions: askExtensions(); case .uses: askUses() } }

    // The part that Broom is looking at right now.
    var guarded: Guard? {
        guard page == .safety, busy != "" else { return nil }; if let g = at { return g }
        return ["Checking the safety": .check, "Looking at the apps": .camera, "Looking at the Wi-Fi": .wifi, "Looking at the extensions": .extensions, "Looking for weak spots": .weak, "Getting the newest virus list": .virus][busy] ?? (busy.hasPrefix("Scanning ") ? .virus : nil)
    }
    // How each part is doing: only what was really looked at has a colour.
    var guards: [Guard: Int] {
        func one(_ l: [Sure]?) -> Int? { l.map { $0.compactMap(\.level).max() ?? 0 } }
        var r: [Guard: Int] = [:]; for (g, l) in [(Guard.check, one(safe)), (.weak, one(weak)), (.extensions, one(added)), (.camera, one(cameras)), (.wifi, one(wifi))] { if let l = l { r[g] = l } }
        let v = Overview.lastScan(scanned); if bad?.isEmpty == false || v == .found { r[.virus] = 2 } else if v == .fine { r[.virus] = 0 }; return r
    }

    // ---- search on Home

    var spots: [Spot] {
        var l = [Spot(sign: "internaldrive", name: "Storage", about: "How full it is", words: "full space free disk") { self.go(.storage) },
                 Spot(sign: "gauge.medium", name: "Speed", about: "RAM and busy apps", words: "slow stuck lag fast hang") { self.problem(.slow) }, Spot(sign: "flame", name: "Heat or a loud fan", about: "What can cause it", words: "hot warm noise") { self.problem(.heat) },
                 Spot(sign: hasBattery ? "battery.75percent" : "bolt", name: hasBattery ? "Battery" : "Power", about: hasBattery ? "Health and use" : "Power mode", words: "charge energy empty") { self.problem(.battery) },
                 Spot(sign: "broom", name: "Temporary files", about: "Safe to clean", words: "junk cache clean crash browser") { self.openStorage() }, Spot(sign: "chart.pie", name: "Storage use", about: "All in one picture", words: "what fills full space") { self.askUse() }]
        l += Tool.allCases.map { t in Spot(sign: t.sign, name: t.name, about: t.short, words: t.words) { self.askTool(t) } }
        l += [Spot(sign: "globe", name: "Browser history", about: "Cookies too", words: "privacy safari chrome clear") { self.go(.browsers) }, Spot(sign: "trash", name: "Remove an app", about: "Leftovers too", words: "uninstall delete") { self.go(.apps) },
              Spot(sign: "checkmark.seal", name: "App companies", about: "Spot suspicious ones", words: "virus safe signature maker") { self.go(.apps); self.askSeals() }, Spot(sign: "arrow.up.circle", name: "App updates", about: "Newer versions", words: "new version homebrew") { self.go(.updates) },
              Spot(sign: "power", name: "Startup apps", about: "Turn off extras", words: "login boot start") { self.go(.startup) }, 
              Spot(sign: "checkmark.shield", name: "Safety check", about: "Gaps and odd helpers", words: "security safe protection firewall hacker malware antivirus") { self.go(.safety); self.askSafety() }, Spot(sign: "lock.open", name: "Weak spots", about: "Old apps and settings", words: "missing updates unsafe gaps vulnerable outdated security") { self.go(.safety); self.askWeak() }, Spot(sign: "ladybug", name: "Virus scan", about: "With ClamAV", words: "antivirus malware trojan infected norton bitdefender malwarebytes") { self.go(.safety); if self.scanner { self.askVirus() } },
              Spot(sign: "doc.viewfinder", name: "Scan one file", about: "Before you open it", words: "virus malware download check clamav") { self.go(.safety); self.chooseOne() }, Spot(sign: "wifi", name: "Wi-Fi check", about: "Is it protected?", words: "wifi wireless network wpa wep hotspot router password security") { self.go(.safety); self.askWifi() }, Spot(sign: "puzzlepiece.extension", name: "Browser extensions", about: "What they can read", words: "addons plugins safari chrome edge brave firefox adblock permissions privacy") { self.go(.safety); self.askExtensions() },
              Spot(sign: "hand.raised", name: "Tracker help", about: "Privacy in each browser", words: "tracking cookies ads safari chrome edge brave firefox opera vivaldi arc") { self.go(.safety); self.showTrackers() }, Spot(sign: "video", name: "Camera and microphone", about: "Who may use them", words: "webcam mic record listen spy screen capture permissions privacy") { self.go(.safety); self.askUses() }, Spot(sign: "waveform.path.ecg", name: "What's running", about: "RAM and processor", words: "health memory task manager activity") { self.go(.health) },
              Spot(sign: "chart.bar", name: "RAM this week", about: "The biggest apps", words: "memory history log") { self.toWeek = true; self.go(.health) }, Spot(sign: "bolt", name: "Low Power Mode", about: "Cooler, a bit slower", words: "quiet energy") { self.settings("com.apple.Battery-Settings.extension") },
              Spot(sign: "calendar", name: "Weekly reminder", about: "Offers to clean", words: "schedule remind automatic") { self.askWeekly() }]
        return l
    }
    var found: [Spot] {
        let q = find.trimmingCharacters(in: .whitespaces); if q == "" { return [] }
        let more = [Spot(sign: "bell", name: "Notices", about: "What Broom noticed", words: "notifications news") { self.go(.notices) }, Spot(sign: "bell.badge", name: "Notification settings", about: "In Settings", words: "daily look alerts messages") { self.go(.settings) }, Spot(sign: "calendar", name: "Weekly safety reminder", about: "On the page Safety", words: "schedule remind security check") { self.go(.safety) }, Spot(sign: "laptopcomputer", name: "This Mac", about: "Name, model and parts", words: "serial model version macos") { self.go(.mac) }, Spot(sign: "clock.arrow.circlepath", name: "History", about: "What was removed", words: "past") { self.go(.history) }, Spot(sign: "sun.max", name: "Light mode", about: "In Settings", words: "dark theme colours") { self.go(.settings) },
                    Spot(sign: "textformat.size", name: "Bigger text", about: "In Settings", words: "letters large zoom") { self.go(.settings) }, Spot(sign: "lock", name: "Your permission", about: "In Settings", words: "privacy access") { self.go(.settings) }, Spot(sign: "info.circle", name: "About Broom", about: "Version", words: "") { self.go(.about) }]
        return (spots + more).filter { ($0.name + " " + $0.about + " " + $0.words).localizedCaseInsensitiveContains(q) } + apps.filter { $0.name.localizedCaseInsensitiveContains(q) }.prefix(8).map { a in Spot(sign: "app", name: a.name, about: "App", words: "", app: a.path) { self.appFind = a.name; self.go(.apps) } }
    }
}
