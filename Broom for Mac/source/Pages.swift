// Every page. They only show what Model knows, and hand each press to it.
import SwiftUI
import UniformTypeIdentifiers

struct Main: View {
    @EnvironmentObject var m: Model
    var body: some View {
        ZStack {
            C.side.ignoresSafeArea()
            if m.agreed && m.allowing { Permissions() }
            else if m.agreed && m.choosing { StyleChoice() }
            else if m.agreed {
                if C.house { HouseMain().ignoresSafeArea().disabled(m.ask != nil).accessibilityHidden(m.ask != nil) } else { HStack(spacing: 0) {
                    Side()
                    ZStack(alignment: .top) { C.back; C.sky; PageView().frame(maxWidth: .infinity, maxHeight: .infinity) }.clipShape(RoundedRectangle(cornerRadius: 14)).padding(.top, 8).padding(.trailing, 0).ignoresSafeArea()
                }.disabled(m.ask != nil).accessibilityHidden(m.ask != nil) }
                if let a = m.ask { C.dim.ignoresSafeArea().contentShape(Rectangle()).onTapGesture {}; Sheet(ask: a).transition(.opacity) }
            } else { Welcome() }
        }.font(C.font(14)).foregroundColor(C.cream).id(m.look).preferredColorScheme(C.light ? .light : .dark).frame(minWidth: 880, minHeight: 620).animation(C.ease(0.14), value: m.ask == nil)
            .onDrop(of: [.fileURL], isTargeted: nil) { m.drop($0) }.onAppear { m.remind(); C.frame() } // a file dropped anywhere is scanned, after a question. It stays where it is
    }
}

struct Sheet: View {
    @EnvironmentObject var m: Model; let ask: Ask
    var body: some View {
        VStack(alignment: .leading, spacing: 14) {
            Text(ask.title).font(C.font(20)).accessibilityAddTraits(.isHeader)
            if ask.text.count > 900 { ScrollView { text }.frame(height: 380) } else { text }
            HStack(spacing: 10) {
                if ask.also != "" { Button(ask.also) { let a = ask; m.ask = nil; a.extra() }.buttonStyle(Soft()) }; Spacer()
                Button(ask.no) { m.ask = nil }.buttonStyle(Soft()).keyboardShortcut(.cancelAction)
                Button(ask.yes) { let a = ask; m.ask = nil; a.go() }.buttonStyle(Soft(main: true)).keyboardShortcut(.defaultAction)
            }
        }.padding(26).frame(width: 540).background(RoundedRectangle(cornerRadius: 16).fill(C.panel)).overlay(RoundedRectangle(cornerRadius: 16).stroke(C.line, lineWidth: 1)).accessibilityAddTraits(.isModal)
    }
    private var text: some View { Text(ask.text).foregroundColor(C.body).lineSpacing(3).fixedSize(horizontal: false, vertical: true).frame(maxWidth: .infinity, alignment: .leading).textSelection(.enabled) }
}

// The question before anything else. Without a yes Broom reads nothing, and closes.
struct Welcome: View {
    @EnvironmentObject var m: Model; @State private var no = false
    static let what = """
    Broom reads:
    •  this Mac: its name, model and parts, such as the processor, RAM, storage and battery
    •  your apps, their companies, what is running and what starts by itself
    •  the names, sizes and dates of files. It looks inside files only to find copies and similar photos, when you ask
    •  for a safety check, when you ask: how macOS' protection is set, what each helper runs, the file “hosts”, the proxy, and if a profile controls this Mac
    •  for a virus scan or a scan of one file, when you ask: ClamAV, a free scanner you can get, looks inside your files on this Mac
    •  when you ask: which extensions your browsers have and what they may do, and macOS' list of apps that may use the camera, microphone and screen
    •  only if you turn it on: a daily look for new apps and full storage, and notes on which apps use the most RAM, also while Broom is closed
    •  your account name and picture, for the Account page

    Broom changes these only after you choose it:
    •  apps: remove or update them, and remove what they leave behind
    •  files: delete temporary ones, and move the ones you pick to the Trash
    •  startup helpers and reminders: turn them on or off

    Everything stays on this Mac. Nothing is sent to the maker of Broom or anyone else. The internet is only used for App updates, and to get ClamAV and its virus list, when you press the button.

    After you agree, Broom shows two switches of macOS:
    •  Full Disk Access: to look for files in your folders. It also opens Mail, Messages and more, which Broom doesn't read
    •  App Management: to remove and update apps

    You can leave them off. macOS then asks about each folder, and Broom can't remove some apps. Broom shows them again the next time you open it.
    """
    static let without = "Without your permission Broom can't:\n•  show the details of this Mac\n•  check its health, or what makes it slow\n•  list, remove or update apps\n•  find files to clean\n•  turn startup helpers on or off\n\nThat is everything Broom does, so it closes now. It has read and changed nothing.\n\nYou can open Broom again at any time. It will ask you again."
    var body: some View {
        VStack(alignment: .leading, spacing: 14) {
            Text(no ? "Broom can't work without it" : "May Broom look at this Mac?").font(C.font(20)).accessibilityAddTraits(.isHeader)
            ScrollView { Text(no ? Self.without : Self.what + "\n\nNothing has been read yet.").foregroundColor(C.body).lineSpacing(3).fixedSize(horizontal: false, vertical: true).frame(maxWidth: .infinity, alignment: .leading) }.frame(maxHeight: 500)
            HStack(spacing: 10) {
                Spacer(); Button(no ? "Close Broom" : "Not now") { if no { NSApp.terminate(nil) } else { no = true } }.buttonStyle(Soft()).keyboardShortcut(.cancelAction)
                Button(no ? "Read it again" : "Agree and start") { if no { no = false } else { m.agree() } }.buttonStyle(Soft(main: true)).keyboardShortcut(.defaultAction)
            }
        }.padding(28).frame(width: 600).background(RoundedRectangle(cornerRadius: 16).fill(C.panel)).overlay(RoundedRectangle(cornerRadius: 16).stroke(C.line, lineWidth: 1)).padding(24)
    }
}

// The two switches only the user can turn on. Shown after the first yes, at a start when one is off, before a step that needs one, and from Settings.
struct Permissions: View {
    @EnvironmentObject var m: Model
    private func row(_ sign: String, _ name: String, _ note: String, _ ok: Bool?, main: Bool, _ open: @escaping () -> Void) -> some View {
        Row(sign: sign, title: name, note: ok == true ? note : note + ". Turn on Broom in the list") {
            if ok == true { Label("Allowed", systemImage: "checkmark").foregroundColor(C.level(0)).font(C.font(12)) }
            else if !m.asking { Button("Open Settings", action: open).buttonStyle(Soft(main: main)).accessibilityLabel("Open Settings for \(name)") }
        }
    }
    var body: some View {
        VStack(alignment: .leading, spacing: 14) {
            Text(m.missing ? "Broom needs a switch in macOS" : "Two switches in macOS").font(C.font(20)).accessibilityAddTraits(.isHeader)
            Text("Only you can turn these on. macOS may close Broom and open it again.").foregroundColor(C.body).fixedSize(horizontal: false, vertical: true)
            VStack(spacing: 8) {
                row("internaldrive", "Full Disk Access", "To look in your folders", m.full, main: true, m.openDisk)
                row("square.grid.2x2", "App Management", "To remove and update apps", m.manage, main: m.full == true, m.openManage)
            }
            Text("Full Disk Access also opens Mail, Messages and more. Broom doesn't read those. If you leave it off, macOS asks about each folder when Broom needs it.\n\nNot in the list? Add Broom with +. Already on? After a new version macOS may still know the old one: remove Broom with −, then add it with +.").font(C.font(12)).foregroundColor(C.soft).fixedSize(horizontal: false, vertical: true)
            HStack { Spacer(); Button(m.missing ? "Not now" : "Continue") { m.allowDone() }.buttonStyle(Soft(main: !m.missing)).keyboardShortcut(.defaultAction).disabled(m.asking) }
        }.padding(28).frame(width: 600).background(RoundedRectangle(cornerRadius: 16).fill(C.panel)).overlay(RoundedRectangle(cornerRadius: 16).stroke(C.line, lineWidth: 1)).padding(24)
    }
}

