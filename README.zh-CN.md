# Edifier MR Volume

[English](README.md) · 简体中文

以英文版 README 为准，本译文的更新可能会滞后。

一款小巧的 Windows 软件：在任务栏上以数字显示漫步者（Edifier）MR 系列监听音箱的音量，并可调节音量、切换音效模式、设置均衡器和声学调校。

![任务栏上的数字 3，即音箱音量](docs/images/tray.png)

![面板：音效模式、音量和静音](docs/images/flyout.zh-CN.png)

它与 Edifier 的手机 App ConneX 一样，通过低功耗蓝牙（Bluetooth LE）与音箱通信。因此无论使用哪种音频输入都能工作，也不会改动 Windows 的音量。

> [!IMPORTANT]
> 这是一个独立项目。它为 Edifier 音箱而制作，但与 Edifier 没有关联，也未获得 Edifier 的认可或支持。

## 安装

需要 Windows 10 2004 或更高版本，支持 x64 和 Arm。音箱无需与电脑配对。

### 安装程序

从 [Releases](https://github.com/tomcoolpxl/edifier-mr-volume/releases) 下载 `edifier-mr-volume-vX.Y.Z-win-x64-setup.exe`（Arm 电脑：`-win-arm64-setup.exe`）并运行。不需要管理员权限。如需卸载，请使用 Windows 设置中的“安装的应用”。

### Scoop

```powershell
scoop bucket add tomcoolpxl https://github.com/tomcoolpxl/scoop-bucket
scoop install edifier-mr-volume
```

### 便携版

从同一页面下载 `edifier-mr-volume-vX.Y.Z-win-x64.zip`（Arm 电脑：`-win-arm64.zip`），解压到任意位置，运行 `EdifierMrVolume.exe`。如需删除，请先关闭**开机自启动**，选择**退出**，然后删除软件所在的文件夹和 `%LOCALAPPDATA%\EdifierMrVolume`（软件的设置和日志保存在这里）。

## 使用

### 任务栏上的数字

这个数字就是音量，范围是 0 到 30。转动音箱旋钮时，它会随之变化。在数字上滚动滚轮可调节音量，单击可打开面板。右键单击可打开菜单：**打开面板**、**关闭音箱**、**连接音箱**、**开机自启动**和**退出**。

使用键盘时，按 Win+B，用方向键移到该数字，然后按 Enter 打开面板，或按 Shift+F10 打开菜单。

### 面板

面板上有音效模式**监听**、**音乐**和**自定义**，还有音量、静音，以及关闭音箱的按钮。模式旁边的指示灯与音箱上的灯颜色相同：监听为红色，音乐为绿色，自定义为白色。单击指示灯可切换到下一个模式。方向键调节音量，Esc 关闭面板。

音箱关机后重新开机，或电脑从睡眠中唤醒后，软件会自动重新连接。

### 设置

单击面板上的齿轮可打开设置。

<img src="docs/images/settings.zh-CN.png" alt="设置" width="320">

#### 面板与外观

**语言 / Language** 可在德语、英语、西班牙语、法语、巴西葡萄牙语和简体中文之间切换，立即生效。选择**跟随系统（自动）** 时，使用 Windows 的显示语言；若软件不支持该语言，则显示英文。

**旋钮调音时自动弹出面板**：转动旋钮时短暂显示面板。在全屏视频或游戏中，改为显示一个小音量条；单击音量条可将其隐藏。默认关闭。

#### 音量

**音量上限**是软件可设置的最高音量，默认为 24。音箱上的旋钮不受限制。**启动时音量**会在软件启动后首次连接音箱时设定音量，默认关闭。

**全局快捷键**在任何软件中都有效：Ctrl+Alt+Up 和 Ctrl+Alt+Down 调节音量，Ctrl+Alt+M 静音。也可以选择其他组合修饰键。默认关闭。

#### 音效与声学

**均衡器 (EQ)** 有三个预设：**重低音**、**均衡**和**重低音 + 均衡**；还有**自定义曲线**，可自行调节各频段。**基准音效**可选择曲线叠加在**监听**或**音乐**底色之上。均衡器在“自定义”音效模式下生效，因此选择任一预设、自定义曲线或基准音效后，都会切换到该模式。**全部归零**会把自定义曲线的所有频段设为 0。之后该按钮变为**撤销**，可恢复原来的曲线，直到再次更改均衡器或关闭面板为止。

**声学调校**让声音适应音箱的摆放位置。**低频快捷预设**有三个选项：**饱满低音 (30 Hz)**、**紧致低音 (50 Hz)** 和**轻柔低音 (80 Hz)**。展开**高级**可精确设置低频切除：频率为 20 到 100 Hz，斜率为每倍频程 6、12、18 或 24 dB，并显示曲线图。如果与三个选项都不相同，预设会显示**自定义**。**空间声学**最多可将低音降低 4 dB，适用于靠近墙壁或位于墙角的音箱。**桌面反射控制**适用于放在桌面上的音箱。

#### 音箱设置

这一部分只显示所连接音箱上报的可用设置；如果音箱未上报任何设置，则不显示这一部分。**声道配置**用于指定主音箱在哪一侧。**高清音频编解码 (LDAC)** 可设为关闭、44.1 / 48 kHz 或 96 kHz。**提示音**用于开启或关闭音箱自身的操作提示音。**音箱蓝牙名称**用于修改音箱的蓝牙名称，重启音箱后生效。

#### 电源

**电脑睡眠时关闭音箱**：电脑进入睡眠状态时关闭音箱，默认不启用。音箱关闭后，只能用音箱自己的电源键重新开机。**节能待机**是音箱自身的功能：15 分钟没有声音后进入待机。并非所有音箱都允许通过软件更改此设置。遇到这种情况时，软件会说明如何用旋钮切换。

#### 连接

**连接音箱**用于保持与音箱的连接；要使用 ConneX 时，请将其关闭。**开机自启动**会在登录 Windows 时启动软件。**AI 助手 (MCP)** 的说明见下文。**诊断信息**显示连接详情，并提供**重新连接**和**打开日志**按钮。

### AI 助手 (MCP)

支持 [Model Context Protocol](https://modelcontextprotocol.io) 的 AI 应用可以读取和更改音箱设置，例如“把音箱音量设为 12”“切换到音乐模式”。请在设置中开启 **AI 助手 (MCP)**，然后在 AI 应用中将本软件添加为本地（stdio）MCP 服务器。设置中会显示完整的命令，并有**复制**按钮。

Claude Code：

```powershell
claude mcp add edifier-mr --scope user -- "<folder>\EdifierMrVolume.exe" --mcp
```

对于 Claude Desktop、VS Code 和其他应用，命令为 `<folder>\EdifierMrVolume.exe`，参数为 `--mcp`。其中 `<folder>` 是软件所在的文件夹。

可用的工具有 `get_status`、`set_volume`、`change_volume`、`set_mute`、`set_sound_mode`、`set_equalizer_preset`、`set_custom_equalizer`、`set_room`（即“声学调校”设置）、`set_power_saving` 和 `power_off`。音量上限对这些工具同样有效。软件必须正在运行：`--mcp` 只是通过命名管道向它传递消息，而该管道只有您的 Windows 帐户才能打开。

### 命令行

`EdifierMrVolume.exe --show` 打开面板，`EdifierMrVolume.exe --exit` 关闭正在运行的软件。

## 支持的音箱

| 型号 | 是否经过测试 |
| --- | --- |
| MR4.5 | 是，由本项目维护者测试（固件 1.0.0） |
| MR5BT（在中国销售） | 是，由添加该型号支持的 [will86863](https://github.com/will86863) 测试（固件 1.0.3） |
| MR3 | 未用本软件测试。其他项目发现 MR3 使用相同的协议（见“致谢”）。 |
| MR5 | 未用本软件测试。根据另一个项目的记录，MR5 的音量消息与上述型号相同。 |
| 采用 8625 DSP 的 MR4.5 和 MR5 | 否 |

未经测试的型号应该也能工作。如果您有其中一款，欢迎[告诉我们使用情况](https://github.com/tomcoolpxl/edifier-mr-volume/issues)。

## 疑难解答

### 任务栏上没有数字

Windows 会隐藏新图标。请在“设置 › 个性化 › 任务栏 › 其他系统托盘图标”中开启 Edifier MR Volume。在 Windows 10 上，请在“设置 › 个性化 › 任务栏 › 选择哪些图标显示在任务栏上”中开启 Edifier MR Volume。软件首次启动时会显示此提示。

### 未找到音箱，或手机 App 无法连接

音箱同一时间只接受一个控制连接。要使用本软件，请关闭手机上的 ConneX。要使用 ConneX，请在本软件中关闭**连接音箱**。

### 电脑蓝牙适配器无响应

有些 USB 蓝牙适配器偶尔会失去响应，不再回应 Windows 的命令。它们仍能发现音箱，但无法连接，Windows 会记录“A command sent to the adapter has timed out”（BTHUSB 事件 3）。这时软件会关闭蓝牙再重新打开，最多每 30 分钟一次。其他蓝牙设备会因此断开几秒钟。如果仍无响应，请拔下适配器再重新插入。

## 构建与贡献

需要 .NET 11 SDK；发布时还需要 Visual Studio 的“使用 C++ 的桌面开发”（Desktop development with C++）工作负载。本软件面向 .NET 10，使用 WinUI 3（Windows App SDK 2）和 [H.NotifyIcon](https://github.com/HavenDV/H.NotifyIcon)。

```powershell
dotnet test tests/EdifierMrVolume.Core.Tests                  # protocol tests
dotnet build src/EdifierMrVolume/EdifierMrVolume.csproj -p:Platform=x64
.\tools\install.ps1                                           # publish, install and start
```

软件同一时间只能运行一个副本，因此启动另一个副本之前，请先关闭已安装的软件。

本软件全天运行，因此使用 Native AOT 提前编译：与普通的 .NET 构建相比，启动更快，占用的 CPU 和内存更少。测量结果见 [docs/NATIVE-AOT.md](docs/NATIVE-AOT.md)。

请先阅读 [CONTRIBUTING.md](CONTRIBUTING.md)。[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) 说明代码结构，[docs/PROTOCOL.md](docs/PROTOCOL.md) 列出蓝牙命令，[docs/RELEASING.md](docs/RELEASING.md) 说明提交信息的格式和发布流程。安全问题请参阅 [SECURITY.md](SECURITY.md)。

## 致谢

协议来自以下采用 MIT 许可证的项目：

- [D4n13l3k00/EdifierControl](https://github.com/D4n13l3k00/EdifierControl)：MR4.5 和 MR3 的 ID、音量查询的响应数据、命令、EQ 布局、声学调校的数值
- [Saikomantisu/omarchy-edifier-mr3](https://github.com/Saikomantisu/omarchy-edifier-mr3)：MR3 的服务、音效模式和 EQ
- [Devis99/omarchy-edifier-mr5](https://github.com/Devis99/omarchy-edifier-mr5)：数据包格式、命令、声学调校的字节布局
- [68776877/Edifier-IR-remote](https://github.com/68776877/Edifier-IR-remote)：MR5 的抓包数据
- [kralonur/edifier-speakers-ble](https://github.com/kralonur/edifier-speakers-ble)：功能列表、M90 和 M60 的抓包数据
- [ximmmi/timbre](https://github.com/ximmmi/timbre)：功能列表、音频解码的数值
- [wh201906/mEDIFIER](https://github.com/wh201906/mEDIFIER)：定时关机命令

节能待机的命令是用本项目自己的探测脚本找到的。MR5BT 支持、低频切除的精确设置、音箱设置和中文文本由 [will86863](https://github.com/will86863) 添加。发布流程参照 [cash](https://github.com/tomcoolpxl/cash)。

## 许可证

[MIT](LICENSE)。所用库的许可证见 [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)。
