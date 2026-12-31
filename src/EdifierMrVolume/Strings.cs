using System.Globalization;
using EdifierMrVolume.Core;

namespace EdifierMrVolume;

/// <summary>
/// The app's texts in six languages, without reflection, switched while it runs. A text is one
/// call of <see cref="T"/> with every language in it, so one that is missing doesn't compile.
/// Canonical English identifiers stay in settings.json and MCP schemas so existing configs never break.
/// <para>
/// Words for the speaker's own functions (Acoustic space, Desktop control and so on) are those of
/// Edifier's MR4.5 manual in each language; names of Windows' settings pages are Windows' own.
/// </para>
/// </summary>
internal static class Strings
{
    public const string LangAuto = "auto";
    public const string LangEn = "en-US";
    public const string LangDe = "de-DE";
    public const string LangEs = "es-ES";
    public const string LangFr = "fr-FR";
    public const string LangPt = "pt-BR";
    public const string LangZh = "zh-CN";

    /// <summary>The languages there are texts in.</summary>
    public static readonly string[] Languages = [LangDe, LangEn, LangEs, LangFr, LangPt, LangZh];

    /// <summary>The choices in Settings, in the order of its list.</summary>
    public static readonly string[] LanguageCodes = [LangAuto, .. Languages];

    /// <summary>The choice in Settings: a language, or "auto".</summary>
    public static string CurrentCode { get; private set; } = LangAuto;

    /// <summary>The language the texts are in now; never "auto".</summary>
    public static string Language { get; private set; } = LanguageFor(CultureInfo.CurrentUICulture.Name);

    /// <summary>
    /// The language for a Windows display language: German, Spanish, French and Portuguese of any
    /// country. The Chinese texts are Simplified, so only a Simplified Chinese Windows gets them:
    /// zh-CN, zh-SG, zh-Hans and zh-Hans-*. Traditional Chinese (zh-TW, zh-HK, zh-MO, zh-Hant-*)
    /// gets English, like every other language.
    /// </summary>
    public static string LanguageFor(string windowsLanguage)
    {
        var name = windowsLanguage.ToLowerInvariant();
        return name.Split('-')[0] switch
        {
            "de" => LangDe,
            "es" => LangEs,
            "fr" => LangFr,
            "pt" => LangPt,
            "zh" when name is "zh-cn" or "zh-sg" or "zh-hans" || name.StartsWith("zh-hans-", StringComparison.Ordinal) => LangZh,
            _ => LangEn,
        };
    }

    public static void SetLanguage(string? code)
    {
        CurrentCode = Languages.Contains(code) ? code! : LangAuto;
        Language = CurrentCode == LangAuto ? LanguageFor(CultureInfo.CurrentUICulture.Name) : CurrentCode;
    }

    private static string T(string en, string de, string es, string fr, string pt, string zh) => Language switch
    {
        LangDe => de,
        LangEs => es,
        LangFr => fr,
        LangPt => pt,
        LangZh => zh,
        _ => en,
    };

    // ── Language choices ──────────────────────────────────────────
    public static string LanguageChoiceLabel(string code) => code switch
    {
        LangEn => "English",
        LangDe => "Deutsch",
        LangEs => "Español",
        LangFr => "Français",
        LangPt => "Português (Brasil)",
        LangZh => "简体中文",
        _ => T("Follow system (Auto)", "Wie Windows (Auto)", "Como Windows (auto)", "Comme Windows (auto)",
            "Igual ao Windows (auto)", "跟随系统（自动）"),
    };

    // ── Tray & App-level ──────────────────────────────────────────
    public static string WindowTitle => SpeakerVolume;
    public static string TrayOpen => T("Open", "Öffnen", "Abrir", "Ouvrir", "Abrir", "打开面板");
    public static string TrayPowerOff => T("Turn off speakers", "Lautsprecher ausschalten", "Apagar los altavoces",
        "Éteindre les enceintes", "Desligar as caixas de som", "关闭音箱");
    public static string TrayConnect => ConnectHeader;
    public static string TrayAutostart => AutostartHeader;
    public static string TrayExit => T("Exit", "Beenden", "Salir", "Quitter", "Sair", "退出");
    public static string TrayTooltipDefault(string model) => T($"{model} volume", $"{model}: Lautstärke", $"{model}: volumen",
        $"{model}\u00A0: volume", $"{model}: volume", $"{model} 音量");
    public static string TrayTooltipConnected(string model, int cur, int max) => T(
        $"{model} volume: {cur} of {max}",
        $"{model}: Lautstärke {cur} von {max}",
        $"{model}: volumen {cur} de {max}",
        $"{model}\u00A0: volume {cur} sur {max}",
        $"{model}: volume {cur} de {max}",
        $"{model} 音量：{cur} / {max}");
    public static string TrayTooltipConnecting(string model) => T($"{model}: connecting…", $"{model}: wird verbunden…",
        $"{model}: conectando…", $"{model}\u00A0: connexion…", $"{model}: conectando…", $"{model}：正在连接…");
    public static string TrayTooltipTurnedOff(string model) => T($"{model}: turned off", $"{model}: ausgeschaltet",
        $"{model}: apagado", $"{model}\u00A0: éteint", $"{model}: desligado", $"{model}：已关机");
    public static string TrayTooltipSearching(string model) => T($"{model}: looking for the speaker…", $"{model}: Lautsprecher wird gesucht…",
        $"{model}: buscando los altavoces…", $"{model}\u00A0: recherche des enceintes…", $"{model}: procurando as caixas de som…",
        $"{model}：正在搜索音箱…");
    public static string TrayTooltipDetail(string model, string detail) => T($"{model}: {detail}", $"{model}: {detail}",
        $"{model}: {detail}", $"{model}\u00A0: {detail}", $"{model}: {detail}", $"{model}：{detail}");
    public static string TrayTooltipReleased(string model) => T($"{model}: released", $"{model}: Verbindung freigegeben",
        $"{model}: conexión liberada", $"{model}\u00A0: connexion libérée", $"{model}: conexão liberada", $"{model}：已释放连接");

    // ── Main panel ────────────────────────────────────────────────
    public static string StatusConnecting => T("Connecting…", "Wird verbunden…", "Conectando…", "Connexion…", "Conectando…", "正在连接…");
    public static string StatusSearching => T("Looking for the speaker…", "Lautsprecher wird gesucht…", "Buscando los altavoces…",
        "Recherche des enceintes…", "Procurando as caixas de som…", "正在搜索音箱…");
    public static string StatusReleased => T("Released", "Verbindung freigegeben", "Conexión liberada", "Connexion libérée",
        "Conexão liberada", "已释放连接");
    public static string SettingsAndDiagnostics => T("Settings and diagnostics", "Einstellungen und Diagnose", "Configuración y diagnóstico",
        "Paramètres et diagnostic", "Configurações e diagnóstico", "设置与诊断");
    public static string BackToVolume => T("Back to volume", "Zurück zur Lautstärke", "Volver al volumen", "Retour au volume",
        "Voltar ao volume", "返回音量控制");
    public static string Back => T("Back", "Zurück", "Atrás", "Retour", "Voltar", "返回");
    public static string SettingsTitle => T("Settings", "Einstellungen", "Configuración", "Paramètres", "Configurações", "设置");
    public static string SwitchOn => T("On", "Ein", "Activado", "Activé", "Ativado", "开");
    public static string SwitchOff => T("Off", "Aus", "Desactivado", "Désactivé", "Desativado", "关");
    public static string Mute => T("Mute", "Stummschalten", "Silenciar", "Couper le son", "Silenciar", "静音");
    public static string SpeakerVolume => T("Speaker volume", "Lautstärke der Lautsprecher", "Volumen de los altavoces",
        "Volume des enceintes", "Volume das caixas de som", "音箱音量");

