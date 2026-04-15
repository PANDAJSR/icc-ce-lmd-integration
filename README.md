# ICC-CE × LanMountainDesktop Integration

GPL-3.0 License | [English](README_en.md)

## 简介

ICC-CE 联动插件，用于在 LanMountainDesktop 中快速调用 ICC-CE 的各项功能：单次抽、随机抽、计时器、白板，以及全屏时自动收纳/展开。

## 功能特性

- **速开面板**：4 个快捷按钮，一键调用 ICC-CE 功能
  - 单次抽 (`icc://randone`)
  - 随机抽 (`icc://rand`)
  - 计时器 (`icc://timer`)
  - 白板 (`icc://whiteboard`)
- **自动 Fold/Unfold**：当 LanMountainDesktop 进入/退出全屏时，自动调用 ICC-CE 的收纳/展开命令
- **ICC-CE 进程管理**：自动检测并按需启动 ICC-CE
- **中英文界面**：完整的国际化支持

## 系统要求

- LanMountainDesktop 4.0.0+
- ICC-CE (Ink Canvas for Class)
- .NET 10.0 Runtime

## 安装

1. 下载最新版本的 `.laapp` 文件
2. 将文件复制到 LanMountainDesktop 插件文件夹
3. 重启 LanMountainDesktop

## 从源码构建

### 前置条件

- .NET 10.0 SDK
- LanMountainDesktop.PluginSdk 4.0.0

### 构建步骤

```bash
# 克隆仓库
git clone https://github.com/YOUR_USERNAME/IccCeLmdIntegration.git
cd IccCeLmdIntegration

# 还原依赖（需要配置本地 PluginSdk 包源）
dotnet restore

# 构建 Release 版本
dotnet build -c Release

# 输出的 .laapp 文件位于 bin/Release/net10.0/content/ 目录
```

### 本地 NuGet 源配置

如果构建时提示找不到 `LanMountainDesktop.PluginSdk`，需要配置本地包源：

```bash
# 在项目目录下创建 NuGet.config，内容如下：
# <?xml version="1.0" encoding="utf-8"?>
# <configuration>
#   <packageSources>
#     <clear />
#     <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
#     <add key="local-packages" value="path/to/LanMountainDesktop/packages" />
#   </packageSources>
# </configuration>
```

## 配置说明

插件会自动在数据目录下创建 `settings.json` 配置文件：

| 配置项 | 说明 | 默认值 |
|--------|------|--------|
| `iccPath` | ICC-CE 程序路径，留空自动搜索 | 空 |
| `autoLaunch` | 自动启动 ICC-CE | true |
| `autoFold` | 全屏时自动 fold | true |
| `autoUnfold` | 退出全屏时自动 unfold | true |
| `monitorIntervalMs` | 窗口监控间隔（毫秒） | 500 |

## 工作原理

### ICC-CE URI 命令

ICC-CE 通过 `icc://` URI 协议提供外部调用接口：

| URI | 功能 |
|-----|------|
| `icc://randone` | 单次抽选 |
| `icc://rand` | 随机抽选 |
| `icc://timer` | 计时器/倒计时 |
| `icc://whiteboard` | 白板模式 |
| `icc://fold` | 进入收纳模式 |
| `icc://unfold` | 退出收纳模式 |

### 全屏检测

由于 LanMountainDesktop 插件 SDK 不提供全屏状态变化的事件通知，本插件通过 Win32 API 轮询监控窗口状态：

1. 每隔 `monitorIntervalMs` 毫秒检查 LanMountainDesktop 窗口位置和尺寸
2. 若窗口覆盖整个屏幕且处于前台，则判定为全屏状态
3. 状态变化时自动调用对应的 ICC-CE URI 命令

## 项目结构

```
IccCeLmdIntegration/
├── Plugin.cs                              # 插件入口
├── plugin.json                            # 插件清单
├── IccCeLmdIntegration.csproj           # 项目文件
├── NuGet.config                           # NuGet 配置
├── Localization/
│   ├── zh-CN.json                         # 中文本地化
│   └── en-US.json                         # 英文本地化
├── Services/
│   ├── IccCeSettingsService.cs           # 设置持久化服务
│   └── IccCeProcessService.cs            # ICC-CE 进程与 URI 调用服务
└── Widgets/
    ├── IccCeLauncherWidget.axaml         # 速开面板 UI
    └── IccCeLauncherWidget.axaml.cs      # 代码 behind
```

## 许可证

本项目基于 **GPL-3.0** 许可证开源。

<!-- iccce-release-info:start -->
- Current version: 0.0.1
- Current release tag: v0.0.1
- Current root package: IccCeLmdIntegration.0.0.1.laapp
- Published assets: .laapp, sha256.txt, md5.txt
<!-- iccce-release-info:end -->

---

## English Description

This plugin integrates ICC-CE (Ink Canvas for Class) functionality into LanMountainDesktop, providing quick access to random selection, timer, whiteboard features, and automatic fold/unfold when entering/exiting fullscreen mode.

### License

This project is open source under **GPL-3.0 License**.
