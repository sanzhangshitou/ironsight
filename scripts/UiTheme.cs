using Godot;

// 界面与 3D 展示共用的颜色、字体与样式工厂。
// 所有界面控件的观感都从这里取，避免各脚本散落硬编码颜色。
public static class UiTheme
{
    public static readonly Color Accent = new(0.96f, 0.72f, 0.16f);
    public static readonly Color AccentSoft = new(0.96f, 0.72f, 0.16f, 0.16f);
    public static readonly Color TextMain = new(0.91f, 0.93f, 0.96f);
    public static readonly Color TextMuted = new(0.62f, 0.67f, 0.74f);
    public static readonly Color PanelBg = new(0.06f, 0.07f, 0.09f, 0.92f);
    public static readonly Color RowBg = new(1f, 1f, 1f, 0.05f);
    public static readonly Color Danger = new(0.90f, 0.30f, 0.27f);
    public static readonly Color Steel = new(0.16f, 0.18f, 0.21f);
    public static readonly Color Polymer = new(0.09f, 0.10f, 0.12f);

    private static Font? _font;

    /// <summary>中文字体：优先走系统字体，避免默认字体缺 CJK 字形。</summary>
    public static Font Font
    {
        get
        {
            if (_font == null)
            {
                var sys = new SystemFont
                {
                    FontNames = new[]
                    {
                        "Microsoft YaHei UI", "Microsoft YaHei", "SimHei",
                        "Noto Sans CJK SC", "Source Han Sans SC", "Arial"
                    }
                };
                _font = sys;
            }

            return _font;
        }
    }

    /// <summary>给根控件挂上默认字体，子控件自动继承。</summary>
    public static Theme BuildTheme()
    {
        var theme = new Theme
        {
            DefaultFont = Font,
            DefaultFontSize = 18
        };
        theme.SetColor("font_color", "Label", TextMain);
        return theme;
    }

    /// <summary>构造一块带边框与内边距的平面样式盒。</summary>
    public static StyleBoxFlat Box(Color bg, Color border, int borderWidth = 2, float margin = 16f)
    {
        var box = new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = border,
            ContentMarginLeft = margin,
            ContentMarginRight = margin,
            ContentMarginTop = margin * 0.6f,
            ContentMarginBottom = margin * 0.6f
        };
        box.SetBorderWidthAll(borderWidth);
        box.SetCornerRadiusAll(3);
        return box;
    }

    /// <summary>构造带左侧强调条的菜单按钮样式。</summary>
    public static StyleBoxFlat MenuBox(Color bg, Color leftBar)
    {
        var box = new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = leftBar,
            BorderWidthLeft = 4,
            ContentMarginLeft = 22f,
            ContentMarginRight = 22f,
            ContentMarginTop = 12f,
            ContentMarginBottom = 12f
        };
        box.SetCornerRadiusAll(2);
        return box;
    }

    public static Label MakeLabel(string text, int size, Color color)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    /// <summary>主菜单竖排按钮：左对齐、键盘可聚焦。</summary>
    public static Button MakeMenuButton(string text)
    {
        var button = new Button
        {
            Text = text,
            Alignment = HorizontalAlignment.Left,
            CustomMinimumSize = new Vector2(340f, 56f),
            FocusMode = Control.FocusModeEnum.All
        };
        button.AddThemeFontSizeOverride("font_size", 24);
        button.AddThemeColorOverride("font_color", TextMain);
        button.AddThemeColorOverride("font_hover_color", Accent);
        button.AddThemeColorOverride("font_focus_color", Accent);
        button.AddThemeColorOverride("font_pressed_color", Accent);
        button.AddThemeStyleboxOverride("normal", MenuBox(new Color(0f, 0f, 0f, 0.35f), new Color(1f, 1f, 1f, 0.12f)));
        button.AddThemeStyleboxOverride("hover", MenuBox(AccentSoft, Accent));
        button.AddThemeStyleboxOverride("focus", MenuBox(AccentSoft, Accent));
        button.AddThemeStyleboxOverride("pressed", MenuBox(new Color(Accent, 0.28f), Accent));
        return button;
    }

    /// <summary>面板内的小号操作按钮。</summary>
    public static Button MakeActionButton(string text, bool danger = false)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(150f, 44f),
            FocusMode = Control.FocusModeEnum.All
        };
        var tint = danger ? Danger : Accent;
        button.AddThemeFontSizeOverride("font_size", 18);
        button.AddThemeColorOverride("font_color", TextMain);
        button.AddThemeColorOverride("font_hover_color", tint);
        button.AddThemeColorOverride("font_focus_color", tint);
        button.AddThemeStyleboxOverride("normal", Box(new Color(1f, 1f, 1f, 0.06f), new Color(1f, 1f, 1f, 0.18f), 1, 14f));
        button.AddThemeStyleboxOverride("hover", Box(new Color(tint, 0.18f), tint, 1, 14f));
        button.AddThemeStyleboxOverride("focus", Box(new Color(tint, 0.18f), tint, 1, 14f));
        button.AddThemeStyleboxOverride("pressed", Box(new Color(tint, 0.32f), tint, 1, 14f));
        return button;
    }

    /// <summary>3D 材质：金属度/粗糙度统一从这里配。</summary>
    public static StandardMaterial3D Mat(Color albedo, float roughness = 0.6f, float metallic = 0.2f)
    {
        return new StandardMaterial3D
        {
            AlbedoColor = albedo,
            Roughness = roughness,
            Metallic = metallic
        };
    }

    /// <summary>自发光材质：用于强调条与靶心。</summary>
    public static StandardMaterial3D Glow(Color color, float energy = 2f)
    {
        return new StandardMaterial3D
        {
            AlbedoColor = color,
            EmissionEnabled = true,
            Emission = color,
            EmissionEnergyMultiplier = energy
        };
    }
}