struct Side: View {
    @EnvironmentObject var m: Model
    private func item(_ p: Page, _ sign: String, _ name: String) -> some View {
        let on = m.tab == p
        return Button { if p == .storage { m.openStorage() } else { m.go(p) } } label: {
            VStack(spacing: 5) { Sign(name: sign, size: 21).frame(height: 21 * C.k); Text(name).font(C.font(12)).lineLimit(1).minimumScaleFactor(0.8) }.foregroundColor(on ? C.cream : C.soft).frame(width: 78, height: 50 * C.k)
                .background(RoundedRectangle(cornerRadius: 10).fill(on ? C.panel : .clear)).overlay(alignment: .leading) { if on { Capsule().fill(C.bar).frame(width: 3, height: 24).offset(x: -5) } }.contentShape(Rectangle())
        }.buttonStyle(.plain).accessibilityAddTraits(on ? .isSelected : [])
    }
    var body: some View {
        VStack(spacing: 2) {
            ScrollView(showsIndicators: false) { VStack(spacing: 2) { item(.home, "house", "Home"); item(.storage, "internaldrive", "Storage"); item(.apps, "square.grid.2x2", "Apps"); item(.startup, "power", "Startup"); item(.health, "waveform.path.ecg", "Health"); item(.safety, "checkmark.shield", "Safety"); item(.history, "clock.arrow.circlepath", "History"); item(.mac, m.hasBattery ? "laptopcomputer" : "desktopcomputer", "This Mac") }.frame(maxWidth: .infinity) }
            item(.notices, "bell", "Notices").overlay(alignment: .topTrailing) { if m.unread > 0 { Circle().fill(C.accent).frame(width: 9, height: 9).offset(x: -20, y: 6).accessibilityLabel("\(m.unread) new") } }; item(.account, "person", "Account"); item(.settings, "gearshape", "Settings")
        }.padding(.top, 10).padding(.bottom, 12).frame(width: 92)
    }
}

struct PageView: View {
    @EnvironmentObject var m: Model
    var body: some View {
        VStack(spacing: 0) {
            Group {
                switch m.page {
                case .home: Home(); case .check: Check(); case .problem(let p): Problem(part: p); case .storage: Storage(); case .files(let n): JunkFiles(name: n); case .list: ListPage(); case .use: Storage(); case .apps: AppsPage(); case .updates: UpdatesPage()
                case .startup: StartupPage(); case .health: Health(); case .history: HistoryPage(); case .mac: MacPage(); case .account: AccountPage(); case .settings: SettingsPage(); case .about: About(); case .browsers: Browsers(); case .safety: Safety(); case .notices: NoticesPage()
                }
            }.id(m.page).transition(.opacity).frame(maxHeight: .infinity, alignment: .top)
            if m.busy != "" && m.page != .check {
                HStack(spacing: 14) { VStack(alignment: .leading, spacing: 6) { Text(m.percent < 1 ? "\(m.busy)…" : "\(m.busy)… \(Int(m.percent))%").font(C.font(12)).foregroundColor(C.soft); Progress(percent: m.percent) }; Button("Stop") { m.stop() }.buttonStyle(Soft()).disabled(!m.stops) }.padding(.horizontal, 24).padding(.vertical, 10).background(C.side.opacity(0.5))
            } else if m.hint && m.said == "" && m.page == .home { // once, for who had Broom before
                HStack(spacing: 14) { Text("Broom has a second style now: House, with rooms and a cat that cleans.").foregroundColor(C.body).frame(maxWidth: .infinity, alignment: .leading); Button("Try it") { m.choose(house: true) }.buttonStyle(Soft()); Button("Not now") { m.hint = false }.buttonStyle(Soft()) }.padding(.horizontal, 24).padding(.vertical, 10).background(C.side.opacity(0.5))
            } else if m.said != "" {
                HStack(spacing: 14) { Text(m.said).font(C.font(14)).foregroundColor(C.body).frame(maxWidth: .infinity, alignment: .leading).fixedSize(horizontal: false, vertical: true); if let u = m.undo { Button("Undo", action: u).buttonStyle(Soft()) } }.padding(.horizontal, 24).padding(.vertical, 10).background(C.side.opacity(0.5))
            }
        }
    }
}

// The usual page: a title, maybe a Back button, and rows that scroll.
// Never a LazyVStack here: on macOS 26 it kept old rows, so a ticked file could look unticked. Long lists show 200 rows at a time.
struct Paper<R: View, V: View>: View {
    @EnvironmentObject var m: Model; let title: String, note: String, back: Bool, right: R, rows: V
    init(title: String, note: String = "", back: Bool = false, @ViewBuilder right: () -> R, @ViewBuilder rows: () -> V) { self.title = title; self.note = note; self.back = back; self.right = right(); self.rows = rows() }
    var body: some View {
        VStack(alignment: .leading, spacing: 0) {
            HStack(alignment: .center, spacing: 12) { if back { Button { m.back() } label: { Image(systemName: "chevron.left") }.buttonStyle(Soft()).accessibilityLabel("Back") }; VStack(alignment: .leading, spacing: 1) { Text(title).font(C.font(24)).accessibilityAddTraits(.isHeader); if note != "" { Text(note).font(C.font(12)).foregroundColor(C.soft) } }; Spacer(); right }.padding(.horizontal, 24).padding(.top, 20).padding(.bottom, 10)
            ScrollViewReader { s in
                ScrollView { VStack(alignment: .leading, spacing: 8) { rows }.padding(.horizontal, 24).padding(.bottom, 24) }.onChange(of: m.down) { if $0 { DispatchQueue.main.async { m.down = false; withAnimation(C.ease(0.25)) { s.scrollTo("newest", anchor: .top) } } } }
            }
        }
    }
}
extension Paper where R == EmptyView { init(title: String, note: String = "", back: Bool = false, @ViewBuilder rows: () -> V) { self.init(title: title, note: note, back: back, right: { EmptyView() }, rows: rows) } }

struct FindBox: View {
    @Binding var text: String; let hint: String; var enter: () -> Void = {}; @FocusState private var here: Bool; @EnvironmentObject var m: Model
    var body: some View {
        HStack(spacing: 12) { Image(systemName: "magnifyingglass").foregroundColor(C.soft); TextField("", text: $text, prompt: Text(hint).foregroundColor(C.soft)).textFieldStyle(.plain).focused($here).onSubmit(enter).accessibilityLabel(hint); if text != "" { Button { text = "" } label: { Image(systemName: "xmark") }.buttonStyle(.plain).accessibilityLabel("Clear") } }
            .padding(.horizontal, 14).frame(height: 40 * C.k).background(RoundedRectangle(cornerRadius: 10).fill(C.panel)).overlay(RoundedRectangle(cornerRadius: 10).stroke(here ? C.ring : C.field, lineWidth: here ? 2 : 1)).onChange(of: m.wantsFind) { _ in here = true }
    }
}

// ---- Home

struct Home: View {
    @EnvironmentObject var m: Model; private let clock = Timer.publish(every: 3, on: .main, in: .common).autoconnect()
    private func meter(_ v: Double, _ name: String, _ level: Int) -> some View {
        HStack(spacing: 14) { Capsule().fill(C.track).frame(width: 8, height: 48).overlay(alignment: .bottom) { Capsule().fill(C.levelBar(level)).frame(width: 8, height: max(4, v * 0.48)) }; VStack(alignment: .leading, spacing: 1) { Text("\(Int(v))%").font(C.font(20)); Text(name).font(C.font(12)).foregroundColor(C.soft) }; Spacer(minLength: 0) }.animation(C.ease(0.6), value: v).accessibilityElement(children: .combine)
    }
    private func small(_ s: Spot) -> some View { Button { s.go() } label: { HStack(spacing: 14) { Pic(app: s.app, sign: s.sign, size: 28); Words(title: s.name, note: line(s) ?? s.about) }.padding(.horizontal, 13).padding(.vertical, 10).frame(minHeight: 56) }.buttonStyle(Tap()) }
    private func line(_ s: Spot) -> String? {
        if s.name == "Temporary files", let j = m.junk { let b = j.reduce(0) { $0 + $1.bytes }; return b > 0 ? Say.size(b) : "Clean" }; if s.name == "Startup apps", let l = m.starters { return "\(l.filter(\.on).count) on" }; if s.name == "Low Power Mode" { return Probe.lowPower ? "On" : "Off" }; if s.name == "Weekly reminder" { return Weekly.cleaning.on ? "On" : "Off" }; return nil
    }
    private func big(_ s: Spot, _ p: Part) -> some View {
        let st = m.checkedNow ? m.parts[p] : nil, level = st.map { $0.state == "care" ? 1 : $0.state == "warn" ? 2 : 0 }
        return Button { s.go() } label: { HStack(alignment: .top) { VStack(alignment: .leading, spacing: 2) { Text(s.name).font(C.font(16)).foregroundColor(C.cream).lineLimit(1).minimumScaleFactor(0.75); if let l = level { Label(st!.value, systemImage: C.sign(l)).font(C.font(12)).foregroundColor(C.level(l)) } else { Text(s.about).font(C.font(12)).foregroundColor(C.soft) } }; Spacer(minLength: 4); Sign(name: s.sign).foregroundColor(C.soft) }.padding(15).frame(height: 74 * C.k, alignment: .top) }.buttonStyle(Tap(edge: level.flatMap { $0 > 0 ? C.level($0) : nil }))
    }
    private func grid<V: View>(_ n: Int, @ViewBuilder _ v: () -> V) -> some View { LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 10), count: n), spacing: 10, content: v) }
    var body: some View {
        ScrollView { VStack(alignment: .leading, spacing: 10) {
            FindBox(text: $m.find, hint: "Find a tool, a setting or an app") { m.found.first?.go() }
            if m.find.trimmingCharacters(in: .whitespaces) != "" {
                let f = m.found; Head(f.isEmpty ? "Nothing found" : "Found"); if f.isEmpty { Text("Try another word, such as “slow”, “photos” or “battery”.").foregroundColor(C.soft) }; ForEach(f) { small($0) }
            } else {
                Card(hero: true, pad: 0) { HStack(spacing: 20) {
                    ZStack { Circle().stroke(C.bar, lineWidth: 3); Sign(name: "broom", size: 32).foregroundColor(C.accent) }.frame(width: 64, height: 64)
                    VStack(alignment: .leading, spacing: 2) { Text(m.checkedNow ? m.checkText : "How can Broom help?").font(C.font(20)); Text(m.lastCheck).font(C.font(12)).foregroundColor(C.soft) }; Spacer(); HeroArt(desk: !m.hasBattery) }.padding(.leading, 16) }
                Card(pad: 16) { VStack(spacing: 16) {
                    HStack { meter(m.ram, "RAM in use", m.ramLevel); meter(m.cpu, "Processor", m.cpu >= 85 ? 1 : 0); meter(m.disk, "Storage in use", m.diskLevel); if let c = m.charge { meter(Double(c), "Battery charge", c > 20 ? 0 : c > 7 ? 1 : 2) } }
                    Button { m.askCheck() } label: { HStack(spacing: 12) { Sign(name: "broom", size: 21); Text(m.busy == "" ? (m.checkedNow ? "Check again" : "Start health check") : "\(m.busy)… \(Int(m.percent))%").font(C.font(16)) }.foregroundColor(C.ink).frame(maxWidth: .infinity).frame(height: 46).background(RoundedRectangle(cornerRadius: 10).fill(C.main)).overlay(RoundedRectangle(cornerRadius: 10).stroke(C.bar, lineWidth: 1)).contentShape(Rectangle()) }.buttonStyle(.plain).disabled(m.busy != "")
                } }
                let s = m.spots; Head("How is it doing?"); grid(4) { big(s[0], .storage); big(s[1], .slow); big(s[2], .heat); big(s[3], .battery) }
                Head("Free up space"); grid(4) { ForEach(s[4...12]) { small($0) } }
                Head("Your apps"); grid(4) { ForEach(s[13...16]) { small($0) } }
                Head("Health and upkeep"); grid(4) { ForEach(s[17...25]) { small($0) } }
            }
        }.padding(24) }.onReceive(clock) { _ in m.now() }
    }
}

