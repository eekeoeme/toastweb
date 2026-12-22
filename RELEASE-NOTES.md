# ToastWeb 1.1.0 for Windows x64

22 December 2026

This release updates the existing WPF browser. The earlier release called 1.0 in conversation reported 0.1.0 in the executable and MSI. Its build, installer and source were backed up before edits. No browsing data is included in that backup.

## Getting started

Close the previous ToastWeb window before launching 1.1. Use the MSI for a per-user installation, or extract the complete Windows ZIP to a new folder and run ToastWeb.exe. Both use the same normal ToastWeb profile. To try a fresh profile, run ToastWeb.exe --test-window from a writable extracted folder. This creates a separate Test directory on each launch. The build uses the installed Microsoft Evergreen WebView2 runtime and .NET Framework 4.8. The application and installer are unsigned. No system security changes are required by the code.

## Changes

- The restored window has a rounded region targeting a 22-pixel radius at 100% scaling. Maximised and fullscreen windows fill their rectangular bounds. The tab strip, menu, buttons, address bar, settings panel, switches and extension windows have new geometry. Hover, menu, tab and theme transitions use WPF animations. Windows-owned dialogs and web content can use their own appearance.
- The live ToastNet homepage, clock, shortcut artwork and ToastWeb icon remain in place. ToasterSearch routes standalone numbers, incomplete dotted addresses and out-of-range IPv4 octets to a search. Complete valid IP addresses and hostnames still navigate. Explicit HTTP and HTTPS URLs retain browser parsing.
- Closed or idle renderers release resources. The memory saver requests suspension after five inactive minutes and resumes on selection. It skips loading, audio-playing and fullscreen tabs, and pauses suspension during active downloads. Some sites may delay background work or notifications. Disable Memory saver for those workflows.
- Startup defers background pages. A marker for an unclean exit selects Home before other restored pages. An atomic previous-save copy allows recovery from malformed profile JSON. Pages that repeatedly lose their renderer get a retry panel. These changes cannot prevent every crash or recover unsaved form entries. Corrupt state files are retained locally with an .invalid suffix.
- ToasterShield ships with 103,021 HaGeZi Multi LIGHT domains and the existing rules. It checks domain boundaries, selected advertising paths and popup destinations. CSS hides selected common ad banners and interstitials. The per-host exception disables these filters. Normal browser restrictions on scripted windows remain in effect.
- In Settings or ToasterShield, select Refresh filter list to obtain the current list from the project's HTTPS feed. Updates are manual. A failed download or invalid list leaves previous rules in use. The updater accepts simple domain rules, not arbitrary filter code. Counts for blocked requests and stopped popups are separate. CSS-hidden elements do not inflate network counts. Worker traffic, first-party video ads and nonstandard overlays can escape detection. A site can also mislabel legitimate content.

## Extension support

Open the puzzle icon and choose Load unpacked. Browse to a trusted extension folder and select Review manifest.json. You can also paste a path or drop the folder on the field. An in-app browser replaces the previous Windows shell picker. Review permissions before installing and reload existing pages afterwards. Keep the unpacked folder in place.

WebView2 handles extension installation, persistence, enumeration, enabling, disabling and removal. ToastWeb reads the manifest for permission review and up to four toolbar buttons. It opens supported static popup and options pages on the extension's own origin in a separate WebView2 window. Folders added in older releases may need to be selected again for manifest-derived controls. The toolbar uses available PNG icons. An extension with no readable PNG can have a generic icon.

Direct Chrome Web Store installation, packaged CRX installation, automatic extension updates, native Chrome action-click events, dynamic badges, per-permission host toggles and automatic activeTab grants are not provided. The permission summary is a review of the manifest. It does not implement Chrome's individual permission controls. Some extensions require unavailable APIs or Chrome's active tab context. Manifest V2 is tried only through the installed engine. A simple MV2 script worked in the tested runtime. Future runtimes can decline it. There are no compatibility flags that weaken browser security.

## Verification and limits

The Windows test run used WebView2 159.0.4402.72 in disposable browser profiles. Windows-checks.txt in the source archive contains the automated results. The tests include Google's Hello World MV3 toolbar icon, its popup and runtime identity, extension lifecycle, invalid manifests, numeric navigation, downloads, page history, bookmarks, session recovery, filtering, live list refresh, theme changes, fullscreen and suspension. Test pages exercise a known ad host and a simulated interstitial alongside a normal dialog. The popup policy test checks decisions directly. Recovery tests invoke the recovery handler and introduce a damaged test JSON file. They do not forcibly crash Windows or Chromium.

Desktop checks covered the floating menu, light and dark appearance, folder path review, maximise and restore. Minimise, manual drag and resize, file drag-and-drop, compatibility with every extension, independent security auditing and full RAM or CPU benchmarking remain unverified. The MSI payload was unpacked for comparison. Installation, upgrade and removal were not executed on the user's machine. The normal browser profile and Firefox were excluded from testing.

## Engine decision and references

The existing WebView2 engine remains in use. Its supported extension APIs handle unpacked extensions without native Chrome UI. Electron also supports only a subset. Migrating to CEF would require a replacement native host, renderer integration, distribution and security-update process without establishing direct Store support. A Chromium fork would need a separate build and patch pipeline. The Windows checkout alone requires substantially more space than available on this PC's system drive. No replacement engine was installed or benchmarked.

- [Microsoft WebView2 extension API](https://learn.microsoft.com/en-us/microsoft-edge/webview2/reference/win32/icorewebview2profile7)
- [Electron extension support](https://www.electronjs.org/docs/latest/api/extensions)
- [Chromium Windows build requirements](https://chromium.googlesource.com/chromium/src/+/main/docs/windows_build_instructions.md)
- [Chrome Manifest V2 retirement](https://developer.chrome.com/docs/extensions/develop/migrate/mv2-deprecation-timeline)
- [HaGeZi blocklist and licence](https://github.com/hagezi/dns-blocklists)
- [Google Chrome extension sample](https://github.com/GoogleChrome/chrome-extensions-samples/tree/main/functional-samples/tutorial.hello-world)
