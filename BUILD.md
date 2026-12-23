# ToastWeb 1.3.1 for Windows x64

*search the web, with no crumbs*

## Themes and music

Open the toast menu, select Settings, then Appearance. Choose among 13 themes, including the original light and dark palettes, five colours, three gradients and three scenic wallpapers. The scenic themes are **Midnight Observatory**, **Cloud Nine** and **The Quiet Halls**. Themes style the desktop browser and the ToastWeb home page. Regular sites keep their own appearance unless you use Force Dark Mode.

In **Settings → Background music**, select Golden Hour, Midnight café or After Hours. Turn on Play background music and adjust the volume. The tracks are original lyric-free instrumental loops stored with the browser. Music starts disabled, and your selection, volume and enabled choice are saved. The browser closes its player when it exits.

The top-left toast uses the provided artwork. Windows also uses a new multi-size embedded icon, including standard small-icon bitmaps. If a pin still shows an old icon after upgrading, unpin the old shortcut and pin the updated ToastWeb app.

## Force Dark Mode

Click the crescent moon just to the left of ToasterShield or open **Settings → Appearance → Force Dark Mode**. A filled moon means the switch is on. The choice applies to websites across tabs and is saved for next time. ToastWeb and the toolbar still follow your browser theme. If a page looks wrong, click the moon again to restore the site's colours.

ToastWeb is a native WPF desktop browser backed by Chromium through Microsoft's Evergreen WebView2 Runtime. The Windows build uses the machine's .NET Framework 4.8 and WebView2 installation. No virtual machine, Python environment, Node or development server is required.

## Run it

Open ToastWeb-1.3.1.msi for a per-user installation under %LOCALAPPDATA%\Programs\ToastWeb with a Start menu shortcut. Alternatively extract the entire Windows ZIP and launch ToastWeb.exe from its folder. Keep the DLLs, filter data and WAV tracks next to it. Both builds are unsigned. Keep Windows protections enabled. Close the running copy before switching builds.

If a different PC lacks the runtime, get the [Evergreen WebView2 Runtime from Microsoft](https://developer.microsoft.com/en-us/microsoft-edge/webview2/). This build was tested on runtime 159.0.4402.72. The system runtime receives updates separately. ToastWeb itself has no auto-updater.

## Importing from your previous browser

Select **Import from previous browser** in the menu, or open **Settings → General**. Select a detected browser or another source. Use a file that you have deliberately exported from that browser. No existing profile is scanned or opened. Choose Bookmarks for HTML, History for JSON, or Saved logins for CSV. Browse to the file, drop it onto the field or paste the local path. Review bookmarks and history before merging.

For saved logins, create a separate vault passphrase of at least 12 characters. No passphrase recovery is available. Open **Settings → Passwords → Imported logins** to unlock the vault. Select one entry to read it. Imported passwords do not automatically sign you in. WebView2 can offer to save new passwords after sign-in if you enable that option.

Keep a password CSV private. It contains readable credentials. Never send it to someone else or upload it to chat. Check the import before removing your export. This browser and its vault have not had a security audit. See RELEASE-NOTES.md before using them for sensitive accounts.

## Use it

- Home and new tabs open [the live ToastWeb site](https://toastnet-home.sturdy-cake-8631.chatgpt.site/). It needs internet access. ToastWeb adds bundled transparent SVG marks on that exact page, repairs its theme glyphs and sets the default search provider. The homepage has been renamed without changing its URL.
- Type an HTTP or HTTPS address, hostname or search in the address bar. ToasterSearch sends searches to Brave Search by default. Choose Google or Bing in Settings. The selector on ToastWeb can override the provider for that page.
- Select the shield for the actual address, a request count and a per-host exception. The bundled HaGeZi PRO list (239,598 domain rules at release) is checked for updates automatically on startup, at most once a day, and can also be refreshed in Settings. Direct navigation to matching advertising domains is now blocked. No blocker can detect all advertising. ToastWeb accepts domain rules in the form ||domain^ and adds selected ad path and CSS rules. It does not inspect encrypted traffic outside the browser.
- Select the puzzle icon, then Load unpacked. Browse to a folder, paste a local absolute folder path or drop a folder onto the field. Choose Review extension, inspect its requested access, then approve only code you trust. Keep the folder in place. Reload existing tabs to run new content scripts. Re-add extensions from an older ToastWeb build to associate the manifest with their icons. Direct Chrome Web Store installation is unavailable; a warning appears on each separate visit to the store. See RELEASE-NOTES.md for compatibility limits.
- The downloads panel shows transfers in this session. WebView2 handles normal download prompts. Open the Downloads folder from the panel to see earlier files.
- Memory saver lowers the memory target of hidden tabs and requests suspension after five idle minutes. Session restore loads the active page first and defers other renderers until selection. It restores URLs and the selected tab, not unsaved page state, form contents or each tab's back stack.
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

The script uses Windows' 64-bit .NET Framework C# compiler and tar.exe. It fetches the WebView2 SDK, Html Agility Pack and WiX tools from NuGet into cache and checks their pinned SHA-256 digests before extraction. No system-wide developer tools are installed. Run without -Test to skip tests, or use -AppOnly to skip packaging. The program is in bin, with both distribution packages in release. Close any running copy from bin before rebuilding.

For a visible isolated session, run bin\ToastWeb.exe --test-window in PowerShell. It uses a new folder beside the executable and never opens the normal ToastWeb profile. Set $env:TOASTWEB_ONLINE_TEST="1" before the build to test the live filter update too.

The test switch starts the real executable in a separate profile with a tiny local Manifest V3 fixture. Tests normally use the live ToastWeb homepage, local test documents and a temporary text download. If the environment blocks external network access, set `$env:TOASTWEB_OFFLINE_TEST="1"` before running the tests. That mode serves a labelled local homepage fixture only inside the self-test. It skips the live list update unless TOASTWEB_ONLINE_TEST is also set, and does not change production browsing. The test cancels its search before sending it to the provider. Results go to bin\check.log. Test profiles are created under bin\Test-* and may be discarded after the test process exits. The optional TOASTWEB_LAYOUT=1 environment variable records the test shell and homepage separately in bin.

Original theme imagery and audio are bundled in art and music. Their optional regeneration script is MakeAssets.py (Python with Pillow and NumPy). Normal builds require neither package. The supplied reference image is art/toast-original.webp.

## Data and security

Imported logins are stored separately in imported-logins.bin with Windows current-user data protection and a vault passphrase. The normal profile is in %LOCALAPPDATA%\ToastWeb\User Data. The local JSON file holds settings, bookmarks, up to 1,500 recent history rows and restored URLs in plain text. Website data is in the Chromium subfolder. Uninstall leaves user data in place. Use Settings to clear cookies, cache, site storage and history. Open tabs and bookmarks remain.

No sandbox-disabling flags, certificate overrides or privileged webpage bridges are installed. Keep the Windows runtime current. This is an early browser build with no independent security assessment. Use an established up-to-date browser for sensitive accounts until further testing.

## Validation and limitations

See RELEASE-NOTES.md for the test scope and outstanding limitations. Windows-checks.txt records the automated run. The test suite includes Google's Hello World MV3 sample from https://github.com/GoogleChrome/chrome-extensions-samples/tree/main/functional-samples/tutorial.hello-world under the Apache 2.0 licence in samples/LICENSE. These fixtures remain in the source archive only.

The source package excludes bin, release, dependency caches, user profiles and test profiles. Rebuild with .\build.ps1 -Test to recreate the application and Windows packages.