struct Check: View {
    @EnvironmentObject var m: Model
    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            HStack { VStack(alignment: .leading, spacing: 1) { Text(m.busy != "" ? "Checking the Mac… \(Int(m.percent))%" : m.checkText).font(C.font(24)); Text(m.busy != "" ? (m.part.map { "Looking at " + $0.name(!m.hasBattery).lowercased() } ?? "Nearly done") : m.checkText.contains("need") ? "Choose a marked one below to see what helps" : "Choose one below to see more").font(C.font(12)).foregroundColor(C.soft) }; Spacer(); Button(m.busy != "" ? "Cancel" : "Done") { if m.busy != "" { m.stop() } else { m.go(.home) } }.buttonStyle(Soft()) }
            Progress(percent: m.percent).opacity(m.busy != "" ? 1 : 0)
            Scene3D(parts: m.parts, busy: m.part, running: m.busy != "", desk: !m.hasBattery).frame(maxWidth: .infinity, maxHeight: .infinity)
            LazyVGrid(columns: Array(repeating: GridItem(.flexible(), spacing: 12), count: 3), spacing: 8) { ForEach(Part.allCases) { p in
                let s = m.parts[p], l = s?.state == "care" ? 1 : s?.state == "warn" ? 2 : 0
                Button { m.result(p) } label: { HStack(spacing: 12) { Sign(name: p == .battery && !m.hasBattery ? "bolt" : p.sign).frame(width: 24).foregroundColor(C.soft); Text(p.name(!m.hasBattery)).foregroundColor(C.cream); Spacer(); if let s = s, s.state != "busy" { Image(systemName: C.sign(l)).foregroundColor(C.level(l)) } }.padding(.horizontal, 14).frame(height: 44) }.buttonStyle(Tap()).disabled(m.busy != "").accessibilityLabel("\(p.name(!m.hasBattery)), \(s?.value ?? "")")
            } }
        }.padding(24)
    }
}

struct FindingRow: View { let f: Finding; var body: some View { Row(app: f.app, sign: f.sign, title: f.title, note: f.note, level: f.level) { if f.button != "" { Button(f.button) { f.go() }.buttonStyle(Soft()).accessibilityLabel("\(f.button): \(f.title)") } } } }
struct Problem: View { @EnvironmentObject var m: Model; let part: Part; var body: some View { Paper(title: part.name(!m.hasBattery), note: "What Broom found, and what helps", back: true) { ForEach(m.findings(part)) { FindingRow(f: $0) } } } }

// What helps with one result: a setting, the browser, the file, or a page of Broom.
struct SureButtons: View {
    @EnvironmentObject var m: Model; let s: Sure
    @ViewBuilder var body: some View {
        if s.pane != "" { Button("Open") { m.settings(s.pane) }.little().accessibilityLabel("Open the setting: \(s.level == nil ? s.part : s.title)") }
        if s.from != "" { Button(s.note.hasPrefix("Broom copies") ? "Copy and open" : "Open") { m.openBrowser(s.from, privacy: s.part == Trackers.part) }.little().accessibilityLabel("Open \(s.part)") }
        if s.file != "" { Button("Show") { m.show(s.file) }.little().accessibilityLabel("Show in Finder: \(s.title)") }
        if s.page != "" { let a = s.page == "apps"; Button(a ? "Apps" : "App updates") { if a { m.appFind = s.title }; m.go(a ? .apps : .updates) }.little().accessibilityLabel("\(a ? "Find on the page Apps" : "App updates"): \(s.title)") }
    }
}

extension View { @ViewBuilder func little() -> some View { if C.house { buttonStyle(Chip()) } else { buttonStyle(Soft()) } } }

