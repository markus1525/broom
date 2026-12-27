// The style House: every room of a house is a part of the Mac. A light is on where something needs the user, and the cat cleans.
// Only the look is here. What Broom knows and does is in Model, the same for both styles. The drawings use the same path strings as House.cs for Windows.
import SwiftUI

enum Room: Int, CaseIterable, Identifiable {
    case storage, startup, apps, health, safety
    var id: Int { rawValue }
    var name: String { ["Storage", "Startup", "Apps", "Health", "Safety"][rawValue] }
    var page: Page { [.storage, .startup, .apps, .health, .safety][rawValue] }
    var d: String { ["M44 222L84 108L340 28L596 108L636 222Z", "M40 242H300V400H40Z", "M310 242H640V400H310Z", "M40 410H380V576H40Z", "M390 410H640V576H390Z"][rawValue] }
    var cat: CGPoint { [CGPoint(x: 338, y: 222), CGPoint(x: 206, y: 400), CGPoint(x: 612, y: 400), CGPoint(x: 196, y: 576), CGPoint(x: 538, y: 576)][rawValue] }
    var words: CGPoint { [CGPoint(x: 340, y: 44), CGPoint(x: 56, y: 252), CGPoint(x: 326, y: 252), CGPoint(x: 56, y: 420), CGPoint(x: 406, y: 420)][rawValue] }
}

enum H { // the colours of the drawings. The same in light and dark, but for the sky and the walls
    static let ink = Color(0x171B47), cream = Color(0xFFF3D6), violet = Color(0xB79CFF), coral = Color(0xFF8A80), plum = Color(0x5B4BB8)
    static var sky: Color { Color(C.light ? 0xA9D3F2 : 0x141A4B) }; static var wall: Color { Color(C.light ? 0x171B47 : 0x3A4794) }; static var earth: Color { Color(C.light ? 0x6FA58A : 0x0C103A) }
    static var calm: Color { Color(C.light ? 0x5C62A8 : 0x262F72) }; static var shape: Color { Color(C.light ? 0x7E84C6 : 0x3D4794) }; static var onEarth: Color { C.light ? ink : Color(0xC6C3DC) }
    static func mix(_ a: Color, _ b: Color, _ k: Double) -> Color {
        let x = NSColor(a).usingColorSpace(.sRGB)!, y = NSColor(b).usingColorSpace(.sRGB)!, k = min(1, max(0, k)); func m(_ p: CGFloat, _ q: CGFloat) -> Double { Double(p) * (1 - k) + Double(q) * k }
        return Color(.sRGB, red: m(x.redComponent, y.redComponent), green: m(x.greenComponent, y.greenComponent), blue: m(x.blueComponent, y.blueComponent))
    }
}

// The short language of SVG and WPF for shapes, without arcs: M L H V C Z, small letters count from where the pen is.
enum Pen {
    private static var made: [String: Path] = [:]
    static func path(_ d: String) -> Path {
        if let p = made[d] { return p }; var p = Path(), at = CGPoint.zero, from = CGPoint.zero, n: [CGFloat] = [], cmd: Character = " ", word = ""
        func done() {
            let s = cmd.isLowercase, o = s ? at : .zero; func pt(_ i: Int) -> CGPoint { CGPoint(x: o.x + n[i], y: o.y + n[i + 1]) }
            switch cmd.uppercased() {
            case "M": at = pt(0); from = at; p.move(to: at); for i in stride(from: 2, to: n.count, by: 2) { let q = s ? CGPoint(x: at.x + n[i], y: at.y + n[i + 1]) : pt(i); at = q; p.addLine(to: q) }
            case "L": for i in stride(from: 0, to: n.count, by: 2) { at = s ? CGPoint(x: at.x + n[i], y: at.y + n[i + 1]) : pt(i); p.addLine(to: at) }
            case "H": at.x = o.x + n[0]; p.addLine(to: at); case "V": at.y = o.y + n[0]; p.addLine(to: at)
            case "C": for i in stride(from: 0, to: n.count, by: 6) { let b = s ? at : .zero; func q(_ j: Int) -> CGPoint { CGPoint(x: b.x + n[i + j], y: b.y + n[i + j + 1]) }; p.addCurve(to: q(4), control1: q(0), control2: q(2)); at = q(4) }
            case "Z": p.closeSubpath(); at = from
            default: break }
            n = []
        }
        func number() { if let v = Double(word) { n.append(v) }; word = "" }
        for c in d { if c.isLetter { number(); done(); cmd = c } else if c == " " || c == "," { number() } else if c == "-" && word != "" { number(); word = "-" } else { word.append(c) } }
        number(); done(); made[d] = p; return p
    }
    static let star = "M0-51L14-14L51 0L14 14L0 51L-14 14L-51 0L-14-14Z"
}

