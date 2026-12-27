// The style House: inside the rooms, and the pages without a room. See House.swift.
import SwiftUI

// ---- Storage: every tool is a box. Opened, it's as big as what it holds

struct Crate: Identifiable { let id: String, name: String, line: String, bytes: Double, look: Int, chosen: Bool, tip: Tip; var act: (() -> Void)? = nil }

enum Pile {
    // Three stacks on the floor, the biggest boxes at the bottom. The size of a box is its real share, but none gets too small to press.
    static func stack(_ l: [Double], _ w: CGFloat, _ high: CGFloat, least: CGFloat = 50, gap: CGFloat = 7) -> [CGRect] {
        let wide = l.count < 3 ? [0.6, 0.4] : [0.45, 0.31, 0.24], cols = wide.map { (w - gap * CGFloat(wide.count - 1)) * $0 }, total = max(1, l.reduce(0, +)); var has = cols.map { _ in [Int]() }, sum = cols.map { _ in CGFloat(0) }
        for i in l.indices.sorted(by: { l[$0] > l[$1] }) { let h = cols.map { CGFloat(l[i] / total) / $0 }, c = cols.indices.min { (sum[$0] + h[$0] + CGFloat(has[$0].count) * 1e-6, $0) < (sum[$1] + h[$1] + CGFloat(has[$1].count) * 1e-6, $1) }!; has[c].append(i); sum[c] += h[c] }
        var k = high / max(1e-9, sum.max()!); for c in cols.indices { for i in has[c] { k = min(k, cols[c] * 1.15 / max(1e-9, CGFloat(l[i] / total) / cols[c])) } }; var r = l.map { _ in CGRect.zero }; func tall(_ i: Int, _ c: Int) -> CGFloat { max(least, CGFloat(l[i] / total) / cols[c] * k) }
        for _ in 0..<60 { if cols.indices.allSatisfy({ c in has[c].reduce(CGFloat(0)) { $0 + tall($1, c) + gap } <= high + gap }) { break }; k *= 0.94 }
        var x: CGFloat = 0; for c in cols.indices { var y = high; for i in has[c] { let h = tall(i, c); r[i] = CGRect(x: x, y: y - h, width: cols[c], height: h); y -= h + gap }; x += cols[c] + gap }; return r
    }
}

struct AtticWall: View { // the room under the roof
    var body: some View { Canvas { c, s in let w = s.width, h = s.height, r = h * 0.3
        c.fill(Path(CGRect(origin: .zero, size: s)), with: .color(H.violet)); c.shape("M0 0H\(w)V\(r + 20)L\(w / 2) 30L0 \(r + 20)Z", H.wall); c.shape("M0 0H\(w)V\(r)L\(w / 2) 10L0 \(r)Z", H.sky); c.box(0, h - 12, w, 12, H.wall)
        c.dot(w / 2, h * 0.17, 28, H.sky); c.line("M\(w / 2) \(h * 0.17 - 28)V\(h * 0.17 + 28)M\(w / 2 - 28) \(h * 0.17)H\(w / 2 + 28)", H.cream, 4) }.accessibilityHidden(true) }
}

struct CrateView: View {
    let c: Crate, w: CGFloat, h: CGFloat, shut: Bool
    static let looks: [(fill: Color, ink: Color)] = [(H.ink, H.cream), (H.plum, H.cream), (H.cream, H.ink), (H.coral, H.ink), (H.ink, H.cream), (H.plum, H.cream), (H.cream, H.ink)]
    var body: some View {
        let l = Self.looks[c.look % 7]
        ZStack(alignment: shut ? .center : .bottomLeading) {
            Rectangle().fill(l.fill); Rectangle().strokeBorder(l.ink.opacity(0.75), lineWidth: 1.5)
            if h > 70 || shut { Rectangle().fill(l.ink.opacity(0.85)).frame(width: shut ? 9 : 16, height: shut ? 10 : min(24, h / 4)).frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .top) }
            if shut { Text(c.name).font(.system(size: 12 * C.k, weight: .semibold)).multilineTextAlignment(.center).lineLimit(2).minimumScaleFactor(0.75).foregroundColor(l.ink).padding(.horizontal, 4).padding(.top, 8) }
            else if h < 66 { VStack(alignment: .leading, spacing: 0) { Text(c.name).font(C.title(15)).minimumScaleFactor(0.55); Text(c.line).font(C.font(12)).minimumScaleFactor(0.65) }.lineLimit(1).foregroundColor(l.ink).padding(.horizontal, 9).frame(maxHeight: .infinity) }
            else { VStack(alignment: .leading, spacing: 1) { Text(c.name).font(C.title(w > 200 && h > 100 ? 23 : 18)); Text(c.line).font(.system(size: 13 * C.k)) }.lineLimit(1).minimumScaleFactor(0.65).foregroundColor(l.ink).padding(12) }
        }.frame(width: w, height: h)
    }
}

struct Attic: View {
    @EnvironmentObject var m: Model
    private var crates: [(c: Crate, open: Bool)] {
        let old = m.dustLeft, page = m.page; var files = false; if case .files = page { files = true }
        let first = Crate(id: "old", name: "Old files", line: old > 0 ? Say.size(Int64(old)) : "Clean", bytes: old, look: 3, chosen: page == .storage || files, tip: Tip(name: "Old files", value: m.junk == nil ? "Not opened yet" : old > 0 ? Say.size(Int64(old)) : "Clean", does: m.junk == nil ? "Click to look for temporary files and caches" : "Click to choose what Broom cleans")) { if m.junk == nil { m.go(.storage); m.askScan() } else { m.go(.storage) } }
        return [(first, m.junk != nil)] + Tool.allCases.map { t in
            let b = m.boxes[t], l = b?.list ?? [], bytes = l.reduce(0) { $0 + $1.bytes }, n = Say.count(l.count, t == .empty ? "folder" : "item", t == .empty ? "folders" : "items"), line = l.isEmpty ? "Empty" : t == .empty ? n : "\(Say.size(bytes)), \(n)"
            return (Crate(id: t.rawValue, name: t.name, line: line, bytes: Double(bytes), look: [1, 2, 4, 6, 0, 5][t.index], chosen: page == .list && m.tool == t, tip: Tip(name: t.name, value: b == nil ? "Not opened yet" : line, does: b == nil ? "Click to look for them. \(t.short)" : l.isEmpty ? "Nothing found in here" : "Click to choose what can go")) { m.openBox(t) }, b != nil)
        }
    }
    var body: some View {
        let l = crates, open = l.filter(\.open).map(\.c), shut = l.filter { !$0.open }.map(\.c)
        GeometryReader { g in let w = g.size.width - 56, h = g.size.height - 12, floor = Pile.stack(open.map(\.bytes), w, h * (shut.isEmpty ? 0.6 : 0.42))
            ZStack(alignment: .topLeading) {
                AtticWall()
                if open.isEmpty { // nothing opened yet: seven boxes of the same size
                    let bw = (w - 24) / 4, bh = min(92, h * 0.17)
                    ForEach(Array(shut.enumerated()), id: \.element.id) { i, c in place(c, CGRect(x: 28 + (i < 4 ? CGFloat(i) : CGFloat(i - 4) + 0.5) * (bw + 8), y: h - bh - (i < 4 ? 0 : bh + 7), width: bw, height: bh), true) }
                    cat(28 + w / 2, h - 2 * bh - 7)
                } else {
                    if !shut.isEmpty { let bw = min(96, (w - CGFloat(shut.count - 1) * 8) / CGFloat(shut.count)), y = h * 0.47, x = 28 + (w - bw * CGFloat(shut.count) - 8 * CGFloat(shut.count - 1)) / 2
                        Rectangle().fill(H.wall).frame(width: w + 16, height: 7).offset(x: 20, y: y); ForEach(Array(shut.enumerated()), id: \.element.id) { i, c in place(c, CGRect(x: x + CGFloat(i) * (bw + 8), y: y - 54, width: bw, height: 54), true) }; cat(28 + w * 0.64, y - 54, 0.62) }
                    ForEach(Array(open.enumerated()), id: \.element.id) { i, c in place(c, floor[i].offsetBy(dx: 28, dy: h - (h * (shut.isEmpty ? 0.6 : 0.42))), false) }
                    let top = floor.filter { $0.minX == 0 }.map(\.minY).min() ?? 0; if shut.isEmpty { cat(28 + (floor.first { $0.minX == 0 }?.width ?? w) * 0.62, h * 0.4 + top) }
                }
            }
        }
    }
    private func place(_ c: Crate, _ r: CGRect, _ shut: Bool) -> some View { Thing(c.tip, Rectangle().inset(by: -4), chosen: c.chosen && !shut, act: c.act) { CrateView(c: c, w: r.width, h: r.height, shut: shut) }.frame(width: r.width, height: r.height).offset(x: r.minX, y: r.minY) }
    private func cat(_ x: CGFloat, _ y: CGFloat, _ k: CGFloat = 0.8) -> some View { LiveCat(k: k, stir: "\(m.page)\(m.tool?.rawValue ?? "")\(m.picked.count)\(m.ticked.count)", ink: H.ink).at(x, y) }
}