struct Safety: View {
    @EnvironmentObject var m: Model
    @State private var most = 20; @State private var cards = 4; @State private var fine = false
    private var results: [(key: String, list: [Sure]?)] { [("check", m.safe), ("weak", m.weak), ("wifi", m.wifi), ("extensions", m.added), ("uses", m.cameras)] }
    // Everything that needs no look, the newest result first.
    private var parts: [(name: String, rows: [Sure])] {
        results.sorted { a, _ in a.key == m.newest }.flatMap { _, l -> [(name: String, rows: [Sure])] in
            let l = (l ?? []).filter { ($0.level ?? 0) == 0 }; return l.reduce(into: [String]()) { if !$0.contains($1.part) { $0.append($1.part) } }.map { n in (n, l.filter { $0.part == n }) }
        }
    }
    private func part(_ p: String, _ l: [Sure]) -> some View {
        Group { Head(p); ForEach(l.prefix(most)) { s in Row(app: s.app, sign: s.sign, title: s.title, note: s.note, level: s.level) { SureButtons(s: s) } }; if l.count > most { Button("Show more (\(l.count - most) left)") { most *= 3 }.buttonStyle(Soft()).accessibilityLabel("Show more: \(p)") } }
    }
    private var status: some View {
        let s = m.overview
        return HStack(spacing: 20) {
            ZStack { Circle().stroke(s.level.map(C.edge) ?? C.bar, lineWidth: 4); Sign(name: s.level.map(C.sign) ?? "checkmark.shield", size: 34).foregroundColor(s.level.map(C.level) ?? C.accent) }.frame(width: 76, height: 76)
            Words(title: s.title, note: s.note, size: 26)
            if s.next != .none { Button(s.next == .check || s.next == .wifi ? "Check" : s.next != .scan ? "Look" : m.scanner ? "Scan" : "Get it") { m.next(s.next) }.buttonStyle(Soft(main: true)).disabled(m.busy != "").accessibilityLabel(s.note) }
        }.padding(.vertical, 10)
    }
    // What has a button for it. An extension is changed in its browser, and that has a line of its own.
    private func helps(_ s: Sure) -> Sure? { !(s.pane + s.from + s.file + s.page).isEmpty ? s : m.added?.first { $0.part == s.part && $0.from != "" } }
    private func card(_ s: Sure) -> some View {
        let l = s.level ?? 1
        return VStack(alignment: .leading, spacing: 8) {
            HStack(spacing: 10) { if s.app != "" { Pic(app: s.app, size: 28) } else { Sign(name: C.sign(l), size: 24).foregroundColor(C.level(l)) }; Text(s.part).font(C.font(12)).foregroundColor(C.soft) }
            Words(title: s.title, size: 17); if s.note != "" { Text(s.note).foregroundColor(C.body).fixedSize(horizontal: false, vertical: true) }; if let b = helps(s) { Spacer(minLength: 4); HStack { SureButtons(s: b) } } else { Spacer(minLength: 0) }
        }.padding(18).frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .leading).background(RoundedRectangle(cornerRadius: 12).fill(C.tint(l))).overlay(RoundedRectangle(cornerRadius: 12).stroke(C.edge(l), lineWidth: 1))
    }
    var body: some View {
        let fresh = Set((m.newest == "check" ? [] : results.first { $0.key == m.newest }?.list ?? []).filter { ($0.level ?? 0) > 0 }.map(\.title)), odd = m.odds.filter { fresh.contains($0.title) } + m.odds.filter { !fresh.contains($0.title) }, good = results.filter { r in r.list.map { !$0.contains { ($0.level ?? 0) > 0 } } ?? false }.count, names = ["check": "Protection", "weak": "Weak spots", "wifi": "Wi-Fi", "extensions": "Extensions", "uses": "Camera and microphone"], show = fine || !["", "check", "trackers"].contains(m.newest) && fresh.isEmpty
        Paper(title: "Safety", note: "Broom looks when you ask. macOS itself keeps watch all the time", right: { if m.overview.next != .check { Button(m.safe == nil ? "Check" : "Check again") { m.askSafety() }.buttonStyle(Soft()).disabled(m.busy != "").accessibilityLabel("Start the safety check") } }) {
            status
            if let s = m.one { Row(sign: s.sign, title: s.title, note: s.note, level: s.level) { if s.file != "" { Button("Show") { m.show(s.file) }.buttonStyle(Soft()).accessibilityLabel("Show in Finder: \(s.title)") } } }
            if let l = m.bad, !l.isEmpty { Head("What the scan found"); ForEach(l) { c in Row(title: c.name, note: "\(c.note), in \(Place.short((c.path as NSString).deletingLastPathComponent))" + (Files.allowed(c.path) ? "" : ". You can remove it under Apps"), level: 2) {
                Button("Show") { m.show(c.path) }.buttonStyle(Soft()).accessibilityLabel("Show \(c.name) in Finder"); if Files.allowed(c.path) { Button("Move to Trash") { m.askBad(c) }.buttonStyle(Soft()).disabled(m.busy != "").accessibilityLabel("Move \(c.name) to the Trash") }
            } } }
            if !odd.isEmpty { Many(330) { ForEach(odd.prefix(cards)) { card($0) } }.padding(.top, 4).id(fresh.isEmpty ? "cards" : "newest"); if odd.count > cards { Button("Show \(odd.count - cards) more") { cards = 999 }.buttonStyle(Soft()) } }
            if !parts.isEmpty {
                HStack(spacing: 12) { Sign(name: "checkmark", size: 18).foregroundColor(C.level(0)); Text(good == 0 ? "Also looked at" : good == 1 ? "1 part looks fine" : "\(good) parts look fine").fixedSize(); Text(results.filter { r in r.list.map { !$0.contains { ($0.level ?? 0) > 0 } } ?? false }.compactMap { names[$0.key] }.joined(separator: ", ")).foregroundColor(C.soft).lineLimit(1).frame(maxWidth: .infinity, alignment: .leading)
                    Button(show ? "Hide" : "Show") { fine = !show; if m.newest != "trackers" { m.newest = "check" } }.buttonStyle(Soft()).accessibilityLabel(show ? "Hide what looks fine" : "Show what looks fine") }.padding(.vertical, 8).padding(.horizontal, 4).id(m.newest == "trackers" || !fresh.isEmpty ? "fine" : "newest")
                if show { ForEach(parts, id: \.name) { part($0.name, $0.rows) } }
            }
            if let l = m.trackers, !l.isEmpty { part(Trackers.part, l).id("trackers"); Color.clear.frame(height: 0).id(m.newest == "trackers" ? "newest" : "end") }
            Head("When you need it")
            Many(200) {
                Tile(sign: "doc.viewfinder", title: "Scan one file", note: "Before you open it. You can also drop it here") { m.chooseOne() }
                Tile(sign: "ladybug", title: m.scanner ? "Virus scan" : "Get ClamAV", note: !m.scanner ? "A free virus scanner" : m.scanned == "" ? "Not done yet" : m.scanned) { m.scanner ? m.askVirus() : m.getScanner() }
                Tile(sign: "wifi", title: "Wi-Fi check", note: "For a network you don't know") { m.askWifi() }
                Tile(sign: "puzzlepiece.extension", title: "Browser extensions", note: "What each one can read") { m.askExtensions() }
                Tile(sign: "hand.raised", title: "Tracker help", note: "Privacy in each browser") { m.showTrackers() }
                Tile(sign: "checkmark.seal", title: "App companies", note: "Spot apps that were changed") { m.go(.apps); m.askSeals() }
            }
            HStack { Remind(on: Weekly.safety.on) { m.setWeekly(.safety, $0) }; Spacer() }.padding(.top, 10)
        }
    }
}

// A row with a switch.
struct Flip: View { let sign: String, title: String, note: String, on: Bool, act: (Bool) -> Void; var body: some View { Row(sign: sign, title: title, note: note) { Toggle("", isOn: Binding(get: { on }, set: act)).toggleStyle(Switch()).accessibilityLabel(title) } } }

struct NoticesPage: View {
    @EnvironmentObject var m: Model
    var body: some View {
        let l = Notices.all()
        Paper(title: "Notices", note: "What is new on this Mac") {
            Card(hero: true, pad: 20) { HStack(spacing: 18) { ZStack { Circle().stroke(C.bar, lineWidth: 3); Sign(name: "bell", size: 28).foregroundColor(C.accent) }.frame(width: 64, height: 64); Words(title: l.isEmpty ? "Nothing new" : "What Broom noticed", note: Job.daily.on ? "Looks once a day" : "Daily look is off", size: 20); Button("Look now") { m.askLook() }.buttonStyle(Soft()).disabled(m.busy != ""); Button("Settings") { m.go(.settings) }.buttonStyle(Soft()).accessibilityLabel("Notification settings") } }
            ForEach(l) { n in Row(sign: ["storage": "internaldrive", "startup": "power", "safety": "checkmark.shield"][n.page] ?? "square.grid.2x2", title: n.title, note: "\(n.text)\n\(Say.date(n.when)), \(Say.time(n.when))") { Button("Open") { m.go(.named(n.page)) }.buttonStyle(Soft()).accessibilityLabel("Open: \(n.title)") } }
        }
    }
}

struct Browsers: View {
    @EnvironmentObject var m: Model
    static let all = [("Safari", "com.apple.Safari", "Menu History, then Clear History"), ("Chrome", "com.google.Chrome", "Press Shift, Command and Delete"), ("Edge", "com.microsoft.edgemac", "Press Shift, Command and Delete"), ("Brave", "com.brave.Browser", "Press Shift, Command and Delete"), ("Firefox", "org.mozilla.firefox", "Press Shift, Command and Delete")]
    var body: some View {
        Paper(title: "Browser history", note: "You clear it in the browser itself. Broom never touches history, cookies or passwords", back: true) {
            ForEach(Self.all, id: \.1) { b in if let u = NSWorkspace.shared.urlForApplication(withBundleIdentifier: b.1) { Row(app: u.path, title: b.0, note: b.2) { Button("Open") { NSWorkspace.shared.openApplication(at: u, configuration: .init()) }.buttonStyle(Soft()).accessibilityLabel("Open \(b.0)") } } }
            Row(sign: "info.circle", title: "Cookies keep you signed in", note: "If you clear them, you have to sign in to websites again")
        }
    }
}

// ---- Storage

