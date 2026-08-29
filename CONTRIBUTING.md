# Contributing

Thanks for helping improve SnipTrans.

## Development setup

Requirements:

- Windows 10 2004 or later
- .NET 10 SDK
- Git with submodule support

```powershell
git clone --recursive https://github.com/Jensen-Yao/sniptrans.git
cd sniptrans
dotnet restore .\SnipTrans.slnx
dotnet build .\SnipTrans.slnx -c Debug
dotnet test .\SnipTrans.slnx -c Debug --no-restore
```

Run the control center visibly during development:

```powershell
dotnet run --project .\src\SnipTrans.App -- --show
```

## Pull requests

- Keep changes focused and consistent with the existing WPF and service patterns.
- Add or update tests when behavior changes.
- Verify tray startup, all three global hotkeys, capture cancellation, and window close-to-tray behavior for UI changes.
- Do not commit API keys, local settings, screenshots from `%LOCALAPPDATA%`, or build output.
- Preserve ShareX GPL and STranslate MIT notices when adapting upstream code.

## Optional live tests

Live translation tests call external services and are disabled by default.

```powershell
$env:SNIPTRANS_LIVE_TESTS='1'
dotnet test .\tests\SnipTrans.Tests\SnipTrans.Tests.csproj `
  -c Debug --filter "FullyQualifiedName~LiveTranslationTests"
```

## Design principles

SnipTrans is a quiet desktop utility. Prefer immediate feedback, familiar Windows behavior, compact layouts, restrained motion, system typography, and clear keyboard-first workflows. Keep advanced settings out of the primary capture path.