    // ── Sound modes ───────────────────────────────────────────────
    public static string SoundMode => T("Sound mode", "Klangmodus", "Modo de sonido", "Mode sonore", "Modo de som", "音效模式");
    public static string NextSoundMode => T("Next sound mode", "Nächster Klangmodus", "Siguiente modo de sonido", "Mode sonore suivant",
        "Próximo modo de som", "切换下一个音效模式");
    public static string NextSoundModeWithName(string name) => T($"Next sound mode: {name}", $"Nächster Klangmodus: {name}",
        $"Siguiente modo de sonido: {name}", $"Mode sonore suivant\u00A0: {name}", $"Próximo modo de som: {name}", $"切换下一个音效模式：{name}");
    public static string NextModeTooltip(string name) => T($"Next: {name}", $"Nächster: {name}", $"Siguiente: {name}",
        $"Suivant\u00A0: {name}", $"Próximo: {name}", $"下一个：{name}");
    public static string ModeMonitor => T("Monitor", "Monitor", "Monitor", "Moniteur", "Monitor", "监听");
    public static string ModeMusic => T("Music", "Musik", "Música", "Musique", "Música", "音乐");
    public static string ModeCustom => T("Custom", "Individuell", "Personalizado", "Personnalisé", "Personalizado", "自定义");
    public static string ModeMonitorTip => T("Neutral, as recorded", "Neutral, wie aufgenommen", "Neutro, tal como se grabó",
        "Neutre, fidèle à l’enregistrement", "Neutro, como foi gravado", "原音重现，平直监听响应");
    public static string ModeMusicTip => T("Warmer, with more mid-bass", "Wärmer, mit mehr oberem Bass", "Más cálido, con más graves medios",
        "Plus chaleureux, avec plus de haut-grave", "Mais quente, com mais médio-grave", "听感更温暖，增强中低频");
    public static string ModeCustomTip => T("Equalizer curve in Settings", "Equalizer-Kurve aus den Einstellungen",
        "Curva del ecualizador en Configuración", "Courbe de l’égaliseur dans les paramètres", "Curva do equalizador nas configurações",
        "使用设置中的自定义均衡器曲线");
    public static string ModeCustomTipCurve(string label) => T($"Equalizer curve in Settings:\n{label}", $"Equalizer-Kurve aus den Einstellungen:\n{label}",
        $"Curva del ecualizador en Configuración:\n{label}", $"Courbe de l’égaliseur dans les paramètres\u00A0:\n{label}",
        $"Curva do equalizador nas configurações:\n{label}", $"当前均衡器曲线：\n{label}");

    // ── First-run & Connection InfoBars ───────────────────────────
    public static string FirstRunTitle => T("Your volume is in the notification area", "Die Lautstärke steht im Infobereich",
        "El volumen está en el área de notificación", "Le volume s’affiche dans la zone de notification",
        "O volume aparece na área de notificação", "音量数字显示在系统托盘区域");
    /// <summary>The button has room for about 24 characters; the message above it names the page.</summary>
    public static string FirstRunAction => T("Taskbar settings", "Taskleisteneinstellungen", "Abrir Configuración",
        "Ouvrir les paramètres", "Abrir Configurações", "任务栏设置");
    public static string FirstRunMessage(bool isWin11) => isWin11
        ? T("If you don't see the number, Windows hid it. Turn it on in Settings › Personalization › Taskbar › Other system tray icons › Edifier MR Volume. Scroll over the number to change the volume.",
            "Wenn Sie die Zahl nicht sehen, hat Windows sie ausgeblendet. Schalten Sie sie ein unter Einstellungen › Personalisierung › Taskleiste › Andere Taskleistensymbole › Edifier MR Volume. Drehen Sie das Mausrad über der Zahl, um die Lautstärke zu ändern.",
            "Si no ves el número, Windows lo ha ocultado. Actívalo en Configuración › Personalización › Barra de tareas › Otros iconos de la bandeja del sistema › Edifier MR Volume. Gira la rueda del ratón sobre el número para cambiar el volumen.",
            "Si vous ne voyez pas le nombre, Windows l’a masqué. Activez-le dans Paramètres › Personnalisation › Barre des tâches › Autres icônes de la barre d’état système › Edifier MR Volume. Tournez la molette de la souris sur le nombre pour régler le volume.",
            "Se você não vê o número, o Windows o ocultou. Ative-o em Configurações › Personalização › Barra de tarefas › Outros ícones da bandeja do sistema › Edifier MR Volume. Gire a roda do mouse sobre o número para mudar o volume.",
            "如果没看到音量数字，可能是被 Windows 隐藏了。请在「设置 › 个性化 › 任务栏 › 其他系统托盘图标 › Edifier MR Volume」中开启。在数字上滚动滚轮即可调音量。")
        : T("If you don't see the number, Windows hid it. Turn it on in Settings › Personalization › Taskbar › Select which icons appear on the taskbar. Scroll over the number to change the volume.",
            "Wenn Sie die Zahl nicht sehen, hat Windows sie ausgeblendet. Schalten Sie sie ein unter Einstellungen › Personalisierung › Taskleiste › Symbole für die Anzeige auf der Taskleiste auswählen. Drehen Sie das Mausrad über der Zahl, um die Lautstärke zu ändern.",
            "Si no ves el número, Windows lo ha ocultado. Actívalo en Configuración › Personalización › Barra de tareas › Seleccionar los iconos que aparecerán en la barra de tareas. Gira la rueda del ratón sobre el número para cambiar el volumen.",
            "Si vous ne voyez pas le nombre, Windows l’a masqué. Activez-le dans Paramètres › Personnalisation › Barre des tâches › Sélectionner les icônes à afficher dans la barre des tâches. Tournez la molette de la souris sur le nombre pour régler le volume.",
            "Se você não vê o número, o Windows o ocultou. Ative-o em Configurações › Personalização › Barra de tarefas › Selecione os ícones que aparecem na barra de tarefas. Gire a roda do mouse sobre o número para mudar o volume.",
            "如果没看到音量数字，可能是被 Windows 隐藏了。请在「设置 › 个性化 › 任务栏 › 选择哪些图标显示在任务栏上」中开启。在数字上滚动滚轮即可调音量。");