struct Storage: View {
    @EnvironmentObject var m: Model
    var body: some View {
        let d = Probe.disk(), known = !m.slices.isEmpty, sum = (m.junk ?? []).reduce(0) { $0 + (m.ticked.contains($1.id) ? $1.bytes : 0) }
        Paper(title: "Storage", note: "\(Say.size(d.free)) of \(Say.size(d.total)) is free" + [". That's enough", ". It's getting full, and below 5% a Mac gets slow", ". It's nearly full, so the Mac can get slow and updates may fail"][m.diskLevel], right: { Button(known ? "Look again" : "Show what fills it") { m.askUse() }.buttonStyle(Soft()).disabled(m.busy != "") }) {
            let l = known ? Files.rest(m.slices, used: d.total - d.free) : [Slice(name: "Used", note: "", colour: 5, bytes: d.total - d.free)]
            GeometryReader { g in HStack(spacing: 2) { ForEach(l.filter { $0.bytes > 0 }) { s in Rectangle().fill(C.use(s.colour)).frame(width: max(3, (g.size.width - 12) * Double(s.bytes) / Double(max(1, d.total)))).help("\(s.name), \(Say.size(s.bytes))") }; Rectangle().fill(C.track).help("Free, \(Say.size(d.free))") } }.frame(height: 54).clipShape(RoundedRectangle(cornerRadius: 10)).padding(.top, 6).accessibilityHidden(true)
            if known { Many(270) { ForEach(l) { kind($0) } }.padding(.horizontal, -10) }
            if m.closed > 0 && known { Text("macOS kept \(Say.count(m.closed, "folder", "folders")) closed, so they count as “macOS and the rest”.").font(C.font(12)).foregroundColor(C.soft) }
            Head("Old files that can go"); old(sum)
            Head("Look through your own files")
            Many(200) { ForEach(Tool.allCases) { t in Tile(sign: t.sign, title: t.name, note: t.short) { m.askTool(t) } } }
            HStack(spacing: 10) {
                Remind(on: Weekly.cleaning.on) { m.setWeekly(.cleaning, $0) }; Spacer()
                Button("System Settings") { m.settings("com.apple.settings.Storage") }.buttonStyle(Soft()).help("What macOS itself suggests").accessibilityLabel("Storage in System Settings"); Button("Open the Trash") { Bin.open() }.buttonStyle(Soft())
            }.padding(.top, 10)
        }
    }
    // One colour of the bar. The user's own files open as a list, apps on their page. What belongs to macOS has no list.
    private func kind(_ s: Slice) -> some View {
        Button { if s.colour == 0 { m.go(.apps) } else if s.colour < 5 { m.run(Tool.kinds[s.colour - 1]) } } label: {
            HStack(spacing: 10) { Circle().fill(C.use(s.colour)).frame(width: 12, height: 12); Text(s.name).lineLimit(1).minimumScaleFactor(0.8); Spacer(minLength: 4); Text(Say.size(s.bytes)).foregroundColor(C.soft).fixedSize(); Image(systemName: "chevron.right").font(.system(size: 11, weight: .bold)).foregroundColor(C.soft).opacity(s.colour == 5 ? 0 : 1) }.padding(.horizontal, 10).padding(.vertical, 7).contentShape(Rectangle())
        }.buttonStyle(Line()).disabled(s.colour == 5 || m.busy != "").help(s.note).accessibilityLabel("\(s.name), \(Say.size(s.bytes))")
    }
    @ViewBuilder private func old(_ sum: Int64) -> some View {
        let l = m.junk ?? []
        Card(hero: true, pad: 18) { VStack(alignment: .leading, spacing: 14) {
            HStack(spacing: 10) {
                Words(title: m.junk == nil ? "Not scanned yet" : l.isEmpty ? "Nothing to clean" : sum == 0 ? "Nothing ticked" : Say.size(sum), note: m.junk == nil ? "Broom looks for what apps and macOS left behind. It only looks" : l.isEmpty ? "It's tidy already. Scanned at \(m.junkTime)" : "Left behind by apps and macOS. None of your own files. Scanned at \(m.junkTime)", size: l.isEmpty ? 20 : 30)
                Button(m.junk == nil ? "Scan" : "Scan again") { m.askScan() }.buttonStyle(Soft(main: m.junk == nil)).disabled(m.busy != "")
                if !l.isEmpty { Button("Clean") { m.askClean() }.buttonStyle(Soft(main: true)).disabled(m.ticked.isEmpty || m.busy != "").accessibilityLabel("Clean ticked") }
            }
            if !l.isEmpty { Many(230) { ForEach(l) { j in let shut = j.blocked, on = m.ticked.contains(j.id)
                HStack(spacing: 6) {
                    Button { if shut { m.say("Close \(j.name.replacingOccurrences(of: " cache", with: "")) first."); return }; if on { m.ticked.remove(j.id) } else { m.ticked.insert(j.id) } } label: { HStack(spacing: 9) { Tick(on: on).opacity(shut ? 0.4 : 1); Text(j.name).lineLimit(1).minimumScaleFactor(0.8); Text(shut ? "Close it first" : Say.size(j.bytes)).foregroundColor(C.soft).fixedSize() }.contentShape(Rectangle()) }.buttonStyle(.plain).help(shut ? "It's open now. Close it first to clean this" : j.note).accessibilityLabel("\(j.name), \(Say.size(j.bytes))").accessibilityValue(on ? "ticked" : "not ticked")
                    Button { m.go(.files(j.name)) } label: { Image(systemName: "chevron.right").font(.system(size: 11, weight: .bold)).foregroundColor(C.soft).frame(width: 26, height: 26).contentShape(Rectangle()) }.buttonStyle(Line()).help("See the files").accessibilityLabel("See files: \(j.name)"); Spacer(minLength: 0)
                } } } }
        } }
    }
}

// Things next to each other, as many as fit in the window. All of them are made at once: the lazy grids can keep old ones on macOS 26, see Paper.
struct Many: Layout {
    let least: CGFloat, gap: CGFloat = 10; init(_ least: CGFloat) { self.least = least * C.k }
    private func rows(_ width: CGFloat, _ s: Subviews) -> (across: Int, wide: CGFloat, tall: [CGFloat]) {
        let across = max(1, min(3, Int((width + gap) / (least + gap)))), wide = max(0, (width - gap * CGFloat(across - 1)) / CGFloat(across))
        return (across, wide, stride(from: 0, to: s.count, by: across).map { i in s[i..<min(s.count, i + across)].map { $0.sizeThatFits(ProposedViewSize(width: wide, height: nil)).height }.max() ?? 0 })
    }
    func sizeThatFits(proposal p: ProposedViewSize, subviews s: Subviews, cache: inout ()) -> CGSize { let w = p.width.flatMap { $0.isFinite ? $0 : nil } ?? 600, r = rows(w, s); return CGSize(width: w, height: r.tall.reduce(0, +) + gap * CGFloat(max(0, r.tall.count - 1))) }
    func placeSubviews(in b: CGRect, proposal p: ProposedViewSize, subviews s: Subviews, cache: inout ()) {
        let r = rows(b.width, s); var y = b.minY
        for (row, tall) in r.tall.enumerated() { for i in 0..<r.across where row * r.across + i < s.count { s[row * r.across + i].place(at: CGPoint(x: b.minX + CGFloat(i) * (r.wide + gap), y: y), proposal: ProposedViewSize(width: r.wide, height: tall)) }; y += tall + gap }
    }
}

struct Line: ButtonStyle { // a line without a card that can be pressed
    @State private var over = false
    func makeBody(configuration c: Configuration) -> some View { c.label.background(RoundedRectangle(cornerRadius: 8).fill(over ? C.panelHi : .clear)).opacity(c.isPressed ? 0.7 : 1).onHover { over = $0 } }
}

struct Tile: View { // a tool: its sign, its name and a few words
    @EnvironmentObject var m: Model; let sign: String, title: String, note: String, act: () -> Void
    var body: some View { Button(action: act) { HStack(spacing: 12) { Sign(name: sign, size: 22).foregroundColor(C.accent).frame(width: 28); Words(title: title, note: note) }.padding(14).frame(maxHeight: .infinity) }.buttonStyle(Tap()).disabled(m.busy != "").accessibilityLabel(title) }
}

struct Remind: View { // the weekly reminder, at the end of a page
    let on: Bool, act: (Bool) -> Void
    var body: some View { HStack(spacing: 10) { Sign(name: "calendar", size: 18).foregroundColor(C.soft); Text("Remind me once a week"); Toggle("", isOn: Binding(get: { on }, set: act)).toggleStyle(Switch()).labelsHidden().accessibilityLabel("Weekly reminder") }.help("Offers it when you open Broom") }
}

struct JunkFiles: View {
    @EnvironmentObject var m: Model; let name: String; @State private var rows = 500
    var body: some View {
        let j = m.junk?.first { $0.name == name }, l = (j?.files ?? []).sorted { $0.bytes > $1.bytes }
        Paper(title: name, note: "\(Say.count(l.count, "file", "files")), \(Say.size(j?.bytes ?? 0)). \(j?.effect ?? "")", back: true) {
            ForEach(l.prefix(rows)) { f in HStack(spacing: 14) { Text(Place.short(f.path)).lineLimit(1).truncationMode(.middle).textSelection(.enabled); Spacer(); Text(Say.size(f.bytes)).foregroundColor(C.soft) }.font(C.font(12)).foregroundColor(C.body).padding(.vertical, 2) }
            if l.count > rows { Button("Show more (\(l.count - rows) left)") { rows *= 3 }.buttonStyle(Soft()).padding(.top, 8) }
        }
    }
}

struct Thumb: View { // a small picture, made when the row comes into view
    let path: String; @State private var image: NSImage?
    var body: some View {
        Group { if let i = image { Image(nsImage: i).resizable().scaledToFill() } else { Rectangle().fill(C.track) } }.frame(width: 64, height: 48).clipShape(RoundedRectangle(cornerRadius: 6)).accessibilityHidden(true)
            .task { image = await Task.detached { guard let s = CGImageSourceCreateWithURL(URL(fileURLWithPath: path) as CFURL, nil), let i = CGImageSourceCreateThumbnailAtIndex(s, 0, [kCGImageSourceCreateThumbnailFromImageAlways: true, kCGImageSourceCreateThumbnailWithTransform: true, kCGImageSourceThumbnailMaxPixelSize: 160] as CFDictionary) else { return nil }; return NSImage(cgImage: i, size: .zero) }.value }
    }
}