struct UseStage: View { // everything on the disk as boxes, and the free space as an empty one
    @EnvironmentObject var m: Model
    var body: some View {
        let l = m.slices.filter { $0.bytes > 0 }, free = Probe.disk().free, looks = [1, 3, 0, 2, 5, 4]
        GeometryReader { g in let w = g.size.width - 56, h = g.size.height - 12, high = h * 0.62, r = Pile.stack(l.map { Double($0.bytes) } + [Double(free)], w, high)
            ZStack(alignment: .topLeading) { AtticWall()
                if !l.isEmpty { ForEach(Array(l.enumerated()), id: \.element.id) { i, s in Thing(Tip(name: s.name, value: Say.size(s.bytes), does: s.note), Rectangle().inset(by: -4)) { CrateView(c: Crate(id: s.name, name: s.name, line: Say.size(s.bytes), bytes: 0, look: looks[s.colour % 6], chosen: false, tip: Tip(name: "", value: "", does: "")), w: r[i].width, h: r[i].height, shut: false) }.frame(width: r[i].width, height: r[i].height).offset(x: 28 + r[i].minX, y: h - high + r[i].minY) }
                    let f = r[l.count]; VStack(spacing: 1) { Text("Free").font(C.title(18)); Text(Say.size(free)).font(.system(size: 13 * C.k)) }.foregroundColor(H.ink).frame(width: f.width, height: f.height).overlay(Rectangle().strokeBorder(H.ink, style: StrokeStyle(lineWidth: 2, dash: [7, 5]))).offset(x: 28 + f.minX, y: h - high + f.minY).accessibilityElement(children: .combine)
                    LiveCat(k: 0.6, ink: H.ink).at(28 + r[0].width * 0.62, h - high + (r.filter { $0.minX == 0 }.map(\.minY).min() ?? 0)) }
            }
        }
    }
}

struct StoragePanel: View {
    @EnvironmentObject var m: Model
    var body: some View {
        let d = Probe.disk(), some = (m.junk ?? []).isEmpty == false
        Panel("Old files", "What apps and macOS leave behind. \(Say.size(d.free)) of \(Say.size(d.total)) is free.") { Full()
            if let c = m.cleaned, m.cleaning.isEmpty { Small("\(Say.size(c)) is free again"); Fine("Your own files are all still there.") }
            if some || !m.cleaning.isEmpty { Small(m.cleaning.isEmpty ? "Pick what can go" : "Cleaning"); OldFiles(open: true) } else if m.junk != nil, m.cleaned == nil { Small("Nothing to clean"); Fine("It's tidy already.") } else if m.junk == nil, m.cleaned == nil { Fine("Open this box to see them. Broom only looks.").padding(.top, 14) }
            Small("More"); Go(sign: "chart.pie", name: "What fills this Mac") { m.askUse() }; Go(sign: "trash", name: "Open the Trash") { Bin.open() }; Go(sign: "gearshape", name: "Storage in System Settings") { m.settings("com.apple.settings.Storage") }; OnOff(name: "Weekly reminder", note: "Offers to clean when you open Broom", on: Weekly.cleaning.on) { m.setWeekly(.cleaning, $0) }
        } end: {
            if some { CleanButton() } else if m.junk == nil { Button(m.cleaned == nil ? "Look for old files" : "Look again") { m.askScan() }.buttonStyle(Wide(main: m.cleaned == nil)) }
            if m.boxes.count < Tool.allCases.count { Button("Open every box") { m.askBoxes() }.buttonStyle(Wide()) } else { Button("Look into every box again") { m.askBoxes() }.buttonStyle(Wide()) }
        }
    }
}

struct FilePanel: View {
    @EnvironmentObject var m: Model; let name: String; @State private var rows = 200
    var body: some View {
        let j = m.junk?.first { $0.name == name }, l = (j?.files ?? []).sorted { $0.bytes > $1.bytes }
        Panel(name, "\(Say.count(l.count, "file", "files")), \(Say.size(j?.bytes ?? 0)). \(j?.effect ?? "")") {
            ForEach(l.prefix(rows)) { f in Fact((f.path as NSString).lastPathComponent, Say.size(f.bytes), note: Place.short((f.path as NSString).deletingLastPathComponent)) }; if l.count > rows { Button("Show more (\(l.count - rows) left)") { rows *= 3 }.buttonStyle(Wide()).padding(.top, 8) }
        } end: { Button("Back to old files") { m.go(.storage) }.buttonStyle(Wide()) }
    }
}

struct UsePanel: View {
    @EnvironmentObject var m: Model
    var body: some View {
        let d = Probe.disk()
        Panel("What fills this Mac", "\(Say.size(d.total - d.free)) of \(Say.size(d.total)) is in use." + (m.closed > 0 ? " macOS kept \(Say.count(m.closed, "folder", "folders")) closed." : "")) { ForEach(m.slices) { s in Fact(s.name, Say.size(s.bytes), note: s.note) }; if !m.slices.isEmpty { Fact("Free", Say.size(d.free)) } } end: { Button("Back to the boxes") { m.go(.storage) }.buttonStyle(Wide()) }
    }
}

