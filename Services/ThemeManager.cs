using System.Windows;
using System.Windows.Media;

namespace HotCornersWin.Services;

/// <summary>
/// V3.1「Graphite / 石墨」语义 token。
///
/// 设计原则：底色是中性冷灰，卡片纯白 + 1px 发丝描边分层，
/// 不靠弥散阴影 —— 阴影会把内容先渲染进中间位图，ClearType 随之失效，
/// 小字号明显发虚。彩色只承担「哪个角」的信息，主操作统一近黑。
/// 运行时按系统主题生成浅 / 深两套 brush，界面统一用 DynamicResource 引用。
/// </summary>
public static class ThemeManager
{
    public static bool IsDark { get; private set; }

    private static readonly (string Key, string Light, string Dark)[] Tokens =
    {
        // 三层中性面：窗口底（冷灰）→ 卡片（白）→ 控件（浅灰）
        ("AppBackground",       "#F2F4F7", "#14171B"),
        ("TitleBarFill",        "#FFFFFF", "#1A1E23"),
        ("CardBackground",      "#FFFFFF", "#1D2229"),
        ("ControlFill",         "#F7F8FA", "#242A32"),
        ("EmphasisFill",        "#EDF0F4", "#2C333C"),
        ("SubtleFill",          "#F4F6F9", "#22282F"),

        // 发丝描边：1px，靠它分层，不用阴影
        ("CardBorder",          "#E3E7EC", "#2C333B"),
        ("SubtleBorder",        "#EAEDF1", "#2A3038"),
        ("Hairline",            "#EDF0F4", "#262C33"),

        // 文字：近黑 + 两级中性灰，保证 12px 也够硬朗
        ("TextPrimary",         "#0F1216", "#F1F4F8"),
        ("TextSecondary",       "#5B6572", "#A5B0BD"),
        ("TextTertiary",        "#8A94A1", "#7B8694"),

        // 主按钮 = 近黑（浅色）/ 反白（深色）
        ("Accent",              "#111418", "#F1F4F8"),
        ("AccentHover",         "#252B33", "#DCE3EA"),
        ("AccentPressed",       "#000000", "#C3CCD6"),
        ("AccentText",          "#FFFFFF", "#12161B"),
        ("FocusRing",           "#2F6FEB", "#5B93F5"),

        // 开关：开启用系统蓝，关闭用中性灰
        ("ToggleOn",            "#2F6FEB", "#4C8DF6"),
        ("ToggleOff",           "#CBD3DD", "#3A424C"),
        ("ToggleKnob",          "#FFFFFF", "#F1F4F8"),

        // 状态语义色
        ("Success",             "#0B7A55", "#5FD0A6"),
        ("SuccessFill",         "#E6F5EF", "#17332A"),
        ("Danger",              "#C0362C", "#F2A198"),
        ("ZoneInactive",        "#D7DEE7", "#3D4650"),

        // 屏幕预览：冷灰桌面，不再是奶油色
        ("PreviewTop",          "#E9EEF4", "#202730"),
        ("PreviewBottom",       "#CFD9E5", "#2A323C"),
        ("PreviewBar",          "#B9C5D3", "#333C47"),
        ("PreviewText",         "#5B6572", "#A5B0BD"),
        ("WindowButtonHover",   "#EDF0F4", "#2C333C"),

        // 四角识别色：下拉色点、预览热区、托盘反馈三处同色对应
        ("CornerTopLeft",       "#3B82F6", "#5B9BF8"),
        ("CornerTopRight",      "#8B5CF6", "#A78BFA"),
        ("CornerBottomLeft",    "#10B981", "#3ECF9C"),
        ("CornerBottomRight",   "#F59E0B", "#FBBF4A"),

        // 各角标签文字：浅色用同族深色达 AA，深色用提亮版
        ("CornerTextTopLeft",       "#1D4ED8", "#9CC2FB"),
        ("CornerTextTopRight",      "#6D28D9", "#C4B0FC"),
        ("CornerTextBottomLeft",    "#047857", "#7FE3C0"),
        ("CornerTextBottomRight",   "#B45309", "#FCD68A"),
    };

    /// <summary>窗口外框 1px 颜色（DWM border color，COLORREF 0x00BBGGRR）。</summary>
    public static int WindowBorderColor => IsDark ? 0x003B332C : 0x00ECE7E3;

    public static void Apply(bool dark)
    {
        IsDark = dark;
        ResourceDictionary resources = Application.Current.Resources;
        foreach (var (key, light, darkValue) in Tokens)
        {
            var brush = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString(dark ? darkValue : light));
            brush.Freeze();
            resources[key] = brush;
        }

        // 屏幕预览用冷灰竖向渐变，深浅主题各一套
        var preview = new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString(dark ? "#202730" : "#E9EEF4"),
            (Color)ColorConverter.ConvertFromString(dark ? "#2A323C" : "#CFD9E5"),
            new Point(0, 0), new Point(0.6, 1));
        preview.Freeze();
        resources["PreviewBrush"] = preview;

        // 预览里的四角热区用同色淡填充，避免抢过上方色点
        var zone = new LinearGradientBrush(
            (Color)ColorConverter.ConvertFromString(dark ? "#2A323C" : "#FFFFFF"),
            (Color)ColorConverter.ConvertFromString(dark ? "#202730" : "#E4EAF2"),
            new Point(0, 0), new Point(1, 1));
        zone.Freeze();
        resources["ZoneSurface"] = zone;
    }
}