    public static string BarReleasedTitle => T("Released", "Verbindung freigegeben", "Conexión liberada", "Connexion libérée",
        "Conexão liberada", "已断开控制连接");
    public static string BarReleasedMsg => T("Another device, such as the ConneX app, can connect to the speaker now.",
        "Ein anderes Gerät, zum Beispiel die ConneX App, kann sich jetzt mit den Lautsprechern verbinden.",
        "Otro dispositivo, como la app ConneX, ya puede conectarse a los altavoces.",
        "Un autre appareil, comme l’application ConneX, peut maintenant se connecter aux enceintes.",
        "Outro dispositivo, como o aplicativo ConneX, já pode se conectar às caixas de som.",
        "现在其他设备（例如手机 EDIFIER ConneX App）可以连接音箱了。");
    public static string BarTurnedOffTitle => T("Speakers turned off", "Lautsprecher ausgeschaltet", "Altavoces apagados", "Enceintes éteintes",
        "Caixas de som desligadas", "音箱已关机");
    public static string BarTurnedOffMsg => T("Turn them on with their power button. The app reconnects by itself.",
        "Schalten Sie sie mit der Ein/Aus-Taste ein. Die App verbindet sich von selbst wieder.",
        "Enciéndelos con su botón de encendido. La aplicación se vuelve a conectar sola.",
        "Allumez-les avec leur bouton d’alimentation. L’application se reconnecte toute seule.",
        "Ligue-as pelo botão de energia. O aplicativo se reconecta sozinho.",
        "请按音箱电源键开机，开机后本软件会自动重连。");
    public static string BarNotFoundTitle => T("Speaker not found", "Lautsprecher nicht gefunden", "No se encuentran los altavoces",
        "Enceintes introuvables", "Caixas de som não encontradas", "未找到音箱");
    public static string BarNotFoundMsg => T("Are the speakers on? Only one device can control them at a time, so close EDIFIER ConneX on your phone.",
        "Sind die Lautsprecher eingeschaltet? Nur ein Gerät kann sie gleichzeitig steuern. Schließen Sie daher EDIFIER ConneX auf dem Smartphone.",
        "¿Están encendidos los altavoces? Solo un dispositivo puede controlarlos a la vez, así que cierra EDIFIER ConneX en el móvil.",
        "Les enceintes sont-elles allumées\u00A0? Un seul appareil peut les contrôler à la fois\u00A0: fermez EDIFIER ConneX sur votre téléphone.",
        "As caixas de som estão ligadas? Só um dispositivo pode controlá-las por vez, então feche o EDIFIER ConneX no celular.",
        "请确认音箱已开机；同一时间仅允许一个设备控制，请关闭手机上的 EDIFIER ConneX。");
    public static string BarBluetoothOffTitle => T("Bluetooth is off", "Bluetooth ist ausgeschaltet", "Bluetooth está desactivado",
        "Le Bluetooth est désactivé", "O Bluetooth está desativado", "蓝牙未开启");
    public static string BarBluetoothOffMsg => T("Turn on Bluetooth, and the app connects by itself.",
        "Schalten Sie Bluetooth ein, dann verbindet sich die App von selbst.",
        "Activa Bluetooth y la aplicación se conectará sola.",
        "Activez le Bluetooth et l’application se connectera toute seule.",
        "Ative o Bluetooth e o aplicativo se conectará sozinho.",
        "请开启电脑蓝牙，软件会自动重新连接。");
    public static string BarAdapterStuckTitle => T("The PC's Bluetooth adapter stopped responding", "Der Bluetooth-Adapter des PCs reagiert nicht mehr",
        "El adaptador Bluetooth del PC no responde", "L’adaptateur Bluetooth du PC ne répond plus",
        "O adaptador Bluetooth do PC parou de responder", "电脑蓝牙适配器无响应");
    public static string BarAdapterStuckMsg => T("The app turns Bluetooth off and on to wake it. If it stays stuck, unplug the adapter and plug it back in.",
        "Die App schaltet Bluetooth aus und wieder ein, um ihn zu wecken. Wenn das nicht hilft, ziehen Sie den Adapter ab und stecken Sie ihn wieder ein.",
        "La aplicación desactiva y activa Bluetooth para recuperarlo. Si sigue sin responder, desconecta el adaptador y vuelve a conectarlo.",
        "L’application désactive puis réactive le Bluetooth pour le relancer. S’il reste bloqué, débranchez l’adaptateur puis rebranchez-le.",
        "O aplicativo desativa e ativa o Bluetooth para recuperá-lo. Se continuar travado, desconecte o adaptador e conecte-o de novo.",
        "软件会尝试自动开关蓝牙来恢复；若仍卡住，请重新插拔蓝牙适配器。");
    public static string BarUnreachableTitle => T("Can't reach the speaker", "Lautsprecher nicht erreichbar", "No se puede acceder a los altavoces",
        "Enceintes injoignables", "Não é possível acessar as caixas de som", "无法连接到音箱");
    public static string BarUnreachableMsg => T("It may be too far away, or another device such as the ConneX app holds its control link.",
        "Vielleicht sind sie zu weit entfernt, oder ein anderes Gerät, zum Beispiel die ConneX App, steuert sie gerade.",
        "Puede que estén demasiado lejos o que otro dispositivo, como la app ConneX, los esté controlando.",
        "Elles sont peut-être trop loin, ou un autre appareil, comme l’application ConneX, les contrôle.",
        "Talvez estejam longe demais, ou outro dispositivo, como o aplicativo ConneX, esteja controlando-as.",
        "音箱可能距离过远，或者正在被手机 ConneX App 等其他设备占用。");
    public static string BarNoAnswerTitle => T("The speaker stopped answering", "Die Lautsprecher antworten nicht mehr", "Los altavoces han dejado de responder",
        "Les enceintes ne répondent plus", "As caixas de som pararam de responder", "音箱停止响应");
    public static string BarNoAnswerMsg => T("The app keeps trying.", "Die App versucht es weiter.", "La aplicación sigue intentándolo.",
        "L’application continue d’essayer.", "O aplicativo continua tentando.", "软件正在持续尝试重连。");
    public static string BarCantConnectTitle => T("Can't connect yet", "Noch keine Verbindung möglich", "Aún no se puede conectar",
        "Connexion impossible pour l’instant", "Ainda não é possível conectar", "暂时无法连接");
    public static string BarCantConnectMsg => T("The app keeps trying. The details are in Settings › Connection › Diagnostics.",
        "Die App versucht es weiter. Einzelheiten stehen unter Einstellungen › Verbindung › Diagnose.",
        "La aplicación sigue intentándolo. Los detalles están en Configuración › Conexión › Diagnóstico.",
        "L’application continue d’essayer. Les détails sont dans Paramètres › Connexion › Diagnostic.",
        "O aplicativo continua tentando. Os detalhes estão em Configurações › Conexão › Diagnóstico.",
        "软件正在持续重试，详细信息见「设置 › 连接 › 诊断信息」。");
    public static string BtnReconnect => T("Reconnect", "Neu verbinden", "Volver a conectar", "Reconnecter", "Reconectar", "重新连接");
    public static string BtnBluetoothSettings => T("Bluetooth settings", "Bluetooth-Einstellungen", "Configuración de Bluetooth",
        "Paramètres Bluetooth", "Configurações de Bluetooth", "蓝牙设置");
    public static string BtnConnect => T("Connect", "Verbinden", "Conectar", "Se connecter", "Conectar", "立即连接");

    // ── Section headers ───────────────────────────────────────────
    public static string SectionPanel => T("Panel", "Fenster", "Panel", "Panneau", "Painel", "面板与外观");
    public static string SectionVolume => T("Volume", "Lautstärke", "Volumen", "Volume", "Volume", "音量");
    public static string SectionSound => T("Sound", "Klang", "Sonido", "Son", "Som", "音效与声学");
    public static string SectionSpeaker => T("Speaker", "Lautsprecher", "Altavoces", "Enceintes", "Caixas de som", "音箱设置");
    public static string SectionPower => T("Power", "Energie", "Energía", "Alimentation", "Energia", "电源");
    public static string SectionConnection => T("Connection", "Verbindung", "Conexión", "Connexion", "Conexão", "连接");
    public static string SectionAbout => T("About", "Info", "Acerca de", "À propos", "Sobre", "关于");