struct ListPage: View {
    @EnvironmentObject var m: Model; @State private var rows = 200
    private var note: String {
        let l = m.shown; if m.busy != "" { return "" }; var t = l.isEmpty ? "Nothing found" : (m.tool == .empty ? Say.count(l.count, "folder", "folders") : "\(Say.count(l.count, "item", "items")), \(Say.size(l.reduce(0) { $0 + $1.bytes }))") + ". What you tick goes to the Trash"
        if m.closed > 0 { t += ". macOS kept \(Say.count(m.closed, "folder", "folders")) closed" }; return t
    }
    var body: some View {
        let l = m.shown, seen = l.prefix(rows), sizes = Dictionary(grouping: l, by: \.group), groups = Dictionary(grouping: seen, by: \.group), order = seen.reduce(into: [String]()) { if $0.last != $1.group && !$0.contains($1.group) { $0.append($1.group) } }
        let picked = m.picked
        VStack(spacing: 0) {
            Paper(title: m.listTitle == "" ? m.tool?.name ?? "" : m.listTitle, note: note, back: true, right: { if let t = m.tool, m.busy == "" { Button("Look again") { m.run(t) }.buttonStyle(Soft()) } }) {
                if m.tool == .big { HStack(spacing: 8) { Text("Over").font(C.font(12)).foregroundColor(C.soft); ForEach([("100 MB", Int64(100_000_000)), ("1 GB", 1_000_000_000), ("10 GB", 10_000_000_000)], id: \.1) { s in Button(s.0) { m.bigSize = s.1; m.picked = [] }.buttonStyle(Soft(chosen: m.bigSize == s.1)).accessibilityAddTraits(m.bigSize == s.1 ? .isSelected : []) } } }
                if m.tool == .copies && !l.isEmpty { Text("The first of each set is the one worth keeping. Copies made in Finder can share their space, so less may be freed.").font(C.font(12)).foregroundColor(C.soft) }
                if m.busy == "" && l.isEmpty {
                    Row(sign: m.closed > 0 ? "lock" : "checkmark", title: m.closed > 0 ? "macOS kept some folders closed" : "Nothing found", note: m.closed > 0 ? "Allow Broom under Privacy & Security, Files & Folders, then look again" : "There's nothing to clear here") { if m.closed > 0 { Button("Open") { m.settings("com.apple.preference.security?Privacy_FilesAndFolders") }.buttonStyle(Soft()) } }
                }
                ForEach(order, id: \.self) { g in
                    let all = groups[g] ?? []; Head(m.tool == .copies ? "\(all[0].name), \(sizes[g]?.count ?? 0) times" : g)
                    ForEach(all) { c in ChoiceRow(c: c, on: picked.contains(c.id), thumb: m.tool == .shots || m.tool == .similar) }
                }
                if l.count > rows { Button("Show more (\(l.count - rows) left)") { rows += 200 }.buttonStyle(Soft()).padding(.top, 8) }
            }
            if !l.isEmpty { HStack { Text(m.picked.isEmpty ? "Nothing ticked" : "\(m.picked.count) ticked" + (m.pickedBytes > 0 ? ", \(Say.size(m.pickedBytes))" : "")).foregroundColor(C.soft); Spacer(); Button("Move to Trash") { m.askTrash() }.buttonStyle(Soft(main: true)).disabled(m.picked.isEmpty || m.busy != "") }.padding(.horizontal, 24).padding(.vertical, 12).background(C.side.opacity(0.5)) }
        }
    }
}

struct ChoiceRow: View {
    @EnvironmentObject var m: Model; let c: Choice, on: Bool, thumb: Bool
    var body: some View {
        Card(pad: 10) { HStack(spacing: 14) {
            Button { m.pick(c) } label: { HStack(spacing: 14) { Tick(on: on); if thumb { Thumb(path: c.path) } else { Pic(app: c.path, size: 30) }; Words(title: c.name, note: c.note); Text(c.empty ? "" : c.sized ? Say.size(c.bytes) : "Size unknown").font(C.font(12)).foregroundColor(C.soft) }.contentShape(Rectangle()) }.buttonStyle(.plain).accessibilityValue(on ? "ticked" : "not ticked")
            Button("Show") { m.show(c.path) }.buttonStyle(Soft()).accessibilityLabel("Show \(c.name) in Finder")
        } }
    }
}

// ---- Apps

struct AppsPage: View {
    @EnvironmentObject var m: Model
    var body: some View {
        VStack(alignment: .leading, spacing: 0) {
            HStack { Text("Apps").font(C.font(24)); Spacer(); FindBox(text: $m.appFind, hint: "App or company").frame(width: 230) }.padding(.horizontal, 24).padding(.top, 20)
            HStack(spacing: 8) { Text("Sort by").font(C.font(12)).foregroundColor(C.soft); ForEach(["Name", "Size", "RAM", "Processor", "Company"], id: \.self) { s in Button(s) { m.sort = s }.buttonStyle(Soft(chosen: m.sort == s)).accessibilityAddTraits(m.sort == s ? .isSelected : []) }; Spacer() }.padding(.horizontal, 24).padding(.vertical, 12)
            HStack(spacing: 10) { Text(m.readingApps ? "Reading your apps…" : "Each app names its own company. Broom can check which names are real. Apps inside macOS aren't listed.").font(C.font(12)).foregroundColor(C.soft); Spacer(); Button("App updates") { m.go(.updates) }.buttonStyle(Soft()); Button("Check the companies") { m.askSeals() }.buttonStyle(Soft()).disabled(m.busy != "" || m.apps.isEmpty) }.padding(.horizontal, 24).padding(.bottom, 10)
            ScrollView { VStack(spacing: 8) { if m.sorted.isEmpty && !m.readingApps { Row(sign: "magnifyingglass", title: "No app found", note: "Try another name or company") }; ForEach(m.sorted) { row($0) } }.padding(.horizontal, 24).padding(.bottom, 24) }
        }
    }
    private func row(_ a: AppItem) -> some View {
        let seal = m.seals[a.path], use = m.uses[a.path], line = [a.company == "" ? (a.store ? "" : "No company named") : a.company, m.sizes[a.path].map(Say.size) ?? "…", a.store ? "App Store" : ""].filter { $0 != "" }.joined(separator: "  ·  ")
        return Card(pad: 11) { HStack(spacing: 14) {
            Pic(app: a.path)
            VStack(alignment: .leading, spacing: 2) {
                Text(a.name + (a.version == "" ? "" : " " + a.version)).lineLimit(1); Text(line).font(C.font(12)).foregroundColor(C.soft)
                if a.keep != "" { Text("Better to keep: \(a.keep)").font(C.font(12)).foregroundColor(C.soft) }
                if let s = seal { Label((s.seal == .confirmed ? "Confirmed. " : s.seal == .unknown ? "Unknown. " : "Suspicious. ") + s.note, systemImage: s.seal == .confirmed ? "checkmark.seal" : s.seal == .unknown ? "questionmark.circle" : "exclamationmark.triangle").font(C.font(12)).foregroundColor(s.seal == .confirmed ? C.level(0) : s.seal == .unknown ? C.soft : C.level(2)) }
            }.frame(maxWidth: .infinity, alignment: .leading)
            if let u = use { VStack(alignment: .trailing, spacing: 1) { Text("\(Say.ram(u.memory)) RAM"); Text("\(Int(u.cpu.rounded()))% processor") }.font(C.font(12)).foregroundColor(C.accent) }
            if Apps.mayRemove(a) { Button(a.keep == "" ? "Remove" : "Remove anyway") { m.askRemove(a) }.buttonStyle(Soft()).disabled(m.busy != "").accessibilityLabel("Remove \(a.name)") }
        } }
    }
}

struct UpdatesPage: View {
    @EnvironmentObject var m: Model
    var body: some View {
        Paper(title: "App updates", note: "Newer versions of your apps", back: true) {
            Row(sign: "bag", title: "Apps from the App Store", note: "The App Store updates these") { Button("Open") { m.open("macappstore://showUpdatesPage") }.buttonStyle(Soft()).accessibilityLabel("Open the App Store") }
            Row(sign: "gearshape", title: "macOS", note: "In System Settings, under Software Update") { Button("Open") { m.settings("com.apple.Software-Update-Settings.extension") }.buttonStyle(Soft()).accessibilityLabel("Open Software Update") }
            Row(sign: "arrow.down.app", title: "Other apps", note: "Most of them look for updates themselves. Open the app and choose its name in the menu bar, then Check for Updates")
            if Updates.brew != nil {
                Row(sign: "terminal", title: "Apps from Homebrew", note: m.newer.map { $0.isEmpty ? "All up to date" : Say.count($0.count, "newer version", "newer versions") } ?? "Broom can ask Homebrew. It needs the internet") { Button(m.newer == nil ? "Look" : "Look again") { m.askUpdates() }.buttonStyle(Soft()).disabled(m.busy != "").accessibilityLabel("Look for updates from Homebrew") }
                ForEach(m.newer ?? []) { n in Row(sign: "arrow.up.circle", title: n.id, note: "\(n.have)  →  \(n.new)") { Button("Update") { m.askUpdate(n) }.buttonStyle(Soft()).disabled(m.busy != "").accessibilityLabel("Update \(n.id)") } }
            }
        }
    }
}

// ---- Startup, Health, History

