# ToastWeb

*search the web, with no crumbs*

ToastWeb's first Windows build puts ToastNet on the home page and every new tab. The address bar shows **Home** there. Type a query to search with ToasterSearch, or enter a website address to go straight to it.

### What shipped

- Pick Brave Search, Google or Bing. Switch between light and dark themes or press F11 for fullscreen.
- Browse in multiple tabs, save bookmarks, revisit pages in History and follow downloads in the Downloads panel.
- Restore the last session with the selected page loaded first. Other restored tabs wait until you open them.
- ToasterShield blocks requests to known advertising and tracking hosts. The shield shows the request count and lets you make an exception for the current site.
- Load a compatible unpacked Chromium extension from its manifest. A Manifest V3 content script ran in the Windows checks. This build has no extension toolbar popups.

**Version note** — Windows shows **0.1.0** for this original installer and executable. This is the build called ToastWeb 1.0 here. The original filenames and binaries are unchanged. The redesigned extension loader and the fix for number-only searches arrived in 1.1.

## Downloads for Windows x64

Select a version to read its release notes.

| Version | What changed | MSI | Portable | Source |
| --- | --- | --- | --- | --- |
| [1.0](https://github.com/eekeoeme/toastweb/releases/tag/v1.0.0) | First Windows release | [Installer](https://github.com/eekeoeme/toastweb/releases/download/v1.0.0/ToastWeb.msi) | [Portable ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.0.0/ToastWeb-Windows-x64.zip) | [Source ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.0.0/ToastWeb-Source.zip) |

Windows identifies the original 1.0 build as 0.1.0.

## Getting started

Run the MSI or extract the entire portable ZIP and open **ToastWeb.exe**. Keep the DLLs alongside it. Both editions use the same local ToastWeb profile. You need .NET Framework 4.8 and the [Microsoft Evergreen WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/). The builds are unsigned.

Chrome Web Store installation is unavailable. Only compatible unpacked extensions can run.

## Building from source

Open PowerShell in the extracted source folder and run ` .\build.ps1 -Test `. The script builds the app, runs the Windows checks in an isolated profile and produces packages in `release`. See [build instructions](BUILD.md) and the [recorded test results](Windows-checks.txt).
