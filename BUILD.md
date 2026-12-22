# ToastWeb 0.1.0 for Windows x64

ToastWeb is a native WPF desktop browser backed by Chromium through Microsoft's Evergreen WebView2 Runtime. The Windows build uses the machine's .NET Framework 4.8 and WebView2 installation. No virtual machine, Python environment, Node or development server is required.

## Run it

Open ToastWeb.msi for a per-user installation under %LOCALAPPDATA%\Programs\ToastWeb with a Start menu shortcut. Alternatively extract the entire Windows ZIP and launch ToastWeb.exe from its folder. Keep the three DLLs next to it. Both builds are unsigned. Keep Windows protections enabled. Close the running copy before switching builds.

If a different PC lacks the runtime, get the [Evergreen WebView2 Runtime from Microsoft](https://developer.microsoft.com/en-us/microsoft-edge/webview2/). This build was tested on runtime 159.0.4402.72. The system runtime receives updates separately. ToastWeb itself has no auto-updater.

## Use it

- Home and new tabs open [the live ToastNet site](https://toastnet-home.sturdy-cake-8631.chatgpt.site/). It needs internet access. ToastWeb adds bundled transparent SVG marks on that exact page, repairs its theme glyphs and sets the default search provider. The hosted site is unchanged.
- Type an HTTP or HTTPS address, hostname or search in the address bar. ToasterSearch sends searches to Brave Search by default. Choose Google or Bing in Settings. The selector on ToastNet can override the provider for that page.
- Select the shield for the actual address, a request count and a per-host exception. The built-in list covers selected advertising and tracking domains. It cannot remove every ad, particularly first-party video ads, and is updated with the app. It does not inspect encrypted traffic outside the browser.
- Select the puzzle icon and choose the manifest.json of a trusted unpacked Chromium extension. Review requested permissions. Keep the folder in place. Reload existing tabs to run new content scripts. Use the panel to disable or remove extensions. Chrome Web Store direct installation, Chrome toolbar pop-ups and some APIs are unavailable.
- The downloads panel shows transfers in this session. WebView2 handles normal download prompts. Open the Downloads folder from the panel to see earlier files.
- Memory saver lowers the memory target of hidden tabs. Session restore loads the active page first and defers other renderers until selection. It restores URLs and the selected tab, not unsaved page state, form contents or each tab's back stack.
- The browser allows web navigation and opens ordinary user-initiated web links in new tabs. Flows needing a full popup connection, some external protocols, local files and some embedded sign-ins can be incompatible.

| Action | Keys |
| --- | --- |
| Address bar | Ctrl+L |
| New, close, reopen | Ctrl+T, Ctrl+W, Ctrl+Shift+T |
| Next or previous tab | Ctrl+Tab, Ctrl+Shift+Tab |
| Select tab | Ctrl+1 through Ctrl+9 |
| Back, forward, home | Alt+Left, Alt+Right, Alt+Home |
| Refresh | F5 or Ctrl+R |
| Save or remove bookmark | Ctrl+D |
| Bookmarks, history, downloads | Ctrl+B, Ctrl+H, Ctrl+J |
| Menu, settings | Alt+F, Ctrl+comma |
| Full screen | F11 |

## Rebuild and test

Extract the source ZIP to a writable directory. Open Windows PowerShell or PowerShell 7 in that folder and run the following command.

    .\build.ps1 -Test

The script uses Windows' 64-bit .NET Framework C# compiler and tar.exe. It fetches the WebView2 SDK and WiX tools from NuGet into cache and checks their pinned SHA-256 digests before extraction. No system-wide developer tools are installed. Run without -Test to skip tests, or use -AppOnly to skip packaging. The program is in bin, with both distribution packages in release. Close any running copy from bin before rebuilding.

The test switch starts the real executable in a separate profile with a tiny local Manifest V3 fixture. Tests use the live ToastNet homepage, local test documents and a temporary text download. The test cancels its search before sending it to the provider. Results go to bin\check.log. Test profiles are created under bin\Test-* and may be discarded after the test process exits. The optional TOASTWEB_LAYOUT=1 environment variable records the test shell and homepage separately in bin.

## Data and security

The normal profile is in %LOCALAPPDATA%\ToastWeb\User Data. The local JSON file holds settings, bookmarks, up to 1,500 recent history rows and restored URLs in plain text. Website data is in the Chromium subfolder. Uninstall leaves user data in place. Use Settings to clear cookies, cache, site storage and history. Open tabs and bookmarks remain.

No sandbox-disabling flags, certificate overrides or privileged webpage bridges are installed. Keep the Windows runtime current. This is an early browser build with no independent security assessment. Use an established up-to-date browser for sensitive accounts until further testing.

## Release validation

The accompanying Windows-checks.txt records the executable's test run. The MSI was unpacked and all eight files compared byte-for-byte by SHA-256 with the build and Windows ZIP. A normal desktop launch from the extracted ZIP displayed the live ToastNet page. New tab and Ctrl+W were also exercised on the desktop. MSI installation, upgrades and removal were not run. Performance targets were implemented without a comparative RAM, CPU or GPU benchmark.

See ThirdParty.txt and icons/LICENSE.md for acknowledgements.
