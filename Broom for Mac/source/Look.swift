// Colours, letters and the pieces every page is built from. The colours are the ones of Broom for Windows.
import SwiftUI

extension Color { init(_ hex: UInt32, _ alpha: Double = 1) { self.init(.sRGB, red: Double(hex >> 16 & 255) / 255, green: Double(hex >> 8 & 255) / 255, blue: Double(hex & 255) / 255, opacity: alpha) } }

enum C {
    static var light = false, bigger = false, still = false, house = false // the page is made again when one of these changes
    // House has a higher bar, so the window's own buttons move to its middle. macOS puts them back when the window changes, so this runs again then.
    // An empty toolbar would do it too, but macOS 26 then crashes when the window gets smaller.
    private static var first: [CGRect] = [], watch: [Any] = []
    static func frame() {
        if watch.isEmpty { watch = [NSWindow.didResizeNotification, NSWindow.didBecomeKeyNotification, NSWindow.didExitFullScreenNotification, NSWindow.didChangeBackingPropertiesNotification].map { NotificationCenter.default.addObserver(forName: $0, object: nil, queue: .main) { _ in if house { frame() } } } }
        guard let w = NSApp.windows.first(where: { $0.contentView != nil && $0.styleMask.contains(.titled) }), !w.styleMask.contains(.fullScreen), let top = w.standardWindowButton(.closeButton)?.superview?.superview else { return }
        let b = [NSWindow.ButtonType.closeButton, .miniaturizeButton, .zoomButton].compactMap { w.standardWindowButton($0) }; if first.isEmpty { first = [top.frame] + b.map(\.frame) }
        let high = house ? 52 : first[0].height; top.frame = CGRect(x: 0, y: w.frame.height - high, width: w.frame.width, height: high)
        for (k, v) in b.enumerated() where k + 1 < first.count { v.setFrameOrigin(CGPoint(x: first[k + 1].minX + (house ? 6 : 0), y: house ? (high - v.frame.height) / 2 : first[k + 1].minY)) }
    }
    private static func p(_ dark: UInt32, _ day: UInt32) -> Color { Color(light ? day : dark) }
    private static func p(_ dark: UInt32, _ day: UInt32, house a: UInt32, _ b: UInt32) -> Color { house ? p(a, b) : p(dark, day) } // the two styles: Classic, and House
    static var back: Color { p(0x0E1842, 0xF5F6FC, house: 0x141A4B, 0xF4F5FA) }; static var side: Color { p(0x0A1233, 0xE8EBF7, house: 0x1C2562, 0xFFFFFF) }
    static var panel: Color { p(0x18235A, 0xFFFFFF, house: 0x1C2562, 0xFFFFFF) }; static var panelHi: Color { p(0x212E6E, 0xDCE2F5, house: 0x2F3A80, 0xE9EAF3) }
    static var line: Color { p(0x33408A, 0xAEB8DD, house: 0x4A5599, 0xC3C7DA) }; static var rule: Color { p(0x26326F, 0xD5DBEE, house: 0x3A4588, 0xD3D6E4) }
    static var cream: Color { p(0xFFF4D6, 0x161C46, house: 0xFFF3D6, 0x171B47) }; static var soft: Color { p(0xBCC4E6, 0x4A5382, house: 0xC6C3DC, 0x545A80) }; static var body: Color { p(0xDCE1F5, 0x2B3363, house: 0xFFF3D6, 0x171B47) }
    static var main: Color { p(0xB79CFF, 0xB79CFF, house: 0xB79CFF, 0x171B47) }; static var ink: Color { p(0x161C46, 0x161C46, house: 0x171B47, 0xFFF3D6) } // the main button, and the words on it
    static var accent: Color { p(0xC4AEFF, 0x5B3FBF) }; static var bar: Color { p(0xB79CFF, 0x7B5BD6, house: 0xB79CFF, 0x5B4BB8) }; static var track: Color { p(0x2C3A86, 0xDCE1F4, house: 0x141A4B, 0xE3E5F0) }
    static var field: Color { p(0x6C79C2, 0x8089B8) }; static var ring: Color { p(0x8CE1FF, 0x1F6FB2) }; static var dim: Color { light ? Color(0x161C46, 0.6) : Color(0x080E2C, 0.85) }
    static var face: Color { p(0xFFF4D6, 0x161C46) }; static var eyes: Color { p(0x161C46, 0xC4AEFF) }
    static func use(_ i: Int) -> Color { [p(0x3D8BF2, 0x257DE0), p(0xF29AC4, 0xE56BA8), p(0x8A60EC, 0x6A3FD0), p(0x4FD0E6, 0x1597B8), p(0xC2409A, 0xA3207F), p(0x8791BE, 0x8A93B5)][i] }
    // Green, yellow and red are only for results.
    static func level(_ n: Int) -> Color { n == 0 ? p(0x5FD9A6, 0x0A7A52) : n == 1 ? p(0xFFCD5F, 0x946200) : p(0xFF8782, 0xB8202F) }
    static func levelBar(_ n: Int) -> Color { n == 0 ? bar : n == 1 ? p(0xFFCD5F, 0xD08A00) : level(2) }
    static func tint(_ n: Int) -> Color { n == 0 ? p(0x234066, 0xE4F3EC) : n == 1 ? p(0x3B3C5B, 0xFFF5DC) : p(0x3D3360, 0xFBECEB) }
    static func edge(_ n: Int) -> Color { n == 0 ? p(0x3A7E80, 0xA3D2BF) : n == 1 ? p(0x80705C, 0xE3C27C) : p(0x8B556E, 0xE5B3B1) }
    static func sign(_ n: Int) -> String { n == 0 ? "checkmark" : n == 1 ? "exclamationmark.circle" : "exclamationmark.triangle" }
    static var hero: LinearGradient { LinearGradient(stops: [.init(color: p(0x18235A, 0xFFFFFF), location: 0), .init(color: p(0x1D2B6C, 0xEEF2FF), location: 0.55), .init(color: p(0x2C3F8E, 0xCFDBFA), location: 1)], startPoint: .topLeading, endPoint: .bottomTrailing) }
    static var sky: some View { GeometryReader { g in RadialGradient(colors: [light ? Color(0x88AEF5, 0.33) : Color(0x3F6EDB, 0.17), .clear], center: UnitPoint(x: 0.9, y: 0), startRadius: 0, endRadius: g.size.width * 0.75) } }
    // Sizes: 12, 14, 16, 20 and 24. "Bigger text" makes them all 15% bigger.
    static func font(_ size: CGFloat) -> Font { !house ? .custom("Quicksand-Bold", fixedSize: size * k) : size >= 18 ? title(size) : .system(size: (size > 12 ? size - 1 : size) * k, weight: size == 16 ? .semibold : .regular) }
    static func title(_ size: CGFloat) -> Font { .custom("Caprasimo-Regular", fixedSize: size * k) } // House: rooms and titles. Everything else is macOS' own font
    static var k: CGFloat { bigger ? 1.15 : 1 }
    static var moves: Bool { !still && !NSWorkspace.shared.accessibilityDisplayShouldReduceMotion }
    static func ease(_ s: Double) -> Animation? { moves ? .easeOut(duration: s) : nil }
}

