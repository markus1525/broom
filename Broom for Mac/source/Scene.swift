// The moving pictures: the inside of the device for the health check, and the board of the Safety page. A broom goes to each part while it's being checked.
// The pictures are drawn by picture/make.sh. A part only lights up when the real check of that part starts or ends.
import SwiftUI
import CoreImage

struct PartState: Equatable { var state = "off", value = "" } // off, busy, good, care or warn

enum Part: String, CaseIterable, Identifiable {
    case slow, storage, start, heat, battery, junk
    var id: String { rawValue }
    var sign: String { switch self { case .slow: return "gauge.medium"; case .storage: return "internaldrive"; case .start: return "power"; case .heat: return "flame"; case .battery: return "battery.75percent"; case .junk: return "broom" } }
    func name(_ desk: Bool) -> String { switch self { case .slow: return "Speed"; case .storage: return "Storage"; case .start: return "Startup"; case .heat: return "Heat"; case .battery: return desk ? "Power" : "Battery"; case .junk: return "Temporary files" } }
    var mask: Int { switch self { case .slow: return 0; case .heat: return 1; case .start: return 2; case .junk: return 3; case .battery: return 4; case .storage: return 5 } }
    var at: CGPoint { switch self { case .slow: return Board.p(5.75, 4.25, 0.72); case .heat: return Board.p(7.85, 2.15, 0.72); case .start: return Board.p(1.25, 2.95, 0.6); case .junk: return Board.p(2, 8.25, 0.9); case .battery: return Board.p(4.05, 8.75, 0.45); case .storage: return Board.p(8.45, 6.35, 0.6) } }
    // Where its name stands: the edge next to the line, the height, and if it's on the left.
    var label: (edge: CGFloat, y: CGFloat, left: Bool) { switch self { case .start: return (335, 62, true); case .junk: return (236, 146, true); case .battery: return (290, 408, true); case .slow: return (640, 62, false); case .heat: return (735, 146, false); case .storage: return (672, 408, false) } }
}

// One thing on a board, for the picture: which mask cuts it out, its name, where the broom sweeps, and where its name stands.
struct Stand: Identifiable { let id: Int, name: String, at: CGPoint, label: (edge: CGFloat, y: CGFloat, left: Bool) }

// The parts of the Safety page. They stand on their board where the parts of the health check stand on theirs.
enum Guard: Int, CaseIterable, Identifiable {
    case check, camera, wifi, extensions, weak, virus
    var id: Int { rawValue }
    var name: String { ["Protection", "Camera", "Wi-Fi", "Extensions", "Weak spots", "Viruses"][rawValue] }
    var stand: Stand { let p = [Part.slow, .heat, .start, .junk, .battery, .storage][rawValue], up: CGFloat = [0, 0.5, 0, 0, 0.1, 0][rawValue]; return Stand(id: rawValue, name: name, at: CGPoint(x: p.at.x, y: p.at.y - up * Board.u), label: p.label) }
    static let order: [Guard] = [.check, .virus, .weak, .extensions, .camera, .wifi]
}

enum Board {
    static let u: CGFloat = 31, size = CGSize(width: 960, height: 462), art = CGRect(x: 185, y: 32, width: 590, height: 400)
    static func p(_ x: CGFloat, _ y: CGFloat, _ z: CGFloat) -> CGPoint { CGPoint(x: 480 + (x - y) * 0.866 * u, y: 72 + (x + y) * 0.5 * u - z * u) }
    static func disc(_ z: CGFloat, _ r: CGFloat) -> CGRect { let c = p(7.85, 2.15, z), w = r * u * 1.2247, h = r * u * 0.7071; return CGRect(x: c.x - w, y: c.y - h, width: w * 2, height: h * 2) }