struct ListPanel: View { // what's in a box, or what an app left behind
    @EnvironmentObject var m: Model; @State private var rows = 100
    var body: some View {
        let l = m.shown, seen = l.prefix(rows), groups = Dictionary(grouping: seen, by: \.group), sizes = Dictionary(grouping: l, by: \.group), order = seen.reduce(into: [String]()) { if $0.last != $1.group && !$0.contains($1.group) { $0.append($1.group) } }, sum = l.reduce(0) { $0 + $1.bytes }
        Panel(m.listTitle == "" ? m.tool?.name ?? "" : m.listTitle, m.busy != "" ? "" : l.isEmpty ? (m.closed > 0 ? "macOS kept some folders closed." : "Nothing to clear in here.") : "\(Say.count(l.count, "item", "items"))" + (sum > 0 ? ", \(Say.size(sum))" : "") + "." + (m.closed > 0 ? " macOS kept \(Say.count(m.closed, "folder", "folders")) closed." : "")) {
            if m.tool == .big { HStack(spacing: 6) { ForEach([("100 MB", Int64(100_000_000)), ("1 GB", 1_000_000_000), ("10 GB", 10_000_000_000)], id: \.1) { s in Button("Over \(s.0)") { m.bigSize = s.1; m.picked = [] }.buttonStyle(Chip(chosen: m.bigSize == s.1)).accessibilityAddTraits(m.bigSize == s.1 ? .isSelected : []) } }.padding(.bottom, 6) }
            if m.tool == .copies && !l.isEmpty { Fine("The first of each set is the one worth keeping. Copies made in Finder can share their space, so less may be freed.").padding(.bottom, 4) }
            if m.busy == "" && l.isEmpty && m.closed > 0 { Go(sign: "lock", name: "Allow Broom in System Settings") { m.settings("com.apple.preference.security?Privacy_FilesAndFolders") } }
            ForEach(order, id: \.self) { g in let all = groups[g] ?? []; if g != "" || m.tool == .copies { Small(m.tool == .copies ? "\(all[0].name), \(sizes[g]?.count ?? 0) times" : g) }; ForEach(all) { row($0) } }
            if l.count > rows { Button("Show more (\(l.count - rows) left)") { rows += 100 }.buttonStyle(Wide()).padding(.top, 8) }
        } end: {
            if !l.isEmpty { Fine(m.picked.isEmpty ? "Tick what can go. It stays in the Trash until you empty it." : "\(m.picked.count) ticked" + (m.pickedBytes > 0 ? ", \(Say.size(m.pickedBytes))" : "") + ". It stays in the Trash until you empty it."); Button("Move \(m.picked.isEmpty ? "" : "\(m.picked.count) ")to the Trash") { m.askTrash() }.buttonStyle(Wide(main: true)).disabled(m.picked.isEmpty) }
            if let t = m.tool { Button("Look again") { m.run(t) }.buttonStyle(Wide()) } else { Button("Back to the apps") { m.go(.apps) }.buttonStyle(Wide()) }
        }
    }
    private func row(_ c: Choice) -> some View {
        let on = m.picked.contains(c.id)
        return HStack(spacing: 4) {
            Press(act: { m.pick(c) }) { HStack(spacing: 9) { Tick(on: on).scaleEffect(0.8); if m.tool == .shots || m.tool == .similar { Thumb(path: c.path) } else { Pic(app: c.path, size: 24) }; VStack(alignment: .leading, spacing: 1) { Text(c.name).lineLimit(1).truncationMode(.middle); Text([c.empty ? "" : c.sized ? Say.size(c.bytes) : "Size unknown", c.note].filter { $0 != "" }.joined(separator: ". ")).font(C.font(12)).foregroundColor(C.soft).lineLimit(2) } }.padding(.horizontal, 5).padding(.vertical, 6) }.accessibilityValue(on ? "ticked" : "not ticked")
            Button { m.show(c.path) } label: { Image(systemName: "folder") }.buttonStyle(Chip()).help("Show in Finder").accessibilityLabel("Show \(c.name) in Finder")
        }.padding(.leading, -5)
    }
}
struct Chip: ButtonStyle { // a small button
    var chosen = false; @State private var over = false; @Environment(\.isEnabled) var on
    func makeBody(configuration c: Configuration) -> some View { c.label.font(.system(size: 12 * C.k, weight: chosen ? .semibold : .regular)).lineLimit(1).fixedSize().padding(.horizontal, 9).frame(height: 27 * C.k).foregroundColor(chosen ? (C.light ? H.cream : H.ink) : C.cream).background(RoundedRectangle(cornerRadius: 6).fill(chosen ? C.cream : C.panelHi)).overlay { if over && on { RoundedRectangle(cornerRadius: 6).inset(by: -1.5).stroke(C.cream, lineWidth: 2) } }.opacity(on ? (c.isPressed ? 0.7 : 1) : 0.45).contentShape(Rectangle()).onHover { over = $0 } }
}

// ---- Startup: a block for each helper. Click one and it falls asleep

struct StartStage: View {
    @EnvironmentObject var m: Model; @Namespace private var space
    private func shelf(_ name: String, _ l: [Starter], _ ink: Color) -> some View {
        Group { if !l.isEmpty { VStack(alignment: .leading, spacing: 10) { Text(name).font(C.title(18)).foregroundColor(ink).accessibilityAddTraits(.isHeader)
            LazyVGrid(columns: [GridItem(.adaptive(minimum: 104), spacing: 10)], alignment: .leading, spacing: 14) { ForEach(l) { s in block(s, ink).matchedGeometryEffect(id: s.id, in: space) } } }.padding(.bottom, 18) } }
    }
    private func block(_ s: Starter, _ ink: Color) -> some View {
        let lock = s.lock != "", i = abs(s.label.hashValue) % 3
        return Thing(Tip(name: s.name, value: lock ? "Better left alone" : s.on ? "Starts by itself" : "Asleep", does: lock ? s.lock : (s.does == "" ? "" : s.does + ". ") + (s.on ? "Click to turn it off" : "Click to turn it on again")), RoundedRectangle(cornerRadius: 12), act: lock ? nil : { withAnimation(C.ease(0.45)) { m.turn(s, !s.on) } }) {
            VStack(spacing: 6) {
                ZStack { RoundedRectangle(cornerRadius: 13).fill(lock ? H.shape : s.on ? [H.coral, H.cream, H.plum][i] : H.shape); RoundedRectangle(cornerRadius: 13).strokeBorder(H.ink.opacity(0.5), lineWidth: 1.5); if s.icon != "" { Pic(app: s.icon, size: 38) } else { Sign(name: "gearshape", size: 28).foregroundColor(s.on && !lock && i < 2 ? H.ink : H.cream) } }.frame(width: 62, height: 62).rotationEffect(.degrees(s.on ? 0 : 90)).opacity(s.on ? 1 : 0.75).overlay(alignment: .topTrailing) { if !s.on { Text("z z").font(C.title(15)).foregroundColor(ink).offset(x: 16, y: -8) } }
                Text(s.name).font(.system(size: 12 * C.k, weight: .medium)).foregroundColor(ink).lineLimit(2).multilineTextAlignment(.center).frame(height: 32 * C.k, alignment: .top)
            }.padding(8).frame(maxWidth: .infinity)
        }
    }
    var body: some View {
        let l = m.starters ?? [], lit = !m.loose.isEmpty, ink = lit ? H.ink : H.cream
        VStack(spacing: 0) { ScrollView { VStack(alignment: .leading, spacing: 0) {
            shelf("Start by themselves", l.filter { $0.on && $0.lock == "" }, ink); shelf("Asleep", l.filter { !$0.on && $0.lock == "" }, ink); shelf("Better left alone", l.filter { $0.lock != "" }, ink)
            if m.starters != nil && l.isEmpty { Text("Nothing extra starts by itself").font(C.title(20)).foregroundColor(ink).padding(.top, 60) }
        }.padding(.horizontal, 28).padding(.vertical, 24).frame(maxWidth: .infinity, alignment: .leading) }
            Canvas { c, s in c.box(0, s.height - 12, s.width, 12, H.wall); c.translateBy(x: s.width - 250, y: s.height - 12); c.box(120, -66, 84, 9, H.ink); c.box(128, -58, 9, 58, H.ink); c.box(187, -58, 9, 58, H.ink); c.line("M144-122L132-112M180-122L192-112", H.coral, 9); c.dot(162, -98, 31, H.ink); c.dot(162, -98, 24, H.cream); c.line("M162-113V-98L173-91", H.ink, 5) }.frame(height: 146).accessibilityHidden(true)
                .overlay { GeometryReader { g in LiveCat(k: 0.85, stir: l.map { $0.on ? "1" : "0" }.joined(), ink: ink).at(g.size.width - 199, 134) } }
        }.background(lit ? H.violet : H.calm).onAppear { m.readStartup() }
    }
}

