using System.Globalization;
using EdifierMrVolume.Core;

namespace EdifierMrVolume;

/// <summary>
/// Zero-reflection localization (English / Simplified Chinese) with instant runtime switching.
/// Canonical English identifiers stay in settings.json and MCP schemas so existing configs never break.
/// </summary>
internal static class Strings
{
    public const string LangAuto = "auto";
    public const string LangZh = "zh-CN";
    public const string LangEn = "en-US";

    public static readonly string[] LanguageCodes = [LangAuto, LangZh, LangEn];

    public static string CurrentCode { get; private set; } = LangAuto;
    public static bool IsChinese { get; private set; } = SystemPrefersChinese();

    /// <summary>
    /// The Chinese texts are Simplified, so only a Simplified Chinese Windows display language
    /// gets them: zh-CN, zh-SG, zh-Hans and zh-Hans-*. Traditional Chinese (zh-TW, zh-HK, zh-MO,
    /// zh-Hant-*) gets English, like every other language.
    /// </summary>
    private static bool SystemPrefersChinese()
    {
        var name = CultureInfo.CurrentUICulture.Name;
        return name.Equals("zh-CN", StringComparison.OrdinalIgnoreCase)
            || name.Equals("zh-SG", StringComparison.OrdinalIgnoreCase)
            || name.Equals("zh-Hans", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("zh-Hans-", StringComparison.OrdinalIgnoreCase);
    }

    public static void SetLanguage(string? code)
    {
        CurrentCode = code is LangZh or LangEn ? code : LangAuto;
        IsChinese = CurrentCode switch
        {
            LangZh => true,
            LangEn => false,
            _ => SystemPrefersChinese(),
        };
    }

    private static string T(string en, string zh) => IsChinese ? zh : en;

    // ── Language choices ──────────────────────────────────────────
    public static string LanguageChoiceLabel(string code) => code switch
    {
        LangZh => "简体中文",
        LangEn => "English",
        _ => T("Follow system (Auto)", "跟随系统（自动）"),
    };

    // ── Tray & App-level ──────────────────────────────────────────
    public static string WindowTitle => T("Speaker volume", "音箱音量");
    public static string TrayOpen => T("Open", "打开面板");
    public static string TrayPowerOff => T("Turn off speakers", "关闭音箱");
    public static string TrayConnect => T("Connect to speaker", "连接音箱");
    public static string TrayAutostart => T("Start with Windows", "开机自启动");
    public static string TrayExit => T("Exit", "退出");
    public static string TrayTooltipDefault(string model) => T($"{model} volume", $"{model} 音量");
    public static string TrayTooltipConnected(string model, int cur, int max) => T($"{model} volume: {cur} of {max}", $"{model} 音量：{cur} / {max}");
    public static string TrayTooltipConnecting(string model) => T($"{model}: connecting…", $"{model}：正在连接…");
    public static string TrayTooltipTurnedOff(string model) => T($"{model}: turned off", $"{model}：已关机");
    public static string TrayTooltipSearching(string model) => T($"{model}: looking for the speaker…", $"{model}：正在搜索音箱…");
    public static string TrayTooltipDetail(string model, string detail) => T($"{model}: {detail}", $"{model}：{detail}");
    public static string TrayTooltipReleased(string model) => T($"{model}: released", $"{model}：已释放连接");

    // ── Main panel ────────────────────────────────────────────────
    public static string StatusConnecting => T("Connecting…", "正在连接…");
    public static string StatusSearching => T("Looking for the speaker…", "正在搜索音箱…");
    public static string StatusReleased => T("Released", "已释放连接");
    public static string SettingsAndDiagnostics => T("Settings and diagnostics", "设置与诊断");
    public static string BackToVolume => T("Back to volume", "返回音量控制");
    public static string Back => T("Back", "返回");
    public static string SettingsTitle => T("Settings", "设置");
    public static string SwitchOn => T("On", "开");
    public static string SwitchOff => T("Off", "关");
    public static string Mute => T("Mute", "静音");
    public static string SpeakerVolume => T("Speaker volume", "音箱音量");

    // ── Sound modes ───────────────────────────────────────────────
    public static string SoundMode => T("Sound mode", "音效模式");
    public static string NextSoundMode => T("Next sound mode", "切换下一个音效模式");
    public static string NextSoundModeWithName(string name) => T($"Next sound mode: {name}", $"切换下一个音效模式：{name}");
    public static string NextModeTooltip(string name) => T($"Next: {name}", $"下一个：{name}");
    public static string ModeMonitor => T("Monitor", "监听");
    public static string ModeMusic => T("Music", "音乐");
    public static string ModeCustom => T("Custom", "自定义");
    public static string ModeMonitorTip => T("Neutral, as recorded", "原音重现，平直监听响应");
    public static string ModeMusicTip => T("Warmer, with more mid-bass", "听感更温暖，增强中低频");
    public static string ModeCustomTip => T("Equalizer curve in Settings", "使用设置中的自定义均衡器曲线");
    public static string ModeCustomTipCurve(string label) => T($"Equalizer curve in Settings:\n{label}", $"当前均衡器曲线：\n{label}");

    // ── First-run & Connection InfoBars ───────────────────────────
    public static string FirstRunTitle => T("Your volume is in the notification area", "音量数字显示在系统托盘区域");
    public static string FirstRunAction => T("Taskbar settings", "任务栏设置");
    public static string FirstRunMessage(bool isWin11) => isWin11
        ? T("If you don't see the number, Windows hid it. Turn it on in Settings › Personalization › Taskbar › Other system tray icons › Edifier MR Volume. Scroll over the number to change the volume.",
            "如果没看到音量数字，可能是被 Windows 隐藏了。请在「设置 › 个性化 › 任务栏 › 其他系统托盘图标 › Edifier MR Volume」中开启。在数字上滚动滚轮即可调音量。")
        : T("If you don't see the number, Windows hid it. Turn it on in Settings › Personalization › Taskbar › Select which icons appear on the taskbar. Scroll over the number to change the volume.",
            "如果没看到音量数字，可能是被 Windows 隐藏了。请在「设置 › 个性化 › 任务栏 › 选择哪些图标显示在任务栏上」中开启。在数字上滚动滚轮即可调音量。");

    public static string BarReleasedTitle => T("Released", "已断开控制连接");
    public static string BarReleasedMsg => T("Another device, such as the ConneX app, can connect to the speaker now.", "现在其他设备（例如手机 EDIFIER ConneX App）可以连接音箱了。");
    public static string BarTurnedOffTitle => T("Speakers turned off", "音箱已关机");
    public static string BarTurnedOffMsg => T("Turn them on with their power button. The app reconnects by itself.", "请按音箱电源键开机，开机后本软件会自动重连。");
    public static string BarNotFoundTitle => T("Speaker not found", "未找到音箱");
    public static string BarNotFoundMsg => T("Are the speakers on? Only one device can control them at a time, so close EDIFIER ConneX on your phone.", "请确认音箱已开机；同一时间仅允许一个设备控制，请关闭手机上的 EDIFIER ConneX。");
    public static string BarBluetoothOffTitle => T("Bluetooth is off", "蓝牙未开启");
    public static string BarBluetoothOffMsg => T("Turn on Bluetooth, and the app connects by itself.", "请开启电脑蓝牙，软件会自动重新连接。");
    public static string BarAdapterStuckTitle => T("The PC's Bluetooth adapter stopped responding", "电脑蓝牙适配器无响应");
    public static string BarAdapterStuckMsg => T("The app turns Bluetooth off and on to wake it. If it stays stuck, unplug the adapter and plug it back in.", "软件会尝试自动开关蓝牙来恢复；若仍卡住，请重新插拔蓝牙适配器。");
    public static string BarUnreachableTitle => T("Can't reach the speaker", "无法连接到音箱");
    public static string BarUnreachableMsg => T("It may be too far away, or another device such as the ConneX app holds its control link.", "音箱可能距离过远，或者正在被手机 ConneX App 等其他设备占用。");
    public static string BarNoAnswerTitle => T("The speaker stopped answering", "音箱停止响应");
    public static string BarNoAnswerMsg => T("The app keeps trying.", "软件正在持续尝试重连。");
    public static string BarCantConnectTitle => T("Can't connect yet", "暂时无法连接");
    public static string BarCantConnectMsg => T("The app keeps trying. The details are in Settings › Connection › Diagnostics.", "软件正在持续重试，详细信息见「设置 › 连接 › 诊断信息」。");
    public static string BtnReconnect => T("Reconnect", "重新连接");
    public static string BtnBluetoothSettings => T("Bluetooth settings", "蓝牙设置");
    public static string BtnConnect => T("Connect", "立即连接");

    // ── Section headers ───────────────────────────────────────────
    public static string SectionPanel => T("Panel", "面板与外观");
    public static string SectionVolume => T("Volume", "音量");
    public static string SectionSound => T("Sound", "音效与声学");
    public static string SectionSpeaker => T("Speaker", "音箱设置");
    public static string SectionPower => T("Power", "电源");
    public static string SectionConnection => T("Connection", "连接");
    public static string SectionAbout => T("About", "关于");

    // ── Panel & Language settings ─────────────────────────────────
    public static string LanguageHeader => T("Language", "语言 / Language");
    public static string LanguageDesc => T("Changes take effect immediately.", "切换后立即生效，无需重启。");
    public static string AutoOpenHeader => T("Auto-open panel", "旋钮调音时自动弹出面板");
    public static string AutoOpenDesc => T("Opens for a moment when you turn the knob.", "转动音箱旋钮时短暂弹出音量面板。");
    public static string CloseAfterHeader => T("Close after", "自动隐藏延迟");
    public static string CloseAfterDisabled => T("Turn on Auto-open panel to choose.", "开启「自动弹出面板」后可设置。");
    public static string SecondsShort(int s) => T($"{s} s", $"{s} 秒");
    public static string SecondsAccessible(int s) => T(s == 1 ? "1 second" : $"{s} seconds", $"{s} 秒");

    // ── Volume settings ───────────────────────────────────────────
    public static string VolumeLimitHeader => T("Volume limit", "音量上限");
    public static string VolumeLimitDescOn(int level, int max) => T($"Up to {level} of {max}. The speaker knob is not limited.", $"软件最高可调至 {level} / {max}（不限制音箱物理旋钮）。");
    public static string VolumeLimitDescOff => T("The speaker knob is not limited.", "不限制软件可调音量（物理旋钮始终不受限）。");
    public static string HighestLevelHeader => T("Highest level", "最高音量");
    public static string HighestLevelDisabled => T("Turn on Volume limit to choose.", "开启「音量上限」后可调节。");
    public static string LevelOfMax(int level, int max) => T($"{level} of {max}", $"{level} / {max}");

    public static string StartVolumeHeader => T("Start volume", "启动初始音量");
    public static string StartVolumeDescOn(int level, int max) => T($"Sets {level} of {max} when the app first connects after it starts.", $"软件启动后首次连接音箱时自动设为 {level} / {max}。");
    public static string StartVolumeDescOff => T("Sets a level when the app first connects after it starts.", "软件启动后首次连接音箱时自动设定指定音量。");
    public static string LevelHeader => T("Level", "初始音量");
    /// <summary>For screen readers, which read it without the card's heading above it.</summary>
    public static string LevelName => T("Start level", "初始音量");
    public static string LevelDisabled => T("Turn on Start volume to choose.", "开启「启动初始音量」后可调节。");

    public static string HotkeysHeader => T("Keyboard shortcuts", "全局快捷键");
    public static string HotkeysDescOff => T("Change the volume from any app.", "在任意窗口下使用快捷键调节音箱音量。");
    public static string HotkeysDescOn(string keys) => T($"{keys} + Up or Down for volume, {keys} + M to mute.", $"{keys} + ↑/↓ 调节音量，{keys} + M 静音。");
    public static string HotkeysDescTaken(string taken) => T($"Another app uses {taken}. Choose other keys.", $"快捷键 {taken} 已被其他程序占用，请更换组合键。");
    public static string HoldKeysHeader => T("Hold", "组合修饰键");
    /// <summary>For screen readers.</summary>
    public static string HoldKeysName => T("Keys to hold", "组合修饰键");
    public static string HoldKeysDisabled => T("Turn on Keyboard shortcuts to choose.", "开启「全局快捷键」后可选择。");

    // ── Equalizer ─────────────────────────────────────────────────
    public static string NotConnectedYet => T("Available once the app is connected to the speaker.", "连接音箱后可用。");
    public static string EqHeader => T("Equalizer", "均衡器 (EQ)");
    /// <summary>For screen readers.</summary>
    public static string EqPresetName => T("Equalizer preset", "均衡器 (EQ)");
    public static string EqDesc => T("Heard in Custom mode.", "在「自定义」音效模式下生效。");
    public static string EqBandsHeader => T("Bands", "频段微调");
    public static string EqBandsLocked => T("Choose Your curve to change them.", "选择「自定义曲线」后可拖动滑块微调各频段。");
    /// <summary>In place of a choice, when the link went while a preset was being set.</summary>
    public static string EqStoppedHalfway => T("Not finished, choose again", "未完成，请重新选择");
    public static string EqReset => T("Reset flat", "全部归零");
    public static string EqUndo => T("Undo", "撤销");
    public static string EqCut(string val) => T($"Cut {val}", $"衰减 {val}");
    public static string EqBoost(string val) => T($"{val} Boost", $"{val} 增益");

    public static string EqChoiceDisplay(string choice) => choice switch
    {
        EqPresets.CustomName => T("Your curve", "自定义曲线"),
        "Deep bass" => T("Deep bass", "重低音"),
        "Balanced" => T("Balanced", "均衡"),
        "Deep + balanced" => T("Deep + balanced", "重低音 + 均衡"),
        _ => choice,
    };

    // ── Acoustic Tuning (Room) ────────────────────────────────────
    public static string RoomHeader => T("Acoustic tuning", "声学调校");
    public static string RoomDesc => T("Low cutoff, acoustic space and desktop compensation.", "低频切除、空间声学与桌面反射控制。");
    public static string RoomUnknown => T("The speaker reports a room setting this app doesn't know. Change it in the Edifier app.", "音箱返回了未知的声学调校参数，请在漫步者 App 中调整。");

    public static string BassPresetHeader => T("Low-cut quick preset", "低频快捷预设");
    public static string BassPresetPlaceholder => T("Custom", "自定义");
    public static string BassPresetDisplay(string name) => name switch
    {
        "Full bass" => T("Full bass", "完整低音 (30 Hz)"),
        "Tighter bass" => T("Tighter bass", "紧致低音 (50 Hz)"),
        "Light bass" => T("Light bass", "轻柔低音 (80 Hz)"),
        _ => name,
    };
    public static string BassNumbers(EdifierProtocol.RoomTuning tuning) =>
        T($"{tuning.LowCutHz} Hz, −{tuning.SlopeDbPerOctave} dB/Octave",
          $"{tuning.LowCutHz} Hz，滚降 −{tuning.SlopeDbPerOctave} dB/Octave");

    /// <summary>The closed fold with the exact low cut, below the named choices.</summary>
    public static string Advanced => T("Advanced", "高级");
    public static string LowCutHeader => T("Low cutoff", "低频切除");
    public static string LowCutDesc => T("High-pass filter frequency (20–100 Hz) and roll-off slope.", "精细调节低频切除频率（20–100 Hz，5 Hz 步进）与滚降斜率。");
    public static string LowCutFreqLabel(int hz) => T($"Frequency: {hz} Hz", $"频率：{hz} Hz");
    public static string LowCutSlopeLabel(int dbPerOct) => T($"Roll-off slope: −{dbPerOct} dB/Octave", $"滚降斜率：−{dbPerOct} dB/Octave");
    // Names for screen readers.
    public static string LowCutFreqName => T("Low cutoff frequency", "低频切除频率");
    public static string LowCutMinusName => T("Lower the low cutoff frequency", "降低低频切除频率");
    public static string LowCutPlusName => T("Raise the low cutoff frequency", "提高低频切除频率");
    public static string LowCutSlopeName => T("Roll-off slope", "滚降斜率");
    public static string LowCutReset => T("Reset", "重置");
    public static string LowCutResetTip => T("Reset to 20 Hz, −24 dB/Octave", "重置为 20 Hz / −24 dB/Octave");

    public static string SpaceHeader => T("Acoustic space", "空间声学");
    public static string SpaceDesc => T("Compensates for bass buildup near walls or corners.", "根据音箱距离墙面/墙角的位置补偿低频驻波。");
    public static string SpaceLeft => T("Middle of the room", "房间中央 (0 dB)");
    public static string SpaceRight => T("In a corner", "墙角 (−4 dB)");

    public static string DeskHeader => T("Desktop control", "桌面反射控制");
    public static string DeskDesc => T("Compensates for reflections from a desk surface.", "补偿音箱摆放在桌面时产生的反射声染色。");

    // ── Power & Connection ────────────────────────────────────────
    public static string SleepOffHeader => T("Turn off when the PC sleeps", "电脑睡眠时关闭音箱");
    public static string SleepOffDesc => T("Turn them back on with their power button.", "唤醒后需手动按音箱电源键开机。");
    public static string PowerSavingHeader => T("Power saving", "节能待机");
    public static string PowerSavingDesc => T("Standby after 15 minutes without sound.", "无音频输入 15 分钟后自动进入待机。");
    public static string PowerSavingKnobOnly => T("Not controllable over BLE on this model (set volume to 0 and double-press the knob).", "此型号暂不支持通过软件切换（请将音量旋至 0 后双击旋钮切换）。");

    public static string PowerSavingUnknown => T("The speaker hasn't reported this setting.", "音箱尚未返回此设置。");

    // ── Speaker detail settings (MR5BT / ConneX V2) ───────────────
    public static string ChannelHeader => T("Audio channel", "声道配置");
    public static string ChannelDesc => T("Choose which side the main (powered) speaker stands on.", "根据主音箱摆放位置配置左右声道。");
    public static string ChannelRightMain => T("Main on right (L / R)", "主音箱在右（左副 / 右主）");
    public static string ChannelLeftMain => T("Main on left (R / L)", "主音箱在左（左主 / 右副）");

    public static string LdacHeader => T("HD audio codec (LDAC)", "高清音频编解码 (LDAC)");
    public static string LdacDesc => T("Bluetooth audio quality preference. Switching may briefly reconnect Bluetooth.", "蓝牙高清音频偏好，切换时蓝牙可能会短暂断开重连。");
    public static string LdacOff => T("Off (Standard)", "关闭（标准）");
    public static string Ldac48k => T("LDAC 44.1 / 48 kHz", "LDAC 44.1 / 48 kHz");
    public static string Ldac96k => T("LDAC 96 kHz", "LDAC 96 kHz");

    public static string PromptToneHeader => T("Prompt tone", "提示音");
    public static string PromptToneDesc => T("Speaker sound prompts for Bluetooth connection and actions.", "开启或关闭音箱蓝牙连接及操作提示音。");

    public static string RenameHeader => T("Bluetooth name", "音箱蓝牙名称");
    public static string RenameDesc => T("Up to 30 UTF-8 bytes. Takes effect after restarting the speakers.", "最多 30 字节（UTF-8），修改后重启音箱生效。");
    public static string RenamePlaceholder => T("Speaker name", "输入新名称");
    public static string RenameSave => T("Save", "保存");
    public static string RenameSaved => T("Saved (restart speaker)", "已保存（重启生效）");
    public static string RenameTooLong => T("Name must be 1–30 UTF-8 bytes.", "名称长度需为 1–30 字节（UTF-8）。");
    public static string RenameFailed => T("Not saved: the speaker didn't confirm the name. Try again.", "未保存：音箱没有确认新名称，请重试。");

    public static string DiagDecodingLabel => T("Audio decoding", "音频解码");
    public static string AudioDecodingDisplay(byte? code) => code switch
    {
        null => "–",
        0x00 => T("Standard", "标准"),
        0x01 => "Snapdragon Sound",
        0x04 => T("Hi-Res Wireless", "Hi-Res 无线金标"),
        0x05 => T("Hi-Res Wired", "Hi-Res 有线金标"),
        0x06 => "192 kHz",
        0x09 => T("Hi-Res Wireless + 192 kHz", "Hi-Res 无线 + 192 kHz"),
        0x0A => T("Snapdragon + Hi-Res Wireless", "Snapdragon + Hi-Res 无线"),
        0x0B => "HWA",
        0x0C => T("HWA + Hi-Res Wireless", "HWA + Hi-Res 无线"),
        0x0D => T("Hi-Res Dual (Wired + Wireless)", "Hi-Res 双金标（有线 + 无线）"),
        0x0E => T("HWA + Hi-Res + 192 kHz", "HWA + Hi-Res + 192 kHz"),
        _ => $"0x{code.Value:X2}",
    };
    public static string ConnectHeader => T("Connect to speaker", "连接音箱");
    public static string ConnectDesc => T("Turn off to let the ConneX app connect.", "关闭后释放 BLE 控制权，以便手机 ConneX App 连接。");
    public static string AutostartHeader => T("Start with Windows", "开机自启动");
    public static string AutostartBlocked => T("Turned off in Windows Settings › Apps › Startup. Turn it on there.", "已在 Windows「设置 › 应用 › 启动」中关闭，请在该处开启。");

    // ── MCP ───────────────────────────────────────────────────────
    public static string McpHeader => T("AI assistants (MCP)", "AI 助手 (MCP)");
    public static string McpDescOn => T("MCP apps can read and change the speaker settings, and turn them off.", "允许 MCP 客户端读取、调节音箱设置或执行关机。");
    public static string McpDescOff => T("Lets Claude, VS Code and other MCP apps control the speakers.", "允许 Claude、VS Code 等支持 MCP 的 AI 应用控制音箱。");
    public static string McpCmdHeader => T("Command for your MCP app", "MCP 启动命令");
    public static string McpCmdDescOn => T("Add it as a local (stdio) MCP server in Claude, VS Code or another MCP app.", "将其作为本地 stdio MCP 服务器添加到 AI 客户端中。");
    public static string McpCmdDescOff => T("Turn on AI assistants (MCP) to use it.", "开启「AI 助手 (MCP)」后可用。");
    public static string Copy => T("Copy", "复制");
    /// <summary>For screen readers.</summary>
    public static string CopyName => T("Copy the command", "复制");
    public static string Copied => T("Copied", "已复制");

    // ── Diagnostics & About ───────────────────────────────────────
    public static string DiagHeader => T("Diagnostics", "诊断信息");
    public static string DiagStatusLabel => T("Status", "连接状态");
    public static string DiagSpeakerLabel => T("Speaker", "音箱型号");
    public static string DiagFirmwareLabel => T("Firmware", "固件版本");
    public static string DiagAddressLabel => T("Bluetooth address", "蓝牙地址");
    public static string DiagReconnectsLabel => T("Reconnects", "重连次数");
    public static string DiagErrorLabel => T("Last error", "最近错误");
    public static string DiagOpenLog => T("Open log", "打开日志");
    public static string DiagConnectedSince(string time) => T($"Connected since {time}", $"已连接（自 {time}）");
    public static string DiagConnected => T("Connected", "已连接");
    public static string DiagConnecting => T("Connecting", "正在连接");
    public static string DiagSearching => T("Looking for the speaker", "正在搜索音箱");
    public static string DiagReleased => T("Released", "已释放");
    public static string DiagNone => T("None", "无");
    public static string DiagReports(string displayModel, string rawName) =>
        T($"{displayModel} (reports \"{rawName}\")", $"{displayModel}（设备名：{rawName}）");

    public static string AboutVersion(string v) => T($"Version {v}", $"版本 {v}");
    public static string AboutGitHub => T("GitHub repository", "GitHub 仓库");
    public static string AboutReport => T("Report a problem", "反馈问题");
    public static string AboutUnofficialHeader => T("Unofficial", "非官方开源项目");
    public static string AboutUnofficialDesc => T("Not affiliated with Edifier. MIT License.", "与漫步者官方无关联，基于 MIT 协议开源。");
    public static string AboutExit => T("Exit", "退出软件");
}
