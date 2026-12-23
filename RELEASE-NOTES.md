# ToastWeb 1.3.2 for Windows x64

23 December 2026

## A sharper toast icon

The updated toast keeps its tilt and dark inner outline. A new transparent high-resolution master generates 20 antialiased Windows icon sizes from 16 to 256 pixels. The toolbar picks a size to match display scaling. Windows can cache existing shortcuts, so the standalone ICO is also available.

## Extension support from Store listings

Open **Extensions → Browse Chrome Web Store**. On a recognised listing, choose **Review developer build** and then **Download and review**. Read the site access and browser permissions before selecting **Install extension**. The same four builds are available in the Extensions panel.

- Dark Reader 4.9.138
- uBlock Origin Lite 2026.1223.54
- SponsorBlock 6.1.7
- Stylus 2.4.20

ToastWeb uses the official developer ZIP on GitHub for each supported listing. The browser checks the SHA-256 digest, manifest, file paths and size limits before installing. If a download fails, **Choose developer ZIP** accepts the same release downloaded separately. The [build guide](https://github.com/eekeoeme/toastweb/blob/v1.3.2/BUILD.md) links the exact packages.

**Compatibility is partial.** Google's **Add to Chrome** button and Store-managed updates remain unavailable. Other listings do not get a developer build button. The existing unpacked extension loader is still available. No extension is preinstalled. Updates are manual. Only install extensions you trust.

## What was tested

239 checks passed on Windows with WebView2 159.0.4402.78 using separate test profiles and local homepage and Store listing fixtures. All four developer packages installed, opened their toolbar pages, disabled, re-enabled and uninstalled. Dark Reader inserted styles on a test page. uBlock Origin Lite reported six active rulesets and opened its settings. Tests also covered icon transparency, toolbar scaling from 100% to 300%, Windows icon extraction, tab recovery and existing browser features.

The test browser's network access was restricted. Downloading inside ToastWeb and live Store navigation were not verified. The developer ZIPs were downloaded separately and verified. Some pop-ups could not identify the active page, including Dark Reader and uBlock Origin Lite. Live YouTube skipping and every extension feature were not tested. The unsigned MSI was packaged without replacing the user's installation. Existing taskbar pins and personal browser profiles were left alone.

## Previous versions

# ToastWeb 1.3.1 for Windows x64

23 December 2026

## New in 1.3.1

- **ToasterShield:** Replaced HaGeZi LIGHT (103,021 domains) with the current HaGeZi Multi PRO list (239,598 unique domain rules at release), alongside ToastWeb's own rules. The list includes advertising, tracking, telemetry and certain harmful domains. It is checked for updates on startup at most once a day, with manual refresh still available. A failed update keeps the previous list.
- Direct navigation to a matching advertising/tracking domain now receives an inert local blocked-page explanation instead of contacting the remote server. Network and cosmetic rules cover more advertising, interstitial and popup paths. The independent request and popup counters and the existing per-site controls still work.
- **Chrome Web Store:** The first opening during each visit shows a compatibility notice. It also detects the legacy Chrome Web Store URL. Direct store installation is not supported by WebView2; compatible unpacked extensions may work. The warning does not prevent you from browsing the store.
- **Homepage:** The existing public home page now displays ToastWeb, with its original address, clock, shortcuts and ToasterSearch. The browser's home title and settings labels match.
- Preserved 1.3 themes, gradient and scenic wallpapers, icon, background music, Force Dark Mode, session restoration and existing browsing controls.

### Verification and limitations

Built on Windows x64 using WebView2 159.0.4402.78. 156 checks passed in an isolated browser profile including direct-ad-destination blocking, exception reload, warning visit detection, the genuine Manifest V3 fixture, toolbar extension popup, downloads, history, tabs, settings, music and themes. The public homepage independently returned HTTP 200 with a ToastWeb heading. The test browser's external network connection was denied by its execution environment; live browsing and fetching updates from within ToastWeb were not verified. The test verified that access denial leaves the existing list active. The installer is unsigned; installing over the user's existing browser was not attempted.

No blocker can guarantee every ad. Domain and selected URL/CSS rules may miss first-party ads, worker-only requests, video ads and new domains. Some legitimate services may match a filter; use the existing per-site control if necessary. Chromium sandboxing and certificate checks remain enabled.

## Previous versions

# ToastWeb 1.3 for Windows x64

23 December 2026

## New in 1.3

- Replaced the top-left menu artwork with the supplied translucent toast. The executable and installer use the same artwork. Small ICO frames use standard 32-bit bitmap data with a transparency mask. Windows icon extraction was tested, but existing taskbar pins were not changed.
- Added 13 selectable themes with visual thumbnails. Original Light and Original Dark remain. Colour palettes include Rosewater, Matcha Garden, Deep Ocean, Lavender Haze and Cocoa & Ember.
- Northern Lights, Peach Sunset and Velvet Twilight add gradients. Midnight Observatory is a starry sky, Cloud Nine is a daytime sky and The Quiet Halls is an original Backrooms-inspired office corridor.
- Scenes are static bundled images. The browser's chrome, menus and settings use matching colours. ToastNet receives a background specific to the selected theme, only on its exact home URL. Original themes remove the added background. Other sites retain their appearance and can still use the independent Force Dark Mode toggle.
- Background music has three original instrumental tracks made from synthesized keys, bass, percussion and pads. Golden Hour, Midnight café and After Hours loop locally. Music defaults off. The track, volume and enabled choice persist, and the player closes with ToastWeb. There are no network requests for audio.
- The previous 1.2.1 source and distributions were backed up. The WebView2 engine, extensions and normal browser security behaviour remain unchanged.

The 1.3 Windows test run passed 140 checks, using a separate profile and an isolated ToastNet fixture because this execution environment denied internet access to the WebView2 process. The tests verify the scenic CSS and rendered fixture, but cannot establish the live site's response or compatibility. They also verify theme selection, saving and Windows audio playback with the output muted. See Windows-checks.txt for the actual checks. MSI installation, upgrading, audible quality on speakers and existing taskbar pin rendering were not tested.

## Previous releases

22 December 2026

## New in 1.2.1

The moon beside ToasterShield turns Force Dark Mode on or off for websites across all tabs. You can also find it in **Settings → Appearance**. It starts off, remembers your choice and leaves ToastNet and the browser theme alone. Sleeping tabs apply the change when they resume.

ToastWeb uses Chromium's automatic dark rendering through WebView2. Some sites may keep their own colours or lose contrast. Click the moon again to undo the change. A tooltip reports if the runtime rejects the override.

The Windows run passed 110 checks in a separate profile. A white test page changed from 255 to 18 on a 0–255 brightness scale and back to 255 without losing form input. The checks also covered rapid clicks, settings search, saved preferences, reloads, a light toolbar, Home and suspended tabs. All 12 files extracted from the MSI matched the portable build. The MSI was not installed or upgrade-tested.

## Import and settings from 1.2

- The main menu and General settings include Import from previous browser. ToastWeb detects common installed browsers through Windows registration keys and known application paths. Installation entries can be stale. Portable editions and unusual installation directories may require manual selection. Selecting a source shows guidance. No browsing profile, cookie database or browser password store is read.
- The local file chooser accepts exported files. Bookmarks use HTML with HTTP or HTTPS links. The preview counts duplicate and skipped entries. The bookmark ceiling is 10,000 and existing entries stay intact. Folder hierarchy is flattened. History accepts a Browser History or history JSON array, or a top-level array with url and title fields. The limit is 1,500 total history entries. Imported rows do not preserve timestamps. Both import formats are limited to 16 MB.
- Saved logins use a CSV with url, username and password headings. Additional columns and URL paths are discarded. The import skips duplicates for the same site and username. Existing passwords are not overwritten. Maximum 4 MB per CSV and 5,000 logins per vault. The input CSV itself remains unencrypted. Keep it local and remove it after verifying the import.
- A separate vault uses Windows current-user data protection and a passphrase-derived value. It needs the original Windows account and the vault passphrase. Losing either may permanently prevent access. Vault recovery and export are unavailable. Do not rely on this experimental vault as your only password store. No independent security audit has been completed. The vault is separate from WebView2 password autofill. It locks after 60 seconds, on leaving the page and on loss of focus. Logins are displayed individually on request. Cookies, signed-in sessions, passkeys, payment data and two-factor secrets are not imported. Sign in again at each website.
- Press Ctrl+comma to open the full settings view. Eleven sections cover startup, imports, themes, zoom, toolbar controls, search, password prompts, autofill, privacy, saved site decisions, idle tabs, downloads, extensions and version information. Permission reset and download location changes depend on runtime support. Windows can manage the download folder in restricted sessions.
- New tests used synthetic HTML, history JSON and CSV files with fictional account data. They cover the settings view, browser list, export picker, merge behaviour, password storage, unlock and incorrect passphrases. No private profile was used. These tests do not prove compatibility with every browser version, export format or Windows policy. Native drag and drop, the full one-minute timeout and actual website sign-ins were not exercised.

## Earlier 1.1 features retained

The earlier 1.1 release updated the existing WPF browser. The initial release called 1.0 in conversation reported 0.1.0 in the executable and MSI. Its build, installer and source were backed up before edits. No browsing data is included in that backup.

## Getting started

Close the previous ToastWeb window before launching 1.3. Use the MSI for a per-user installation, or extract the complete Windows ZIP to a new folder and run ToastWeb.exe. Both use the same normal ToastWeb profile. To try a fresh profile, run ToastWeb.exe --test-window from a writable extracted folder. This creates a separate Test directory on each launch. The build uses the installed Microsoft Evergreen WebView2 runtime and .NET Framework 4.8. The application and installer are unsigned. No system security changes are required by the code.

## Browser features

- The restored window has a rounded region targeting a 22-pixel radius at 100% scaling. Maximised and fullscreen windows fill their rectangular bounds. The tab strip, menu, buttons, address bar, settings panel, switches and extension windows have new geometry. Hover, menu, tab and theme transitions use WPF animations. Windows-owned dialogs and web content can use their own appearance.
- The live ToastNet homepage, clock, shortcut artwork and ToastWeb icon remain in place. ToasterSearch routes standalone numbers, incomplete dotted addresses and out-of-range IPv4 octets to a search. Complete valid IP addresses and hostnames still navigate. Explicit HTTP and HTTPS URLs retain browser parsing.
- Closed or idle renderers release resources. The memory saver requests suspension after the selected idle time, initially five minutes and resumes on selection. It skips loading, audio-playing and fullscreen tabs, and pauses suspension during active downloads. Some sites may delay background work or notifications. Disable Memory saver for those workflows.
- Startup defers background pages. A marker for an unclean exit selects Home before other restored pages. An atomic previous-save copy allows recovery from malformed profile JSON. Pages that repeatedly lose their renderer get a retry panel. These changes cannot prevent every crash or recover unsaved form entries. Corrupt state files are retained locally with an .invalid suffix.
- ToasterShield ships with 103,021 HaGeZi Multi LIGHT domains and the existing rules. It checks domain boundaries, selected advertising paths and popup destinations. CSS hides selected common ad banners and interstitials. The per-host exception disables these filters. Normal browser restrictions on scripted windows remain in effect.
- In Settings or ToasterShield, select Refresh filter list to obtain the current list from the project's HTTPS feed. Updates are manual. A failed download or invalid list leaves previous rules in use. The updater accepts simple domain rules, not arbitrary filter code. Counts for blocked requests and stopped popups are separate. CSS-hidden elements do not inflate network counts. Worker traffic, first-party video ads and nonstandard overlays can escape detection. A site can also mislabel legitimate content.

## Extension support

Open the puzzle icon and choose Load unpacked. Browse to a trusted extension folder and select Review manifest.json. You can also paste a path or drop the folder on the field. An in-app browser replaces the previous Windows shell picker. Review permissions before installing and reload existing pages afterwards. Keep the unpacked folder in place.

WebView2 handles extension installation, persistence, enumeration, enabling, disabling and removal. ToastWeb reads the manifest for permission review and up to four toolbar buttons. It opens supported static popup and options pages on the extension's own origin in a separate WebView2 window. Folders added in older releases may need to be selected again for manifest-derived controls. The toolbar uses available PNG icons. An extension with no readable PNG can have a generic icon.

Direct Chrome Web Store installation, packaged CRX installation, automatic extension updates, native Chrome action-click events, dynamic badges, per-permission host toggles and automatic activeTab grants are not provided. The permission summary is a review of the manifest. It does not implement Chrome's individual permission controls. Some extensions require unavailable APIs or Chrome's active tab context. Manifest V2 is tried only through the installed engine. A simple MV2 script worked in the tested runtime. Future runtimes can decline it. There are no compatibility flags that weaken browser security.

## Verification and limits in 1.2 and earlier

The Windows test run used WebView2 159.0.4402.72 in disposable browser profiles. Windows-checks.txt in the source archive contains the automated results. The tests include Google's Hello World MV3 toolbar icon, its popup and runtime identity, extension lifecycle, invalid manifests, numeric navigation, downloads, page history, bookmarks, session recovery, filtering, live list refresh, theme changes, fullscreen and suspension. Test pages exercise a known ad host and a simulated interstitial alongside a normal dialog. The popup policy test checks decisions directly. Recovery tests invoke the recovery handler and introduce a damaged test JSON file. They do not forcibly crash Windows or Chromium.

Desktop checks covered the floating menu, light and dark appearance, folder path review, maximise and restore. Minimise, manual drag and resize, file drag-and-drop, compatibility with every extension, independent security auditing and full RAM or CPU benchmarking remain unverified. The MSI payload was unpacked for comparison. Installation, upgrade and removal were not executed on the user's machine. The normal browser profile and Firefox were excluded from testing.

## Other references

- [Export Firefox bookmarks](https://support.mozilla.org/en-US/kb/export-firefox-bookmarks-to-backup-or-transfer)
- [Firefox password CSV safety](https://support.mozilla.org/en-US/kb/export-login-data-firefox)
- [Google Password Manager CSV format](https://support.google.com/chrome/answer/13068232)
- [Windows data protection](https://learn.microsoft.com/en-us/dotnet/standard/security/how-to-use-data-protection)
- [WebView2 password prompts](https://learn.microsoft.com/en-us/dotnet/api/microsoft.web.webview2.core.corewebview2profile.ispasswordautosaveenabled)

## Engine decision and references

The existing WebView2 engine remains in use. Its supported extension APIs handle unpacked extensions without native Chrome UI. Electron also supports only a subset. Migrating to CEF would require a replacement native host, renderer integration, distribution and security-update process without establishing direct Store support. A Chromium fork would need a separate build and patch pipeline. The Windows checkout alone requires substantially more space than available on this PC's system drive. No replacement engine was installed or benchmarked.

- [Microsoft WebView2 extension API](https://learn.microsoft.com/en-us/microsoft-edge/webview2/reference/win32/icorewebview2profile7)
- [Electron extension support](https://www.electronjs.org/docs/latest/api/extensions)
- [Chromium Windows build requirements](https://chromium.googlesource.com/chromium/src/+/main/docs/windows_build_instructions.md)
- [Chrome Manifest V2 retirement](https://developer.chrome.com/docs/extensions/develop/migrate/mv2-deprecation-timeline)
- [HaGeZi blocklist and licence](https://github.com/hagezi/dns-blocklists)
- [Google Chrome extension sample](https://github.com/GoogleChrome/chrome-extensions-samples/tree/main/functional-samples/tutorial.hello-world)
