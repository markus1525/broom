#if TEST
// Only in the test copy: walks through the pages and saves a picture of its own window for each one. BROOM_SHOTS is the folder for the pictures.
import SwiftUI

@MainActor enum Shots {
    private static weak var model: Model?
    static func start(_ m: Model) { model = m; if let dir = ProcessInfo.processInfo.environment["BROOM_SHOTS"] { Task { await walk(m, dir); NSApp.terminate(nil) } } }

    // It also says what happened.
    @discardableResult private static func toEnd(_ part: CGFloat = 1) -> Bool {
        guard let v = Delegate.pane(NSApp.windows.first { $0.isVisible }?.contentView), let d = v.documentView else { return false }
        let far = (d.frame.height - v.contentView.bounds.height) * part; v.contentView.scroll(to: NSPoint(x: 0, y: d.isFlipped ? far : d.frame.height - v.contentView.bounds.height - far)); return true
    }
    // A short film of the safety check, or of the health check with BROOM_FILM=health, as single pictures. The name of each one is its time in milliseconds.
    private static func film(_ m: Model, _ dir: String) async {
        if ProcessInfo.processInfo.environment["BROOM_FILM"] == "cat" { await cat(m, dir); return }
        let health = ProcessInfo.processInfo.environment["BROOM_FILM"] == "health"; m.allowing = false; m.go(health ? .home : .safety); try? await Task.sleep(nanoseconds: 800_000_000); let start = Date(); var asked = false, went = false, end: Date?
        typealias Take = @convention(c) (CGRect, UInt32, UInt32, UInt32) -> Unmanaged<CGImage>?; guard let f = dlsym(UnsafeMutableRawPointer(bitPattern: -2), "CGWindowListCreateImage"), let w = NSApp.windows.first(where: { $0.contentView != nil && $0.isVisible }) else { return }; let take = unsafeBitCast(f, to: Take.self)
        while end.map({ Date().timeIntervalSince($0) < 3.5 }) ?? (Date().timeIntervalSince(start) < 60) {
            let t = Date().timeIntervalSince(start); if t > 1, !asked { if health { m.askCheck() } else { m.askSafety() }; asked = true }; if t > 2.6, !went { yes(m); went = true }; if went, m.busy == "", end == nil { end = Date() }
            if let i = take(.null, 8, UInt32(w.windowNumber), 1)?.takeRetainedValue() { DispatchQueue.global().async { try? NSBitmapImageRep(cgImage: i).representation(using: .jpeg, properties: [.compressionFactor: 0.9])?.write(to: URL(fileURLWithPath: dir + String(format: "/%06d.jpg", Int(t * 1000)))) } }
            try? await Task.sleep(nanoseconds: 33_000_000)
        }
        try? await Task.sleep(nanoseconds: 1_000_000_000)
    }
    // The cat in every room of House: at rest, asleep, checking, cleaning, and happy. BROOM_FILM=cat
    private static func cat(_ m: Model, _ dir: String) async {
        typealias Take = @convention(c) (CGRect, UInt32, UInt32, UInt32) -> Unmanaged<CGImage>?; guard let f = dlsym(UnsafeMutableRawPointer(bitPattern: -2), "CGWindowListCreateImage"), let w = NSApp.windows.first(where: { $0.contentView != nil && $0.isVisible }) else { return }; let take = unsafeBitCast(f, to: Take.self), start = Date(); var over = false
        func wait(_ s: Double) async { try? await Task.sleep(nanoseconds: UInt64(s * 1e9)) }
        m.choose(house: true); await wait(0.6); while m.asking { await wait(0.05) }; m.allowDone(); m.go(.home); await wait(1)
        Task { @MainActor in
            await wait(2); m.askAll(); await wait(1.4); yes(m); await wait(0.5); await done(m); await wait(2.5)
            for r in [Room.startup, .apps, .health, .safety, .storage] { m.room = r; await wait(1.1) }
            m.askClean(); await wait(1.2); yes(m); await wait(0.3); await done(m); await done(m); await wait(2.5)
            for r in [Room.startup, .apps, .health, .safety] { m.enter(r); await wait(4); if r == .health { m.askCheck(); yes(m); await wait(0.3); await done(m); await wait(2.5) }; if r == .safety { m.askSafety(); yes(m); await wait(0.3); await done(m); await wait(2.5) } }
            m.enter(.storage); m.askBoxes(); yes(m); await wait(0.3); await done(m); await done(m); await wait(2.5); m.openBox(.shots); await wait(1); for c in m.shown.prefix(1) where !m.picked.contains(c.path) { m.pick(c) }; await wait(0.8); m.askTrash(); await wait(1); yes(m); await wait(0.2); await done(m); await wait(14); over = true
        }
        while !over && Date().timeIntervalSince(start) < 150 {
            let t = Date().timeIntervalSince(start); if let i = take(.null, 8, UInt32(w.windowNumber), 1)?.takeRetainedValue() { DispatchQueue.global().async { try? NSBitmapImageRep(cgImage: i).representation(using: .jpeg, properties: [.compressionFactor: 0.9])?.write(to: URL(fileURLWithPath: dir + String(format: "/%06d.jpg", Int(t * 1000)))) } }
            await wait(0.033)
        }
        await wait(1)
    }
    private static func snap(_ dir: String, _ name: String) async {
        if let m = model, m.said != "" { print("\(name): \(m.said) [\(m.shown.count) in the list, \(m.picked.count) ticked]") }
        try? await Task.sleep(nanoseconds: C.house ? 420_000_000 : 700_000_000)
        // An app may always take a picture of its own window. The call is hidden in new SDKs, so it's looked up by name.
        // While the Mac is locked that picture is white, so the window draws itself.
        if let v = NSApp.windows.first(where: { $0.contentView != nil && $0.isVisible })?.contentView, (CGSessionCopyCurrentDictionary() as? [String: Any])?["CGSSessionScreenIsLocked"] as? Bool == true, let r = v.bitmapImageRepForCachingDisplay(in: v.bounds) {
            v.cacheDisplay(in: v.bounds, to: r); try? r.representation(using: .png, properties: [:])?.write(to: URL(fileURLWithPath: dir + "/" + name + ".png")); return
        }
        typealias Take = @convention(c) (CGRect, UInt32, UInt32, UInt32) -> Unmanaged<CGImage>?
        guard let w = NSApp.windows.first(where: { $0.contentView != nil && $0.isVisible }), let f = dlsym(UnsafeMutableRawPointer(bitPattern: -2), "CGWindowListCreateImage"), let i = unsafeBitCast(f, to: Take.self)(.null, 8, UInt32(w.windowNumber), 1)?.takeRetainedValue() else { print("no picture of \(name)"); return }
        try? NSBitmapImageRep(cgImage: i).representation(using: .png, properties: [:])?.write(to: URL(fileURLWithPath: dir + "/" + name + ".png"))
    }
    private static func done(_ m: Model) async { for _ in 0..<300 { try? await Task.sleep(nanoseconds: 100_000_000); if m.busy == "" { return } }; print("still busy: \(m.busy)") }
    private static func yes(_ m: Model) { let a = m.ask; m.ask = nil; a?.go() }

