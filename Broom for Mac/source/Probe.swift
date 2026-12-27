// What the Mac is doing right now, and what it is: RAM, processor, open apps, heat, battery, model. It only reads.
import AppKit
import Collaboration
import Foundation
import IOKit
import SystemConfiguration

struct Use: Identifiable {
    let name: String, path: String; var pids: [Int32], memory: Int64, cpu: Double, window = false, lock = ""
    var id: String { path }
}

struct Battery { var health: Int, cycles: Int, charge: Int, plugged: Bool, charging: Bool }

enum Probe {
    // ---- numbers

    static let ramTotal = Int64(ProcessInfo.processInfo.physicalMemory)

    // Counted like Activity Monitor: apps, what macOS holds on to, and what is compressed. Files kept ready for later don't count.
    static func ramUsed() -> Int64 {
        var s = vm_statistics64(), n = mach_msg_type_number_t(MemoryLayout<vm_statistics64>.size / MemoryLayout<integer_t>.size)
        let r = withUnsafeMutablePointer(to: &s) { $0.withMemoryRebound(to: integer_t.self, capacity: Int(n)) { host_statistics64(mach_host_self(), HOST_VM_INFO64, $0, &n) } }
        guard r == KERN_SUCCESS else { return 0 }
        let pages = Int64(s.internal_page_count) - Int64(s.purgeable_count) + Int64(s.wire_count) + Int64(s.compressor_page_count)
        return max(0, min(ramTotal, pages * Int64(vm_kernel_page_size)))
    }

    static func number(_ name: String) -> Int? {
        var v: Int64 = 0, size = MemoryLayout<Int64>.size; guard sysctlbyname(name, &v, &size, nil, 0) == 0 else { return nil }
        return size == 4 ? Int(Int32(truncatingIfNeeded: v)) : Int(v)
    }
    static func text(_ name: String) -> String {
        var size = 0; guard sysctlbyname(name, nil, &size, nil, 0) == 0, size > 0 else { return "" }
        var b = [CChar](repeating: 0, count: size); return sysctlbyname(name, &b, &size, nil, 0) == 0 ? String(cString: b) : ""
    }

    // A Mac fills its RAM on purpose. How hard macOS has to work for more is what counts: 0 fine, 1 busy, 2 full.
    static func ramLevel() -> Int { switch number("kern.memorystatus_vm_pressure_level") ?? 1 { case 4: return 2; case 2: return 1; default: return 0 } }

    private static func ticks() -> (busy: Double, all: Double) {
        var i = host_cpu_load_info(), n = mach_msg_type_number_t(MemoryLayout<host_cpu_load_info>.size / MemoryLayout<integer_t>.size)
        _ = withUnsafeMutablePointer(to: &i) { $0.withMemoryRebound(to: integer_t.self, capacity: Int(n)) { host_statistics(mach_host_self(), HOST_CPU_LOAD_INFO, $0, &n) } }
        let t = i.cpu_ticks, busy = Double(t.0) + Double(t.1) + Double(t.3); return (busy, busy + Double(t.2))
    }
    private static var before = (busy: 0.0, all: 0.0)
    // Since the last time it was asked.
    static func cpu() -> Double {
        let now = ticks(), was = before; before = now; guard now.all > was.all else { return 0 }
        return max(0, min(100, 100 * (now.busy - was.busy) / (now.all - was.all)))
    }

    static func disk() -> (free: Int64, total: Int64) {
        let v = try? URL(fileURLWithPath: Place.home).resourceValues(forKeys: [.volumeTotalCapacityKey, .volumeAvailableCapacityForImportantUsageKey, .volumeAvailableCapacityKey])
        let free = v?.volumeAvailableCapacityForImportantUsage ?? 0; return (free > 0 ? free : Int64(v?.volumeAvailableCapacity ?? 0), Int64(v?.volumeTotalCapacity ?? 1))
    }

    static func daysOn() -> Int {
        var t = timeval(), size = MemoryLayout<timeval>.size; guard sysctlbyname("kern.boottime", &t, &size, nil, 0) == 0 else { return 0 }
        return Int(Date().timeIntervalSince1970 - Double(t.tv_sec)) / 86400
    }