struct StartPanel: View {
    @EnvironmentObject var m: Model
    var body: some View {
        let l = m.loose
        Panel("Startup", "What starts by itself when you log in.") {
            if !l.isEmpty { Small("Do you need \(l.count == 1 ? "this one" : "these") right away?"); ForEach(l) { s in Fact(s.name, note: s.company, app: s.icon, sign: "gearshape") { Toggle("", isOn: Binding(get: { s.on }, set: { m.turn(s, $0) })).toggleStyle(Switch()).labelsHidden().accessibilityLabel(s.name) } } }
            Small("Good to know"); Fine("Turning a helper off doesn't remove its app. Some helpers look for updates, so that app may not update by itself any more.")
            Small("More"); Go(sign: "person.crop.circle", name: "Apps that open at login") { m.settings("com.apple.LoginItems-Settings.extension") }; Fine("macOS keeps this list itself, under General, Login Items.")
        } end: { if !l.isEmpty { Button(l.count == 1 ? "Turn it off" : "Turn off all \(l.count)") { m.turnAll(l, false) }.buttonStyle(Wide(main: true)); Button("Keep \(l.count == 1 ? "it" : "them") on") { m.keepLoose() }.buttonStyle(Wide()) } }
    }
}

// ---- Apps: all of them on shelves. A big one takes more space

struct AppStage: View {
    @EnvironmentObject var m: Model
    var body: some View {
        let l = m.sorted, most = Double(max(1, m.apps.compactMap { m.sizes[$0.path] }.max() ?? 1))
        VStack(spacing: 0) {
            HStack(spacing: 6) { Text("Sort by").font(C.font(12)).foregroundColor(C.soft).padding(.trailing, 2).accessibilityHidden(true); ForEach(["Name", "Size", "RAM", "Processor", "Company"], id: \.self) { s in Button(s) { m.sort = s }.buttonStyle(Chip(chosen: m.sort == s)).accessibilityLabel("Sort by \(s)").accessibilityAddTraits(m.sort == s ? .isSelected : []) }; Spacer(minLength: 6) }.padding(.horizontal, 20).padding(.vertical, 11).background(C.panel).overlay(alignment: .bottom) { Rectangle().fill(C.rule).frame(height: 1) }
            GeometryReader { g in let n = max(3, Int((g.size.width - 32) / 112)), w = (g.size.width - 32) / CGFloat(n)
                ScrollView { VStack(spacing: 0) {
                    if l.isEmpty { VStack(spacing: 12) { Cat().frame(width: 100, height: 138); Text(m.readingApps ? "Reading your apps…" : "No app found").font(C.title(18)).foregroundColor(H.cream) }.padding(.top, 90) }
                    ForEach(Array(stride(from: 0, to: l.count, by: n)), id: \.self) { i in VStack(spacing: 0) {
                        HStack(alignment: .bottom, spacing: 0) { ForEach(l[i..<min(l.count, i + n)]) { a in app(a, w, most) }; Spacer(minLength: 0) }; Rectangle().fill(H.ink).frame(height: 7).padding(.horizontal, -4)
                        HStack(alignment: .top, spacing: 0) { ForEach(l[i..<min(l.count, i + n)]) { a in Text(a.name).font(.system(size: 12 * C.k, weight: m.chosen == a ? .bold : .medium)).lineLimit(2).multilineTextAlignment(.center).foregroundColor(H.cream).padding(.horizontal, 5).frame(width: w).accessibilityHidden(true) }; Spacer(minLength: 0) }.padding(.top, 5).frame(height: 38 * C.k, alignment: .top) }.padding(.top, 12) }
                }.padding(.horizontal, 16).padding(.bottom, 16) }
            }
            if !l.isEmpty { Canvas { c, s in c.box(0, s.height - 10, s.width, 10, H.wall) }.frame(height: 82).accessibilityHidden(true).overlay { GeometryReader { g in LiveCat(k: 0.55, stir: "\(m.chosen?.path ?? "")\(m.sort)", left: true).at(g.size.width - 62, 72) } } } // the cat on the floor under the shelves
        }.background(H.calm).onDisappear { m.appFind = "" }
    }
    private func app(_ a: AppItem, _ w: CGFloat, _ most: Double) -> some View {
        let b = m.sizes[a.path], s = 38 + 42 * sqrt(Double(b ?? 0) / most), bad = m.seals[a.path]?.seal == .suspicious, new = m.newer?.contains { $0.id.localizedCaseInsensitiveContains(a.name) } ?? false
        return Thing(Tip(name: a.name, value: b.map(Say.size) ?? "", does: bad ? "Its signature looks wrong. Click to see more" : new ? "A newer version is there. Click to see more" : "Click to see more, or to remove it"), RoundedRectangle(cornerRadius: 10), chosen: m.chosen == a) { m.chosen = a; if m.page != .apps { m.go(.apps) } } inside: { Pic(app: a.path, size: s).overlay(alignment: .topTrailing) { if bad || new { Image(systemName: bad ? "exclamationmark.triangle.fill" : "arrow.up.circle.fill").font(.system(size: 17)).foregroundStyle(H.ink, H.coral) } }.frame(width: max(44, w - 14), height: 86, alignment: .bottom) }.padding(.horizontal, 7).padding(.bottom, 2)
    }
}

