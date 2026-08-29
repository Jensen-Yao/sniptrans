<p align="center">
  <img src="docs/assets/readme-hero.svg" alt="SnipTrans" width="100%">
</p>

<p align="center">
  <a href="README.md">简体中文</a> ·
  <a href="https://github.com/Jensen-Yao/sniptrans/actions/workflows/build.yml"><img alt="Build" src="https://github.com/Jensen-Yao/sniptrans/actions/workflows/build.yml/badge.svg"></a> ·
  <img alt="Windows 10/11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows">
  <img alt="License" src="https://img.shields.io/badge/license-GPL--3.0--or--later-007AFF">
</p>

> Capture, annotate, OCR, translate, and pin in one selection. SnipTrans is an open-source Windows utility designed around the system tray and global hotkeys.

![SnipTrans workbench](docs/assets/screenshot-workbench.png)

<details>
  <summary>View the dark theme</summary>
  <br>
  <img src="docs/assets/screenshot-dark.png" alt="SnipTrans dark theme" width="100%">
</details>

## Highlights

- **One integrated application:** ShareX capture and annotation capabilities meet STranslate-inspired translation providers in a single `SnipTrans.exe`.
- **A complete capture workflow:** region capture, annotation, image import/export, clipboard pinning, source/translated pinning, and history.
- **Local OCR:** text recognition uses Windows OCR and does not require a cloud OCR service.
- **Multiple translation providers:** Microsoft, Baidu, OpenAI-compatible endpoints/Ollama, DeepL, and Google.
- **Tray first:** SnipTrans starts hidden by default and stays available through global hotkeys and its tray menu.
- **Native Windows UI:** WPF, Mica, rounded corners, light/dark themes, and a restrained Apple-inspired visual language.

## Hotkeys

| Hotkey | Action |
| --- | --- |
| `Ctrl + Shift + 1` | Capture a region and annotate it |
| `Ctrl + Shift + 2` | Capture, OCR, translate, and render a translated image |
| `Ctrl + Shift + 3` | Pin the clipboard image on screen |

Double-click the tray icon to open the control center. Closing or minimizing the window keeps SnipTrans running in the tray.

## Install

Download `SnipTrans-win-x64.zip` from [Releases](https://github.com/Jensen-Yao/sniptrans/releases), extract it, and run `SnipTrans.exe`. Release builds are self-contained for Windows x64 and do not require a separate .NET installation.

The preview build is not commercially code-signed yet, so Windows SmartScreen may display a warning on first launch. Download only from this repository's Releases page.

Requirements: Windows 10 version 2004 (Build 19041) or later; Windows 11 is recommended. Available OCR languages depend on installed Windows language packs.

### Build from source

```powershell
git clone --recursive https://github.com/Jensen-Yao/sniptrans.git
cd sniptrans
dotnet restore .\SnipTrans.slnx
dotnet build .\SnipTrans.slnx -c Debug
dotnet run --project .\src\SnipTrans.App -- --show
```

If the repository was cloned without submodules:

```powershell
git submodule update --init --recursive
```

Building requires Git, Windows 10/11, and the .NET 10 SDK.

## Translation Providers

| Provider | Configuration | Notes |
| --- | --- | --- |
| Microsoft | None | Default; online endpoint availability may change |
| Baidu | APP ID + secret key | Uses Baidu's general translation API |
| OpenAI / Ollama | Base URL, model, optional API key | Any compatible `/chat/completions` endpoint |
| DeepL | API key | Uses the DeepL Free API endpoint |
| Google | None | Network availability varies by region |

### Baidu setup

1. Enable General Text Translation in Baidu Translate Open Platform and obtain an `APP ID` and secret key.
2. Open **Settings** in the SnipTrans control center.
3. Select `Baidu` as the translation provider.
4. Enter **Baidu APP ID** and **Baidu secret**, then choose **Save settings**.
5. Press `Ctrl + Shift + 2` to capture and translate.

SnipTrans reports readable messages for common Baidu API failures such as invalid signatures, rate limits, insufficient balance, and IP restrictions.

### Ollama / OpenAI-compatible setup

Default Ollama values:

```text
Base URL: http://localhost:11434/v1
Model: qwen3:8b
API key: leave empty
```

For hosted compatible services, enter the provider's Base URL, model, and API key. SnipTrans appends `/chat/completions` when needed.

## Privacy

- OCR runs locally through Windows OCR.
- Only recognized text is sent to the selected online translation provider.
- API secrets are protected with Windows DPAPI for the current user before they are written to disk.
- Settings live at `%LOCALAPPDATA%\SnipTrans\settings.json`.
- Capture history lives at `%LOCALAPPDATA%\SnipTrans\captures`.

Review the privacy policy and terms of any online provider before using it with sensitive content.

## License and Credits

SnipTrans is licensed under [GPL-3.0-or-later](LICENSE-NOTICE.md); the complete GPL v3 text is in [LICENSE](LICENSE). This keeps the project compatible with the integrated ShareX code. STranslate-derived code retains its MIT notice. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for details.

ShareX and STranslate names, trademarks, and copyrights belong to their respective projects. SnipTrans is not an official distribution of either project.

Contributions are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md) and [SECURITY.md](SECURITY.md).
