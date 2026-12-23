# ToastWeb

*search the web, with no crumbs*

ToastWeb is a Chromium-based web browser for Windows 11, built with simplicity, performance and privacy in mind. It features a clean, rounded interface with smooth animations, light and dark themes, and plenty of customisation options.

ToastWeb comes with **ToasterShield**, a built-in ad and tracker blocker that filters 239,598 known advertising, tracking, telemetry and other filtered domains at release. It's enabled by default, and you can turn it off for individual websites whenever you need to.

The default homepage, **ToastWeb**, features customisable shortcuts, a live clock and **ToasterSearch**, which lets you choose between Brave Search, Google and Bing.

ToastWeb also includes a memory saver that automatically puts inactive tabs to sleep, making it suitable for older computers and systems with limited RAM.

Other features include:

- Thirteen themes, including colour palettes, gradients, a night sky, a daytime sky and a liminal office corridor.
- Optional original instrumental background music, with track selection and volume controls in Settings.
- Force Dark Mode for websites. Click the moon beside ToasterShield or open **Settings → Appearance**. The homepage keeps the browser theme.
- Developer builds for Dark Reader, uBlock Origin Lite, SponsorBlock and Stylus, available through their Chrome Web Store listings or the Extensions panel. Compatible unpacked extensions are also supported.
- Built-in download, bookmark and history managers.
- An encrypted local password vault.
- Automatic session restoration and crash recovery.
- Browser detection and importing from exported files.
- Customisable privacy settings and website permissions.
- Fullscreen browsing and familiar keyboard shortcuts.

ToastWeb is available as both a Windows installer and a portable application, with ongoing development focused on improving compatibility, performance and the overall browsing experience.

## Downloads for Windows x64

Select a version to read its release notes.

| Version | What changed | MSI | Portable | Source |
| --- | --- | --- | --- | --- |
| [1.3.2](https://github.com/eekeoeme/toastweb/releases/tag/v1.3.2) | Sharper toast icon and four developer builds on Store listings | [Installer](https://github.com/eekeoeme/toastweb/releases/download/v1.3.2/ToastWeb-1.3.2.msi) | [Portable ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.3.2/ToastWeb-1.3.2-Windows-x64.zip) | [Source ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.3.2/ToastWeb-1.3.2-Source.zip) |
| [1.3.1](https://github.com/eekeoeme/toastweb/releases/tag/v1.3.1) | Stronger ToasterShield, homepage rename and Chrome Web Store notice | [Installer](https://github.com/eekeoeme/toastweb/releases/download/v1.3.1/ToastWeb-1.3.1.msi) | [Portable ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.3.1/ToastWeb-1.3.1-Windows-x64.zip) | [Source ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.3.1/ToastWeb-1.3.1-Source.zip) |
| [1.3](https://github.com/eekeoeme/toastweb/releases/tag/v1.3.0) | New toast icon, 13 themes and original background music | [Installer](https://github.com/eekeoeme/toastweb/releases/download/v1.3.0/ToastWeb-1.3.msi) | [Portable ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.3.0/ToastWeb-1.3-Windows-x64.zip) | [Source ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.3.0/ToastWeb-1.3-Source.zip) |
| [1.2.1](https://github.com/eekeoeme/toastweb/releases/tag/v1.2.1) | Force Dark Mode for websites | [Installer](https://github.com/eekeoeme/toastweb/releases/download/v1.2.1/ToastWeb-1.2.1.msi) | [Portable ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.2.1/ToastWeb-1.2.1-Windows-x64.zip) | [Source ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.2.1/ToastWeb-1.2.1-Source.zip) |
| [1.2](https://github.com/eekeoeme/toastweb/releases/tag/v1.2.0) | Browser imports and searchable settings | [Installer](https://github.com/eekeoeme/toastweb/releases/download/v1.2.0/ToastWeb-1.2.msi) | [Portable ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.2.0/ToastWeb-1.2-Windows-x64.zip) | [Source ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.2.0/ToastWeb-1.2-Source.zip) |
| [1.1](https://github.com/eekeoeme/toastweb/releases/tag/v1.1.0) | Rounded tabs, extensions and ToasterShield | [Installer](https://github.com/eekeoeme/toastweb/releases/download/v1.1.0/ToastWeb-1.1.msi) | [Portable ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.1.0/ToastWeb-1.1-Windows-x64.zip) | [Source ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.1.0/ToastWeb-1.1-Source.zip) |
| [1.0](https://github.com/eekeoeme/toastweb/releases/tag/v1.0.0) | First Windows release | [Installer](https://github.com/eekeoeme/toastweb/releases/download/v1.0.0/ToastWeb.msi) | [Portable ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.0.0/ToastWeb-Windows-x64.zip) | [Source ZIP](https://github.com/eekeoeme/toastweb/releases/download/v1.0.0/ToastWeb-Source.zip) |

Windows identifies the original 1.0 build as 0.1.0.

## Getting started

Run the MSI or extract the entire portable ZIP and open **ToastWeb.exe**. Keep the DLLs alongside it. Both editions use the same local ToastWeb profile. You need .NET Framework 4.8 and the [Microsoft Evergreen WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/). The builds are unsigned.

Use **Review developer build** on a supported listing. ToastWeb checks the developer's GitHub ZIP and asks you to confirm permissions. Direct **Add to Chrome** installation and automatic Store updates are unavailable. Some pop-ups cannot identify the current tab. See [extension support and limitations](BUILD.md#chrome-extension-support). The experimental password vault has no independent security audit. Keep a separate copy of important credentials. Imported logins require manual sign-in.

## Building from source

Open PowerShell in the extracted source folder and run ` .\build.ps1 -Test `. The script builds the app, runs the Windows checks in an isolated profile and produces packages in `release`. See [build instructions](BUILD.md) and the [recorded test results](Windows-checks.txt).