struct AppPanel: View {
    @EnvironmentObject var m: Model
    var body: some View {
        if let a = m.chosen, m.apps.contains(a) {
            let use = m.uses[a.path], seal = m.seals[a.path]
            Panel(a.name, a.company == "" ? (a.store ? "From the App Store" : "No company named") : a.company) {
                Pic(app: a.path, size: 72).padding(.bottom, 8); if a.version != "" { Fact("Version", a.version) }; Fact("Size", m.sizes[a.path].map(Say.size) ?? "…"); Fact("From", a.store ? "App Store" : "Not the App Store"); if let u = use { Fact("RAM now", Say.ram(u.memory)); Fact("Processor now", "\(Int(u.cpu.rounded()))%") } else { Fact("Now", "Not open") }
                if let s = seal { Small(s.seal == .confirmed ? "The company is confirmed" : s.seal == .unknown ? "The company is unknown" : "It looks suspicious"); HStack(alignment: .firstTextBaseline, spacing: 7) { Image(systemName: s.seal == .confirmed ? "checkmark.seal" : s.seal == .unknown ? "questionmark.circle" : "exclamationmark.triangle").foregroundColor(s.seal == .confirmed ? C.level(0) : s.seal == .unknown ? C.soft : C.level(2)); Fine(s.note) } }
                if a.keep != "" { Small("Better to keep it"); Fine("It \(a.keep).") }
            } end: { if Apps.mayRemove(a) { Fine("It goes to the Trash. Then you see what it left behind."); Button(a.keep == "" ? "Remove \(a.name)" : "Remove it anyway") { m.askRemove(a) }.buttonStyle(Wide(main: a.keep == "")) }; Button("Show in Finder") { m.show(a.path) }.buttonStyle(Wide()); Button("All apps") { m.chosen = nil }.buttonStyle(Wide()) }
        } else {
            let odd = m.seals.values.filter { $0.seal == .suspicious }.count, open = m.apps.filter { m.uses[$0.path] != nil }.sorted { m.uses[$0.path]!.memory > m.uses[$1.path]!.memory }.prefix(6)
            Panel("Apps", "\(Say.count(m.apps.count, "app", "apps")), \(Say.size(m.sizes.values.reduce(0, +))). Those inside macOS aren't here.") {
                if !open.isEmpty { Small("Open now, by RAM"); ForEach(open) { a in Press(act: { m.chosen = a }) { Fact(a.name, Say.ram(m.uses[a.path]!.memory), app: a.path).padding(.horizontal, 5) }.padding(.horizontal, -5) } }
                Small("Who made them?"); Fine(m.seals.isEmpty ? "Each app names its own company. Broom can check which names are real." : "\(m.seals.count) checked, \(odd == 0 ? "none is" : "\(odd) \(odd == 1 ? "is" : "are")") suspicious."); Go(sign: "checkmark.seal", name: m.seals.isEmpty ? "Check the companies" : "Check them again") { m.askSeals() }
            } end: { Button("App updates") { m.go(.updates) }.buttonStyle(Wide(main: m.newer?.isEmpty != true)) }
        }
    }
}

struct UpdatePanel: View {
    @EnvironmentObject var m: Model
    var body: some View {
        Panel("App updates", "Newer versions of your apps.") {
            if Updates.brew != nil { Small("From Homebrew"); if let l = m.newer { if l.isEmpty { Fine("All up to date.") }; ForEach(l) { n in Fact(n.id, note: "\(n.have) to \(n.new)", sign: "arrow.up.circle") { Button("Update") { m.askUpdate(n) }.buttonStyle(Chip()).disabled(m.busy != "").accessibilityLabel("Update \(n.id)") } } } else { Fine("Broom can ask Homebrew. It needs the internet.") } }
            Small("From somewhere else"); Go(sign: "bag", name: "App Store") { m.open("macappstore://showUpdatesPage") }; Go(sign: "gearshape", name: "macOS itself") { m.settings("com.apple.Software-Update-Settings.extension") }; Fine("Most other apps look for updates themselves. Open the app and choose its name in the menu bar, then Check for Updates.").padding(.top, 6)
        } end: { if Updates.brew != nil { Button(m.newer == nil ? "Look for updates" : "Look again") { m.askUpdates() }.buttonStyle(Wide(main: m.newer == nil)) }; Button("Back to the apps") { m.go(.apps) }.buttonStyle(Wide()) }
    }
}

// ---- Health and Safety: the boards. Their parts can be pressed, and Broom's broom goes to the one it looks at

struct BoardStage<P: Identifiable>: View {
    let scene: Scene3D, parts: [P], at: (P) -> CGPoint, // the middle of the part, in the picture of 590 by 400
    name: (P) -> String, value: (P) -> String, level: (P) -> Int?, chosen: (P) -> Bool, busy: Bool, act: (P) -> Void
    var body: some View {
        GeometryReader { g in let k = min(g.size.width / 620, g.size.height / 470), ox = g.size.width / 2, oy = g.size.height / 2
            ZStack(alignment: .topLeading) {
                H.calm; Canvas { c, s in c.shape("M0 \(s.height * 0.62)H\(s.width)V\(s.height)H0Z", H.wall.opacity(0.45)) }.accessibilityHidden(true)
                LiveCat(k: 0.62 * max(1, k), stir: parts.map { chosen($0) ? "1" : "0" }.joined()).at(64 * max(1, k), g.size.height - 14) // in the corner, next to the board
                scene.frame(width: 590 * k, height: 400 * k).offset(x: ox - 295 * k, y: oy - 200 * k).allowsHitTesting(false)
                ForEach(parts) { p in let a = at(p), w = 122 * k, h = 100 * k
                    Thing(Tip(name: name(p), value: value(p) == "" ? "Not checked yet" : value(p), does: busy ? "" : "Click to see more"), RoundedRectangle(cornerRadius: 14), chosen: chosen(p), act: busy ? nil : { act(p) }) {
                        Color.clear.frame(width: w, height: h)
                    }.frame(width: w, height: h).offset(x: ox + (a.x - 295) * k - w / 2, y: oy + (a.y - 200) * k - h / 2 + 8 * k)
                }
                ForEach(parts) { p in let a = at(p), l = level(p), w = 122 * k, h = 100 * k // the names stand above every border
                        VStack(spacing: 0) { Color.clear.frame(height: h - 28 * C.k); HStack(spacing: 6) { if let l = l { Image(systemName: C.sign(l)).font(.system(size: 11, weight: .bold)).foregroundColor(C.level(l)) }; Text(name(p)).font(.system(size: 12.5 * C.k, weight: .semibold)).foregroundColor(C.cream).lineLimit(1).fixedSize() }.padding(.horizontal, 10).frame(height: 24 * C.k).background(Capsule().fill(C.panel)).overlay(Capsule().stroke(C.line, lineWidth: 1)) }.frame(width: w).frame(height: h).offset(x: ox + (a.x - 295) * k - w / 2, y: oy + (a.y - 200) * k - h / 2 + 8 * k).allowsHitTesting(false).accessibilityHidden(true)
                }
            }
        }
    }
}

struct HealthStage: View {
    @EnvironmentObject var m: Model
    var body: some View {
        BoardStage(scene: Scene3D(parts: m.parts, busy: m.part, running: m.busy != "" && m.part != nil, desk: !m.hasBattery, names: false), parts: Part.allCases, at: { [.start: CGPoint(x: 295, y: 101), .slow: CGPoint(x: 295, y: 182), .heat: CGPoint(x: 450, y: 184), .junk: CGPoint(x: 122, y: 184), .battery: CGPoint(x: 206, y: 244), .storage: CGPoint(x: 346, y: 266)][$0]! }, name: { $0.name(!m.hasBattery) }, value: { m.parts[$0]?.value ?? "" }, level: { p in m.parts[p].flatMap { ["good": 0, "care": 1, "warn": 2][$0.state] } }, chosen: { m.page == .problem($0) }, busy: m.busy != "") { p in m.checkedNow || [.storage, .junk, .start].contains(p) ? m.result(p) : m.problem(p) }
    }
}

struct SafeStage: View {
    @EnvironmentObject var m: Model
    var body: some View {
        let g = m.guards, s = g.mapValues { ["good", "care", "warn"][$0] }.merging(m.guarded.map { [$0: "busy"] } ?? [:]) { $1 }
        BoardStage(scene: Scene3D(safety: s, busy: m.guarded), parts: Guard.allCases, at: { [.wifi: CGPoint(x: 295, y: 100), .check: CGPoint(x: 295, y: 186), .camera: CGPoint(x: 448, y: 170), .extensions: CGPoint(x: 137, y: 183), .weak: CGPoint(x: 200, y: 242), .virus: CGPoint(x: 339, y: 264)][$0]! }, name: { $0.name }, value: { x in g[x].map { $0 == 0 ? "Looks fine" : "Needs a look" } ?? "" }, level: { g[$0] }, chosen: { m.guardian == $0 && m.page == .safety }, busy: m.busy != "") { x in if m.page != .safety { m.go(.safety) }; m.guardian = x }
    }
}

