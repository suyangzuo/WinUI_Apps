# 🟦 WinUI_Clock（WinUI 3）

🔹 简短说明

这是一个基于 WinUI 3（Windows App SDK）的桌面时钟示例程序，项目名为 `WinUI_Clock`。演示自定义标题栏、指针时钟绘制和时间显示。

## 📁 项目结构

- `WinUI_Clock/` - 主项目目录
  - `MainWindow.xaml` / `MainWindow.xaml.cs` - 主窗体和逻辑
  - `App.xaml` / `App.xaml.cs` - 程序入口与全局异常处理
  - `Assets/` - 资源文件（图标、图片等）

## ⚙️ 运行要求

- .NET 10（目标框架：`net10.0-windows10.0.19041.0`）
- Windows 10 19041 或更高
- 需要时可安装 Windows App SDK 运行时，或发布为自包含（self-contained）模式

## 🧩 本地构建与运行

1. 在解决方案根目录执行：

```powershell
dotnet build WinUI_Clock\WinUI_Clock.csproj -c Debug
```

2. 运行（在 Visual Studio 中直接启动更方便）：

```powershell
dotnet run --project WinUI_Clock\WinUI_Clock.csproj -c Debug
```

## 📦 发布（示例）

发布到 `WinUI_Clock/publish/win-x64`（框架依赖模式）：

```powershell
dotnet publish "WinUI_Clock/WinUI_Clock.csproj" -c Release -r win-x64 -o "WinUI_Clock/publish/win-x64" --self-contained false
```

- 若目标机器未安装需要的运行时，请使用 `--self-contained true` 或在目标机上安装 Windows App SDK 运行时。
- 若遇到裁剪（trimming）或 ILLink 警告，项目中已关闭 `PublishTrimmed` 来避免 Windows App SDK 被误裁剪。

## 🐞 常见问题与排查

- 📄 启动后无界面或异常：请查看程序目录下的 `startup-error.log`（程序在启动异常时会写入该文件）。
- 🖼 资源未找到：确认 `Assets/` 中的文件已包含在项目并复制到输出目录。
- ⚙️ 发布后 exe 无窗口：在发布目录用命令行运行 exe 以查看错误输出，确认是否缺少运行时依赖或本机 DLL。

## 🤝 贡献

- 欢迎提交 issue 或 PR，请保持风格一致并附上复现步骤。

## 📜 许可

- 请在仓库中添加 `LICENSE` 文件以声明项目许可。