struct StartupPage: View {
    @EnvironmentObject var m: Model; @State private var open = Set<Int>(); @State private var locked = false
    // Everything that does the same thing, with one switch. Opened, each one has its own.
    private func bunch(_ i: Int, _ l: [Starter]) -> some View {
        let on = l.filter(\.on), all = open.contains(i), b = Starter.bunches[i]
        return Card { VStack(spacing: 14) {
            HStack(spacing: 14) {
                Button { withAnimation(C.ease(0.18)) { if all { open.remove(i) } else { open.insert(i) } } } label: { HStack(spacing: 14) {
                    HStack(spacing: -8) { ForEach(l.prefix(3)) { s in Pic(app: s.icon, sign: "gearshape", size: 34) } }.frame(width: 90, alignment: .leading)
                    VStack(alignment: .leading, spacing: 2) { Text(b.name).font(C.font(16)); Text(b.note).font(C.font(12)).foregroundColor(C.soft).fixedSize(horizontal: false, vertical: true); if !all { Text(l.map(\.name).joined(separator: ", ")).font(C.font(12)).foregroundColor(C.body).lineLimit(1) } }.frame(maxWidth: .infinity, alignment: .leading)
                    Text(l.count == 1 ? (on.isEmpty ? "Off" : "On") : "\(on.count) of \(l.count) on").font(C.font(12)).foregroundColor(C.soft); Image(systemName: all ? "chevron.up" : "chevron.down").font(.system(size: 13, weight: .bold)).foregroundColor(C.soft)
                }.contentShape(Rectangle()) }.buttonStyle(.plain).accessibilityLabel("\(b.name): \(l.map(\.name).joined(separator: ", "))").accessibilityValue(all ? "open" : "closed")
                Toggle("", isOn: Binding(get: { !on.isEmpty }, set: { v in if l.count == 1 { m.turn(l[0], v) } else { m.turnAll(l.filter { $0.on != v }, v) } })).toggleStyle(Switch()).accessibilityLabel("\(b.name), all")
            }
            if all { VStack(spacing: 9) { ForEach(l) { s in HStack(spacing: 12) { Pic(app: s.icon, sign: "gearshape", size: 24); Text(s.name); Text([s.company == s.name ? "" : s.company, s.name == s.label ? "" : s.label].filter { $0 != "" }.joined(separator: "  ·  ")).font(C.font(12)).foregroundColor(C.soft).lineLimit(1).truncationMode(.middle); Spacer(); Toggle("", isOn: Binding(get: { s.on }, set: { m.turn(s, $0) })).toggleStyle(Switch()).accessibilityLabel(s.name) } } }.padding(.leading, 104) }
        } }
    }
    @ViewBuilder private func part(_ name: String, _ which: ClosedRange<Int>, _ l: [Starter]) -> some View {
        let some = which.map { i in (i, l.filter { $0.bunch == i }) }.filter { !$0.1.isEmpty }
        if !some.isEmpty { Head(name); ForEach(some, id: \.0) { bunch($0.0, $0.1) } }
    }
    var body: some View {
        let l = m.starters ?? [], free = l.filter { $0.lock == "" }, shut = l.filter { $0.lock != "" }, on = l.filter(\.on).count, easy = free.filter { $0.on && $0.bunch < 2 }, last = Starter.bunches.count - 1
        Paper(title: "Startup", note: "What starts by itself when you log in") {
            if m.starters != nil { Card(hero: true, pad: 20) { HStack(spacing: 18) {
                Text("\(on)").font(C.font(44)); Words(title: on == 1 ? "helper starts with this Mac" : "helpers start with this Mac", note: easy.isEmpty ? (free.contains(where: \.on) ? "Turn off what you don't need right after login. The apps themselves stay" : "Nothing here needs your attention") : easy.count == 1 ? "\(easy[0].name) can be off. You can open it yourself when you need it" : "\(easy.count) of them can be off. You can open those yourself when you need them", size: 20)
                if !easy.isEmpty { Button(easy.count == 1 ? "Turn it off" : "Turn off those \(easy.count)") { if easy.count == 1 { m.turn(easy[0], false) } else { m.turnAll(easy, false) } }.buttonStyle(Soft(main: true)) }
            } } }
            part("Can be off", 0...1, free); part("Better keep on, if you use them", 2...(last - 1), free); part("You decide", last...last, free)
            HStack(spacing: 10) {
                if !shut.isEmpty { Sign(name: "lock", size: 16); Text("\(shut.count) more \(shut.count == 1 ? "is" : "are") better left alone"); Button(locked ? "Hide" : "Show") { locked.toggle() }.buttonStyle(Soft()).accessibilityLabel(locked ? "Hide what is better left alone" : "Show what is better left alone") }
                Spacer(); Button("Apps that open at login") { m.settings("com.apple.LoginItems-Settings.extension") }.buttonStyle(Soft()).help("macOS keeps this list itself, under General, Login Items").accessibilityLabel("Open Login Items")
            }.foregroundColor(C.soft).padding(.top, 8)
            if locked { ForEach(shut) { s in Row(app: s.icon, sign: "gearshape", title: s.name, note: "Broom leaves this alone: \(s.lock)") } }
        }
    }
}

struct Health: View {
    @EnvironmentObject var m: Model; private let clock = Timer.publish(every: 5, on: .main, in: .common).autoconnect()
    var body: some View {
        Paper(title: "Health", note: "What the Mac is doing right now", right: { Button("Refresh") { m.readHealth() }.buttonStyle(Soft()) }) {
            HStack(alignment: .top, spacing: 12) {
                Card { VStack(alignment: .leading, spacing: 10) {
                    top("RAM", "\(Say.ram(Int64(m.ram / 100 * Double(Probe.ramTotal)))) of \(Say.ram(Probe.ramTotal))", m.ram, m.ramLevel); Text(m.ramLevel == 0 ? "Fine. A Mac fills its RAM on purpose." : m.ramLevel == 1 ? "Busy. Close a big app if it feels slow." : "Full. Close a big app.").font(C.font(12)).foregroundColor(C.soft)
                    Text("All \(m.running.count + 1), the biggest first. Scroll down to see them.").font(C.font(12)).foregroundColor(C.soft)
                    line("", "laptopcomputer", "macOS and shared helpers", "Needed", Say.ram(m.system)) { EmptyView() }
                    ForEach(m.running) { u in line(u.path.hasSuffix(".app") ? u.path : "", "gearshape", u.name, u.lock != "" ? u.lock.prefix(1).uppercased() + u.lock.dropFirst() : u.window ? "" : "In the background", Say.ram(u.memory)) { if u.lock == "" { Button(u.window ? "Close" : "End") { m.askClose(u) }.buttonStyle(Soft()).accessibilityLabel("\(u.window ? "Close" : "End") \(u.name)") } } }
                } }
                VStack(spacing: 12) {
                    if m.toWeek { week } // came here from its tile on Home, so it is on top
                    Card { VStack(alignment: .leading, spacing: 10) { top("Processor", "\(Int(m.cpu))% busy", m.cpu, m.cpu >= 85 ? 1 : 0); ForEach(m.running.filter { $0.cpu >= 0.5 }.sorted { $0.cpu > $1.cpu }) { u in line(u.path.hasSuffix(".app") ? u.path : "", "gearshape", u.name, "", "\(Int(u.cpu.rounded()))%") { EmptyView() } } } }
                    Card { HStack { Words(title: "Heat", note: "macOS doesn't show the fan speed or temperature", size: 16); Text(m.heat.text).foregroundColor(C.level(m.heat.level)) } }
                    if let b = m.battery { Card { VStack(alignment: .leading, spacing: 10) { top("Battery", "\(b.health)% health", Double(b.health), Probe.batteryLevel(b)); Text("\(Say.count(b.cycles, "charge cycle", "charge cycles")), \(b.charge)% charged\(b.charging ? ", charging" : "")").font(C.font(12)).foregroundColor(C.soft); months } } }
                    Card { VStack(alignment: .leading, spacing: 10) { let d = Probe.disk(); top("Storage", "\(Say.size(d.free)) free", m.disk, m.diskLevel); Button("See what can go") { m.openStorage() }.buttonStyle(Soft()) } }
                    Button("Open Activity Monitor") { NSWorkspace.shared.open(URL(fileURLWithPath: "/System/Applications/Utilities/Activity Monitor.app")) }.buttonStyle(Soft()).frame(maxWidth: .infinity, alignment: .leading)
                    if !m.toWeek { week }
                }
            }
        }.onReceive(clock) { _ in if m.ask == nil { m.readHealth() } }.onDisappear { m.toWeek = false }
    }
    @ViewBuilder private var months: some View {
        let l = BatteryLog.all().sorted { $0.key > $1.key }
        if let new = l.first, let old = l.last {
            Text("Month by month").font(C.font(12)).foregroundColor(C.soft)
            ForEach(l.prefix(24), id: \.key) { x in HStack(spacing: 10) { Text(BatteryLog.name(x.key)).frame(width: 76 * C.k, alignment: .leading); Progress(percent: Double(x.value)); Text("\(x.value)%").frame(width: 44 * C.k, alignment: .trailing) }.font(C.font(12)).accessibilityElement(children: .combine) }
            Text(l.count == 1 ? "One line a month, to see if it gets weaker" : new.value < old.value ? "Down \(old.value - new.value) since \(BatteryLog.name(old.key))." : "No drop since \(BatteryLog.name(old.key)).").font(C.font(12)).foregroundColor(C.soft)
        }
    }
    private var week: some View {
        let looks = RamLog.looks(), l = RamLog.week(looks), most = Double(l.first?.average ?? 1), on = Job.ram.on
        return Card { VStack(alignment: .leading, spacing: 10) {
            HStack { Text("RAM this week").font(C.font(16)); Spacer(); Toggle("", isOn: Binding(get: { on }, set: { _ in m.askWeek() })).toggleStyle(Switch()).accessibilityLabel("Note RAM use this week") }
            Text(l.isEmpty ? (on ? "The first numbers come in a moment." : "Turn this on to see which apps use the most RAM over a week.") : "Average while running. \(Say.count(looks.count, "look", "looks")) since \(Say.date(looks[0].when)), \(Say.time(looks[0].when)).").font(C.font(12)).foregroundColor(C.soft)
            ForEach(l) { u in VStack(spacing: 4) { line(u.path.hasSuffix(".app") ? u.path : "", "gearshape", u.name, "Up to \(Say.ram(u.most))" + (looks.count > 1 ? ", running in \(u.times) of \(looks.count) looks" : ""), Say.ram(u.average)) { EmptyView() }; Progress(percent: 100 * Double(u.average) / max(1, most)) } }
        } }
    }
    private func top(_ n: String, _ v: String, _ p: Double, _ l: Int) -> some View { VStack(spacing: 8) { HStack { Text(n).font(C.font(16)); Spacer(); Text(v) }; Progress(percent: p, level: l) } }
    private func line<V: View>(_ app: String, _ sign: String, _ n: String, _ note: String, _ v: String, @ViewBuilder _ b: () -> V) -> some View { HStack(spacing: 10) { Pic(app: app, sign: sign, size: 24); Words(title: n, note: note); Text(v).lineLimit(1).fixedSize(); b() }.frame(minHeight: 32) }
}