struct HealthPanel: View {
    @EnvironmentObject var m: Model; private let clock = Timer.publish(every: 5, on: .main, in: .common).autoconnect()
    var body: some View {
        if m.busy == "Checking the Mac" {
            Panel("Health", m.part.map { "Looking at " + $0.name(!m.hasBattery).lowercased() + "." } ?? "Nearly done.") { ForEach(Part.allCases) { p in let s = m.parts[p]; Fact(p.name(!m.hasBattery), s == nil ? "" : s!.state == "busy" ? "Looking…" : s!.value) } } end: { EmptyView() }
        } else {
            Panel("Health", m.checkedNow ? m.checkText + "." : "What this Mac is doing right now.") {
                if m.toWeek { Week() }; Worries(); if m.checkedNow && !m.worries.isEmpty { Small("Right now") }; Now(); let d = Probe.disk(); Fact("Storage", "\(Say.size(d.free)) free"); if let b = m.battery { Fact("Battery health", "\(b.health)%") }
                Small("Using RAM, the biggest first"); Fact("macOS and shared helpers", Say.ram(m.system), sign: "laptopcomputer"); ForEach(m.running) { Runner(u: $0) }
                if !m.toWeek { Week() }; Go(sign: "waveform.path.ecg", name: "Open Activity Monitor") { NSWorkspace.shared.open(URL(fileURLWithPath: "/System/Applications/Utilities/Activity Monitor.app")) }
            } end: { Button(m.checkedNow ? "Check again" : "Check the health") { m.askCheck() }.buttonStyle(Wide(main: !m.checkedNow)) }.onReceive(clock) { _ in if m.ask == nil { m.readHealth() } }.onDisappear { m.toWeek = false }
        }
    }
}
struct Runner: View { @EnvironmentObject var m: Model; let u: Use; var body: some View { Fact(u.name, Say.ram(u.memory), note: u.lock != "" ? u.lock.prefix(1).uppercased() + u.lock.dropFirst() : u.window ? "" : "In the background", app: u.path.hasSuffix(".app") ? u.path : "", sign: "gearshape") { if u.lock == "" { Button(u.window ? "Close" : "End") { m.askClose(u) }.buttonStyle(Chip()).accessibilityLabel("\(u.window ? "Close" : "End") \(u.name)") } } } }
struct Week: View {
    @EnvironmentObject var m: Model
    var body: some View { let looks = RamLog.looks(), l = RamLog.week(looks), on = Job.ram.on
        Small("RAM this week"); OnOff(name: "Note it every 30 minutes", on: on) { _ in m.askWeek() }; Fine(l.isEmpty ? (on ? "The first numbers come in a moment." : "Shows which apps use the most RAM over a week.") : "Average while running, since \(Say.date(looks[0].when)).").padding(.top, 5); ForEach(l.prefix(12)) { u in Fact(u.name, Say.ram(u.average), note: "Up to \(Say.ram(u.most))", app: u.path.hasSuffix(".app") ? u.path : "", sign: "gearshape") }
    }
}

struct PartPanel: View {
    @EnvironmentObject var m: Model; let part: Part
    var body: some View {
        Panel(part.name(!m.hasBattery), "What Broom found, and what helps.") {
            ForEach(m.findings(part)) { f in VStack(alignment: .leading, spacing: 7) { HStack(alignment: f.level == nil && f.app != "" ? .center : .firstTextBaseline, spacing: 8) { if let l = f.level { Image(systemName: C.sign(l)).foregroundColor(C.level(l)) } else if f.app != "" { Pic(app: f.app, size: 20) }; Text(f.title).fontWeight(.medium).fixedSize(horizontal: false, vertical: true) }; Fine(f.note); if f.button != "" { Button(f.button) { f.go() }.buttonStyle(Chip()).accessibilityLabel("\(f.button): \(f.title)") } }.padding(.vertical, 9).overlay(alignment: .bottom) { Rectangle().fill(C.rule).frame(height: 1) } }
            if part == .battery { let l = BatteryLog.all().sorted { $0.key > $1.key }; if !l.isEmpty { Small("Month by month"); ForEach(l.prefix(24), id: \.key) { x in Fact(BatteryLog.name(x.key), "\(x.value)%") } } }
        } end: { Button("Back to Health") { m.go(.health) }.buttonStyle(Wide()) }
    }
}

struct SafePanel: View {
    @EnvironmentObject var m: Model
    private func rows(_ l: [Sure]) -> some View { let parts = l.reduce(into: [String]()) { if !$0.contains($1.part) { $0.append($1.part) } }; return ForEach(parts, id: \.self) { p in if p != "" && p != Trackers.part { Small(p) }; ForEach(l.filter { $0.part == p }) { Odd(s: $0) } } }
    @ViewBuilder private var found: some View {
        if let s = m.one { Odd(s: s) }
        ForEach(m.bad ?? []) { c in VStack(alignment: .leading, spacing: 7) { HStack(alignment: .firstTextBaseline, spacing: 8) { Image(systemName: C.sign(2)).foregroundColor(C.level(2)); Text(c.name).fontWeight(.medium) }; Fine("\(c.note), in \(Place.short((c.path as NSString).deletingLastPathComponent))" + (Files.allowed(c.path) ? "" : ". You can remove it in the Apps room")); HStack(spacing: 8) { Button("Show") { m.show(c.path) }.buttonStyle(Chip()).accessibilityLabel("Show \(c.name) in Finder"); if Files.allowed(c.path) { Button("Move to Trash") { m.askBad(c) }.buttonStyle(Chip()).disabled(m.busy != "").accessibilityLabel("Move \(c.name) to the Trash") } } }.padding(.vertical, 9) }
    }
    var body: some View {
        if m.busy.hasPrefix("Checking") { let g = m.guards; Panel("Safety", m.guarded.map { "Looking at " + ($0 == .wifi ? $0.name : $0.name.lowercased()) + "." } ?? "Nearly done.") { ForEach(Guard.order) { x in Fact(x.name, m.guarded == x ? "Looking…" : g[x].map { $0 == 0 ? "Looks fine" : "Needs a look" } ?? "") } } end: { EmptyView() } }
        else if m.newest == "trackers", m.guardian == nil, let t = m.trackers { Panel("Tracker help", "The privacy setting in each browser. You choose there.") { rows(t) } end: { Button("Back to Safety") { m.newest = "check" }.buttonStyle(Wide()) } }
        else if let g = m.guardian {
            let l: [Sure]? = [.check: m.safe, .weak: m.weak, .wifi: m.wifi, .extensions: m.added, .camera: m.cameras][g] ?? nil
            Panel([.check: "Protection", .camera: "Camera and microphone"][g] ?? g.name, [.check: "How macOS protects itself, what starts by itself, and internet settings.", .weak: "Old apps, missing updates and unsafe settings.", .wifi: "If the network you're on is protected.", .extensions: "What each one can read and change.", .camera: "Which apps may use them, and the screen.", .virus: !m.scanner ? "Needs ClamAV, a free virus scanner." : m.scanned == "" ? "Not scanned yet." : "Last scan: \(m.scanned)."][g]!) {
                if g == .virus { found; Small("One file"); Fine("Before you open a download. Drop it anywhere on this window, or choose it."); Go(sign: "doc.viewfinder", name: "Choose a file") { m.chooseOne() } } else if let l = l { if l.isEmpty { Fine("Nothing found.") }; rows(l) } else { Fine("Not checked yet. Broom only looks, and nothing leaves this Mac.") }
            } end: {
                Button(g == .virus ? (m.scanner ? "Scan for viruses" : "Get ClamAV") : l == nil ? "Look now" : "Look again") { switch g { case .check: m.askSafety(); case .weak: m.askWeak(); case .wifi: m.askWifi(); case .extensions: m.askExtensions(); case .camera: m.askUses(); case .virus: m.scanner ? m.askVirus() : m.getScanner() } }.buttonStyle(Wide(main: g == .virus ? m.scanned == "" : l == nil)); Button("All of Safety") { m.guardian = nil }.buttonStyle(Wide())
            }
        } else {
            let o = m.overview, l = m.odds
            Panel(o.title, o.level == nil || o.next != .none ? o.note + "." : l.isEmpty ? "Broom looks when you ask." : "Here is what, and what helps.") {
                if m.bad?.isEmpty == false || m.one != nil { found }; ForEach(l) { Odd(s: $0) }
                Small("More"); Go(sign: "doc.viewfinder", name: "Scan one file") { m.chooseOne() }; Go(sign: "hand.raised", name: "Tracker help") { m.showTrackers() }; Go(sign: "globe", name: "Clear browser history") { m.go(.browsers) }; Go(sign: "checkmark.seal", name: "Check who made your apps") { m.go(.apps); m.askSeals() }; OnOff(name: "Weekly safety reminder", note: "Offers the check when you open Broom", on: Weekly.safety.on) { m.setWeekly(.safety, $0) }
            } end: { if o.next != .none && o.next != .check { Button([.scan: m.scanner ? "Scan for viruses" : "Get ClamAV", .weak: "Look for weak spots", .wifi: "Check the Wi-Fi", .extensions: "Look at the extensions", .uses: "Look at the camera"][o.next] ?? "Look") { m.next(o.next) }.buttonStyle(Wide(main: true)) }; Button(m.safe == nil ? "Check the safety" : "Check it all again") { m.askSafety() }.buttonStyle(Wide(main: m.safe == nil && (o.next == .check || o.next == .none))) }
        }
    }
}