// ---- drawn signs

struct BroomSign: Shape { // the same broom as on Windows
    func path(in r: CGRect) -> Path {
        var p = Path(); func at(_ x: CGFloat, _ y: CGFloat) -> CGPoint { CGPoint(x: r.minX + x / 24 * r.width, y: r.minY + y / 24 * r.height) }
        p.move(to: at(21.5, 2.5)); p.addLine(to: at(14.5, 9.5))
        p.move(to: at(11.5, 7.5)); p.addLine(to: at(16.5, 12.5)); p.addLine(to: at(14.8, 14.2)); p.addLine(to: at(9.8, 9.2)); p.closeSubpath()
        p.move(to: at(9.8, 9.2)); p.addQuadCurve(to: at(2.5, 13.5), control: at(7, 12.8)); p.addLine(to: at(10.5, 21.5)); p.addQuadCurve(to: at(14.8, 14.2), control: at(11.2, 17))
        p.move(to: at(5.2, 16.2)); p.addLine(to: at(8, 13.6)); p.move(to: at(7.8, 18.8)); p.addLine(to: at(10.6, 15.8)); return p
    }
}

struct Sign: View { // a picture for a row. "broom" is drawn, the others come with macOS
    let name: String; var size: CGFloat = 20
    var body: some View {
        if name == "broom" { BroomSign().stroke(style: StrokeStyle(lineWidth: max(1.4, size / 14), lineCap: .round, lineJoin: .round)).frame(width: size * C.k, height: size * C.k) }
        else { Image(systemName: name).font(.system(size: size * 0.9 * C.k, weight: .regular)).accessibilityHidden(true) }
    }
}

