# SteadyPay

跨平台（Windows / macOS）的 ISO8583 组包与解包桌面工具（Avalonia）。

## 运行环境

本项目目标框架为 **.NET 8 (net8.0)**。

如果你机器上安装了 `dotnet` 10 但没有安装 .NET 8 Runtime，会出现：

- `You must install or update .NET to run this application`
- `Framework: 'Microsoft.NETCore.App', version '8.0.0'`

解决方式：使用/安装 .NET 8 的 `dotnet`（macOS Homebrew 例子）：

```bash
brew install dotnet@8
export PATH="/opt/homebrew/opt/dotnet@8/bin:$PATH"
export DOTNET_ROOT="/opt/homebrew/opt/dotnet@8/libexec"
```

## 启动

```bash
dotnet build SteadyPay.sln -c Release
dotnet run --project src/SteadyPay.App/SteadyPay.App.csproj -c Release
```

## 测试

```bash
dotnet test SteadyPay.sln -c Release
```