extension GraphicsContext {
    func box(_ x: CGFloat, _ y: CGFloat, _ w: CGFloat, _ h: CGFloat, _ f: Color, _ r: CGFloat = 0) { fill(Path(roundedRect: CGRect(x: x, y: y, width: max(0, w), height: max(0, h)), cornerRadius: min(r, w / 2, h / 2)), with: .color(f)) }
    func dot(_ x: CGFloat, _ y: CGFloat, _ r: CGFloat, _ f: Color) { fill(Path(ellipseIn: CGRect(x: x - r, y: y - r, width: 2 * r, height: 2 * r)), with: .color(f)) }
    func shape(_ d: String, _ f: Color) { fill(Pen.path(d), with: .color(f)) }
    func line(_ d: String, _ f: Color, _ w: CGFloat) { stroke(Pen.path(d), with: .color(f), style: StrokeStyle(lineWidth: w, lineCap: .round, lineJoin: .round)) }
    func star(_ x: CGFloat, _ y: CGFloat, _ r: CGFloat, _ f: Color, edge: Color? = nil) { guard r > 0.3 else { return }; var c = self; c.translateBy(x: x, y: y); c.scaleBy(x: r / 51, y: r / 51); if let e = edge { c.stroke(Pen.path(Pen.star), with: .color(e), style: StrokeStyle(lineWidth: min(5, r * 0.4) * 51 / r, lineJoin: .round)) }; c.shape(Pen.star, f) }
    // The dust: as many stars as there are old files. k goes from 0, clean, to 1.
    func dust(_ x: CGFloat, _ y: CGFloat, _ k: Double) { if k > 0.01 { for (a, b, r) in [(0.0, -10.0, 13.0), (24, -18, 17), (50, -11, 14), (70, -6, 8), (12, -32, 9), (36, -40, 9), (88, -5, 6)] { star(x + a * sqrt(k), y + b * sqrt(k), r * 1.3 * sqrt(k), H.ink, edge: H.cream.opacity(0.55)) } } }
    // The cat of the logo, sitting. x and y are where it sits.
    func cat(_ x: CGFloat, _ y: CGFloat, broom: Double? = nil, shut: Bool = false) {
        var c = self; c.translateBy(x: x, y: y); c.line("M-22-6c-24 4-34-8-28-26", H.cream, 10); c.shape("M-30 0c-2-42 8-62 30-62c22 0 32 20 30 62Z", H.cream)
        var f = c; f.translateBy(x: -512 * 0.17, y: -48 - 752 * 0.17); f.scaleBy(x: 0.17, y: 0.17); f.shape("M348 306L478 409H546L675 306L700 505C718 640 640 752 512 752C384 752 306 640 323 505Z", H.cream)
        for e in [430.0, 593] { if shut { f.line("M\(e - 42) 548c20 42 64 42 84 0", H.ink, 15) } else { f.fill(Path(ellipseIn: CGRect(x: e - 39, y: 511, width: 78, height: 104)), with: .color(H.ink)) } }; f.shape("M486 632H538L512 667Z", H.coral)
        guard let swing = broom else { return }
        var b = c; b.translateBy(x: 18, y: -44); b.rotate(by: .degrees(swing)); b.translateBy(x: -18, y: 44); b.line("M14-62L52-24", H.ink, 5); b.translateBy(x: 52, y: -25); b.rotate(by: .degrees(-42)); b.box(-12, 0, 24, 8, H.ink, 3); b.shape("M-11 8H11L19 34H-19Z", H.coral); b.line("M-6 13L-9 32M0 13V32M6 13L9 32", H.ink, 1.6)
    }
}

struct Cat: View { var body: some View { Canvas { c, s in c.scaleBy(x: s.width / 110, y: s.height / 152); c.cat(68, 150) }.accessibilityHidden(true) } }

// ---- things to press in a picture: a border follows the pointer, and a small note says what it is and what a press does

struct Tip: Equatable { let name: String, value: String, does: String }
struct TipKey: PreferenceKey { static var defaultValue: [(tip: Tip, at: Anchor<CGRect>, over: Bool)] = []; static func reduce(value: inout [(tip: Tip, at: Anchor<CGRect>, over: Bool)], nextValue: () -> [(tip: Tip, at: Anchor<CGRect>, over: Bool)]) { value += nextValue() } }

// The border. Under the pointer: thin. Chosen: thick. With the keyboard: two lines.
struct Edge<S: Shape>: View {
    let shape: S, over: Bool, chosen: Bool, keys: Bool; var color: Color? = nil // without a colour it has a light and a dark line, to be seen on every wall
    private func line(_ w: CGFloat) -> some View { ZStack { if color == nil { shape.stroke(H.ink, style: StrokeStyle(lineWidth: w + 3.5, lineJoin: .round)) }; shape.stroke(color ?? H.cream, style: StrokeStyle(lineWidth: w, lineJoin: .round)) } }
    var body: some View { ZStack {
        if keys { shape.stroke(C.light ? H.ink : H.cream, style: StrokeStyle(lineWidth: 9, lineJoin: .round)); shape.stroke(C.light ? H.cream : H.ink, style: StrokeStyle(lineWidth: 5, lineJoin: .round)); shape.stroke(C.light ? H.ink : H.cream, style: StrokeStyle(lineWidth: 1.5, lineJoin: .round)) }
        else if chosen { line(4.5) } else if over { line(2) }
    }.allowsHitTesting(false) }
}

// Return and Space press the thing that the keyboard is on. See App.swift
enum Keys { static var press: (() -> Void)?, on: UUID? }