    // ── Panel & Language settings ─────────────────────────────────
    public static string LanguageHeader => T("Language", "Sprache", "Idioma", "Langue", "Idioma", "语言 / Language");
    public static string LanguageDesc => T("Changes take effect immediately.", "Änderungen gelten sofort.", "Los cambios se aplican al instante.",
        "Les changements s’appliquent aussitôt.", "As mudanças valem na hora.", "切换后立即生效，无需重启。");
    public static string AutoOpenHeader => T("Auto-open panel", "Fenster automatisch öffnen", "Abrir el panel automáticamente",
        "Ouvrir le panneau automatiquement", "Abrir o painel automaticamente", "旋钮调音时自动弹出面板");
    public static string AutoOpenDesc => T("Opens for a moment when you turn the knob.", "Öffnet sich kurz, wenn Sie am Lautstärkeregler drehen.",
        "Se abre un momento al girar el dial de volumen.", "S’ouvre un instant quand vous tournez la molette de volume.",
        "Abre por um momento quando você gira o botão de volume.", "转动音箱旋钮时短暂弹出音量面板。");
    public static string CloseAfterHeader => T("Close after", "Schließen nach", "Cerrar después de", "Fermer après", "Fechar após", "自动隐藏延迟");
    public static string CloseAfterDisabled => T("Turn on Auto-open panel to choose.", "Zum Auswählen „Fenster automatisch öffnen“ einschalten.",
        "Activa «Abrir el panel automáticamente» para elegir.", "Activez «\u00A0Ouvrir le panneau automatiquement\u00A0» pour choisir.",
        "Ative “Abrir o painel automaticamente” para escolher.", "开启「自动弹出面板」后可设置。");
    public static string SecondsShort(int s) => T($"{s} s", $"{s} s", $"{s} s", $"{s} s", $"{s} s", $"{s} 秒");
    public static string SecondsAccessible(int s) => T(s == 1 ? "1 second" : $"{s} seconds", s == 1 ? "1 Sekunde" : $"{s} Sekunden",
        s == 1 ? "1 segundo" : $"{s} segundos", s == 1 ? "1 seconde" : $"{s} secondes", s == 1 ? "1 segundo" : $"{s} segundos", $"{s} 秒");

    // ── Volume settings ───────────────────────────────────────────
    public static string VolumeLimitHeader => T("Volume limit", "Lautstärkegrenze", "Límite de volumen", "Limite de volume", "Limite de volume", "音量上限");
    public static string VolumeLimitDescOn(int level, int max) => T($"Up to {level} of {max}. The speaker knob is not limited.",
        $"Bis {level} von {max}. Der Regler am Lautsprecher ist nicht begrenzt.",
        $"Hasta {level} de {max}. El dial de los altavoces no tiene límite.",
        $"Jusqu’à {level} sur {max}. La molette des enceintes n’est pas limitée.",
        $"Até {level} de {max}. O botão das caixas de som não é limitado.",
        $"软件最高可调至 {level} / {max}（不限制音箱物理旋钮）。");
    public static string VolumeLimitDescOff => T("The speaker knob is not limited.", "Der Regler am Lautsprecher ist nicht begrenzt.",
        "El dial de los altavoces no tiene límite.", "La molette des enceintes n’est pas limitée.", "O botão das caixas de som não é limitado.",
        "不限制软件可调音量（物理旋钮始终不受限）。");
    public static string HighestLevelHeader => T("Highest level", "Höchster Wert", "Nivel máximo", "Niveau maximal", "Nível máximo", "最高音量");
    public static string HighestLevelDisabled => T("Turn on Volume limit to choose.", "Zum Auswählen „Lautstärkegrenze“ einschalten.",
        "Activa «Límite de volumen» para elegir.", "Activez «\u00A0Limite de volume\u00A0» pour choisir.", "Ative “Limite de volume” para escolher.",
        "开启「音量上限」后可调节。");
    public static string LevelOfMax(int level, int max) => T($"{level} of {max}", $"{level} von {max}", $"{level} de {max}", $"{level} sur {max}",
        $"{level} de {max}", $"{level} / {max}");

    public static string StartVolumeHeader => T("Start volume", "Startlautstärke", "Volumen inicial", "Volume de départ", "Volume inicial", "启动时音量");
    public static string StartVolumeDescOn(int level, int max) => T($"Sets {level} of {max} when the app first connects after it starts.",
        $"Stellt {level} von {max} ein, wenn sich die App nach dem Start zum ersten Mal verbindet.",
        $"Pone {level} de {max} cuando la aplicación se conecta por primera vez tras iniciarse.",
        $"Règle {level} sur {max} à la première connexion après le démarrage de l’application.",
        $"Define {level} de {max} na primeira conexão depois que o aplicativo inicia.",
        $"软件启动后首次连接音箱时自动设为 {level} / {max}。");
    public static string StartVolumeDescOff => T("Sets a level when the app first connects after it starts.",
        "Stellt einen Wert ein, wenn sich die App nach dem Start zum ersten Mal verbindet.",
        "Pone un nivel cuando la aplicación se conecta por primera vez tras iniciarse.",
        "Règle un niveau à la première connexion après le démarrage de l’application.",
        "Define um nível na primeira conexão depois que o aplicativo inicia.",
        "软件启动后首次连接音箱时自动设定指定音量。");
    public static string LevelHeader => T("Level", "Wert", "Nivel", "Niveau", "Nível", "初始音量");
    /// <summary>For screen readers, which read it without the card's heading above it.</summary>
    public static string LevelName => T("Start level", "Startwert", "Nivel inicial", "Niveau de départ", "Nível inicial", "初始音量");
    public static string LevelDisabled => T("Turn on Start volume to choose.", "Zum Auswählen „Startlautstärke“ einschalten.",
        "Activa «Volumen inicial» para elegir.", "Activez «\u00A0Volume de départ\u00A0» pour choisir.", "Ative “Volume inicial” para escolher.",
        "开启「启动时音量」后可调节。");

    public static string HotkeysHeader => T("Keyboard shortcuts", "Tastenkombinationen", "Atajos de teclado", "Raccourcis clavier", "Atalhos de teclado", "全局快捷键");
    public static string HotkeysDescOff => T("Change the volume from any app.", "Lautstärke aus jeder App ändern.", "Cambia el volumen desde cualquier aplicación.",
        "Réglez le volume depuis n’importe quelle application.", "Mude o volume a partir de qualquer aplicativo.", "在任意窗口下使用快捷键调节音箱音量。");
    /// <param name="keys">The modifiers as the settings name them, "Ctrl + Alt".</param>
    public static string HotkeysDescOn(string keys)
    {
        keys = KeysDisplay(keys);
        return T($"{keys} + Up or Down for volume, {keys} + M to mute.",
            $"{keys} + ↑ oder ↓ für die Lautstärke, {keys} + M zum Stummschalten.",
            $"{keys} + ↑ o ↓ para el volumen, {keys} + M para silenciar.",
            $"{keys} + ↑ ou ↓ pour le volume, {keys} + M pour couper le son.",
            $"{keys} + ↑ ou ↓ para o volume, {keys} + M para silenciar.",
            $"{keys} + ↑/↓ 调节音量，{keys} + M 静音。");
    }
    /// <param name="taken">As <see cref="Hotkeys"/> gives them: "Ctrl + Alt + Up, Ctrl + Alt + M".</param>
    public static string HotkeysDescTaken(string taken)
    {
        taken = KeysDisplay(taken);
        return T($"Another app uses {taken}. Choose other keys.", $"Eine andere App verwendet {taken}. Wählen Sie andere Tasten.",
            $"Otra aplicación usa {taken}. Elige otras teclas.", $"Une autre application utilise {taken}. Choisissez d’autres touches.",
            $"Outro aplicativo usa {taken}. Escolha outras teclas.", $"快捷键 {taken} 已被其他程序占用，请更换组合键。");
    }
    /// <summary>Key names as printed on a keyboard of the language; settings.json and the log keep the English ones.</summary>
    public static string KeysDisplay(string keys) =>
        string.Join(", ", keys.Split(", ").Select(one => string.Join(" + ", one.Split(" + ").Select(KeyDisplay))));
    private static string KeyDisplay(string key) => key switch
    {
        "Ctrl" => T("Ctrl", "Strg", "Ctrl", "Ctrl", "Ctrl", "Ctrl"),
        "Shift" => T("Shift", "Umschalt", "Mayús", "Maj", "Shift", "Shift"),
        "Up" => T("Up", "↑", "↑", "↑", "↑", "↑"),
        "Down" => T("Down", "↓", "↓", "↓", "↓", "↓"),
        _ => key,
    };
    public static string HoldKeysHeader => T("Hold", "Gedrückt halten", "Mantener pulsadas", "Maintenir", "Segurar", "组合修饰键");
    /// <summary>For screen readers.</summary>
    public static string HoldKeysName => T("Keys to hold", "Tasten zum Gedrückthalten", "Teclas que se mantienen pulsadas", "Touches à maintenir",
        "Teclas para segurar", "组合修饰键");
    public static string HoldKeysDisabled => T("Turn on Keyboard shortcuts to choose.", "Zum Auswählen „Tastenkombinationen“ einschalten.",
        "Activa «Atajos de teclado» para elegir.", "Activez «\u00A0Raccourcis clavier\u00A0» pour choisir.", "Ative “Atalhos de teclado” para escolher.",
        "开启「全局快捷键」后可选择。");