struct CatFace: View {
    var body: some View {
        Canvas { c, s in
            c.scaleBy(x: s.width / 64, y: s.height / 64); var p = Path(); p.move(to: CGPoint(x: 10, y: 30)); for q in [(13, 6), (28, 18), (36, 18), (51, 6), (54, 30)] { p.addLine(to: CGPoint(x: q.0, y: q.1)) }
            p.addCurve(to: CGPoint(x: 32, y: 58), control1: CGPoint(x: 56, y: 48), control2: CGPoint(x: 46, y: 58)); p.addCurve(to: CGPoint(x: 10, y: 30), control1: CGPoint(x: 18, y: 58), control2: CGPoint(x: 8, y: 48)); c.fill(p, with: .color(C.face))
            for x in [22.5, 41.5] { c.fill(Path(ellipseIn: CGRect(x: x - 4.5, y: 29, width: 9, height: 12)), with: .color(C.eyes)) }
            var n = Path(); n.move(to: CGPoint(x: 29, y: 44)); n.addLine(to: CGPoint(x: 35, y: 44)); n.addLine(to: CGPoint(x: 32, y: 48)); n.closeSubpath(); c.fill(n, with: .color(Color(0xFF8782)))
        }.accessibilityHidden(true)
    }
}

// The drawing on Home: a laptop, or a screen for a Mac without a battery.
struct HeroArt: View {
    let desk: Bool
    var body: some View {
        ZStack {
            ForEach([(18.0, 22.0, 13.0), (84.0, 8.0, 8.0), (172.0, 46.0, 9.0)], id: \.0) { s in Image(systemName: "sparkle").font(.system(size: s.2)).foregroundColor(C.soft).position(x: s.0, y: s.1) }
            Circle().fill(C.main).frame(width: 30).position(x: 142, y: 22)
            let edge = C.light ? Color(0x7F8AC0) : Color(0x38427A)
            RoundedRectangle(cornerRadius: 6).fill(edge).frame(width: 92, height: 60).position(x: 92, y: 66)
            RoundedRectangle(cornerRadius: 3).fill(C.light ? Color(0xF5F6FC) : Color(0x121A4B)).frame(width: 82, height: 49).position(x: 92, y: 65)
            CatFace().frame(width: 32, height: 32).position(x: 92, y: 66)
            if desk { Rectangle().fill(edge).frame(width: 10, height: 10).position(x: 92, y: 100); Capsule().fill(C.light ? Color(0xC3CBEA) : Color(0x6C79B4)).frame(width: 44, height: 6).position(x: 92, y: 107) }
            else { Capsule().fill(C.light ? Color(0xC3CBEA) : Color(0x6C79B4)).frame(width: 122, height: 8).position(x: 92, y: 101) }
        }.frame(width: 190, height: 120).accessibilityHidden(true)
    }
}

// ---- buttons and cards

struct Soft: ButtonStyle { // the usual button
    var main = false, chosen = false, danger = false; @Environment(\.isEnabled) var on; @State private var over = false
    func makeBody(configuration c: Configuration) -> some View {
        c.label.font(C.font(14)).lineLimit(1).fixedSize().padding(.horizontal, 15).padding(.vertical, 9)
            .foregroundColor(main ? C.ink : chosen ? (C.light ? .white : C.ink) : C.cream)
            .background(RoundedRectangle(cornerRadius: 10).fill(main ? C.main : chosen ? C.cream : C.panelHi).brightness(over && on ? (C.light ? -0.03 : 0.05) : 0))
            .overlay(RoundedRectangle(cornerRadius: 10).stroke(main ? C.bar : C.line, lineWidth: 1)).overlay { if C.house && over && on { RoundedRectangle(cornerRadius: 10).inset(by: -1).stroke(C.cream, lineWidth: 2) } }
            .opacity(on ? (c.isPressed ? 0.75 : 1) : 0.45).contentShape(Rectangle()).onHover { over = $0 }
    }
}

struct Tap: ButtonStyle { // a whole card that can be pressed
    var edge: Color? = nil; @State private var over = false; @Environment(\.isEnabled) var on
    func makeBody(configuration c: Configuration) -> some View {
        c.label.frame(maxWidth: .infinity, alignment: .leading).background(RoundedRectangle(cornerRadius: 12).fill(over && on ? C.panelHi : C.panel)).overlay(RoundedRectangle(cornerRadius: 12).stroke(over && on ? C.line : edge ?? C.rule, lineWidth: 1))
            .opacity(c.isPressed ? 0.8 : 1).contentShape(Rectangle()).onHover { over = $0 }
    }
}