struct BrowserPanel: View {
    @EnvironmentObject var m: Model
    var body: some View { Panel("Browser history", "You clear it in the browser itself. Broom never touches history, cookies or passwords.") { ForEach(Browsers.all, id: \.1) { b in if let u = NSWorkspace.shared.urlForApplication(withBundleIdentifier: b.1) { Fact(b.0, note: b.2, app: u.path) { Button("Open") { NSWorkspace.shared.openApplication(at: u, configuration: .init()) }.buttonStyle(Chip()).accessibilityLabel("Open \(b.0)") } } }; Fine("Cookies keep you signed in. If you clear them, you have to sign in to websites again.").padding(.top, 10) } end: { Button("Back to Safety") { m.go(.safety) }.buttonStyle(Wide()) } }
}

// ---- the Diary: what Broom did, and what it noticed

struct Diary: View {
    @EnvironmentObject var m: Model
    private struct Entry: Identifiable { let id: String, when: Date, title: String, note: String, sign: String, page: String }
    var body: some View {
        let news = m.page == .notices, l = news ? Notices.all().map { Entry(id: "\($0.id)", when: $0.when, title: $0.title, note: $0.text, sign: "bell", page: $0.page) } : m.past.map { Entry(id: "\($0.id)", when: $0.when, title: $0.title, note: $0.note, sign: $0.symbol, page: "") }, days = Dictionary(grouping: l) { Calendar.current.startOfDay(for: $0.when) }.sorted { $0.key > $1.key }
        ScrollView { VStack(alignment: .leading, spacing: 0) {
            HStack(spacing: 6) { Button("What Broom did") { m.go(.history) }.buttonStyle(Chip(chosen: !news)).accessibilityAddTraits(news ? [] : .isSelected); Button("What Broom noticed") { m.go(.notices) }.buttonStyle(Chip(chosen: news)).accessibilityAddTraits(news ? .isSelected : []); Spacer()
                if news { Button("Look now") { m.askLook() }.buttonStyle(Chip()).disabled(m.busy != "") } else if !l.isEmpty { Button("Clear the diary") { m.ask = Ask(title: "Clear the history?", text: "The list goes. It changes nothing else.", yes: "Clear") { History.clear(); m.past = [] } }.buttonStyle(Chip()) } }.padding(.bottom, 26)
            if l.isEmpty { HStack(spacing: 26) { Cat().frame(width: 110, height: 152); VStack(alignment: .leading, spacing: 5) { Text(news ? "Nothing new" : "An empty page").font(C.title(24)); Fine(news ? (Job.daily.on ? "Broom looks once a day." : "The daily look is off. You can turn it on in Settings.") : "What you clean or remove is written down here. Only on this Mac.") } }.padding(.top, 60) }
            ForEach(days, id: \.key) { d in HStack(alignment: .top, spacing: 24) {
                VStack(alignment: .leading, spacing: 0) { Text(Calendar.current.isDateInToday(d.key) ? "Today" : Calendar.current.isDateInYesterday(d.key) ? "Yesterday" : Say.date(d.key)).font(C.title(20)); Text(Say.count(d.value.count, "entry", "entries")).font(C.font(12)).foregroundColor(C.soft) }.frame(width: 150 * C.k, alignment: .leading)
                VStack(spacing: 0) { ForEach(d.value) { e in HStack(alignment: .top, spacing: 13) { Sign(name: e.sign, size: 18).foregroundColor(C.soft).frame(width: 24); VStack(alignment: .leading, spacing: 2) { Text(e.title).fontWeight(.medium); if e.note != "" { Fine(e.note) } }; Text(Say.time(e.when)).font(C.font(12)).foregroundColor(C.soft); if e.page != "" { Button("Open") { m.go(.named(e.page)) }.buttonStyle(Chip()).accessibilityLabel("Open: \(e.title)") } }.padding(.vertical, 10).overlay(alignment: .bottom) { Rectangle().fill(C.rule).frame(height: 1) } } }
            }.padding(.bottom, 26) }
        }.padding(.horizontal, 34).padding(.vertical, 24).frame(maxWidth: 860, alignment: .leading).frame(maxWidth: .infinity) }.background(C.back)
    }
}

// ---- Settings: the list at the left, as in System Settings