    // ── Equalizer ─────────────────────────────────────────────────
    public static string NotConnectedYet => T("Available once the app is connected to the speaker.", "Verfügbar, sobald die App mit den Lautsprechern verbunden ist.",
        "Disponible cuando la aplicación esté conectada a los altavoces.", "Disponible une fois l’application connectée aux enceintes.",
        "Disponível quando o aplicativo estiver conectado às caixas de som.", "连接音箱后可用。");
    public static string EqHeader => T("Equalizer", "Equalizer", "Ecualizador", "Égaliseur", "Equalizador", "均衡器 (EQ)");
    /// <summary>For screen readers.</summary>
    public static string EqPresetName => T("Equalizer preset", "Equalizer-Voreinstellung", "Preajuste del ecualizador", "Préréglage de l’égaliseur",
        "Predefinição do equalizador", "均衡器 (EQ)");
    public static string EqDesc => T("Heard in Custom mode.", "Hörbar im Modus „Individuell“.", "Se oye en el modo Personalizado.",
        "Audible en mode Personnalisé.", "Ouvido no modo Personalizado.", "在「自定义」音效模式下生效。");
    public static string EqBaseHeader => T("Base sound", "Grundklang", "Sonido base", "Son de base", "Som base", "基准音效");
    public static string EqBaseDesc => T("Sound profile the curve builds on.", "Klangprofil, auf dem die Kurve aufbaut.",
        "Perfil de sonido sobre el que actúa la curva.", "Profil sonore sur lequel s’appuie la courbe.",
        "Perfil de som sobre o qual a curva atua.", "均衡器曲线所叠加的音效底色。");
    public static string EqBandsHeader => T("Bands", "Bänder", "Bandas", "Bandes", "Bandas", "频段微调");
    public static string EqBandsLocked => T("Choose Your curve to change them.", "Zum Ändern „Eigene Kurve“ wählen.", "Elige «Tu curva» para cambiarlas.",
        "Choisissez «\u00A0Votre courbe\u00A0» pour les modifier.", "Escolha “Sua curva” para mudá-las.", "选择「自定义曲线」后可拖动滑块微调各频段。");
    /// <summary>In place of a choice, when the link went while a preset was being set.</summary>
    public static string EqStoppedHalfway => T("Not finished, choose again", "Unvollständig, neu wählen", "Incompleto, elige otra vez", "Inachevé, choisissez à nouveau",
        "Incompleto, escolha de novo", "未完成，请重新选择");
    public static string EqReset => T("Reset flat", "Auf 0 setzen", "Poner a cero", "Remettre à zéro", "Zerar", "全部归零");
    public static string EqUndo => T("Undo", "Rückgängig", "Deshacer", "Annuler", "Desfazer", "撤销");
    public static string EqCut(string val) => T($"Cut {val}", $"Absenken {val}", $"Atenuar {val}", $"Atténuer {val}", $"Atenuar {val}", $"衰减 {val}");
    public static string EqBoost(string val) => T($"{val} Boost", $"{val} Anheben", $"{val} Realzar", $"{val} Amplifier", $"{val} Reforçar", $"{val} 增益");

    public static string EqChoiceDisplay(string choice) => choice switch
    {
        EqPresets.CustomName => T("Your curve", "Eigene Kurve", "Tu curva", "Votre courbe", "Sua curva", "自定义曲线"),
        "Deep bass" => T("Deep bass", "Tiefer Bass", "Graves profundos", "Basses profondes", "Graves profundos", "重低音"),
        "Balanced" => T("Balanced", "Ausgewogen", "Equilibrado", "Équilibré", "Equilibrado", "均衡"),
        "Deep + balanced" => T("Deep + balanced", "Tief + ausgewogen", "Profundo + equilibrado", "Profond + équilibré", "Profundo + equilibrado", "重低音 + 均衡"),
        _ => choice,
    };

    // ── Acoustic Tuning (Room) ────────────────────────────────────
    public static string RoomHeader => T("Acoustic tuning", "Akustische Abstimmung", "Ajuste acústico", "Réglage acoustique", "Ajuste acústico", "声学调校");
    public static string RoomDesc => T("Low cutoff, acoustic space and desktop compensation.", "Low-Cut, Akustikraum und Desktop-Steuerung.",
        "Corte de graves, espacio acústico y control de escritorio.", "Coupure basse, espace acoustique et commande du bureau.",
        "Corte de graves, espaço acústico e controle de mesa.", "低频切除、空间声学与桌面反射控制。");
    public static string RoomUnknown => T("The speaker reports a room setting this app doesn't know. Change it in the Edifier app.",
        "Die Lautsprecher melden eine Raumeinstellung, die diese App nicht kennt. Ändern Sie sie in der Edifier-App.",
        "Los altavoces indican un ajuste acústico que esta aplicación no conoce. Cámbialo en la app de Edifier.",
        "Les enceintes signalent un réglage acoustique que cette application ne connaît pas. Modifiez-le dans l’application Edifier.",
        "As caixas de som informam um ajuste acústico que este aplicativo não conhece. Mude-o no aplicativo da Edifier.",
        "音箱返回了未知的声学调校参数，请在漫步者 App 中调整。");

    public static string BassPresetHeader => T("Low-cut quick preset", "Low-Cut-Schnellauswahl", "Preajuste rápido de graves", "Préréglage rapide des basses",
        "Predefinição rápida de graves", "低频快捷预设");
    public static string BassPresetPlaceholder => T("Custom", "Individuell", "Personalizado", "Personnalisé", "Personalizado", "自定义");
    public static string BassPresetDisplay(string name) => name switch
    {
        "Full bass" => T("Full bass", "Voller Bass", "Graves completos", "Basses pleines", "Graves cheios", "饱满低音 (30 Hz)"),
        "Tighter bass" => T("Tighter bass", "Strafferer Bass", "Graves más firmes", "Basses plus fermes", "Graves mais firmes", "紧致低音 (50 Hz)"),
        "Light bass" => T("Light bass", "Leichter Bass", "Graves ligeros", "Basses légères", "Graves leves", "轻柔低音 (80 Hz)"),
        _ => name,
    };
    /// <summary>"dB per octave", as each language writes the unit.</summary>
    private static string PerOctave => T("dB/Octave", "dB/Oktave", "dB/octava", "dB/octave", "dB/oitava", "dB/Octave");
    public static string BassNumbers(EdifierProtocol.RoomTuning tuning)
    {
        var numbers = $"{tuning.LowCutHz} Hz, −{tuning.SlopeDbPerOctave} {PerOctave}";
        return T(numbers, numbers, numbers, numbers, numbers, $"{tuning.LowCutHz} Hz，滚降 −{tuning.SlopeDbPerOctave} {PerOctave}");
    }