    // The style House: every room from outside and inside, and what moves.
    private static func house(_ m: Model, _ dir: String) async {
        func say(_ ok: Bool, _ what: String) { print("\(ok ? "ok  " : "FAIL")  house: \(what)") }
        func key(_ c: String, _ code: UInt16) { if let w = NSApp.windows.first(where: { $0.isVisible }) { NSApp.postEvent(NSEvent.keyEvent(with: .keyDown, location: .zero, modifierFlags: [], timestamp: 0, windowNumber: w.windowNumber, context: nil, characters: c, charactersIgnoringModifiers: c, isARepeat: false, keyCode: code)!, atStart: false) } }
        for l in [[0, 0, 0, 0, 0, 0, 0], [9e9, 1, 1, 1, 1, 1, 1], [5e9, 4e9, 3e9, 2e9, 1e9, 9e8, 8e8], [1e9, 2e9], [7]] as [[Double]] { for z in [CGSize(width: 440, height: 300), CGSize(width: 1100, height: 760)] {
            let r = Pile.stack(l, z.width, z.height), apart = r.indices.allSatisfy { i in r.indices.allSatisfy { $0 == i || !r[i].insetBy(dx: 1, dy: 1).intersects(r[$0]) } }
            if !(r.count == l.count && apart && r.allSatisfy { $0.minY >= -1 && $0.minX >= 0 && $0.maxX <= z.width + 1 && $0.maxY <= z.height + 1 && $0.height >= 49 }) { say(false, "boxes \(l) stand next to each other in \(z)") } } }
        do { let z = Pose(.rest, 30), a = Pose(.rest, 0.5), l = Pose(.look, 1), s = Pose(.sweep, 1), n = Pose(.rest, -1)
            say(z.shut == 1 && z.sleep != nil && a.shut == 0 && a.sleep == nil, "the cat falls asleep when nothing happens"); say(l.glass != nil && l.broom == nil && s.broom != nil && s.glass == nil, "it looks with a glass and cleans with a broom"); say(Pose(.rest, 0.3, glad: true).glad && !Pose(.rest, 3, glad: true).glad && n.shut == 0 && n.tail == 0 && n.hop == 0, "it's happy for a moment, and keeps still without animations"); say(m.mood == .rest, "it rests at the start") }
        await snap(dir, "01 first")
        if let w = NSApp.windows.first(where: { $0.contentView != nil && $0.isVisible }), let b = w.standardWindowButton(.closeButton), let v = w.contentView?.superview {
            let r = b.convert(b.bounds, to: nil), h = w.frame.height; print("close button: \(Int(r.midX)) from the left, \(Int(h - r.midY)) from the top"); say(abs(h - r.midY - 26) < 4, "the window's own buttons stand in the middle of the bar")
            let hit = v.hitTest(NSPoint(x: w.frame.width - 30, y: h - 26)).map { "\(type(of: $0))" } ?? "nothing"; say(!hit.contains("Toolbar") && !hit.contains("Titlebar"), "a press in the bar reaches Broom (\(hit))") }
        m.askAll(); await snap(dir, "02 ask"); yes(m); var seen = Set<Room>(), shot = Set<Room>(); let eye = m.$visiting.sink { if let r = $0 { seen.insert(r) } }; for i in 0..<600 { try? await Task.sleep(nanoseconds: 50_000_000); if let r = m.visiting { if m.mood != .look { say(false, "the cat looks while Broom checks") }; if shot.insert(r).inserted { await snap(dir, "03 cat in \(r.name)") } }; if m.busy == "" && i > 5 { break } }
        eye.cancel(); say(seen.count == 5, "the cat goes to all five rooms"); say(m.checkedNow && m.safe != nil && m.weak != nil && m.junk != nil, "everything is checked"); say(m.page == .home, "and the house stays open")
        for r in Room.allCases { m.room = r; await snap(dir, "04 home, \(r.name)") }
        let n = m.loose.count; say(m.state(.startup).lit == (n > 0), "a light where something can be turned off"); if n > 0 { m.room = .startup; let l = m.loose; m.turnAll(l, false); try? await Task.sleep(nanoseconds: 400_000_000); await snap(dir, "05 asleep"); say(m.loose.isEmpty && m.nap.count == n && !m.state(.startup).lit, "all off: the light goes out"); m.turnAll(m.nap, true); try? await Task.sleep(nanoseconds: 500_000_000); say(m.loose.count == n, "undo brings them back"); m.keepLoose(); say(!m.state(.startup).lit && Prefs.get("startup kept") != "", "kept ones don't ask again"); await snap(dir, "06 kept") }
        m.room = .storage; let old = m.dustLeft; say(old > 0, "there is dust"); m.askClean(); await snap(dir, "07 ask clean"); yes(m); try? await Task.sleep(nanoseconds: 100_000_000); await snap(dir, "08 cleaning"); await done(m); await done(m); say(m.dustLeft < old && (m.cleaned ?? 0) > 0, "less dust after cleaning"); await snap(dir, "09 cleaned")
        m.enter(.storage); m.boxes = [:]; m.junk = nil; await snap(dir, "10 boxes shut"); m.openBox(.big); yes(m); await done(m); await snap(dir, "11 one box open"); m.askBoxes(); yes(m); try? await Task.sleep(nanoseconds: 300_000_000); await done(m); say(m.boxes.count == Tool.allCases.count, "every box is open"); await snap(dir, "12 boxes open")
        for t in [Tool.copies, .downloads, .shots] { m.openBox(t); if let c = m.shown.last { m.pick(c) }; await snap(dir, "13 box \(t.rawValue)") }; if !m.picked.isEmpty { let had = m.boxes[.shots]!.list.count; m.askTrash(); yes(m); await done(m); say(m.boxes[.shots]!.list.count < had, "a box gets smaller when something leaves it") }
        m.askUse(); yes(m); await done(m); await snap(dir, "14 what fills it"); if let j = m.junk?.first { m.go(.files(j.name)); await snap(dir, "15 files") }
        m.enter(.startup); await snap(dir, "16 startup"); m.enter(.apps); m.sort = "Size"; await snap(dir, "17 apps"); m.chosen = m.apps.first { $0.name == "Studio" } ?? m.apps.first; await snap(dir, "18 one app"); m.go(.updates); await snap(dir, "19 updates")
        m.enter(.health); await snap(dir, "20 health"); m.askCheck(); yes(m); try? await Task.sleep(nanoseconds: 1_500_000_000); await snap(dir, "21 health check"); await done(m); await snap(dir, "22 health checked"); m.go(.problem(.slow)); await snap(dir, "23 speed"); m.go(.problem(.battery)); await snap(dir, "24 battery")
        m.enter(.safety); await snap(dir, "25 safety"); m.askSafety(); yes(m); try? await Task.sleep(nanoseconds: 1_300_000_000); await snap(dir, "26 safety check"); await done(m); await snap(dir, "27 safety checked"); for g in Guard.allCases { m.guardian = g; await snap(dir, "28 \(g.name)") }; m.askVirus(); yes(m); await done(m); await done(m); await snap(dir, "29 virus found"); m.guardian = nil; m.showTrackers(); await snap(dir, "30 trackers"); m.go(.browsers); await snap(dir, "31 browsers")
        for p in [Page.history, .notices, .settings, .mac, .account, .about] { m.go(p); await snap(dir, "32 \(p)") }
        m.go(.home); m.find = "photo"; await snap(dir, "33 search"); m.find = ""; m.back(); say(m.page == .home, "Back stays at the house"); m.go(.files("x")); m.back(); say(m.page == .storage, "Back: from the files to the boxes"); m.back(); say(m.page == .home, "and then home")
        if let w = NSApp.windows.first(where: { $0.contentView != nil && $0.isVisible }) { let f = w.frame; w.setContentSize(NSSize(width: 880, height: 620)); if let b = w.standardWindowButton(.closeButton) { let r = b.convert(b.bounds, to: nil); say(abs(w.frame.height - r.midY - 26) < 4, "and they stay there in a small window") }; await snap(dir, "34 smallest"); m.go(.storage); await snap(dir, "34 smallest, boxes"); m.go(.health); await snap(dir, "34 smallest, health"); m.go(.apps); await snap(dir, "34 smallest, apps"); w.setFrame(f, display: true) }
        m.go(.home); NSApp.activate(ignoringOtherApps: true); for i in 0..<9 { key("\t", 48); try? await Task.sleep(nanoseconds: 150_000_000); if Keys.press != nil { await snap(dir, "35 keyboard \(i)") } }; say(Keys.press != nil && Keys.last, "Tab reaches the rooms"); let was = m.page, r = m.room; key("\r", 36); try? await Task.sleep(nanoseconds: 400_000_000); say(m.page != was || m.room != r, "and Return opens one")
        m.go(.home); if let w = NSApp.windows.first(where: { $0.contentView != nil && $0.isVisible }) { let at = NSPoint(x: w.frame.width - 30, y: w.contentView!.superview!.bounds.height - 26); try? await Task.sleep(nanoseconds: 300_000_000)
            for t in [NSEvent.EventType.leftMouseDown, .leftMouseUp] { NSApp.postEvent(NSEvent.mouseEvent(with: t, location: at, modifierFlags: [], timestamp: ProcessInfo.processInfo.systemUptime, windowNumber: w.windowNumber, context: nil, eventNumber: 0, clickCount: 1, pressure: 1)!, atStart: false); try? await Task.sleep(nanoseconds: 80_000_000) }
            try? await Task.sleep(nanoseconds: 400_000_000); say(m.page == .settings && !Keys.last, "a click opens Settings, and the keyboard's border is gone"); await snap(dir, "35 after a click") }
        let same = Prefs.on("animations", true); m.choose(house: false); await snap(dir, "36 back to Classic"); say(!C.house && !m.allowing && Prefs.on("animations", true) == same, "the switch changes only the look")
    }