struct Thing<S: Shape, V: View>: View {
    let tip: Tip, shape: S, chosen: Bool, edge: Color?, act: (() -> Void)?, inside: V // without an act it only tells what it is
    init(_ tip: Tip, _ shape: S, chosen: Bool = false, edge: Color? = nil, act: (() -> Void)? = nil, @ViewBuilder inside: () -> V) { self.tip = tip; self.shape = shape; self.chosen = chosen; self.edge = edge; self.act = act; self.inside = inside() }
    @State private var over = false; @State private var wait = false; @FocusState private var here: Bool; @State private var id = UUID()
    var body: some View {
        Button { act?() } label: { inside.contentShape(shape) }.buttonStyle(.plain).focusable().focused($here).modifier(NoRing()).overlay { Edge(shape: shape, over: over, chosen: chosen, keys: here, color: edge) }
            .onHover { over = $0; wait = false; if $0 { DispatchQueue.main.asyncAfter(deadline: .now() + 0.3) { wait = over } } }
            .onChange(of: here) { if $0 { Keys.press = act; Keys.on = id } else if Keys.on == id { Keys.press = nil } }.onDisappear { if Keys.on == id { Keys.press = nil } }
            .anchorPreference(key: TipKey.self, value: .bounds) { (over && wait) || (here && !over) ? [(tip, $0, over)] : [] }
            .accessibilityElement(children: .ignore).accessibilityLabel(tip.name).accessibilityValue(tip.value).accessibilityHint(tip.does).accessibilityAddTraits(act == nil ? [] : chosen ? [.isButton, .isSelected] : .isButton).accessibilityAction { act?() }
    }
}
struct NoRing: ViewModifier { func body(content: Content) -> some View { if #available(macOS 14, *) { content.focusEffectDisabled() } else { content } } }

// The note next to the thing: under it, else above it, else inside at the bottom. Never outside the window.
struct TipLayer: View {
    let list: [(tip: Tip, at: Anchor<CGRect>, over: Bool)]; @State private var size = CGSize(width: 200, height: 60)
    var body: some View {
        GeometryReader { g in
            if let t = list.first(where: \.over) ?? list.first {
                let r = g[t.at], w = size.width, h = size.height, x = min(g.size.width - w - 8, max(8, r.midX - w / 2)), below = r.maxY + 10 + h < g.size.height - 6, above = r.minY - 10 - h > 6
                let side = !below && !above, y = below ? r.maxY + 10 : above ? r.minY - 10 - h : r.maxY - h - 12
                VStack(alignment: .leading, spacing: 2) { HStack(spacing: 8) { Text(t.tip.name).fontWeight(.semibold); if t.tip.value != "" { Text(t.tip.value) } }; if t.tip.does != "" { Text(t.tip.does).foregroundColor(C.light ? H.cream.opacity(0.85) : H.ink.opacity(0.8)) } }
                    .font(.system(size: 12.5 * C.k)).foregroundColor(C.light ? H.cream : H.ink).fixedSize().padding(.horizontal, 11).padding(.vertical, 8).background(RoundedRectangle(cornerRadius: 7).fill(C.light ? H.ink : H.cream)).overlay(RoundedRectangle(cornerRadius: 7).stroke(C.light ? H.cream : H.ink, lineWidth: 1.5))
                    .background(GeometryReader { s in Color.clear.onAppear { size = s.size }.onChange(of: s.size) { size = $0 } }).offset(x: side ? min(g.size.width - w - 8, r.midX - w / 2) : x, y: y).transition(.opacity)
            }
        }.allowsHitTesting(false).accessibilityHidden(true)
    }
}

// ---- the window

struct HouseMain: View {
    @EnvironmentObject var m: Model
    // Diary and Settings use the whole width. Every room has its picture at the left and its panel at the right.
    private var wide: Bool { switch m.page { case .history, .notices, .settings, .mac, .account, .about: return true; default: return false } }
    private var stage: String { switch m.page { case .home: return "home"; case .use: return "use"; case .storage, .files: return "storage"; case .list: return m.tool == nil ? "apps" : "storage"; case .apps, .updates: return "apps"; case .startup: return "startup"; case .health, .check, .problem: return "health"; case .safety, .browsers: return "safety"; default: return "wide" } }
    var body: some View {
        VStack(spacing: 0) {
            Bar().zIndex(1) // above the pages: the window lets them reach under its toolbar
            HStack(spacing: 0) {
                VStack(spacing: 0) {
                    Group { switch stage { case "home": HomeStage(); case "storage": Attic(); case "use": UseStage(); case "startup": StartStage(); case "apps": AppStage(); case "health": HealthStage(); case "safety": SafeStage()
                        default: if m.page == .history || m.page == .notices { Diary() } else { Choices() } } }.id(stage).transition(.opacity).frame(maxWidth: .infinity, maxHeight: .infinity).clipped()
                    if !wide || m.said != "" || m.busy != "" { Ground(wide: wide) }
                }
                if !wide { Rectangle().fill(C.rule).frame(width: 1); panel.frame(width: (stage == "home" ? 310 : 348) * (C.bigger ? 1.08 : 1)).frame(maxHeight: .infinity).background(C.panel) }
            }
        }.overlay(alignment: .topTrailing) { if m.find != "" { Hits() } }.overlayPreferenceValue(TipKey.self) { TipLayer(list: $0) }.background(C.panel)
    }
    @ViewBuilder private var panel: some View {
        switch m.page {
        case .home: HomePanel(); case .files(let n): FilePanel(name: n); case .storage: StoragePanel(); case .use: UsePanel(); case .list: ListPanel(); case .updates: UpdatePanel(); case .apps: AppPanel()
        case .startup: StartPanel(); case .problem(let p): PartPanel(part: p); case .health, .check: HealthPanel(); case .browsers: BrowserPanel(); default: SafePanel() }
    }
}

struct Bar: View {
    @EnvironmentObject var m: Model
    private var title: (String, String) {
        func room(_ r: Room) -> (String, String) { (r.name, m.state(r).line) }
        switch m.page {
        case .storage, .use, .list, .files: return m.page == .list && m.tool == nil ? room(.apps) : ("Storage", "\(Say.size(Probe.disk().free)) free"); case .startup: return room(.startup); case .apps, .updates: return room(.apps); case .health, .check, .problem: return room(.health); case .safety, .browsers: return room(.safety)
        case .history, .notices: return ("Diary", "What Broom did and noticed"); case .settings, .mac, .account, .about: return ("Settings", "")
        default: return ("Broom", m.checked.map { "Checked \(Calendar.current.isDateInToday($0) ? "today at \(Say.time($0))" : "on \(Say.date($0))")" } ?? "Not checked yet") }
    }
    private func icon(_ sign: String, _ name: String, _ does: String, _ on: Bool, _ act: @escaping () -> Void) -> some View { Thing(Tip(name: name, value: "", does: does), RoundedRectangle(cornerRadius: 7), chosen: on, edge: C.cream, act: act) { Image(systemName: sign).font(.system(size: 15)).foregroundColor(C.cream).frame(width: 32, height: 30) } }
    var body: some View {
        HStack(spacing: 10) {
            if m.page != .home { icon("chevron.left", "Back", m.page.up == .home ? "To the house" : "One step back", false) { m.go(m.page.up) } }
            VStack(alignment: .leading, spacing: 0) { Text(title.0).font(.system(size: 14 * C.k, weight: .bold)).accessibilityAddTraits(.isHeader); if title.1 != "" { Text(title.1).font(C.font(12)).foregroundColor(C.soft) } }.lineLimit(1).transaction { $0.animation = nil }; Spacer(minLength: 8)
            Button("Check everything") { m.askAll() }.buttonStyle(Soft()).disabled(m.busy != "")
            Finder1()
            icon("book.closed", "Diary", "What Broom did and noticed", m.page == .history || m.page == .notices) { m.go(m.unread > 0 ? .notices : .history) }.overlay(alignment: .topTrailing) { if m.unread > 0 { Circle().fill(H.coral).frame(width: 9, height: 9).offset(x: -3, y: 3).accessibilityLabel("\(m.unread) new") } }
            icon("slider.horizontal.3", "Settings", "Style, reminders, this Mac", [.settings, .mac, .account, .about].contains(m.page)) { m.go(.settings) }
        }.padding(.leading, 92).padding(.trailing, 14).frame(height: 52).background(C.panel).overlay(alignment: .bottom) { Rectangle().fill(C.rule).frame(height: 1) }
    }
}

struct Finder1: View { // the search in the bar
    @EnvironmentObject var m: Model; @FocusState private var here: Bool
    var body: some View {
        HStack(spacing: 7) { Image(systemName: "magnifyingglass").foregroundColor(C.soft); TextField("", text: $m.find, prompt: Text("Find a tool or an app").foregroundColor(C.soft)).textFieldStyle(.plain).focused($here).onSubmit { m.found.first?.go() }.accessibilityLabel("Find a tool or an app"); if m.find != "" { Button { m.find = "" } label: { Image(systemName: "xmark") }.buttonStyle(.plain).accessibilityLabel("Clear") } }
            .font(C.font(14)).padding(.horizontal, 9).frame(width: 186 * (C.bigger ? 1.1 : 1), height: 30).background(RoundedRectangle(cornerRadius: 7).fill(C.track)).overlay(RoundedRectangle(cornerRadius: 7).stroke(here ? C.cream : C.line, lineWidth: here ? 2 : 1)).onChange(of: m.wantsFind) { _ in here = true }
    }
}

struct Hits: View { // what the search found, under its field
    @EnvironmentObject var m: Model
    var body: some View {
        let f = m.found
        ScrollView { VStack(spacing: 2) {
            if f.isEmpty { Text("Nothing found. Try another word, such as “slow”, “photos” or “battery”.").foregroundColor(C.soft).padding(10).frame(maxWidth: .infinity, alignment: .leading) }
            ForEach(f.prefix(12)) { s in Press(act: s.go) { HStack(spacing: 11) { Pic(app: s.app, sign: s.sign, size: 24); Words(title: s.name, note: s.about) }.padding(.horizontal, 9).padding(.vertical, 6) } }
        }.padding(6) }.frame(width: 320, height: min(420, CGFloat(max(1, min(12, f.count))) * 50 * C.k + 14)).background(RoundedRectangle(cornerRadius: 10).fill(C.panel)).overlay(RoundedRectangle(cornerRadius: 10).stroke(C.line, lineWidth: 1.5)).padding(.top, 50).padding(.trailing, 60)
    }
}

struct Press<V: View>: View { // a line in a panel that can be pressed
    var chosen = false; let act: () -> Void; @ViewBuilder let inside: () -> V; @State private var over = false
    var body: some View { Button(action: act) { inside().frame(maxWidth: .infinity, alignment: .leading).contentShape(Rectangle()) }.buttonStyle(.plain).background(RoundedRectangle(cornerRadius: 7).fill(chosen ? C.panelHi : .clear)).overlay { Edge(shape: RoundedRectangle(cornerRadius: 7), over: over, chosen: chosen, keys: false, color: C.cream) }.onHover { over = $0 } }
}

// The ground under the house: what just happened, and the way back.
struct Ground: View {
    @EnvironmentObject var m: Model; let wide: Bool
    private var hint: String {
        switch m.page {
        case .home: return Room.allCases.contains { m.state($0).lit } ? "A light is on where something needs you." : m.checked == nil ? "Broom hasn't looked yet. “Check everything” is a good start." : "All lights are off. Nothing needs you now."
        case .storage, .files, .list: return m.tool == nil && m.page == .list ? "" : m.boxes.isEmpty ? "Click a box to look inside. Nothing goes without your yes." : "A bigger box takes more space. Click one to see what's inside."
        case .use: return "Everything on this Mac, each in its real size."; case .startup: return "Click a block to put it to sleep, or to wake it up."; case .apps, .updates: return "A bigger picture takes more space. Click an app to see more."
        case .health, .check, .problem: return "Click a part to see how it's doing."; case .safety, .browsers: return "Broom looks when you ask. macOS itself keeps watch all the time."; default: return "" }
    }
    var body: some View {
        HStack(spacing: 12) {
            if wide && m.busy != "" { Text(m.percent < 1 ? "\(m.busy)…" : "\(m.busy)… \(Int(m.percent))%"); Progress(percent: m.percent).frame(maxWidth: 260); Button("Stop") { m.stop() }.buttonStyle(Soft()) }
            else { Text(m.said != "" ? m.said : hint).fixedSize(horizontal: false, vertical: true).textSelection(.enabled); if let u = m.undo { Button("Undo") { m.turn(u, u.on, undoing: true) }.buttonStyle(Soft()) } else if !m.nap.isEmpty { Button("Undo") { m.turnAll(m.nap, true) }.buttonStyle(Soft()) } }
        }.font(C.font(14)).foregroundColor(H.onEarth).padding(.horizontal, 24).padding(.vertical, 8).frame(maxWidth: .infinity, minHeight: 52).background(wide ? AnyView(C.panel) : AnyView(H.earth))
    }
}

// ---- the house

struct Dream: VectorArithmetic { // the numbers of the picture that move
    var v: [Double]; static var zero = Dream(v: [])
    private static func both(_ a: Dream, _ b: Dream, _ f: (Double, Double) -> Double) -> Dream { Dream(v: (0..<max(a.v.count, b.v.count)).map { f($0 < a.v.count ? a.v[$0] : 0, $0 < b.v.count ? b.v[$0] : 0) }) }
    static func + (a: Dream, b: Dream) -> Dream { both(a, b, +) }; static func - (a: Dream, b: Dream) -> Dream { both(a, b, -) }
    mutating func scale(by k: Double) { v = v.map { $0 * k } }; var magnitudeSquared: Double { v.reduce(0) { $0 + $1 * $1 } }
}

struct HouseArt: View, Animatable {
    var d: Dream // five lights, dust, window, how the cat hops, cat x, cat y, then for each block: asleep, and dim
    let blocks: Int, sweeps: Bool
    var animatableData: Dream { get { d } set { d = newValue } }
    init(lights: [Bool], dust: Double, window: Bool, hop: Int, cat: CGPoint, blocks: [(asleep: Bool, dim: Bool)], sweeps: Bool) {
        d = Dream(v: lights.map { $0 ? 1 : 0 } + [dust, window ? 1 : 0, Double(hop), cat.x, cat.y] + (0..<5).flatMap { i in i < blocks.count ? [blocks[i].asleep ? 1.0 : 0, blocks[i].dim ? 1 : 0] : [0, 0] }); self.blocks = min(5, blocks.count); self.sweeps = sweeps
    }
    var body: some View { TimelineView(.animation(minimumInterval: 1 / 30, paused: !sweeps || !C.moves)) { t in Canvas { c, s in draw(&c, s, sweeps && C.moves ? t.date.timeIntervalSinceReferenceDate : 0) } }.accessibilityHidden(true) }