    /// <summary>The closed fold with the exact low cut, below the named choices.</summary>
    public static string Advanced => T("Advanced", "Erweitert", "Avanzado", "Avancé", "Avançado", "高级");
    public static string LowCutHeader => T("Low cutoff", "Low-Cut", "Corte de graves", "Coupure basse", "Corte de graves", "低频切除");
    public static string LowCutDesc => T("High-pass filter frequency (20–100 Hz) and roll-off slope.", "Frequenz (20–100 Hz) und Flankensteilheit des Hochpassfilters.",
        "Frecuencia (20–100 Hz) y pendiente del filtro de paso alto.", "Fréquence (20–100 Hz) et pente du filtre passe-haut.",
        "Frequência (20–100 Hz) e inclinação do filtro passa-altas.", "精细调节低频切除频率（20–100 Hz，5 Hz 步进）与滚降斜率。");
    public static string LowCutFreqLabel(int hz) => T($"Frequency: {hz} Hz", $"Frequenz: {hz} Hz", $"Frecuencia: {hz} Hz", $"Fréquence\u00A0: {hz} Hz",
        $"Frequência: {hz} Hz", $"频率：{hz} Hz");
    public static string LowCutSlopeLabel(int dbPerOct) => T($"Roll-off slope: −{dbPerOct} {PerOctave}", $"Flankensteilheit: −{dbPerOct} {PerOctave}",
        $"Pendiente: −{dbPerOct} {PerOctave}", $"Pente\u00A0: −{dbPerOct} {PerOctave}", $"Inclinação: −{dbPerOct} {PerOctave}", $"滚降斜率：−{dbPerOct} {PerOctave}");
    // Names for screen readers.
    public static string LowCutFreqName => T("Low cutoff frequency", "Low-Cut-Frequenz", "Frecuencia del corte de graves", "Fréquence de coupure basse",
        "Frequência do corte de graves", "低频切除频率");
    public static string LowCutMinusName => T("Lower the low cutoff frequency", "Low-Cut-Frequenz verringern", "Bajar la frecuencia del corte de graves",
        "Baisser la fréquence de coupure basse", "Diminuir a frequência do corte de graves", "降低低频切除频率");
    public static string LowCutPlusName => T("Raise the low cutoff frequency", "Low-Cut-Frequenz erhöhen", "Subir la frecuencia del corte de graves",
        "Augmenter la fréquence de coupure basse", "Aumentar a frequência do corte de graves", "提高低频切除频率");
    public static string LowCutSlopeName => T("Roll-off slope", "Flankensteilheit", "Pendiente", "Pente", "Inclinação", "滚降斜率");
    public static string LowCutReset => T("Reset", "Zurücksetzen", "Restablecer", "Réinitialiser", "Redefinir", "重置");
    public static string LowCutResetTip => T($"Reset to 20 Hz, −24 {PerOctave}", $"Auf 20 Hz, −24 {PerOctave} zurücksetzen", $"Restablecer a 20 Hz, −24 {PerOctave}",
        $"Réinitialiser à 20 Hz, −24 {PerOctave}", $"Redefinir para 20 Hz, −24 {PerOctave}", $"重置为 20 Hz / −24 {PerOctave}");

    public static string SpaceHeader => T("Acoustic space", "Akustikraum", "Espacio acústico", "Espace acoustique", "Espaço acústico", "空间声学");
    public static string SpaceDesc => T("Compensates for bass buildup near walls or corners.", "Gleicht die Bassanhebung an Wänden und in Ecken aus.",
        "Compensa el refuerzo de graves cerca de paredes o esquinas.", "Compense le renforcement des basses près des murs ou des coins.",
        "Compensa o reforço de graves perto de paredes ou cantos.", "根据音箱距离墙面/墙角的位置补偿低频驻波。");
    public static string SpaceLeft => T("Middle of the room", "Mitten im Raum", "En medio de la sala", "Au milieu de la pièce", "No meio da sala", "房间中央 (0 dB)");
    public static string SpaceRight => T("In a corner", "In einer Ecke", "En una esquina", "Dans un coin", "Em um canto", "墙角 (−4 dB)");

    public static string DeskHeader => T("Desktop control", "Desktop-Steuerung", "Control de escritorio", "Commande du bureau", "Controle de mesa", "桌面反射控制");
    public static string DeskDesc => T("Compensates for reflections from a desk surface.", "Gleicht Reflexionen von der Tischplatte aus.",
        "Compensa las reflexiones de la superficie de la mesa.", "Compense les réflexions sur la surface du bureau.",
        "Compensa as reflexões na superfície da mesa.", "补偿音箱摆放在桌面时产生的反射声染色。");

    // ── Power & Connection ────────────────────────────────────────
    public static string SleepOffHeader => T("Turn off when the PC sleeps", "Ausschalten, wenn der PC in den Energiesparmodus geht",
        "Apagar cuando el PC se suspende", "Éteindre quand le PC se met en veille", "Desligar quando o PC entra em suspensão", "电脑睡眠时关闭音箱");
    public static string SleepOffDesc => T("Turn them back on with their power button.", "Schalten Sie sie mit der Ein/Aus-Taste wieder ein.",
        "Vuelve a encenderlos con su botón de encendido.", "Rallumez-les avec leur bouton d’alimentation.", "Ligue-as de novo pelo botão de energia.",
        "唤醒后需手动按音箱电源键开机。");
    public static string PowerSavingHeader => T("Power saving", "Stromsparfunktion", "Ahorro de energía", "Économie d’énergie", "Economia de energia", "节能待机");
    public static string PowerSavingDesc => T("Standby after 15 minutes without sound.", "Standby nach 15 Minuten ohne Ton.", "En espera tras 15 minutos sin sonido.",
        "Mise en veille après 15 minutes sans son.", "Modo de espera após 15 minutos sem som.", "无音频输入 15 分钟后自动进入待机。");
    public static string PowerSavingKnobOnly => T("Not controllable over BLE on this model (set volume to 0 and double-press the knob).",
        "Bei diesem Modell nicht über BLE steuerbar (Lautstärke auf 0 stellen und den Regler zweimal drücken).",
        "En este modelo no se controla por BLE (pon el volumen a 0 y pulsa dos veces el dial).",
        "Non réglable en BLE sur ce modèle (mettez le volume à 0 et appuyez deux fois sur la molette).",
        "Não controlável por BLE neste modelo (coloque o volume em 0 e pressione o botão duas vezes).",
        "此型号暂不支持通过软件切换（请将音量旋至 0 后双击旋钮切换）。");

    public static string PowerSavingUnknown => T("The speaker hasn't reported this setting.", "Die Lautsprecher haben diese Einstellung nicht gemeldet.",
        "Los altavoces no han indicado este ajuste.", "Les enceintes n’ont pas signalé ce réglage.", "As caixas de som não informaram este ajuste.",
        "音箱尚未返回此设置。");

