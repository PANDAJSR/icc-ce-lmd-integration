using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using LanMountainDesktop.PluginSdk;
using IccCeLmdIntegration.Services;

namespace IccCeLmdIntegration.Widgets;

public partial class IccCeLauncherWidget : UserControl
{
    private PluginDesktopComponentContext? _context;
    private PluginLocalizer? _localizer;
    private IccCeSettingsService? _settingsService;
    private IccCeProcessService? _processService;
    private bool _isDarkMode;
    private bool _isDesignMode;

    private static class ThemeColors
    {
        public static readonly Color LightCardBackground = Color.Parse("#FCFBFA");
        public static readonly Color LightCardBorder = Color.Parse("#E8E8E8");

        public static readonly Color DarkCardBackground = Color.Parse("#1B2129");
        public static readonly Color DarkCardBorder = Color.Parse("#2D3440");
    }

    public IccCeLauncherWidget()
    {
        InitializeComponent();
        _isDesignMode = Design.IsDesignMode;
        if (_isDesignMode)
        {
            SetupDesignTimePreview();
        }
    }

    public IccCeLauncherWidget(
        PluginDesktopComponentContext context,
        IccCeSettingsService settingsService,
        IccCeProcessService processService) : this()
    {
        _context = context;
        _localizer = PluginLocalizer.Create(context);
        _settingsService = settingsService;
        _processService = processService;

        _isDarkMode = ResolveIsDarkMode();
        ApplyTheme();
        UpdateLocalizedTexts();

        AttachedToVisualTree += OnAttachedToVisualTree;
        DetachedFromVisualTree += OnDetachedFromVisualTree;
        ActualThemeVariantChanged += OnThemeVariantChanged;
    }

    private void SetupDesignTimePreview()
    {
        Width = 200;
        Height = 200;
        _isDarkMode = false;
        ApplyTheme();
    }

    private bool ResolveIsDarkMode()
    {
        if (_isDesignMode || _context is null)
        {
            return false;
        }

        var themeVariant = _context.Appearance.Snapshot.ThemeVariant;
        if (string.Equals(themeVariant, "Dark", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(themeVariant, "Light", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (ActualThemeVariant == ThemeVariant.Dark)
        {
            return true;
        }

        if (ActualThemeVariant == ThemeVariant.Light)
        {
            return false;
        }

        return Application.Current?.ActualThemeVariant == ThemeVariant.Dark;
    }

    private void OnThemeVariantChanged(object? sender, EventArgs e)
    {
        if (_isDesignMode) return;

        var newIsDarkMode = ResolveIsDarkMode();
        if (_isDarkMode != newIsDarkMode)
        {
            _isDarkMode = newIsDarkMode;
            ApplyTheme();
        }
    }

    private void ApplyTheme()
    {
        if (_isDesignMode || _context is null) return;

        var cornerRadius = _context.CornerRadiusTokens.Component;
        RootBorder.CornerRadius = new CornerRadius(cornerRadius);
        CardBackground.CornerRadius = new CornerRadius(cornerRadius);
        CardBorder.CornerRadius = new CornerRadius(cornerRadius);

        if (_isDarkMode)
        {
            CardBorder.Background = new SolidColorBrush(ThemeColors.DarkCardBackground);
            CardBorder.BorderBrush = new SolidColorBrush(ThemeColors.DarkCardBorder);
        }
        else
        {
            CardBorder.Background = new SolidColorBrush(ThemeColors.LightCardBackground);
            CardBorder.BorderBrush = new SolidColorBrush(ThemeColors.LightCardBorder);
        }
    }

    private void UpdateLocalizedTexts()
    {
        if (_localizer is null) return;

        RandoneText.Text = _localizer.GetString("button.randone", "单次抽");
        RandText.Text = _localizer.GetString("button.rand", "随机抽");
        TimerText.Text = _localizer.GetString("button.timer", "计时器");
        WhiteboardText.Text = _localizer.GetString("button.whiteboard", "白板");
    }

    private void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (_isDesignMode) return;

        _isDarkMode = ResolveIsDarkMode();
        ApplyTheme();
        UpdateLocalizedTexts();

        if (_processService != null)
        {
            _processService.StartMonitoring();
        }
    }

    private void OnDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (_isDesignMode) return;

        if (_processService != null)
        {
            _processService.StopMonitoring();
        }
    }

    private void OnRandoneClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _processService?.SendRandone();
    }

    private void OnRandClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _processService?.SendRand();
    }

    private void OnTimerClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _processService?.SendTimer();
    }

    private void OnWhiteboardClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        _processService?.SendWhiteboard();
    }
}