    static func fit(_ s: CGSize) -> (k: CGFloat, x: CGFloat, y: CGFloat) { let k = min(s.width / 690, s.height / 636, 1.7); return (k, (s.width - 690 * k) / 2, s.height - 636 * k) }

    private func draw(_ c: inout GraphicsContext, _ s: CGSize, _ now: Double) {
        let f = Self.fit(s), v = d.v, w = s.width / f.k; c.fill(Path(CGRect(origin: .zero, size: s)), with: .color(H.sky)); c.translateBy(x: f.x, y: f.y); c.scaleBy(x: f.k, y: f.k)
        let right = 690 + (w - 690) / 2, left = -(w - 690) / 2, top = -f.y / f.k; c.dot(right - 54, top + 52, 24, C.light ? .white : H.violet); if !C.light { for (x, y, r) in [(70.0, 60.0, 9.0), (170, 28, 6), (560, 30, 6)] { c.star(left + x, top + y, r, H.violet) } }
        c.translateBy(x: 5, y: 54); let wall = H.wall, off = H.shape; func fill(_ r: Room) -> Color { H.mix(H.calm, H.violet, v[r.rawValue]) }
        c.box(120, 18, 34, 74, wall); c.shape("M10 232L62 92L340 4L618 92L670 232Z", wall); c.box(30, 230, 620, 354, wall); for r in Room.allCases { c.shape(r.d, fill(r)) }
        // storage
        for (i, b) in [(104.0, 176.0, 62.0, 46.0), (172, 162, 50, 60), (176, 122, 40, 40), (228, 184, 54, 38)].enumerated() { c.box(b.0, b.1, b.2, b.3, i % 2 == 1 ? H.ink : H.plum); c.box(b.0 + b.2 / 2 - 5, b.1, 10, b.3 / 3, i % 2 == 1 ? H.plum : H.ink) }
        c.dot(560, 150, 26, H.sky); c.line("M560 124V176M534 150H586", H.cream, 4); c.dust(398, 222, v[5]); c.box(40, 222, 600, 10, wall)
        if sweeps && now > 0 { for i in 0..<9 { let u = (now * 1.7 + Double(i) / 9).truncatingRemainder(dividingBy: 1); c.star(408 + (34 + Double(i % 4) * 17) * u, 214 - (46 + Double(i % 3) * 22) * u * (1.7 - u), Double(3 + i % 3 * 2) * (1 - u), H.ink) } }
        // startup: a clock, and one block for each helper. Asleep, it lies down
        c.box(238, 346, 58, 7, H.ink); c.box(242, 353, 7, 47, H.ink); c.box(285, 353, 7, 47, H.ink); c.dot(267, 322, 23, H.ink); c.dot(267, 322, 18, H.cream); c.line("M267 311V322L275 327", H.ink, 4); c.line("M249 303L256 297M285 303L278 297", H.coral, 7)
        for i in 0..<blocks { let n = v[10 + i * 2], dim = v[11 + i * 2], x = 52 + Double(i) * 34; c.box(x, 372 + 14 * n - 18 * sin(.pi * n), 28, 28 - 14 * n, H.mix([H.coral, H.cream, H.plum][i % 3], off, max(n * 0.75, dim)), 7) }
        // apps: a shelf
        for (x, h) in [(0.0, 30.0), (36, 42), (84, 34), (120, 24), (152, 38), (200, 28), (234, 42)] { let l = (h * 7).truncatingRemainder(dividingBy: 20) + 22; c.box(332 + x, 350 - h, 28, h, off, 5); c.box(332 + x, 400 - l, 28, l, off, 5) }; c.box(324, 350, 276, 5, H.ink)
        // health: a stove
        c.box(290, 410, 14, 62, off); c.box(252, 470, 90, 98, off, 7); c.box(268, 496, 58, 44, H.ink, 5); c.shape("M297 502c12 12 14 32 0 36c-14-4-12-20 0-36Z", H.coral); c.box(260, 568, 9, 8, off); c.box(325, 568, 9, 8, off)
        // safety: a window, open while there's a weak spot
        let o = v[6]; c.box(420, 490, 62, 56, H.sky); c.line("M451 490V546", H.cream, 4); c.box(414, 546, 74, 6, H.cream); if o > 0.01 { c.shape("M420 490l\(-16 * o) \(12 * o)v\(56 - 4 * o)l\(16 * o) \(-7 * o)Z", H.cream) }; if o < 0.4 { c.line("M420 490H482V546H420ZM451 490V546", H.cream, 4); c.box(446, 512, 10, 14, H.coral, 2) }
        c.box(572, 462, 54, 114, H.ink); c.dot(582, 522, 4, H.coral)
        let p = v[7] - v[7].rounded(.down); c.cat(v[8], v[9] - 46 * sin(.pi * p), broom: sweeps ? (now > 0 ? sin(now * 9) * 13 : 0) : nil)
    }
}

struct RoomShape: Shape { let p: Path; func path(in r: CGRect) -> Path { p } }

struct HomeStage: View {
    @EnvironmentObject var m: Model; @State private var hop = 0; @State private var shown: Double?; private let clock = Timer.publish(every: 3, on: .main, in: .common).autoconnect()
    static func dust(_ bytes: Double) -> Double { bytes <= 0 ? 0 : max(0.12, min(1, bytes / 6e9)) }
    var body: some View {
        let at = m.visiting ?? m.room, s = Room.allCases.map(m.state), sweeps = !m.cleaning.isEmpty
        let slots = m.loose.map { _ in (asleep: false, dim: false) } + m.nap.map { _ in (asleep: true, dim: false) } + (m.starters ?? []).filter { x in x.on && x.lock == "" && m.kept.contains(x.label) }.map { _ in (asleep: false, dim: true) }
        GeometryReader { g in let f = HouseArt.fit(g.size)
            HouseArt(lights: s.map(\.lit), dust: Self.dust(m.dustLeft), window: m.state(.safety).lit, hop: hop, cat: at.cat, blocks: slots, sweeps: sweeps).animation(C.moves ? .easeInOut(duration: sweeps ? 1.4 : 0.45) : nil, value: Key(a: s.map(\.lit), b: sweeps ? m.cleaning.isEmpty ? 0 : Int(m.percent) : Int(m.dustLeft / 1e6), c: at.rawValue, d: slots.map { $0.asleep ? 2 : $0.dim ? 1 : 0 }))
            ForEach(Room.allCases) { r in let t = m.state(r), dark = t.lit, p = Pen.path(r.d).applying(CGAffineTransform(translationX: f.x + 5 * f.k, y: f.y + 54 * f.k).scaledBy(x: f.k, y: f.k)), b = p.boundingRect
                Thing(Tip(name: r.name, value: t.line, does: at == r && m.room == r ? "Click again to go in" : "Click to see more here"), RoomShape(p: p.offsetBy(dx: -b.minX, dy: -b.minY)), chosen: m.room == r && !sweeps) { if m.room == r && m.busy == "" { m.enter(r) } else { m.room = r } } inside: { Color.clear.frame(width: b.width, height: b.height) }.offset(x: b.minX, y: b.minY)
                VStack(alignment: r == .storage ? .center : .leading, spacing: 1) { Text(r.name).font(.custom("Caprasimo-Regular", fixedSize: 21 * max(0.9, f.k) * (C.bigger ? 1.1 : 1))); Text(t.line).font(.system(size: 13 * max(0.94, f.k) * (C.bigger ? 1.1 : 1))) }.lineLimit(1).fixedSize().foregroundColor(dark ? H.ink : H.cream)
                    .frame(width: r == .storage ? 300 * f.k : nil).offset(x: f.x + (r.words.x + 5 - (r == .storage ? 150 : 0)) * f.k, y: f.y + (r.words.y + 54) * f.k).allowsHitTesting(false).accessibilityHidden(true)
            }
        }.background(H.sky).onChange(of: at) { _ in hop += 1 }.onReceive(clock) { _ in m.now() }.onAppear { if m.starters == nil { m.readStartup() } }
    }
    private struct Key: Equatable { let a: [Bool], b: Int, c: Int, d: [Int] }
}

// ---- panels

// A title, a line, what there is to know, and at the bottom what can be done. While Broom works, its progress is there.
struct Panel<V: View, E: View>: View {
    @EnvironmentObject var m: Model; let title: String, note: String, inside: V, end: E
    init(_ title: String, _ note: String = "", @ViewBuilder inside: () -> V, @ViewBuilder end: () -> E) { self.title = title; self.note = note; self.inside = inside(); self.end = end() }
    var body: some View {
        VStack(alignment: .leading, spacing: 0) {
            VStack(alignment: .leading, spacing: 5) { Text(title).font(C.title(25)).lineLimit(2).minimumScaleFactor(0.7).accessibilityAddTraits(.isHeader); if note != "" { Text(note).foregroundColor(C.soft).fixedSize(horizontal: false, vertical: true) } }.padding(.horizontal, 18).padding(.top, 20).padding(.bottom, 12)
            ScrollView { VStack(alignment: .leading, spacing: 0) { inside }.frame(maxWidth: .infinity, alignment: .leading).padding(.horizontal, 18).padding(.vertical, 3) }
            VStack(spacing: 8) {
                if m.busy != "" { Text(m.percent < 1 ? "\(m.busy)…" : "\(m.busy)… \(Int(m.percent))%").font(C.font(12)).foregroundColor(C.soft).frame(maxWidth: .infinity, alignment: .leading); Progress(percent: m.percent); Button("Stop") { m.stop() }.buttonStyle(Wide()) } else { end }
            }.padding(.horizontal, 18).padding(.top, 12).padding(.bottom, 16)
        }.font(C.font(14)).foregroundColor(C.cream).transaction { $0.animation = nil } // words change at once
    }
}
struct Wide: ButtonStyle { // a button as wide as the panel
    var main = false; @Environment(\.isEnabled) var on; @State private var over = false
    func makeBody(configuration c: Configuration) -> some View {
        c.label.font(.system(size: 13.5 * C.k, weight: main ? .semibold : .medium)).lineLimit(1).minimumScaleFactor(0.8).padding(.horizontal, 10).frame(maxWidth: .infinity).frame(height: (main ? 38 : 32) * C.k).foregroundColor(main ? C.ink : C.cream).background(RoundedRectangle(cornerRadius: 7).fill(main ? C.main : C.panelHi))
            .overlay { if over && on { RoundedRectangle(cornerRadius: 7).inset(by: -2).stroke(C.cream, lineWidth: 2) } }.opacity(on ? (c.isPressed ? 0.75 : 1) : 0.45).contentShape(Rectangle()).onHover { over = $0 }
    }
}
struct Small: View { let text: String; init(_ t: String) { text = t }; var body: some View { Text(text).font(.system(size: 13 * C.k, weight: .semibold)).padding(.top, 16).padding(.bottom, 5).accessibilityAddTraits(.isHeader) } }
struct Fine: View { let text: String; init(_ t: String) { text = t }; var body: some View { Text(text).font(C.font(12)).foregroundColor(C.soft).fixedSize(horizontal: false, vertical: true).frame(maxWidth: .infinity, alignment: .leading) } }
struct Fact<R: View>: View { // one line in a panel
    let app: String, sign: String, name: String, note: String, value: String, right: R
    init(_ name: String, _ value: String = "", note: String = "", app: String = "", sign: String = "", @ViewBuilder right: () -> R) { self.name = name; self.value = value; self.note = note; self.app = app; self.sign = sign; self.right = right() }
    var body: some View { HStack(spacing: 9) { if app != "" || sign != "" { Pic(app: app, sign: sign, size: 22) }; VStack(alignment: .leading, spacing: 1) { Text(name).lineLimit(note == "" ? 1 : 2).truncationMode(.middle); if note != "" { Text(note).font(C.font(12)).foregroundColor(C.soft).fixedSize(horizontal: false, vertical: true) } }; Spacer(minLength: 4); if value != "" { Text(value).foregroundColor(C.soft).monospacedDigit().lineLimit(1).fixedSize() }; right }.padding(.vertical, 6).frame(minHeight: 34 * C.k).overlay(alignment: .bottom) { Rectangle().fill(C.rule).frame(height: 1) } }
}
extension Fact where R == EmptyView { init(_ name: String, _ value: String = "", note: String = "", app: String = "", sign: String = "") { self.init(name, value, note: note, app: app, sign: sign) { EmptyView() } } }
struct Go: View { // a line that opens something
    let sign: String, name: String; var note = ""; let act: () -> Void
    var body: some View { Press(act: act) { HStack(spacing: 10) { Sign(name: sign, size: 17).foregroundColor(C.soft).frame(width: 22); Text(name); Spacer(minLength: 4); if note != "" { Text(note).font(C.font(12)).foregroundColor(C.soft).lineLimit(1) }; Image(systemName: "chevron.right").font(.system(size: 10, weight: .semibold)).foregroundColor(C.soft) }.padding(.horizontal, 7).frame(height: 34 * C.k) }.padding(.horizontal, -7) }
}
struct OnOff: View { let name: String; var note = ""; let on: Bool, act: (Bool) -> Void; var body: some View { Fact(name, note: note) { Toggle("", isOn: Binding(get: { on }, set: act)).toggleStyle(Switch()).labelsHidden().accessibilityLabel(name) } } }

struct Full: View { // how full the Mac is: in use, old files, free
    @EnvironmentObject var m: Model
    var body: some View {
        let d = Probe.disk(), t = Double(max(1, d.total)), old = min(m.dustLeft, Double(d.total - d.free))
        GeometryReader { g in HStack(spacing: 0) { Rectangle().fill(H.plum).frame(width: g.size.width * (Double(d.total - d.free) - old) / t); Rectangle().fill(H.coral).frame(width: old > 0 ? max(3, g.size.width * old / t) : 0); Spacer(minLength: 0) } }.frame(height: 10).background(C.track).clipShape(RoundedRectangle(cornerRadius: 3)).overlay(RoundedRectangle(cornerRadius: 3).stroke(C.line, lineWidth: 1)).accessibilityElement().accessibilityLabel("Storage in use").accessibilityValue("\(Int(m.disk)) percent")
    }
}

// The old files, one line for each kind. While Broom cleans, each line shows what is still left of it.
struct OldFiles: View {
    @EnvironmentObject var m: Model; var open = false
    var body: some View {
        if !m.cleaning.isEmpty {
            let left = m.kindsLeft; ForEach(Array(m.cleaning.enumerated()), id: \.element.id) { i, j in Fact(j.name, left[i] <= 0 ? "Deleted" : Say.size(Int64(left[i]))) }
        } else { ForEach(m.junk ?? []) { j in let shut = j.blocked, on = m.ticked.contains(j.id)
            HStack(spacing: 6) {
                Press(act: { if shut { m.say("Close \(j.name.replacingOccurrences(of: " cache", with: "")) first.") } else if on { m.ticked.remove(j.id) } else { m.ticked.insert(j.id) } }) { HStack(spacing: 9) { Tick(on: on).scaleEffect(0.8).opacity(shut ? 0.4 : 1); VStack(alignment: .leading, spacing: 1) { Text(j.name).lineLimit(1); if open || shut { Text(shut ? "Close it first to clean this" : j.note).font(C.font(12)).foregroundColor(C.soft) } }; Spacer(minLength: 4); Text(Say.size(j.bytes)).foregroundColor(C.soft).monospacedDigit() }.padding(.horizontal, 5).padding(.vertical, 5).frame(minHeight: 34 * C.k) }.accessibilityValue(on ? "ticked" : "not ticked")
                if open { Button { m.go(.files(j.name)) } label: { Image(systemName: "list.bullet") }.buttonStyle(Soft()).help("See the files").accessibilityLabel("See files: \(j.name)") }
            }.padding(.horizontal, -5) } }
    }
}
struct CleanButton: View { @EnvironmentObject var m: Model; var body: some View { let b = (m.junk ?? []).filter { m.ticked.contains($0.id) }.reduce(0) { $0 + $1.bytes }; Button(b > 0 ? "Clean \(Say.size(b))" : "Nothing ticked") { m.askClean() }.buttonStyle(Wide(main: true)).disabled(b == 0) } }

struct HomePanel: View {
    @EnvironmentObject var m: Model
    private func into(_ r: Room) -> some View { Button("Go into \(r.name)") { m.enter(r) }.buttonStyle(Wide()) }
    var body: some View {
        switch m.room {
        case .storage:
            let d = Probe.disk(), some = (m.junk ?? []).isEmpty == false
            Panel("Storage", "\(Say.size(d.free)) free of \(Say.size(d.total))") { Full().padding(.bottom, 2)
                if let c = m.cleaned, m.cleaning.isEmpty { Small("\(Say.size(c)) is free again"); Fine("Your own files are all still there.") }
                if some || !m.cleaning.isEmpty { Small(m.cleaning.isEmpty ? "Old files you can delete" : "Cleaning"); OldFiles() } else if m.junk != nil { if m.cleaned == nil { Small("Nothing to clean"); Fine("It's tidy already.") } } else { Small("Old files"); Fine("Apps and browsers leave files behind. Broom can look how many there are. It only looks.") }
            } end: {
                if some { Fine("Your own files stay where they are."); CleanButton() } else if m.junk == nil { Button("Look for old files") { m.askScan() }.buttonStyle(Wide(main: true)) }
                into(.storage)
            }
        case .startup:
            let l = m.loose, all = (m.starters ?? []).filter(\.on).count
            Panel("Startup", l.isEmpty ? "\(Say.count(all, "helper starts", "helpers start")) when you log in." : "\(Say.count(l.count, "helper starts by itself. Do you need it", "helpers start by themselves. Do you need them")) right away?") {
                if !l.isEmpty { ForEach(l) { s in helper(s) } } else if !m.nap.isEmpty { Small("These no longer start by themselves"); ForEach(m.nap) { s in Fact(s.name, "Off", app: s.icon, sign: "gearshape") } } else { Small("You looked at all of them"); Fine("Broom tells you here when a new one comes.") }
            } end: {
                if !l.isEmpty { Fine("You can still open the apps yourself any time."); Button(l.count == 1 ? "Turn it off" : "Turn off all \(l.count)") { m.turnAll(l, false) }.buttonStyle(Wide(main: true)); Button("Keep \(l.count == 1 ? "it" : "them") on") { m.keepLoose() }.buttonStyle(Wide()) }
                into(.startup)
            }
        case .apps:
            let big = m.apps.sorted { m.sizes[$0.path] ?? 0 > m.sizes[$1.path] ?? 0 }.prefix(5), n = m.newer ?? []
            Panel("Apps", "\(Say.count(m.apps.count, "app", "apps")) on this Mac" + (m.newer == nil ? "." : n.isEmpty ? ", all up to date." : ".")) {
                if !n.isEmpty { Small("Newer versions"); ForEach(n.prefix(6)) { x in Fact(x.id, x.new) } }; Small("These take the most space"); ForEach(big) { a in Press(act: { m.chosen = a; m.enter(.apps, keep: true) }) { Fact(a.name, m.sizes[a.path].map(Say.size) ?? "…", app: a.path).padding(.horizontal, 5) }.padding(.horizontal, -5) }
            } end: { if !n.isEmpty { Button("See the updates") { m.go(.updates) }.buttonStyle(Wide(main: true)) } else { Button("Choose apps to remove") { m.enter(.apps) }.buttonStyle(Wide(main: true)) }; into(.apps) }
        case .health:
            Panel("Health", m.state(.health).lit ? "Something needs a look." : "Nothing is holding this Mac up now.") { Small("Right now"); Now() } end: { Button("Check the health") { m.askCheck() }.buttonStyle(Wide(main: true)); into(.health) }
        case .safety:
            let l = m.odds, g = m.guards
            Panel("Safety", l.isEmpty ? (m.safe == nil ? "Broom hasn't checked it since you opened it." : "Broom found nothing to worry about.") : "\(Say.count(l.count, "thing needs", "things need")) a look.") {
                ForEach(l.prefix(3)) { s in Odd(s: s) }; if l.count > 3 { Fine("And \(l.count - 3) more in the Safety room.").padding(.top, 8) }
                Small("The six parts"); ForEach(Guard.order) { x in Fact(x.name, g[x].map { $0 == 0 ? "Looks fine" : "Needs a look" } ?? "Not checked") }
            } end: { Button(m.safe == nil ? "Check the safety" : "Check again") { m.askSafety() }.buttonStyle(Wide(main: m.safe == nil)); into(.safety) }
        }
    }
    private func helper(_ s: Starter) -> some View { Fact(s.name, note: s.company, app: s.icon, sign: "gearshape") { Toggle("", isOn: Binding(get: { s.on }, set: { m.turn(s, $0) })).toggleStyle(Switch()).labelsHidden().accessibilityLabel(s.name) } }
}

struct Now: View { // the numbers of this moment
    @EnvironmentObject var m: Model
    private func one(_ n: String, _ v: String, _ p: Double, _ l: Int) -> some View { VStack(alignment: .leading, spacing: 6) { HStack { Text(n); Spacer(); if l > 0 { Image(systemName: C.sign(l)).foregroundColor(C.level(l)) }; Text(v).foregroundColor(C.soft).monospacedDigit() }; Progress(percent: p, level: l) }.padding(.vertical, 8) }
    var body: some View {
        one("RAM in use", "\(Int(m.ram))%", m.ram, m.ramLevel); one("Processor", "\(Int(m.cpu))%", m.cpu, m.cpu >= 85 ? 1 : 0); if let c = m.charge { one("Battery charge", "\(c)%", Double(c), c > 20 ? 0 : c > 7 ? 1 : 2) }
        Fact("Heat", m.heat.text) { if m.heat.level > 0 { Image(systemName: C.sign(m.heat.level)).foregroundColor(C.level(m.heat.level)) } }
    }
}

struct Odd: View { // one result with what helps
    let s: Sure
    var body: some View {
        VStack(alignment: .leading, spacing: 7) {
            HStack(alignment: .firstTextBaseline, spacing: 8) { if let l = s.level { Image(systemName: C.sign(l)).foregroundColor(C.level(l)) } else if s.app != "" { Pic(app: s.app, size: 20) }; Text(s.title).fontWeight(.medium).fixedSize(horizontal: false, vertical: true) }; if s.note != "" { Fine(s.note) }; if s.acts { HStack(spacing: 8) { SureButtons(s: s) } }
        }.padding(.vertical, 9).frame(maxWidth: .infinity, alignment: .leading).overlay(alignment: .bottom) { Rectangle().fill(C.rule).frame(height: 1) }
    }
}
extension Sure { var acts: Bool { pane != "" || from != "" || file != "" || page != "" } }