struct Choices: View {
    @EnvironmentObject var m: Model; @State private var serial = ""
    private func tab(_ p: Page, _ sign: String, _ n: String) -> some View { Press(chosen: m.page == p, act: { m.go(p) }) { HStack(spacing: 10) { Sign(name: sign, size: 17).frame(width: 22); Text(n) }.padding(.horizontal, 9).frame(height: 34 * C.k) }.accessibilityAddTraits(m.page == p ? .isSelected : []) }
    private func flip(_ key: String, _ or: Bool, _ n: String, _ note: String = "") -> some View { OnOff(name: n, note: note, on: Prefs.on(key, or)) { m.set(key, $0) } }
    private func title(_ t: String, _ n: String = "") -> some View { VStack(alignment: .leading, spacing: 4) { Text(t).font(C.title(25)).accessibilityAddTraits(.isHeader); if n != "" { Fine(n) } }.padding(.bottom, 6) }
    var body: some View {
        HStack(spacing: 0) {
            VStack(alignment: .leading, spacing: 4) { tab(.settings, "slider.horizontal.3", "Settings"); tab(.mac, m.hasBattery ? "laptopcomputer" : "desktopcomputer", "This Mac"); tab(.account, "person", "Account"); tab(.about, "info.circle", "About Broom"); Spacer() }.padding(12).frame(width: 190 * (C.bigger ? 1.1 : 1)).background(C.panel); Rectangle().fill(C.rule).frame(width: 1)
            ScrollView { VStack(alignment: .leading, spacing: 0) {
                switch m.page {
                case .mac: title(Probe.macName(), "\(Probe.model()). \(Probe.system())"); ForEach(Probe.facts(), id: \.name) { f in Fact(f.name, f.value, sign: f.symbol) }; Fact("Serial number", serial, note: serial == "" ? "Hidden. Only share it with Apple or a repair shop" : "", sign: "number") { Button(serial == "" ? "Show" : "Hide") { serial = serial == "" ? Probe.serial() : "" }.buttonStyle(Chip()).accessibilityLabel(serial == "" ? "Show the serial number" : "Hide the serial number") }
                case .account: let a = Probe.account(); HStack(spacing: 16) { Group { if let p = a.picture { Image(nsImage: p).resizable().scaledToFill() } else { Sign(name: "person", size: 34) } }.frame(width: 64, height: 64).clipShape(Circle()).overlay(Circle().stroke(C.line, lineWidth: 2)).accessibilityHidden(true); title(a.name, a.login) }
                    Fact(a.admin ? "Administrator" : "Standard account", note: a.admin ? "You can install and remove apps for everyone" : "macOS asks for an administrator for some steps", sign: "key"); Go(sign: "gearshape", name: "Change your name, picture or password") { m.settings("com.apple.Users-Groups-Settings.extension") }; Fine("Your account on this Mac. Broom has no account of its own.").padding(.top, 10)
                case .about: HStack(alignment: .bottom, spacing: 22) { Cat().frame(width: 110, height: 152); title("Broom \(About.version) for Mac", "Developed by Markus with love ♥") }.padding(.bottom, 12)
                    Small("What you can count on"); Fact("Broom always asks first", sign: "text.bubble"); Fact("Broom sends nothing about you", note: "No ads, no tracking, no passwords read", sign: "lock"); Fact("Your own files go to the Trash", note: "Temporary files and caches are deleted right away", sign: "trash"); Small("Thanks"); Fact("Caprasimo and Quicksand", note: "The letters, by the Caprasimo Project Authors and Andrew Paglinawan. SIL Open Font License 1.1", sign: "textformat")
                default: title("How Broom looks"); StylePick(house: true) { m.choose(house: $0) }.padding(.vertical, 8); flip("light", false, "Light mode"); flip("animations", true, "Animations", NSWorkspace.shared.accessibilityDisplayShouldReduceMotion ? "Off in macOS, so Broom keeps still too" : ""); flip("bigger", false, "Bigger text", "Buttons grow too")
                    Small("Reminders"); OnOff(name: "Weekly cleaning", note: "Offers to clean when you open Broom", on: Weekly.cleaning.on) { m.setWeekly(.cleaning, $0) }; OnOff(name: "Weekly safety check", note: "Offers the safety check when you open Broom", on: Weekly.safety.on) { m.setWeekly(.safety, $0) }
                    Small("Notifications"); OnOff(name: "When a long task is done", note: "If another window is in front", on: Prefs.on("tell", true)) { m.setTell($0) }; OnOff(name: "Look once a day", note: "New apps, full storage, temporary files", on: Job.daily.on) { _ in m.askDaily() }; Go(sign: "app.badge", name: "macOS' notification settings") { m.settings("com.apple.Notifications-Settings.extension") }
                    Small("What Broom may do"); Go(sign: "lock", name: "Your permission") { m.takeBack() }; Go(sign: "checkmark.shield", name: "What macOS allows") { m.askMac(open: false) }; Go(sign: "folder", name: "Broom's own files") { NSWorkspace.shared.open(URL(fileURLWithPath: Place.data)) }
                    Small("Keyboard"); Fine("⌘F to search, ⌘R to refresh, Esc to go back, ⌘, for these settings. Tab moves through the rooms, and Return opens one.") }
            }.padding(.horizontal, 34).padding(.vertical, 26).frame(maxWidth: 640, alignment: .leading).frame(maxWidth: .infinity, alignment: .leading) }.background(C.back)
        }.font(C.font(14)).foregroundColor(C.cream)
    }
}

// ---- choosing the style

struct StylePick: View { // two pictures. The chosen one has a thick border and a tick
    let house: Bool, act: (Bool) -> Void
    private func one(_ h: Bool, _ name: String, _ note: String) -> some View {
        let on = h == house
        return Press2(on: on, act: { act(h) }) { VStack(alignment: .leading, spacing: 8) {
            Image(nsImage: Board.photo("style-\(h ? "house" : "classic")-\(C.light ? "light" : "dark")")).resizable().aspectRatio(contentMode: .fit).clipShape(RoundedRectangle(cornerRadius: 6)).overlay(RoundedRectangle(cornerRadius: 6).stroke(C.line, lineWidth: 1)); HStack(spacing: 8) { Image(systemName: on ? "checkmark.circle.fill" : "circle").foregroundColor(on ? C.cream : C.soft); VStack(alignment: .leading, spacing: 1) { Text(name).font(C.font(16)).foregroundColor(C.cream); Text(note).font(C.font(12)).foregroundColor(C.soft).fixedSize(horizontal: false, vertical: true) } } }.padding(10) }.accessibilityElement(children: .ignore).accessibilityLabel("\(name). \(note)").accessibilityAddTraits(on ? [.isButton, .isSelected] : .isButton).accessibilityAction { act(h) }
    }
    var body: some View { HStack(alignment: .top, spacing: 14) { one(false, "Classic", "Cards and a menu at the side"); one(true, "House", "Rooms, and a cat that cleans") } }
}
struct Press2<V: View>: View { let on: Bool, act: () -> Void; @ViewBuilder let inside: () -> V; @State private var over = false; var body: some View { Button(action: act) { inside().contentShape(Rectangle()) }.buttonStyle(.plain).overlay(RoundedRectangle(cornerRadius: 12).stroke(on || over ? C.cream : C.line, lineWidth: on ? 3 : over ? 2 : 1)).onHover { over = $0 } } }

struct StyleChoice: View { // once, after the first yes
    @EnvironmentObject var m: Model; @State private var house = false
    var body: some View {
        VStack(alignment: .leading, spacing: 16) {
            Text("How should Broom look?").font(C.font(20)).accessibilityAddTraits(.isHeader); Text("Both do the same. You can change it any time in Settings.").foregroundColor(C.body)
            StylePick(house: house) { house = $0 }; HStack { Spacer(); Button("Continue") { m.choose(house: house) }.buttonStyle(Soft(main: true)).keyboardShortcut(.defaultAction) }
        }.padding(28).frame(width: 760).background(RoundedRectangle(cornerRadius: 16).fill(C.panel)).overlay(RoundedRectangle(cornerRadius: 16).stroke(C.line, lineWidth: 1)).padding(24)
    }
}
