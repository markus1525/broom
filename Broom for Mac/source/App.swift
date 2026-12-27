import SwiftUI
import UserNotifications

final class Delegate: NSObject, NSApplicationDelegate, UNUserNotificationCenterDelegate {
    static var open: ((String) -> Void)?, wanted = "" // a press on a notification can come before the window is there
    func userNotificationCenter(_ c: UNUserNotificationCenter, didReceive r: UNNotificationResponse, withCompletionHandler done: @escaping () -> Void) {
        let page = r.notification.request.content.userInfo["page"] as? String ?? ""; DispatchQueue.main.async { if let o = Self.open { o(page) } else { Self.wanted = page }; done() }
    }
    func applicationShouldTerminateAfterLastWindowClosed(_ s: NSApplication) -> Bool { true }
    // Page Up, Page Down, Home and End move the page, as in other apps. SwiftUI doesn't do that by itself.
    func applicationDidFinishLaunching(_ n: Notification) {
#if !TEST
        UNUserNotificationCenter.current().delegate = self
#endif
        NSEvent.addLocalMonitorForEvents(matching: [.leftMouseDown, .rightMouseDown]) { Keys.last = false; NotificationCenter.default.post(name: Keys.mouse, object: nil); return $0 }
        NSEvent.addLocalMonitorForEvents(matching: .keyDown) { e in
            Keys.last = true
            if e.keyCode == 36 || e.keyCode == 49, let p = Keys.press, !(e.window?.firstResponder is NSText) { p(); return nil } // Return or Space on a part of a picture in House
            guard let k = e.specialKey, [.pageUp, .pageDown, .home, .end].contains(k), let w = e.window, !(w.firstResponder is NSText), let v = Self.pane(w.contentView), let d = v.documentView else { return e }
            let c = v.contentView, most = max(0, d.frame.height - c.bounds.height), page = c.bounds.height * 0.9, now = c.bounds.minY, up = d.isFlipped
            let to = k == .home ? (up ? 0 : most) : k == .end ? (up ? most : 0) : now + ((k == .pageDown) == up ? page : -page)
            c.scroll(to: NSPoint(x: c.bounds.minX, y: min(most, max(0, to)))); v.reflectScrolledClipView(c); return nil
        }
    }
    // The biggest part of the window that has more than fits.
    static func pane(_ v: NSView?) -> NSScrollView? {
        guard let v = v, !v.isHidden else { return nil }; if let s = v as? NSScrollView, let d = s.documentView, d.frame.height > s.contentView.bounds.height + 1 { return s }
        return v.subviews.compactMap { pane($0) }.max { $0.frame.width * $0.frame.height < $1.frame.width * $1.frame.height }
    }
}

// macOS can start Broom for a moment without a window, if the user turned that on. See Notices.swift.
@main enum Start {
    static func main() { switch CommandLine.arguments.dropFirst().first { case Job.daily.word: Notices.daily(); case Job.ram.word: RamLog.note(); default: BroomApp.main() } }
}

struct BroomApp: App {
    @NSApplicationDelegateAdaptor(Delegate.self) var delegate
    @StateObject private var m = Model()
    var body: some Scene {
        Window("Broom", id: "main") {
            Main().environmentObject(m).onAppear { let go = { (p: String) in if p != "" { m.go(.named(p)) } }; Delegate.open = go; go(Delegate.wanted); Delegate.wanted = "" }
#if TEST
                .onAppear { Shots.start(m) }
#endif
        }.windowStyle(.hiddenTitleBar).defaultSize(width: 986, height: 733).commands {
            CommandGroup(replacing: .appInfo) { Button("About Broom") { m.go(.about) } }
            CommandGroup(replacing: .appSettings) { Button("Settings…") { m.go(.settings) }.keyboardShortcut(",") }
            CommandGroup(replacing: .help) {}
            CommandMenu("Go") {
                Button("Back") { m.back() }.keyboardShortcut("[")
                Button("Back ") { m.back() }.keyboardShortcut(.escape, modifiers: [])
                Button("Search") { if !C.house && m.page != .apps { m.go(.home) }; DispatchQueue.main.async { m.wantsFind += 1 } }.keyboardShortcut("f")
                Button("Refresh") { m.refresh() }.keyboardShortcut("r")
            }
        }
    }
}