    // ── Speaker detail settings (MR5BT / ConneX V2) ───────────────
    public static string ChannelHeader => T("Audio channel", "Audiokanal", "Canal de audio", "Canal audio", "Canal de áudio", "声道配置");
    public static string ChannelDesc => T("Choose which side the main (powered) speaker stands on.", "Wählen Sie, auf welcher Seite der Aktiv-Lautsprecher steht.",
        "Elige en qué lado está el altavoz activo.", "Choisissez de quel côté se trouve l’enceinte active.", "Escolha de que lado fica a caixa de som ativa.",
        "根据主音箱摆放位置配置左右声道。");
    public static string ChannelRightMain => T("Main on right (L / R)", "Aktiv rechts (L / R)", "Activo a la derecha (I / D)", "Active à droite (G / D)",
        "Ativa à direita (E / D)", "主音箱在右（左副 / 右主）");
    public static string ChannelLeftMain => T("Main on left (R / L)", "Aktiv links (R / L)", "Activo a la izquierda (D / I)", "Active à gauche (D / G)",
        "Ativa à esquerda (D / E)", "主音箱在左（左主 / 右副）");

    public static string LdacHeader => T("HD audio codec (LDAC)", "HD-Audiocodec (LDAC)", "Códec de audio HD (LDAC)", "Codec audio HD (LDAC)", "Codec de áudio HD (LDAC)",
        "高清音频编解码 (LDAC)");
    public static string LdacDesc => T("Bluetooth audio quality preference. Switching may briefly reconnect Bluetooth.",
        "Bevorzugte Bluetooth-Klangqualität. Beim Wechsel kann sich Bluetooth kurz neu verbinden.",
        "Calidad de audio Bluetooth preferida. Al cambiarla, Bluetooth puede reconectarse un momento.",
        "Qualité audio Bluetooth préférée. Le Bluetooth peut se reconnecter brièvement lors du changement.",
        "Qualidade de áudio Bluetooth preferida. Ao mudar, o Bluetooth pode se reconectar rapidamente.",
        "蓝牙高清音频偏好，切换时蓝牙可能会短暂断开重连。");
    public static string LdacOff => T("Off (Standard)", "Aus (Standard)", "Desactivado (estándar)", "Désactivé (standard)", "Desativado (padrão)", "关闭（标准）");
    public static string Ldac48k => "LDAC 44.1 / 48 kHz";
    public static string Ldac96k => "LDAC 96 kHz";

    public static string PromptToneHeader => T("Prompt tone", "Hinweistöne", "Avisos sonoros", "Signaux sonores", "Avisos sonoros", "提示音");
    public static string PromptToneDesc => T("Speaker sound prompts for Bluetooth connection and actions.", "Töne der Lautsprecher bei Bluetooth-Verbindung und Bedienung.",
        "Sonidos de los altavoces al conectar Bluetooth y al usarlos.", "Sons des enceintes lors de la connexion Bluetooth et des actions.",
        "Sons das caixas de som ao conectar o Bluetooth e nas ações.", "开启或关闭音箱蓝牙连接及操作提示音。");

    public static string RenameHeader => T("Bluetooth name", "Bluetooth-Name", "Nombre de Bluetooth", "Nom Bluetooth", "Nome do Bluetooth", "音箱蓝牙名称");
    public static string RenameDesc => T("Up to 30 UTF-8 bytes. Takes effect after restarting the speakers.", "Bis zu 30 UTF-8-Bytes. Gilt nach einem Neustart der Lautsprecher.",
        "Hasta 30 bytes UTF-8. Se aplica al reiniciar los altavoces.", "Jusqu’à 30 octets UTF-8. S’applique après le redémarrage des enceintes.",
        "Até 30 bytes UTF-8. Vale depois de reiniciar as caixas de som.", "最多 30 字节（UTF-8），修改后重启音箱生效。");
    public static string RenamePlaceholder => T("Speaker name", "Name der Lautsprecher", "Nombre de los altavoces", "Nom des enceintes", "Nome das caixas de som", "输入新名称");
    public static string RenameSave => T("Save", "Speichern", "Guardar", "Enregistrer", "Salvar", "保存");
    public static string RenameSaved => T("Saved (restart speaker)", "Gespeichert (Lautsprecher neu starten)", "Guardado (reinicia los altavoces)",
        "Enregistré (redémarrez les enceintes)", "Salvo (reinicie as caixas de som)", "已保存（重启生效）");
    public static string RenameTooLong => T("Name must be 1–30 UTF-8 bytes.", "Der Name muss 1–30 UTF-8-Bytes lang sein.", "El nombre debe tener entre 1 y 30 bytes UTF-8.",
        "Le nom doit compter de 1 à 30 octets UTF-8.", "O nome deve ter de 1 a 30 bytes UTF-8.", "名称长度需为 1–30 字节（UTF-8）。");
    public static string RenameFailed => T("Not saved: the speaker didn't confirm the name. Try again.",
        "Nicht gespeichert: Die Lautsprecher haben den Namen nicht bestätigt. Versuchen Sie es erneut.",
        "No guardado: los altavoces no confirmaron el nombre. Inténtalo de nuevo.",
        "Non enregistré\u00A0: les enceintes n’ont pas confirmé le nom. Réessayez.",
        "Não foi salvo: as caixas de som não confirmaram o nome. Tente de novo.",
        "未保存：音箱没有确认新名称，请重试。");

    public static string DiagDecodingLabel => T("Audio decoding", "Audiodekodierung", "Decodificación de audio", "Décodage audio", "Decodificação de áudio", "音频解码");
    public static string AudioDecodingDisplay(byte? code) => code switch
    {
        null => "–",
        0x00 => T("Standard", "Standard", "Estándar", "Standard", "Padrão", "标准"),
        0x01 => "Snapdragon Sound",
        0x04 => HiRes("Hi-Res Wireless", "Hi-Res 无线金标"),
        0x05 => T("Hi-Res Wired", "Hi-Res (Kabel)", "Hi-Res por cable", "Hi-Res filaire", "Hi-Res com fio", "Hi-Res 有线金标"),
        0x06 => "192 kHz",
        0x09 => HiRes("Hi-Res Wireless + 192 kHz", "Hi-Res 无线 + 192 kHz"),
        0x0A => HiRes("Snapdragon + Hi-Res Wireless", "Snapdragon + Hi-Res 无线"),
        0x0B => "HWA",
        0x0C => HiRes("HWA + Hi-Res Wireless", "HWA + Hi-Res 无线"),
        0x0D => T("Hi-Res Dual (Wired + Wireless)", "Hi-Res dual (Kabel + Wireless)", "Hi-Res dual (cable + Wireless)", "Hi-Res double (filaire + Wireless)",
            "Hi-Res duplo (com fio + Wireless)", "Hi-Res 双金标（有线 + 无线）"),
        0x0E => "HWA + Hi-Res + 192 kHz",
        _ => $"0x{code.Value:X2}",
    };
    /// <summary>"Hi-Res Wireless" is a certification's name, kept as it is except in Chinese.</summary>
    private static string HiRes(string name, string zh) => T(name, name, name, name, name, zh);

    public static string ConnectHeader => T("Connect to speaker", "Mit Lautsprechern verbinden", "Conectar a los altavoces", "Se connecter aux enceintes",
        "Conectar às caixas de som", "连接音箱");
    public static string ConnectDesc => T("Turn off to let the ConneX app connect.", "Ausschalten, damit sich die ConneX App verbinden kann.",
        "Desactívalo para que la app ConneX pueda conectarse.", "Désactivez pour laisser l’application ConneX se connecter.",
        "Desative para que o aplicativo ConneX possa se conectar.", "关闭后释放 BLE 控制权，以便手机 ConneX App 连接。");
    public static string AutostartHeader => T("Start with Windows", "Mit Windows starten", "Iniciar con Windows", "Démarrer avec Windows", "Iniciar com o Windows", "开机自启动");
    public static string AutostartBlocked => T("Turned off in Windows Settings › Apps › Startup. Turn it on there.",
        "In den Windows-Einstellungen unter Apps › Autostart ausgeschaltet. Schalten Sie es dort ein.",
        "Desactivado en Windows: Configuración › Aplicaciones › Inicio. Actívalo allí.",
        "Désactivé dans Windows\u00A0: Paramètres › Applications › Démarrage. Activez-le à cet endroit.",
        "Desativado no Windows: Configurações › Aplicativos › Inicialização. Ative-o ali.",
        "已在 Windows「设置 › 应用 › 启动」中关闭，请在该处开启。");