    static func walk(_ m: Model, _ dir: String) async {
        defer { m.past.reversed().forEach { print("history: \($0.title) | \($0.note)") } }
        if ProcessInfo.processInfo.environment["BROOM_FILM"] != nil { if !m.agreed { m.agree(); while m.asking { try? await Task.sleep(nanoseconds: 50_000_000) }; m.allowDone() }; await film(m, dir); return }
        if !m.agreed { if let w = NSApp.windows.first(where: { $0.contentView != nil && $0.isVisible }) { w.setContentSize(NSSize(width: 986, height: 733)) } // macOS remembers the size of the last run
        await snap(dir, "00 welcome"); m.agree(); print("\(m.choosing && !m.allowing ? "ok  " : "FAIL")  the first start asks for a style"); await snap(dir, "00a style"); m.choose(house: ProcessInfo.processInfo.environment["BROOM_STYLE"] == "house"); while m.asking { try? await Task.sleep(nanoseconds: 50_000_000) }; await snap(dir, "00b permissions"); m.allowDone()
            // Every start looks again. "Not now" only counts until Broom closes.
            func say(_ ok: Bool, _ what: String) { print("\(ok ? "ok  " : "FAIL")  \(what)") }
            say(!m.allowing, "Not now opens Broom"); m.askTool(.big); say(m.ask != nil && !m.allowing, "and isn't asked twice"); m.ask = nil
            say(Model().allowing, "both off: the next start asks first"); Prefs.set("disk", "on"); say(Model().allowing, "one off: too"); Prefs.set("manage", "on"); let n = Model(); say(!n.allowing, "both on: no question")
            Prefs.set("disk", "off"); n.askTool(.big); say(n.allowing && n.ask == nil, "turned off while Broom is open: the step asks first"); while n.asking { try? await Task.sleep(nanoseconds: 50_000_000) }; n.allowDone(); say(!n.allowing && n.ask != nil, "and goes on after the answer")
        }
        if C.house { await house(m, dir); return }
        func ok(_ yes: Bool, _ what: String) { print("\(yes ? "ok  " : "FAIL")  \(what)") }
        await snap(dir, "01 home"); m.askCheck(); await snap(dir, "02 ask"); yes(m); await snap(dir, "03 checking"); await done(m); await snap(dir, "04 checked")
        for (i, p) in [Part.slow, .heat, .battery].enumerated() { m.go(.problem(p)); await snap(dir, "05 problem \(i)") }
        m.go(.home); await snap(dir, "06 home after"); m.find = "photo"; await snap(dir, "07 search"); m.find = ""
        m.openStorage(); await snap(dir, "08 storage"); m.tickSafe(); await snap(dir, "08 storage ticked"); if let j = m.junk?.first { m.go(.files(j.name)); await snap(dir, "09 files") }
        for t in Tool.allCases { m.askTool(t); yes(m); await done(m); if let c = m.shown.last { m.pick(c) }; await snap(dir, "10 \(t.rawValue)") }
        m.askTrash(); await snap(dir, "11 ask trash"); m.ask = nil; m.askUse(); yes(m); await done(m); await snap(dir, "12 use"); ok(m.page == .storage && !m.slices.isEmpty, "the bar shows what fills the Mac")
        for (i, t) in Tool.kinds.enumerated() { m.run(t); await done(m); let same = m.list.reduce(0) { $0 + $1.bytes } == m.slices.first { $0.colour == i + 1 }?.bytes; ok(m.page == .list && same, "\(t.name): the list and the bar agree"); if i == 0 { await snap(dir, "12 use, \(t.rawValue)") } }
        m.go(.apps); m.askSeals(); yes(m); await done(m); await snap(dir, "13 apps"); m.go(.updates); m.askUpdates(); yes(m); await done(m); await snap(dir, "14 updates")
        m.go(.startup); await snap(dir, "15 startup"); if let s = m.starters?.first(where: { $0.lock == "" }) {
            func on() -> Bool? { m.starters?.first { $0.label == s.label }?.on }; func rest() async { try? await Task.sleep(nanoseconds: 400_000_000) }
            m.turn(s, !s.on); await snap(dir, "16 startup undo"); m.undo?(); await rest(); ok(on() == s.on && m.undo == nil, "Undo turns the helper back")
            m.turn(s, !s.on); await rest(); let had = m.undo != nil; m.say("Something else."); ok(had && m.undo == nil, "Undo goes with its message")
        }
        m.askTool(.big); yes(m); m.stop(); await done(m); ok(m.page == .storage && m.said.hasPrefix("Stopped"), "a stopped look goes back to Storage"); m.askUse(); yes(m); m.stop(); await done(m); ok(m.page == .storage, "a stopped Storage use too")
        m.go(.home); m.askCheck(); yes(m); await Task { try? await Task.sleep(nanoseconds: 900_000_000) }.value; m.stop(); await done(m); ok(m.page == .home && !m.parts.values.contains { $0.state == "busy" }, "a stopped check leaves no part busy")
        do { func c(_ p: String, _ k: String) -> Choice { Choice(path: p, name: p, keep: k) }; let l = [c("/a/1", "x"), c("/b/1", "x"), c("/b/2", "y"), c("/bb/2", "y")]
            ok(Model.still(l, ["/a"], .copies).map(\.path) == ["/b/2", "/bb/2"] && Model.still(l, ["/b"], .big).map(\.path) == ["/a/1", "/bb/2"], "what is in the Trash leaves every box") }

        // the real thing, on the made-up files: remove an app and what it left, move copies, clean
        // An app that macOS won't let go: locked like in Finder's Get Info.
        if let x = m.apps.first(where: { $0.name == "Paint" }) {
            func lock(_ on: Bool) { try? FileManager.default.setAttributes([.immutable: on], ofItemAtPath: x.path) }
            lock(true); m.askRemove(x); yes(m); await done(m); await snap(dir, "16 refused")
            print("\(m.ask?.title == "macOS didn't let Broom remove it" && FileManager.default.fileExists(atPath: x.path + "/Contents/Info.plist") && m.apps.contains { $0.path == x.path } && !History.all().contains { $0.title == "Removed Paint" } ? "ok  " : "FAIL")  an app that can't be removed stays whole, and Broom says so"); m.ask = nil; lock(false)
        }
        if let x = m.apps.first(where: { $0.name == "Studio" }) { m.askRemove(x); await snap(dir, "16a ask remove"); yes(m); await done(m); await snap(dir, "16b leftovers"); ok(m.tab == .apps, "leftovers belong to Apps"); m.shown.forEach(m.pick); m.askTrash(); yes(m); await done(m); await snap(dir, "16c leftovers gone") }
        m.askTool(.copies); yes(m); await done(m); m.shown.forEach(m.pick); await snap(dir, "16d copies, one stays"); m.askTrash(); yes(m); await done(m); await snap(dir, "16e copies gone")
        m.go(.storage); m.tickSafe(); m.askClean(); await snap(dir, "16f ask clean"); let eye = m.$busy.sink { b in if b == "Scanning again" { DispatchQueue.main.async { m.stop() } } }; yes(m); await done(m); await done(m); eye.cancel()
        ok(m.said.hasPrefix("Cleaned"), "Stop after the cleaning doesn't say that nothing was changed"); await snap(dir, "16g cleaned")
        Weekly.cleaning.turn(true); Prefs.set("cleaned", "0"); m.go(.home); m.reminded = false; m.remind(); yes(m); await done(m); ok(m.said != "" || m.ask != nil, "the weekly reminder always says something: \(m.said)"); m.ask = nil; Weekly.cleaning.turn(false)
        if let w = NSApp.windows.first(where: { $0.contentView != nil && $0.isVisible }) { let f = w.frame; m.go(.safety); w.setContentSize(NSSize(width: 880, height: 620)); await snap(dir, "29 smallest window"); m.go(.storage); await snap(dir, "29 smallest, storage"); m.go(.startup); await snap(dir, "29 smallest, startup"); w.setFrame(f, display: true) }
        m.go(.safety); await snap(dir, "30 safety"); m.say("Broom can't find that file."); m.askOne([Place.home + "/Downloads"]); print("\(m.said != "" && m.ask == nil ? "ok  " : "FAIL")  a folder: a line, no question"); m.askVirus(); print("\(m.said == "" && m.ask != nil ? "ok  " : "FAIL")  a new question: the old line goes"); m.ask = nil; m.askSafety(); await snap(dir, "31 ask safety"); yes(m); await done(m); await snap(dir, "32 safety checked"); m.askVirus(); await snap(dir, "33 ask virus"); yes(m); await done(m); await done(m); await snap(dir, "34 virus found"); if let b = m.bad?.first { m.askBad(b); await snap(dir, "35 ask bad"); yes(m); await done(m); await snap(dir, "36 bad gone") }
        m.go(.safety); m.askExtensions(); await snap(dir, "37 ask extensions"); yes(m); await done(m); await snap(dir, "38 extensions"); m.askUses(); yes(m); await done(m); await snap(dir, "39 camera"); m.askWeak(); await snap(dir, "39 ask weak"); yes(m); await done(m); await snap(dir, "39 weak spots, the rows"); toEnd(0); await snap(dir, "39 weak spots"); m.askWifi(); await snap(dir, "39 ask wifi"); yes(m); await done(m); await snap(dir, "39 wifi, the rows"); toEnd(0); await snap(dir, "39 wifi"); m.showTrackers(); await snap(dir, "39 trackers, the rows"); toEnd(0); await snap(dir, "39 trackers"); m.go(.home); m.find = "wifi"; await snap(dir, "39 find wifi"); m.find = ""; m.go(.safety); await snap(dir, "39 overview")
        // one file, with the button's own question and what comes out
        func made(_ n: String, _ t: String) -> String { let p = Place.downloads + "/" + n; try? Data(t.utf8).write(to: URL(fileURLWithPath: p)); return p }
        m.askOne([made("New tool.dmg", "fine")]); await snap(dir, "50 ask one"); yes(m); await done(m); await snap(dir, "51 nothing found"); m.askOne([made("Invoice.zip", "pretend lock")]); yes(m); await done(m); await snap(dir, "52 not checked"); m.askOne([made("Free game.dmg", "pretend virus")]); yes(m); await done(m); await snap(dir, "53 one is bad")
        m.askOne([Place.downloads]); await snap(dir, "54 a folder"); m.scanner = false; m.askOne([made("New tool.dmg", "fine")]); await snap(dir, "55 no scanner"); m.ask = nil; m.scanner = true
        // notices, reminders and the week
        m.go(.notices); await snap(dir, "56 no notices"); _ = Store.write(["x"], Place.data + "/seen.json"); m.askLook(); await snap(dir, "57 ask look"); yes(m); await done(m); await snap(dir, "58 notices"); m.go(.settings); m.askDaily(); await snap(dir, "59 ask daily"); yes(m); try? await Task.sleep(nanoseconds: 400_000_000); print("\(Job.daily.on ? "ok  " : "FAIL")  daily look on")
        Weekly.safety.turn(true); Prefs.set("safety checked", "0"); m.go(.home); m.reminded = false; m.remind(); await snap(dir, "60 weekly safety"); print("\(m.ask?.title == "Time for the weekly safety check" ? "ok  " : "FAIL")  the reminder comes when it's due"); m.ask = nil; m.remind(); print("\(m.ask == nil ? "ok  " : "FAIL")  and only once"); Weekly.cleaning.turn(true); Prefs.set("cleaned", "0"); let again = Model(); again.allowing = false; again.remind(); print("\(again.ask?.title == "Time for the weekly cleaning" ? "ok  " : "FAIL")  one question at a time, cleaning first")
        m.askWeek(); yes(m); try? await Task.sleep(nanoseconds: 1_000_000_000); let gb: Int64 = 1_073_741_824
        _ = Store.write([RamLog.Look(when: Date().addingTimeInterval(-90000), apps: [.init(name: "Studio Beta", path: Place.home + "/Applications/Studio Beta.app", bytes: 3 * gb), .init(name: "Canva", path: Place.home + "/Applications/Canva.app", bytes: gb)]), .init(when: Date(), apps: [.init(name: "Studio Beta", path: Place.home + "/Applications/Studio Beta.app", bytes: 2 * gb)])], Place.data + "/ram.json"); _ = Store.write(["2026-10": 92, "2026-11": 91, "2026-12": 91], Place.data + "/battery.json")
        m.toWeek = true; m.go(.health); await snap(dir, "61 week"); m.go(.startup); await snap(dir, "62 startup"); m.go(.home); await snap(dir, "63 home"); if toEnd() { m.askWeekly(); await snap(dir, "64 home, the end"); m.ask = nil } // while the Mac is locked, Home only comes out with a question over it
        m.go(.settings); await snap(dir, "65 settings"); if toEnd() { await snap(dir, "66 settings, the end") }
        for (i, p) in [Page.health, .history, .mac, .account, .settings, .about, .browsers].enumerated() { m.go(p); await snap(dir, "\(17 + i) \(p)") }
        // Health shows every app: the page key goes down one page, End goes to the last one
        let began = Date(); m.go(.health); try? await Task.sleep(nanoseconds: 1_000_000); print("health opens in \(Int(Date().timeIntervalSince(began) * 1000)) ms with \(m.running.count) apps"); await snap(dir, "40 health")
        for (n, k) in [("41 health, one page down", 0xF72D), ("42 health, the end", 0xF72B)] {
            let c = String(UnicodeScalar(k)!), w = NSApp.windows.first { $0.isVisible }!, code: UInt16 = k == 0xF72D ? 121 : 119
            NSApp.postEvent(NSEvent.keyEvent(with: .keyDown, location: .zero, modifierFlags: .function, timestamp: 0, windowNumber: w.windowNumber, context: nil, characters: c, charactersIgnoringModifiers: c, isARepeat: false, keyCode: code)!, atStart: false)
            await snap(dir, n); let v = Delegate.pane(w.contentView); print("\(n): at \(Int(v?.contentView.bounds.minY ?? -1)) of \(Int((v?.documentView?.frame.height ?? 0) - (v?.contentView.bounds.height ?? 0)))")
        }
    }
}
#endif