    private static var kept: [String: CGImage] = [:]
    private static func file(_ name: String) -> CGImage? {
        guard let u = Bundle.main.url(forResource: name, withExtension: name.contains("mask") || name.hasSuffix("alpha") || name == "broom" ? "png" : "jpg"), let s = CGImageSourceCreateWithURL(u as CFURL, nil) else { return nil }; return CGImageSourceCreateImageAtIndex(s, 0, nil)
    }
    static func photo(_ name: String) -> NSImage { file(name).map { NSImage(cgImage: $0, size: .zero) } ?? NSImage() }
    // A Mac without a battery has a power supply in its place, so it has its own pictures: desk-*.
    static func image(_ name: String, _ desk: Bool = false) -> Image {
        let house = C.house && name.hasSuffix("-off"), key = (desk ? "desk-" : "") + name; if house, let k = kept["house " + key] { return Image(decorative: k, scale: 1) }; if !house, let k = kept[key] { return Image(decorative: k, scale: 1) }
        guard var i = file(key) else { return Image(systemName: "questionmark") }
        // In House the metal and the board are violet. The parts keep the colours of their results.
        if house, let f = CIFilter(name: "CIHueAdjust", parameters: [kCIInputImageKey: CIImage(cgImage: i), kCIInputAngleKey: 0.28]), let o = f.outputImage, let c = CIContext().createCGImage(o, from: o.extent) { i = c }
        kept[(house ? "house " : "") + key] = i; return Image(decorative: i, scale: 1)
    }
}

struct Scene3D: View {
    let board: String, stands: [Stand], states: [Int: PartState], busy: Int?, running: Bool, desk: Bool, names: Bool
    @State private var hidden = false // no movement while nobody can see the window
    init(parts: [Part: PartState], busy: Part?, running: Bool, desk: Bool, names: Bool = true) {
        board = ""; stands = Part.allCases.map { Stand(id: $0.mask, name: $0.name(desk), at: $0.at, label: $0.label) }; states = Dictionary(uniqueKeysWithValues: parts.map { ($0.key.mask, $0.value) }); self.busy = busy?.mask; self.running = running; self.desk = desk; self.names = names
    }
    init(safety: [Guard: String], busy: Guard?) { board = "safe-"; stands = Guard.allCases.map(\.stand); states = Dictionary(uniqueKeysWithValues: safety.map { ($0.key.rawValue, PartState(state: $0.value)) }); self.busy = busy?.rawValue; running = busy != nil; desk = false; names = false }

    private func color(_ s: String) -> Color { s == "busy" ? C.main : s == "good" ? C.level(0) : s == "care" ? C.level(1) : s == "warn" ? C.level(2) : C.soft }
    private func placed(_ i: Image) -> some View { i.resizable().interpolation(.high).frame(width: Board.art.width, height: Board.art.height).position(x: Board.art.midX, y: Board.art.midY) }

    // One picture, cut to what can be seen of the board or of one part.
    private func layer(_ state: String, _ mask: String) -> some View { placed(Board.image(board + (C.light ? "light-" : "dark-") + state, desk)).mask { placed(Board.image(board + mask, desk)) } }

    // The fan again, with blades that turn and the hub standing still on top.
    private func fan(_ state: String, _ angle: Double) -> some View {
        let o = Board.p(7.85, 2.15, 0.36), flat = CGAffineTransform(a: 0.866, b: 0.5, c: -0.866, d: 0.5, tx: o.x, ty: o.y), turn = flat.inverted().concatenating(CGAffineTransform(rotationAngle: angle * .pi / 180)).concatenating(flat)
        return ZStack {
            Board.image("fan-" + (C.light ? "light-" : "dark-") + state).resizable().frame(width: 150, height: 100).position(x: Board.art.minX + 375 + 75, y: Board.art.minY + 130 + 50).mask { Path(ellipseIn: Board.disc(0.36, 1.4)).fill() }.transformEffect(turn)
            layer(state, "alpha").mask { Path { $0.addEllipse(in: Board.disc(0.56, 0.44)) }.fill(); Path(ellipseIn: Board.disc(0.3, 0.44)).fill() }
        }
    }