    // ── MCP ───────────────────────────────────────────────────────
    public static string McpHeader => T("AI assistants (MCP)", "KI-Assistenten (MCP)", "Asistentes de IA (MCP)", "Assistants IA (MCP)", "Assistentes de IA (MCP)", "AI 助手 (MCP)");
    public static string McpDescOn => T("MCP apps can read and change the speaker settings, and turn them off.",
        "MCP-Apps können die Einstellungen der Lautsprecher lesen und ändern und sie ausschalten.",
        "Las aplicaciones MCP pueden leer y cambiar los ajustes de los altavoces, y apagarlos.",
        "Les applications MCP peuvent lire et modifier les réglages des enceintes, et les éteindre.",
        "Aplicativos MCP podem ler e mudar os ajustes das caixas de som, e desligá-las.",
        "允许 MCP 客户端读取、调节音箱设置或执行关机。");
    public static string McpDescOff => T("Lets Claude, VS Code and other MCP apps control the speakers.",
        "Claude, VS Code und andere MCP-Apps können die Lautsprecher steuern.",
        "Permite que Claude, VS Code y otras aplicaciones MCP controlen los altavoces.",
        "Permet à Claude, VS Code et d’autres applications MCP de contrôler les enceintes.",
        "Permite que Claude, VS Code e outros aplicativos MCP controlem as caixas de som.",
        "允许 Claude、VS Code 等支持 MCP 的 AI 应用控制音箱。");
    public static string McpCmdHeader => T("Command for your MCP app", "Befehl für Ihre MCP-App", "Comando para tu aplicación MCP", "Commande pour votre application MCP",
        "Comando para seu aplicativo MCP", "MCP 启动命令");
    public static string McpCmdDescOn => T("Add it as a local (stdio) MCP server in Claude, VS Code or another MCP app.",
        "Fügen Sie ihn in Claude, VS Code oder einer anderen MCP-App als lokalen MCP-Server (stdio) hinzu.",
        "Añádelo como servidor MCP local (stdio) en Claude, VS Code u otra aplicación MCP.",
        "Ajoutez-la comme serveur MCP local (stdio) dans Claude, VS Code ou une autre application MCP.",
        "Adicione-o como servidor MCP local (stdio) no Claude, no VS Code ou em outro aplicativo MCP.",
        "将其作为本地 stdio MCP 服务器添加到 AI 客户端中。");
    public static string McpCmdDescOff => T("Turn on AI assistants (MCP) to use it.", "Zum Verwenden „KI-Assistenten (MCP)“ einschalten.",
        "Activa «Asistentes de IA (MCP)» para usarlo.", "Activez «\u00A0Assistants IA (MCP)\u00A0» pour l’utiliser.", "Ative “Assistentes de IA (MCP)” para usá-lo.",
        "开启「AI 助手 (MCP)」后可用。");
    public static string Copy => T("Copy", "Kopieren", "Copiar", "Copier", "Copiar", "复制");
    /// <summary>For screen readers.</summary>
    public static string CopyName => T("Copy the command", "Befehl kopieren", "Copiar el comando", "Copier la commande", "Copiar o comando", "复制");
    public static string Copied => T("Copied", "Kopiert", "Copiado", "Copié", "Copiado", "已复制");

    // ── Diagnostics & About ───────────────────────────────────────
    public static string DiagHeader => T("Diagnostics", "Diagnose", "Diagnóstico", "Diagnostic", "Diagnóstico", "诊断信息");
    public static string DiagStatusLabel => T("Status", "Status", "Estado", "État", "Status", "连接状态");
    public static string DiagSpeakerLabel => T("Speaker", "Lautsprecher", "Altavoces", "Enceintes", "Caixas de som", "音箱型号");
    public static string DiagFirmwareLabel => T("Firmware", "Firmware", "Firmware", "Firmware", "Firmware", "固件版本");
    public static string DiagAddressLabel => T("Bluetooth address", "Bluetooth-Adresse", "Dirección Bluetooth", "Adresse Bluetooth", "Endereço Bluetooth", "蓝牙地址");
    public static string DiagReconnectsLabel => T("Reconnects", "Neuverbindungen", "Reconexiones", "Reconnexions", "Reconexões", "重连次数");
    public static string DiagErrorLabel => T("Last error", "Letzter Fehler", "Último error", "Dernière erreur", "Último erro", "最近错误");
    public static string DiagOpenLog => T("Open log", "Protokoll öffnen", "Abrir el registro", "Ouvrir le journal", "Abrir o log", "打开日志");
    public static string DiagConnectedSince(string time) => T($"Connected since {time}", $"Verbunden seit {time}", $"Conectado desde las {time}",
        $"Connecté depuis {time}", $"Conectado desde {time}", $"已连接（自 {time}）");
    public static string DiagConnected => T("Connected", "Verbunden", "Conectado", "Connecté", "Conectado", "已连接");
    public static string DiagConnecting => T("Connecting", "Wird verbunden", "Conectando", "Connexion en cours", "Conectando", "正在连接");
    public static string DiagSearching => T("Looking for the speaker", "Lautsprecher wird gesucht", "Buscando los altavoces", "Recherche des enceintes",
        "Procurando as caixas de som", "正在搜索音箱");
    public static string DiagReleased => T("Released", "Verbindung freigegeben", "Conexión liberada", "Connexion libérée", "Conexão liberada", "已释放");
    public static string DiagNone => T("None", "Keiner", "Ninguno", "Aucune", "Nenhum", "无");
    public static string DiagReports(string displayModel, string rawName) =>
        T($"{displayModel} (reports \"{rawName}\")", $"{displayModel} (meldet „{rawName}“)", $"{displayModel} (indica «{rawName}»)",
            $"{displayModel} (signale «\u00A0{rawName}\u00A0»)", $"{displayModel} (informa “{rawName}”)", $"{displayModel}（设备名：{rawName}）");

    public static string AboutVersion(string v) => T($"Version {v}", $"Version {v}", $"Versión {v}", $"Version {v}", $"Versão {v}", $"版本 {v}");
    public static string AboutGitHub => T("GitHub repository", "GitHub-Repository", "Repositorio de GitHub", "Dépôt GitHub", "Repositório no GitHub", "GitHub 仓库");
    public static string AboutReport => T("Report a problem", "Problem melden", "Informar de un problema", "Signaler un problème", "Relatar um problema", "反馈问题");
    public static string AboutUnofficialHeader => T("Unofficial", "Inoffiziell", "No oficial", "Non officiel", "Não oficial", "非官方开源项目");
    public static string AboutUnofficialDesc => T("Not affiliated with Edifier. MIT License.", "Keine Verbindung zu Edifier. MIT-Lizenz.",
        "Sin relación con Edifier. Licencia MIT.", "Sans lien avec Edifier. Licence MIT.", "Sem vínculo com a Edifier. Licença MIT.",
        "与漫步者官方无关联，基于 MIT 协议开源。");
    public static string AboutExit => T("Exit", "Beenden", "Salir", "Quitter", "Sair", "退出软件");
}
