<p align="center">
  <img src="docs/assets/readme-hero.svg" alt="SnipTrans" width="100%">
</p>

<p align="center">
  <a href="README_EN.md">English</a> ·
  <a href="https://github.com/Jensen-Yao/sniptrans/actions/workflows/build.yml"><img alt="Build" src="https://github.com/Jensen-Yao/sniptrans/actions/workflows/build.yml/badge.svg"></a> ·
  <img alt="Windows 10/11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D4?logo=windows">
  <img alt="License" src="https://img.shields.io/badge/license-GPL--3.0--or--later-007AFF">
</p>

> 一次框选，完成截图、标注、本地 OCR、翻译和贴图。SnipTrans 是一款常驻托盘、快捷键优先的 Windows 开源效率工具。

<p align="center">
  <a href="USAGE.md"><strong>使用说明</strong></a> ·
  <a href="https://github.com/Jensen-Yao/sniptrans/releases"><strong>下载最新版</strong></a>
</p>

![SnipTrans 工作台](docs/assets/screenshot-workbench.png)

<p align="center"><strong>截图留在原位预览，底部悬浮工具栏直接选择下一步</strong></p>

![SnipTrans 截图预览工具栏](docs/assets/screenshot-actionbar.png)

<details>
  <summary>查看深色主题</summary>
  <br>
  <img src="docs/assets/screenshot-dark.png" alt="SnipTrans 深色主题" width="100%">
</details>

## 为什么是 SnipTrans

- **一个应用完成整条流程**：ShareX 截图与标注能力、STranslate 翻译思路被整合进同一个 `SnipTrans.exe`，不是两个程序的启动器。
- **截图足够完整**：区域捕获、原生标注，截图后保持原位预览，并在底部提供复制、翻译、贴图、保存与工作台操作。
- **OCR 默认本地完成**：使用 Windows OCR，图像识别阶段无需上传到 OCR 服务。
- **翻译服务可选择**：Microsoft、百度翻译、OpenAI 兼容接口/Ollama、DeepL、Google。
- **安静地待在托盘**：默认启动后隐藏，三组全局快捷键均可修改或停用，托盘菜单会同步显示当前组合键。
- **原生 Windows 体验**：WPF、Mica、圆角、深浅主题和克制的 Apple Design 风格。

## 快捷键与托盘

| 快捷键 | 操作 |
| --- | --- |
| `Ctrl + Shift + 1` | 区域截图、标注并显示操作栏 |
| `Ctrl + Shift + 2` | 区域截图、OCR、翻译并生成译图 |
| `Ctrl + Shift + 3` | 将剪贴板图片贴到屏幕 |

以上为默认值。进入 **设置 → 快捷键**，单击输入框后直接按下新组合键即可修改；`Backspace` 可停用，恢复按钮可还原默认值。重复或被系统占用的组合键不会覆盖原有配置。

双击托盘图标可打开控制中心。关闭或最小化主窗口时，SnipTrans 会继续在托盘运行，托盘右键菜单也可直接截图、翻译、贴图或打开[使用说明](USAGE.md)。

## 截图后操作

普通截图完成后，图片会留在原截取位置，底部显示紧凑图标工具栏。从工作台顶部按钮或 `Ctrl + Shift + 1` 进入截图时，会使用同一流程。既可以点击按钮，也可以直接按键：

工具栏左侧提供矩形、椭圆、表情、箭头、画笔、马赛克和文字工具；点击后会打开 ShareX 编辑器并预选对应工具，编辑完成会自动回写当前图片和历史记录。

| 操作 | 按键 | 结果 |
| --- | --- | --- |
| 复制 | `Enter` / `Ctrl + C` | 复制图片到剪贴板 |
| 编辑 | `E` | 打开图片编辑器并继续标注 |
| 翻译 | `T` | 本地 OCR、在线翻译并打开工作台 |
| 贴图 | `P` | 将截图置顶贴在屏幕上 |
| 保存 | `S` | 打开系统另存为对话框 |
| 工作台 | `W` | 在控制中心继续处理 |
| 关闭 | `Esc` | 关闭操作栏，截图保留在历史中 |

框选后可直接按 `Enter` 完成。使用 ShareX 工具绘制后，按 `Tab` 回到区域工具，再按 `Enter` 进入上述预览与操作栏。

截图翻译快捷键会跳过操作栏，直接执行 OCR 与翻译。更完整的流程、贴图操作和常见问题见[使用说明](USAGE.md)。

## 安装

### 下载发布包