    // Only what moves is drawn again: the fan, the glow and the broom.
    private func moving<V: View>(@ViewBuilder _ v: @escaping (_ now: Double) -> V) -> some View { TimelineView(.animation(minimumInterval: 1 / 30, paused: !running || hidden || !C.moves)) { t in v(running && C.moves ? t.date.timeIntervalSinceReferenceDate : 0) } }

    var body: some View {
        GeometryReader { g in
            let k = names ? min(g.size.width / Board.size.width, g.size.height / Board.size.height) : min(g.size.width / Board.art.width, g.size.height / Board.art.height)
            picture.frame(width: Board.size.width, height: Board.size.height).scaleEffect(k).position(x: g.size.width / 2, y: g.size.height / 2)
        }.accessibilityHidden(true) // the rows below say the same
        .onReceive(NotificationCenter.default.publisher(for: NSApplication.didChangeOcclusionStateNotification)) { _ in hidden = !NSApp.occlusionState.contains(.visible) }
    }

    private var picture: some View {
        ZStack {
            if names { Ellipse().fill(EllipticalGradient(colors: [Color(0x508CFF, 0.33), Color(0x508CFF, 0.13), .clear])).frame(width: 820, height: 430).position(x: 480, y: 245) }
            layer("off", "alpha")
            ForEach(stands) { p in if let s = states[p.id], s.state != "off" { layer(s.state, "mask\(p.id)").transition(.opacity) } }
            if board == "" { let s = states[Part.heat.mask]?.state ?? "off"; moving { now in let a = now.truncatingRemainder(dividingBy: 1.1) / 1.1 * 360; ZStack { fan("off", a); if s != "off" { fan(s, a).transition(.opacity) } } } }
            moving { now in
                let beat = running && C.moves ? 0.5 + 0.5 * sin(now * 7) : 1
                ZStack {
                    ForEach(stands) { p in if let s = states[p.id], s.state != "off", names || p.id == busy { Ellipse().fill(EllipticalGradient(colors: [color(s.state).opacity(C.light ? 0.27 : 0.37), .clear])).frame(width: 300, height: 190).position(x: p.at.x, y: p.at.y + 15).opacity(p.id == busy ? 0.35 + 0.65 * beat : 0.6) } }
                    if names { ForEach(stands) { p in label(p, states[p.id] ?? PartState(), p.id == busy ? beat : 0) } }
                    if running, C.moves, let b = stands.first(where: { $0.id == busy }) { Board.image("broom").resizable().frame(width: 130, height: 136).rotationEffect(.degrees(sin(now * 14) * 11), anchor: UnitPoint(x: 0.66, y: 0.35)).position(x: b.at.x + 4 + 25, y: b.at.y - 6 - 44).animation(.easeOut(duration: 0.4), value: b.id) }
                }
            }
        }
    }

    @ViewBuilder private func label(_ p: Stand, _ s: PartState, _ beat: Double) -> some View {
        let l = p.label, mid = (l.edge + p.at.x) / 2
        Path { q in q.move(to: CGPoint(x: l.edge, y: l.y)); q.addCurve(to: p.at, control1: CGPoint(x: mid, y: l.y), control2: CGPoint(x: p.at.x, y: (l.y + p.at.y) / 2)) }.stroke(C.soft.opacity(0.6), lineWidth: 1.5)
        Circle().fill(.white.opacity(0.35)).frame(width: 28 + 14 * beat).position(p.at)
        Circle().fill(color(s.state)).overlay(Circle().stroke(.white, lineWidth: 3.5)).frame(width: 13).position(p.at)
        HStack(spacing: 8) { Text(p.name).foregroundColor(s.state == "off" ? C.soft : C.cream); if s.value != "" { Text(s.value).foregroundColor(color(s.state)) } }
            .font(.custom("Quicksand-Bold", fixedSize: 15)).lineLimit(1).fixedSize().padding(.horizontal, 15).padding(.vertical, 8).background(Capsule().fill(C.panel)).overlay(Capsule().stroke(C.line, lineWidth: 1))
            .frame(width: 300, alignment: l.left ? .trailing : .leading).position(x: l.left ? l.edge - 150 : l.edge + 150, y: l.y)
    }
}
