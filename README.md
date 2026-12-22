# ToastWeb

*search the web, with no crumbs*

The main changes since 1.0 are in the tab strip, the extension loader and how ToastWeb handles background tabs.

### Interface and navigation

- The restored window has a rounded outline targeting 22 pixels at 100% scaling. Tabs, the address bar, menus and extension windows have softer corners, with animations for tabs, menus and theme changes.
- Typing **67** or **192** now runs a search. Complete IP addresses still open as addresses. ToastNet keeps its clock, shortcuts and Home label.

### Extensions

- Replaced the Windows folder picker that could crash the loader. Browse inside ToastWeb or paste an unpacked folder path, then review the manifest and permissions before installing.
- Show up to four extension buttons, open supported popup and options pages, and enable, disable or remove extensions. Google's Hello World MV3 popup worked in testing. A simple MV2 script also ran, but runtime support varies.

### Blocking, memory and recovery

- Added over 100,000 HaGeZi Multi LIGHT domains, manual filter updates, ad path checks and rules that hide selected banners and interstitials. Blocked requests and popups have separate counters. Hidden elements do not count as blocked requests.
- Memory saver asks inactive tabs to sleep after five minutes by default. It skips tabs playing audio, loading pages and fullscreen content, and pauses during downloads.
- After an unclean exit, ToastWeb opens Home first. It can recover a damaged settings file from the previous save and stops retrying a repeatedly failing page.

## Downloads for Windows x64

Select a version to read its release notes.

| Version | What changed | MSI | Portable | Source |
| --- | --- | --- | --- | --- |
| [1.1](https://github.com/eekeoeme/toastweb/releases/tag/v1.1.0) | Rounded tabs, extensions and ToasterShield | [Installer](https://github.com/eekeoeme/toastweb/releases/download/v1.1.0/ToastWeb-1.1.msi) | [Portable ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.1.0/ToastWeb-1.1-Windows-x64.zip) | [Source ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.1.0/ToastWeb-1.1-Source.zip) |
| [1.0](https://github.com/eekeoeme/toastweb/releases/tag/v1.0.0) | First Windows release | [Installer](https://github.com/eekeoeme/toastweb/releases/download/v1.0.0/ToastWeb.msi) | [Portable ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.0.0/ToastWeb-Windows-x64.zip) | [Source ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.0.0/ToastWeb-Source.zip) |

Windows identifies the original 1.0 build as 0.1.0.

## Getting started

Run the MSI or extract the entire portable ZIP and open **ToastWeb.exe**. Keep the DLLs alongside it. Both editions use the same local ToastWeb profile. You need .NET Framework 4.8 and the [Microsoft Evergreen WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/). The builds are unsigned.

Chrome Web Store installation is unavailable. Only compatible unpacked extensions can run.

## Building from source

Open PowerShell in the extracted source folder and run ` .\build.ps1 -Test `. The script builds the app, runs the Windows checks in an isolated profile and produces packages in `release`. See [build instructions](BUILD.md) and the [recorded test results](Windows-checks.txt).