    static func heat() -> (text: String, level: Int) {
        switch ProcessInfo.processInfo.thermalState { case .fair: return ("A bit warm", 0); case .serious: return ("Hot", 1); case .critical: return ("Too hot", 2); default: return ("Normal", 0) }
    }
    static var lowPower: Bool { ProcessInfo.processInfo.isLowPowerModeEnabled }

    // ---- what is running

    static func path(of pid: Int32) -> String { var b = [CChar](repeating: 0, count: 4096); return proc_pidpath(pid, &b, 4096) > 0 ? String(cString: b) : "" }

    // The app a program belongs to: helpers inside an app count as that app.
    static func owner(_ path: String) -> String { path.range(of: ".app/").map { String(path[..<$0.lowerBound]) + ".app" } ?? path }

    static func partOfSystem(_ p: String) -> Bool { ["/System/", "/usr/libexec/", "/usr/sbin/", "/usr/bin/", "/sbin/", "/bin/", "/Library/Apple/"].contains { p.hasPrefix($0) } }

    // Every app of this user, the biggest first. Everything of macOS itself is one line.
    static func running() -> (apps: [Use], system: Int64) {
        let cores = Double(max(1, ProcessInfo.processInfo.activeProcessorCount)), me = String(getuid()); var all: [String: Use] = [:], system: Int64 = 0
        let open = Set(NSWorkspace.shared.runningApplications.filter { $0.activationPolicy == .regular }.compactMap { $0.bundleURL?.path })
        for l in tool("/bin/ps", ["-axo", "pid=,uid=,rss=,%cpu="]).text.split(separator: "\n") {
            let p = l.split(separator: " "); guard p.count == 4, let pid = Int32(p[0]) else { continue }
            let file = path(of: pid)
            var r = rusage_info_v2(); let ok = withUnsafeMutablePointer(to: &r) { $0.withMemoryRebound(to: rusage_info_t?.self, capacity: 1) { proc_pid_rusage(pid, RUSAGE_INFO_V2, $0) } } == 0
            let memory = ok ? Int64(r.ri_phys_footprint) : (Int64(p[2]) ?? 0) * 1024, cpu = (Double(p[3].replacingOccurrences(of: ",", with: ".")) ?? 0) / cores, key = owner(file); if file == "" || p[1] != me || (partOfSystem(file) && !(open.contains(key) && key.contains("/System/Applications/"))) { system += memory; continue } // Notes or TextEdit is an app like any other while it is open
            if all[key] == nil { all[key] = Use(name: (key as NSString).lastPathComponent.replacingOccurrences(of: ".app", with: ""), path: key, pids: [], memory: 0, cpu: 0) }
            all[key]!.pids.append(pid); all[key]!.memory += memory; all[key]!.cpu += cpu
        }
        for k in all.keys {
            all[k]!.window = open.contains(k)
            all[k]!.lock = k == Bundle.main.bundlePath ? "This app" : why(k, all[k]!.name, open.contains(k))
        }
        let apps = all.values.sorted { $0.memory > $1.memory }; return (apps, system)
    }

    // An app of Apple's with a window may be asked to quit, the same as its own menu does.
    private static func why(_ path: String, _ name: String, _ window: Bool) -> String { let id = path.hasSuffix(".app") ? Bundle(path: path)?.bundleIdentifier ?? "" : path; return window && id.hasPrefix("com.apple.") ? "" : Keep.why(name: name, id: id, running: true) }

    // Stops a program without a window. It checks first that the number still belongs to the same program.
    static func end(_ u: Use) -> Bool { u.lock == "" && u.pids.filter { owner(path(of: $0)) == u.path }.map { kill($0, SIGTERM) == 0 }.contains(true) }

    // ---- battery

    private static func registry(_ name: String) -> [String: Any]? {
        let s = IOServiceGetMatchingService(kIOMainPortDefault, IOServiceMatching(name)); guard s != 0 else { return nil }; defer { IOObjectRelease(s) }
        var p: Unmanaged<CFMutableDictionary>?; return IORegistryEntryCreateCFProperties(s, &p, kCFAllocatorDefault, 0) == KERN_SUCCESS ? p?.takeRetainedValue() as? [String: Any] : nil
    }