struct Card<V: View>: View {
    let level: Int?, hero: Bool, pad: CGFloat, inside: V // made right away, not kept as a closure: rows that were made later could show old values
    init(level: Int? = nil, hero: Bool = false, pad: CGFloat = 14, @ViewBuilder inside: () -> V) { self.level = level; self.hero = hero; self.pad = pad; self.inside = inside() }
    var body: some View {
        inside.padding(.horizontal, pad + 2).padding(.vertical, pad).frame(maxWidth: .infinity, alignment: .leading)
            .background(RoundedRectangle(cornerRadius: 12).fill(hero ? AnyShapeStyle(C.hero) : AnyShapeStyle(level.map(C.tint) ?? C.panel))).overlay(RoundedRectangle(cornerRadius: 12).stroke(level.map(C.edge) ?? C.rule, lineWidth: 1))
    }
}

struct Words: View { // a name with a few words under it
    let title: String; var note = "", size: CGFloat = 14
    var body: some View { VStack(alignment: .leading, spacing: 2) { Text(title).font(C.font(size)).foregroundColor(C.cream); if note != "" { Text(note).font(C.font(12)).foregroundColor(C.soft) } }.fixedSize(horizontal: false, vertical: true).frame(maxWidth: .infinity, alignment: .leading) }
}

struct Pic: View { // the icon of an app, or a sign
    var app = "", sign = "app", size: CGFloat = 34
    var body: some View {
        Group { if app != "" { Image(nsImage: Apps.icon(app)).resizable().interpolation(.high).frame(width: size, height: size) } else { Sign(name: sign, size: size * 0.65).foregroundColor(C.soft) } }.frame(width: size, height: size).accessibilityHidden(true)
    }
}

struct Row<R: View>: View { // one line on a card, with something on the right
    let app: String, sign: String, title: String, note: String, level: Int?, right: R
    init(app: String = "", sign: String = "app", title: String, note: String = "", level: Int? = nil, @ViewBuilder right: () -> R) { self.app = app; self.sign = sign; self.title = title; self.note = note; self.level = level; self.right = right() }
    var body: some View { Card(level: level) { HStack(spacing: 14) { if let l = level { Sign(name: C.sign(l)).foregroundColor(C.level(l)).frame(width: 34) } else { Pic(app: app, sign: sign) }; Words(title: title, note: note); right } } }
}
extension Row where R == EmptyView { init(app: String = "", sign: String = "app", title: String, note: String = "", level: Int? = nil) { self.init(app: app, sign: sign, title: title, note: note, level: level) { EmptyView() } } }

struct Head: View { let text: String; init(_ t: String) { text = t }; var body: some View { Text(text).font(C.font(16)).foregroundColor(C.cream).padding(.top, 12).accessibilityAddTraits(.isHeader) } }

struct Tick: View {
    let on: Bool
    var body: some View {
        RoundedRectangle(cornerRadius: 6).fill(on ? C.main : .clear).overlay(RoundedRectangle(cornerRadius: 6).stroke(on ? C.bar : C.soft, lineWidth: 2)).overlay { if on { Image(systemName: "checkmark").font(.system(size: 12, weight: .bold)).foregroundColor(C.ink) } }.frame(width: 21, height: 21)
    }
}

struct Halo: ViewModifier { // House: a border while the pointer is on a switch
    @State private var over = false; @Environment(\.isEnabled) var on
    func body(content: Content) -> some View { content.overlay { if C.house && over && on { Capsule().inset(by: -3).stroke(C.cream, lineWidth: 2) } }.onHover { over = $0 } }
}
struct Switch: ToggleStyle {
    func makeBody(configuration c: Configuration) -> some View {
        Button { c.isOn.toggle() } label: {
            Capsule().fill(c.isOn ? C.main : .clear).overlay(Capsule().stroke(c.isOn ? C.bar : C.soft, lineWidth: 2)).frame(width: 38, height: 22)
                .overlay(alignment: c.isOn ? .trailing : .leading) { Circle().fill(c.isOn ? C.ink : C.soft).frame(width: 12, height: 12).padding(.horizontal, 5) }.contentShape(Rectangle())
        }.buttonStyle(.plain).animation(C.ease(0.15), value: c.isOn).modifier(Halo())
    }
}

struct Progress: View { let percent: Double; var level = 0; var body: some View { GeometryReader { g in Capsule().fill(C.track).overlay(alignment: .leading) { Capsule().fill(C.levelBar(level)).frame(width: max(6, g.size.width * min(100, max(0, percent)) / 100)) } }.frame(height: 6).accessibilityElement().accessibilityLabel("Progress").accessibilityValue("\(Int(percent)) percent") } }
