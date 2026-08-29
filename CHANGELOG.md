# Changelog

All notable changes to SnipTrans are documented here.

## [0.2.0] - 2026-08-29

### Added

- Editable global hotkeys for capture actions, including disabling bindings and restoring defaults.
- A post-capture action bar with copy, translate, pin, save, workbench, and cancel actions.
- Keyboard actions for the capture bar: `Enter`, `Ctrl+C`, `T`, `P`, `S`, `W`, and `Esc`.
- A bundled `USAGE.md` guide accessible from the control center and tray menu.
- Automated tests for hotkey parsing, validation, duplicate detection, and settings persistence.

### Changed

- The tray menu now displays the currently configured hotkeys.
- Translation settings only show fields required by the selected provider.
- Provider labels and Baidu configuration copy are clearer and user-facing.

## [0.1.0] - 2026-08-29

### Added

- ShareX-powered region capture and annotation.
- Source and translated image pinning, clipboard pinning, image open/save, and capture history.
- Local Windows OCR with selectable recognition language.
- Image translation with translated text rendered back over detected text regions.
- Microsoft, Baidu, Google, DeepL, and OpenAI-compatible/Ollama translation providers.
- Baidu APP ID and secret configuration with readable API error messages.
- Windows DPAPI protection for Baidu, DeepL, and OpenAI API secrets.
- Tray-first startup, native tray menu, and global capture hotkeys.
- Light and dark Apple-inspired themes with Mica and rounded window corners.
- Automated tests and Windows release workflow.