从 [Releases](https://github.com/Jensen-Yao/sniptrans/releases) 下载 `SnipTrans-win-x64.zip`，解压后运行 `SnipTrans.exe`。发布包为 Windows x64 自包含版本，无需单独安装 .NET。

当前预览版尚未进行商业代码签名，Windows SmartScreen 首次运行时可能显示提醒；请只从本仓库 Releases 下载，并核对发布页提供的文件。

系统要求：Windows 10 2004（Build 19041）或更高版本，推荐 Windows 11。OCR 语言由 Windows 已安装的语言包决定。

### 从源码构建

```powershell
git clone --recursive https://github.com/Jensen-Yao/sniptrans.git
cd sniptrans
dotnet restore .\SnipTrans.slnx
dotnet build .\SnipTrans.slnx -c Debug
dotnet run --project .\src\SnipTrans.App -- --show
```

如果已经克隆但遗漏了子模块：

```powershell
git submodule update --init --recursive
```

需要 Git、Windows 10/11 与 .NET 10 SDK。

## 翻译服务

| 服务 | 配置 | 说明 |
| --- | --- | --- |
| Microsoft | 无需密钥 | 默认选项；依赖在线服务，接口可用性可能变化 |
| 百度翻译 | APP ID + 密钥 | 适合中国大陆网络环境，使用官方通用翻译 API |
| OpenAI / Ollama | Base URL、模型、可选 API Key | 支持 OpenAI 兼容的 `/chat/completions` 接口 |
| DeepL | API Key | 当前使用 DeepL Free API 地址 |
| Google | 无需密钥 | 网络可达性因地区而异 |

### 配置百度翻译

1. 在百度翻译开放平台开通“通用文本翻译”服务，取得 `APP ID` 和密钥。
2. 打开 SnipTrans 控制中心，进入 **设置**。
3. 将 **翻译服务** 选择为 **百度翻译**。
4. 填写 **百度 APP ID** 和 **百度密钥**，然后点击 **保存设置**。
5. 使用 `Ctrl + Shift + 2` 开始截图翻译。

百度接口错误会在状态栏或托盘通知中显示可读提示，包括签名错误、频率限制、余额不足和 IP 白名单限制。

### 配置 Ollama / OpenAI 兼容接口

Ollama 默认可使用：

```text
接口：http://localhost:11434/v1
模型：qwen3:8b
API Key：留空
```

云端 OpenAI 兼容服务请填写对应 Base URL、模型和 API Key。SnipTrans 会自动在 Base URL 后补充 `/chat/completions`。

## 隐私与数据

- OCR 在本机通过 Windows OCR 完成。
- 只有识别后的文字会发送给当前选择的在线翻译服务。
- API 密钥通过 Windows DPAPI 以当前用户身份加密后写入设置文件，不以明文保存。
- 设置保存在 `%LOCALAPPDATA%\SnipTrans\settings.json`。
- 截图与译图历史保存在 `%LOCALAPPDATA%\SnipTrans\captures`。
- 使用任何在线翻译服务前，请确认其隐私政策和使用条款满足你的场景。

## 发布与测试

```powershell
# 运行测试、发布单文件并生成压缩包
pwsh .\tools\publish.ps1

# 只发布，不运行测试
pwsh .\tools\publish.ps1 -SkipTests
```

脚本会将可直接运行的 `SnipTrans.exe` 放在仓库根目录，同时生成 `artifacts\SnipTrans-win-x64.zip`。

可选在线链路测试：

```powershell
$env:SNIPTRANS_LIVE_TESTS='1'
dotnet test .\tests\SnipTrans.Tests\SnipTrans.Tests.csproj `
  -c Release --filter "FullyQualifiedName~LiveTranslationTests"
```

## 项目结构

```text
src/SnipTrans.App/       WPF 主程序
tests/SnipTrans.Tests/   OCR、译图、设置与在线链路测试
vendor/ShareX/           ShareX Git 子模块
vendor/STranslate/       STranslate Git 子模块
docs/assets/             品牌与 README 资源
```

## 开源许可

SnipTrans 以 [GPL-3.0-or-later](LICENSE-NOTICE.md) 发布，完整 GPL v3 许可文本见 [LICENSE](LICENSE)。这是整合 ShareX GPL 代码所要求的兼容许可。STranslate 相关代码保留其 MIT 版权与许可声明。详细信息见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。

ShareX 与 STranslate 的商标、名称和版权归各自项目所有；SnipTrans 不是它们的官方发行版。

## 参与贡献

欢迎提交 Issue 与 Pull Request。开始前请阅读 [CONTRIBUTING.md](CONTRIBUTING.md) 与 [SECURITY.md](SECURITY.md)。