struct HistoryPage: View {
    @EnvironmentObject var m: Model
    var body: some View {
        Paper(title: "History", note: "What Broom removed and changed. Only kept on this Mac", right: { if !m.past.isEmpty { Button("Clear history") { m.ask = Ask(title: "Clear the history?", text: "The list goes. It changes nothing else.", yes: "Clear") { History.clear(); m.past = [] } }.buttonStyle(Soft()) } }) {
            if m.past.isEmpty { Row(sign: "clock.arrow.circlepath", title: "Nothing yet", note: "What you remove or clean shows up here") }
            ForEach(m.past) { p in Row(sign: p.symbol, title: p.title, note: p.note) { Text("\(Say.date(p.when)), \(Say.time(p.when))").font(C.font(12)).foregroundColor(C.soft) } }
        }
    }
}

// ---- This Mac, Account, Settings, About

struct MacPage: View {
    @EnvironmentObject var m: Model; @State private var serial = ""
    var body: some View {
        Paper(title: "This Mac", note: "Read from macOS each time you open this page") {
            Card(hero: true, pad: 20) { HStack(spacing: 18) { Sign(name: m.hasBattery ? "laptopcomputer" : "desktopcomputer", size: 40).foregroundColor(C.accent); Words(title: Probe.macName(), note: "\(Probe.model())\n\(Probe.system())", size: 20) } }
            ForEach(Probe.facts(), id: \.name) { f in Row(sign: f.symbol, title: f.name, note: f.value) }
            Row(sign: "number", title: "Serial number", note: serial == "" ? "Hidden. Only share it with Apple or a repair shop" : serial) { Button(serial == "" ? "Show" : "Hide") { serial = serial == "" ? Probe.serial() : "" }.buttonStyle(Soft()).accessibilityLabel(serial == "" ? "Show the serial number" : "Hide the serial number") }
        }
    }
}

struct AccountPage: View {
    @EnvironmentObject var m: Model
    var body: some View {
        let a = Probe.account()
        Paper(title: "Account", note: "Your account on this Mac. Broom has no account of its own") {
            Card(hero: true, pad: 20) { HStack(spacing: 18) { Group { if let p = a.picture { Image(nsImage: p).resizable().scaledToFill() } else { Sign(name: "person", size: 34).foregroundColor(C.accent) } }.frame(width: 64, height: 64).clipShape(Circle()).overlay(Circle().stroke(C.bar, lineWidth: 3)).accessibilityHidden(true); Words(title: a.name, note: a.login, size: 20) } }
            Row(sign: "key", title: a.admin ? "Administrator" : "Standard account", note: a.admin ? "You can install and remove apps for everyone" : "macOS asks for an administrator for some steps")
            Row(sign: "gearshape", title: "Users & Groups", note: "Change your name, picture or password") { Button("Open") { m.settings("com.apple.Users-Groups-Settings.extension") }.buttonStyle(Soft()).accessibilityLabel("Open Users and Groups") }
        }
    }
}

struct SettingsPage: View {
    @EnvironmentObject var m: Model
    private func flip(_ key: String, _ or: Bool, _ sign: String, _ title: String, _ note: String) -> some View { Row(sign: sign, title: title, note: note) { Toggle("", isOn: Binding(get: { Prefs.on(key, or) }, set: { m.set(key, $0) })).toggleStyle(Switch()).accessibilityLabel(title) } }
    private func link(_ sign: String, _ title: String, _ note: String, _ act: @escaping () -> Void) -> some View { Row(sign: sign, title: title, note: note) { Button("Open") { act() }.buttonStyle(Soft()).accessibilityLabel("Open: \(title)") } }
    var body: some View {
        Paper(title: "Settings") {
            Head("Appearance"); StylePick(house: false) { if $0 { m.choose(house: true) } }.frame(maxWidth: 640).padding(.top, 4).padding(.bottom, 8)
            flip("light", false, "sun.max", "Light mode", ""); flip("animations", true, "wand.and.rays", "Animations", NSWorkspace.shared.accessibilityDisplayShouldReduceMotion ? "Off in macOS, so Broom keeps still too" : ""); flip("bigger", false, "textformat.size", "Bigger text", "Buttons grow too")
            Head("Notifications")
            Flip(sign: "checkmark", title: "When a long task is done", note: "If another window is in front", on: Prefs.on("tell", true)) { m.setTell($0) }
            Flip(sign: "bell", title: "Look once a day", note: "New apps, full storage, temporary files", on: Job.daily.on) { _ in m.askDaily() }
            link("app.badge", "macOS' notification settings", "If nothing appears, check here") { m.settings("com.apple.Notifications-Settings.extension") }
            Head("Cleaning"); Flip(sign: "calendar", title: "Weekly reminder", note: "Offers to clean when you open Broom", on: Weekly.cleaning.on) { m.setWeekly(.cleaning, $0) }
            Head("Safety"); Flip(sign: "calendar", title: "Weekly safety reminder", note: "Offers the safety check when you open Broom", on: Weekly.safety.on) { m.setWeekly(.safety, $0) }
            Head("Broom itself"); link("folder", "Broom's own files", "Settings and history, as plain files") { NSWorkspace.shared.open(URL(fileURLWithPath: Place.data)) }
            Head("More"); Row(sign: "keyboard", title: "Keyboard shortcuts", note: "⌘F to search, ⌘R to refresh, Esc to go back, ⌘, for these settings")
            Row(sign: "lock", title: "Your permission", note: "Given. See what Broom may read and change") { Button("See") { m.takeBack() }.buttonStyle(Soft()).accessibilityLabel("See or take back your permission") }
            link("checkmark.shield", "What macOS allows", "Your folders, and removing apps") { m.askMac(open: false) }
            link("info.circle", "About Broom", "") { m.go(.about) }
        }
    }
}

struct About: View {
    static var version: String { Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String ?? "?" }
    var body: some View {
        Paper(title: "About", back: true) {
            Card(hero: true, pad: 20) { HStack(spacing: 22) { CatFace().frame(width: 72, height: 72); Words(title: "Broom \(Self.version) for Mac", note: "A small broom for your Mac", size: 20) } }
            Card { HStack(spacing: 8) { Text("Developed by Markus with love").font(C.font(16)); Image(systemName: "heart.fill").foregroundColor(C.accent) } }
            Head("What you can count on")
            Row(sign: "text.bubble", title: "Broom always asks first"); Row(sign: "lock", title: "Broom sends nothing about you", note: "No ads, no tracking, no passwords read"); Row(sign: "trash", title: "Your own files go to the Trash", note: "Temporary files and caches are deleted right away")
            Head("New in this version")
            Row(sign: "chart.bar", title: "Storage in one bar", note: "See what fills this Mac, and click a kind of file to look through it"); Row(sign: "power", title: "Startup in groups", note: "Helpers that do the same thing have one switch, and Broom says what happens if you turn it off"); Row(sign: "checkmark.shield", title: "Safety in cards", note: "What needs a look comes first, and one check looks at everything")
            Row(sign: "pawprint", title: "The cat in House is alive", note: "It rests, sleeps, looks around, cleans and is happy, in every room"); Row(sign: "house", title: "House is easier to read", note: "One bright button, one search, and it names what needs a look")
            Head("Thanks"); Row(sign: "textformat", title: "Quicksand", note: "The letters, by Andrew Paglinawan. SIL Open Font License 1.1"); Row(sign: "textformat", title: "Caprasimo", note: "The titles in the style House, by the Caprasimo Project Authors. SIL Open Font License 1.1")
        }
    }
}
