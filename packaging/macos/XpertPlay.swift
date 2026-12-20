// XpertPlay for macOS: starts the bundled server and lives in the menu bar.
// Built by build.sh; the server, web client and FFmpeg sit next to this executable in the app bundle.
import AppKit

// ponytail: fixed port. If it is changed in the dashboard, "Open XpertPlay" opens the old one; read config/network.xml then.
let port = 8096

final class AppDelegate: NSObject, NSApplicationDelegate {
	private let server = Process()
	private var statusItem: NSStatusItem!
	private let loginItem = NSMenuItem(title: "Start at Login", action: #selector(toggleStartAtLogin), keyEquivalent: "")
	private let updateItem = NSMenuItem(title: "", action: #selector(openUpdate), keyEquivalent: "")
	private var updatePage: URL?
	private var updateTimer: Timer?
	private var quitting = false

	private let home = FileManager.default.homeDirectoryForCurrentUser
	private var launchAgent: URL { home.appendingPathComponent("Library/LaunchAgents/in.xpertxyz.xpertplay.server.plist") }

	func applicationDidFinishLaunching(_ notification: Notification) {
		let macOS = Bundle.main.bundleURL.appendingPathComponent("Contents/MacOS")
		// A release may bundle FFmpeg; otherwise use Homebrew's
		let bundledFFmpeg = macOS.appendingPathComponent("ffmpeg").path
		let ffmpeg = FileManager.default.isExecutableFile(atPath: bundledFFmpeg) ? bundledFFmpeg : "/opt/homebrew/bin/ffmpeg"
		server.executableURL = macOS.appendingPathComponent("jellyfin")
		server.arguments = [
			"--datadir", home.appendingPathComponent("Library/Application Support/XpertPlay").path,
			"--cachedir", home.appendingPathComponent("Library/Caches/XpertPlay").path,
			"--webdir", Bundle.main.resourceURL!.appendingPathComponent("web").path,
			"--ffmpeg", ffmpeg,
		]
		// Shut down from the dashboard, or crashed: nothing left to show in the menu bar.
		server.terminationHandler = { _ in
			DispatchQueue.main.async { if !self.quitting { NSApp.terminate(nil) } }
		}

		do {
			try server.run()
		} catch {
			let alert = NSAlert()
			alert.messageText = "XpertPlay could not start its server"
			alert.informativeText = error.localizedDescription
			alert.runModal()
			NSApp.terminate(nil)
			return
		}

		statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
		if let icon = NSImage(contentsOf: Bundle.main.resourceURL!.appendingPathComponent("MenuBarIcon.png")) {
			icon.size = NSSize(width: 22, height: 14)
			icon.isTemplate = true
			statusItem.button?.image = icon
		}
		statusItem.button?.toolTip = "XpertPlay"

		let menu = NSMenu()
		if let version = Bundle.main.object(forInfoDictionaryKey: "XPReleaseVersion") as? String {
			menu.addItem(NSMenuItem(title: "XpertPlay \(version)", action: nil, keyEquivalent: ""))
		}
		updateItem.isHidden = true
		menu.addItem(updateItem)
		menu.addItem(NSMenuItem(title: "Open XpertPlay", action: #selector(openInBrowser), keyEquivalent: "o"))
		loginItem.state = FileManager.default.fileExists(atPath: launchAgent.path) ? .on : .off
		menu.addItem(loginItem)
		menu.addItem(.separator())
		menu.addItem(NSMenuItem(title: "Quit XpertPlay", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q"))
		menu.items.filter { $0.action != #selector(NSApplication.terminate(_:)) }.forEach { $0.target = self }
		statusItem.menu = menu

		// Check shortly after launch, then once a day while the app runs.
		DispatchQueue.main.asyncAfter(deadline: .now() + 30) { self.checkForUpdate() }
		updateTimer = Timer.scheduledTimer(withTimeInterval: 24 * 60 * 60, repeats: true) { _ in self.checkForUpdate() }
	}

	/// Compares this build with the latest XpertPlay release on GitHub; a newer one shows at the top of the menu.
	private func checkForUpdate() {
		guard let current = Bundle.main.object(forInfoDictionaryKey: "XPReleaseVersion") as? String else { return }
		var request = URLRequest(url: URL(string: "https://api.github.com/repos/MrBPK/jellyfin/releases/latest")!)
		request.setValue("application/vnd.github+json", forHTTPHeaderField: "Accept")
		URLSession.shared.dataTask(with: request) { data, _, _ in
			guard let data,
				let release = try? JSONSerialization.jsonObject(with: data) as? [String: Any],
				let tag = release["tag_name"] as? String,
				let page = (release["html_url"] as? String).flatMap(URL.init(string:)),
				tag.hasPrefix("xpertplay-v")
			else { return }
			let latest = String(tag.dropFirst("xpertplay-v".count))
			guard isNewer(latest, than: current) else { return }
			DispatchQueue.main.async {
				self.updatePage = page
				self.updateItem.title = "Update available: XpertPlay \(latest)…"
				self.updateItem.isHidden = false
				self.statusItem.button?.title = "•"
			}
		}.resume()
	}

	@objc private func openUpdate() {
		if let updatePage { NSWorkspace.shared.open(updatePage) }
	}

	@objc private func openInBrowser() {
		NSWorkspace.shared.open(URL(string: "http://localhost:\(port)")!)
	}

	// A launch agent instead of SMAppService, which needs a signed app.
	@objc private func toggleStartAtLogin() {
		if loginItem.state == .on {
			try? FileManager.default.removeItem(at: launchAgent)
			loginItem.state = .off
			return
		}

		let plist: [String: Any] = [
			"Label": "in.xpertxyz.xpertplay.server",
			"ProgramArguments": ["/usr/bin/open", "-a", Bundle.main.bundlePath],
			"RunAtLoad": true,
		]
		do {
			try FileManager.default.createDirectory(at: launchAgent.deletingLastPathComponent(), withIntermediateDirectories: true)
			try PropertyListSerialization.data(fromPropertyList: plist, format: .xml, options: 0).write(to: launchAgent)
			loginItem.state = .on
		} catch {
			NSAlert(error: error).runModal()
		}
	}

	func applicationWillTerminate(_ notification: Notification) {
		quitting = true
		if server.isRunning {
			server.terminate() // SIGTERM: the server shuts down cleanly
			server.waitUntilExit()
		}
	}
}

/// Release versions such as 12.4.0-3, compared number by number.
func isNewer(_ candidate: String, than current: String) -> Bool {
	func parts(_ version: String) -> [Int] { version.split(whereSeparator: { $0 == "." || $0 == "-" }).map { Int($0) ?? 0 } }
	let a = parts(candidate), b = parts(current)
	for i in 0..<max(a.count, b.count) {
		let x = i < a.count ? a[i] : 0, y = i < b.count ? b[i] : 0
		if x != y { return x > y }
	}
	return false
}

let app = NSApplication.shared
let delegate = AppDelegate()
app.delegate = delegate
app.setActivationPolicy(.accessory)
app.run()