    // Nil on a Mac without a battery.
    static func battery() -> Battery? {
        guard let d = registry("AppleSmartBattery"), d["BatteryInstalled"] as? Bool != false, let new = d["DesignCapacity"] as? Int, new > 0 else { return nil }
        let holds = d["NominalChargeCapacity"] as? Int ?? d["AppleRawMaxCapacity"] as? Int ?? 0, now = d["CurrentCapacity"] as? Int ?? 0, most = d["MaxCapacity"] as? Int ?? 100
        return Battery(health: min(100, Int((100 * Double(holds) / Double(new)).rounded())), cycles: d["CycleCount"] as? Int ?? 0, charge: most > 0 ? 100 * now / most : 0, plugged: d["ExternalConnected"] as? Bool ?? false, charging: d["IsCharging"] as? Bool ?? false)
    }
    static func batteryLevel(_ b: Battery?) -> Int { guard let h = b?.health, h > 0 else { return 0 }; return h >= 80 ? 0 : h >= 60 ? 1 : 2 }

    // ---- this Mac. Read each time a page opens, and never kept.

    static func macName() -> String { SCDynamicStoreCopyComputerName(nil, nil) as String? ?? "This Mac" }

    static func model() -> String {
        let e = IORegistryEntryFromPath(kIOMainPortDefault, "IODeviceTree:/product"); defer { if e != 0 { IOObjectRelease(e) } }
        if e != 0, let d = IORegistryEntryCreateCFProperty(e, "product-name" as CFString, kCFAllocatorDefault, 0)?.takeRetainedValue() as? Data { return String(decoding: d.prefix { $0 != 0 }, as: UTF8.self) }
        let id = text("hw.model"); return id == "" ? "Mac" : "Mac (\(id))" // Macs with an Intel processor
    }

    static func facts() -> [(symbol: String, name: String, value: String)] {
        var l: [(String, String, String)] = []; let fast = number("hw.perflevel0.physicalcpu"), slow = number("hw.perflevel1.physicalcpu"), all = number("hw.physicalcpu") ?? 0
        l.append(("cpu", "Processor", text("machdep.cpu.brand_string") + ", \(all) cores" + (fast != nil && slow != nil ? " (\(fast!) fast, \(slow!) saving energy)" : "")))
        l.append(("memorychip", "RAM", Say.ram(ramTotal)))
        if let g = registry("IOAccelerator") { let cores = g["gpu-core-count"] as? Int, name = g["model"] as? String ?? ""; if cores != nil || name != "" { l.append(("cube", "Graphics", [name, cores.map { "\($0) cores" } ?? ""].filter { $0 != "" }.joined(separator: ", "))) } }
        for s in NSScreen.screens { let f = s.frame, k = s.backingScaleFactor; l.append(("display", s.localizedName, "\(Int(f.width * k)) × \(Int(f.height * k)), \(s.maximumFramesPerSecond) Hz")) }
        let d = disk(); l.append(("internaldrive", "Storage", "\(Say.size(d.total)), \(Say.size(d.free)) free"))
        if let b = battery() { l.append(("battery.75percent", "Battery", "\(b.health)% health, \(Say.count(b.cycles, "cycle", "cycles"))")) }
        l.append(("clock", "Last restart", daysOn() == 0 ? "Less than a day ago" : Say.count(daysOn(), "day", "days") + " ago")); return l
    }
    static func system() -> String { let v = ProcessInfo.processInfo.operatingSystemVersion; return "macOS \(v.majorVersion).\(v.minorVersion)" + (v.patchVersion > 0 ? ".\(v.patchVersion)" : "") + " (\(text("kern.osversion")))" }

    // Only read when the user presses Show.
    static func serial() -> String {
        let s = IOServiceGetMatchingService(kIOMainPortDefault, IOServiceMatching("IOPlatformExpertDevice")); defer { if s != 0 { IOObjectRelease(s) } }
        return s == 0 ? "" : IORegistryEntryCreateCFProperty(s, kIOPlatformSerialNumberKey as CFString, kCFAllocatorDefault, 0)?.takeRetainedValue() as? String ?? ""
    }

    static func account() -> (name: String, login: String, admin: Bool, picture: NSImage?) {
        var admin = false; if let g = getgrnam("admin") { var n: Int32 = 64, l = [Int32](repeating: 0, count: 64); if getgrouplist(NSUserName(), Int32(getgid()), &l, &n) >= 0 { admin = l.prefix(Int(n)).contains(Int32(g.pointee.gr_gid)) } }
        return (NSFullUserName(), NSUserName(), admin, CBUserIdentity(posixUID: getuid(), authority: .local())?.image)
    }
}
