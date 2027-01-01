
<p align="center">
  <img src="Installer/Msix/Assets/Square44x44Logo.targetsize-256_altform-unplated.png" width="128" alt="OpenNetMeter 徽标"/>
</p>

<h1 align="center">OpenNetMeter™</h1>

<p align="center">
  <a href="README.md"><img src="https://img.shields.io/badge/English-64748b?style=flat-square" height="26" alt="English"/></a>
  <img src="https://img.shields.io/badge/%E7%AE%80%E4%BD%93%E4%B8%AD%E6%96%87-0f766e?style=flat-square" height="26" alt="简体中文"/>
  <a href="README.es.md"><img src="https://img.shields.io/badge/Espa%C3%B1ol-64748b?style=flat-square" height="26" alt="Español"/></a>
  <a href="README.de.md"><img src="https://img.shields.io/badge/Deutsch-64748b?style=flat-square" height="26" alt="Deutsch"/></a>
</p>

一款监控网络和流量使用情况的简单程序，为普通 Windows 用户而做。
https://opennetmeter.com

<a href="https://apps.microsoft.com/detail/9NT6DDJJ8D4W?mode=direct"><img src="https://get.microsoft.com/images/zh-cn%20dark.svg" width="200" alt="从 Microsoft 获取"/></a>

[![Buy me a coffee](https://img.shields.io/badge/Buy%20me%20a%20coffee-support%20OpenNetMeter-FFDD00?logo=buymeacoffee&logoColor=black)](https://buymeacoffee.com/ashfaaq18)

> 本文为译文。如有出入，以[英文 README](README.md) 为准。

## 简介

本程序提供以下功能：

- 网络速度。
- 当前连接本次会话的流量用量。
- 今天的流量用量。
- 在您选择的历史记录保留期内（默认 60 天，最长可永久保留），查看任意日期范围的详细用量，并导出为 CSV、JSON 或 HTML 报告。
- 录制从开始到停止之间每个应用的流量用量（例如一次游戏下载或视频通话），并导出结果。
- 跟随 Windows 实际用于上网的网络适配器，因此全隧道 VPN（WireGuard 等）的流量也会按应用统计。您也可以固定某个适配器。
- 为某个网络设置每日或每月流量限额，达到时收到通知，还可选择提前提醒。
- 迷你悬浮窗显示网络速度，以及本次会话或自您选定日期以来的用量。它可以嵌入任务栏（任意屏幕边缘，包括竖向任务栏），也可以作为小窗口悬浮在任意位置，并且不会遮挡全屏应用。
- 提供英语、简体中文、西班牙语和德语。想要其他语言，或者发现了错误？请参阅[翻译指南](OpenNetMeter/Localization/README.md)（英文）。

## 安装

### Microsoft Store（推荐）

<a href="https://apps.microsoft.com/detail/9NT6DDJJ8D4W?mode=direct"><img src="https://get.microsoft.com/images/zh-cn%20dark.svg" width="200" alt="从 Microsoft 获取"/></a>

Store 版本由 Microsoft 签名，因此安装时不会出现安全警告（即使开启了智能应用控制），并且会自动更新。

也可以通过 winget 安装：

```
winget install --id 9NT6DDJJ8D4W --source msstore
```

### MSI 安装程序

> 此安装程序没有代码签名，可能会触发 Windows 安全警告。这并不表示它是恶意软件。我目前没有代码签名证书，而这类证书需要花钱购买。如果您是从 OpenNetMeter 官方 GitHub 发布页面下载的，可以放心继续。如果开启了智能应用控制，Windows 会阻止未签名的应用启动；请改用 Microsoft Store 版本。

1. 从[发布页面](https://github.com/Ashfaaq18/OpenNetMeter/releases)下载最新的 .msi 并运行。Windows on Arm 电脑请选择文件名中带有 `arm64` 的文件。

> 不再需要 .zip 压缩包，也不用单独安装 .NET 运行时 :)

### 安装之后

1. 本应用需要管理员权限，因此启动时 Windows 会请求许可。
2. 可选：如需开机自动启动，请打开“设置”选项卡并开启“开机时启动”。
3. Store 版本和 MSI 只需安装其中一个，不要同时安装。如果改用 Store 版本，请先卸载 MSI。

## 卸载

1. 通过控制面板，或在“设置 > 应用 > 已安装的应用”中卸载即可。
（0.12.1 及更早的版本，直接删除文件夹即可。）

## 使用/示例

完整的产品介绍请见 https://opennetmeter.com/features

## 支持

OpenNetMeter 免费，由一位开发者独立开发。如果它对您有用，可以在 https://buymeacoffee.com/ashfaaq18 支持它 ☕

## 许可与商标

源代码以 [Apache License 2.0](LICENSE) 授权。OpenNetMeter 名称和徽标是项目维护者的商标，不在该许可范围内。如果您派生本项目，请参阅[商标政策](TRADEMARKS.md)（英文）。
