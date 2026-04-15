using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using LanMountainDesktop.PluginSdk;
using IccCeLmdIntegration.Services;

namespace IccCeLmdIntegration.ViewModels;

public sealed class IccCeSettingsViewModel : INotifyPropertyChanged
{
    private readonly IccCeSettingsService _settingsService;
    private readonly PluginLocalizer? _localizer;

    private string _originalIccPath = string.Empty;
    private bool _originalAutoLaunch;
    private bool _originalAutoFold;
    private bool _originalAutoUnfold;
    private int _originalMonitorInterval;

    private string _iccPath = string.Empty;
    private bool _autoLaunch = true;
    private bool _autoFold = true;
    private bool _autoUnfold = true;
    private int _monitorInterval = 500;

    public IccCeSettingsViewModel(
        IccCeSettingsService settingsService,
        PluginLocalizer? localizer = null)
    {
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        _localizer = localizer;

        LoadSettings();
        SaveOriginalValues();
    }

    public string PageTitle => T("settings.page_title", "ICC-CE 联动设置");

    public string GeneralSectionTitle => T("settingsview.general_title", "常规设置");
    public string GeneralSectionDescription => T("settingsview.general_desc", "配置 ICC-CE 集成的基本行为");

    public string AutoFoldSectionTitle => T("settingsview.auto_fold_title", "自动收纳设置");
    public string AutoFoldSectionDescription => T("settingsview.auto_fold_desc", "配置全屏时自动 fold/unfold 的行为");

    public string IccPathLabel => T("settings.icc_path", "ICC-CE 程序路径");
    public string IccPathDescription => T("settings.icc_path_desc", "ICC-CE 可执行文件的完整路径，留空则自动搜索。");

    public string AutoLaunchLabel => T("settings.auto_launch", "自动启动 ICC-CE");
    public string AutoLaunchDescription => T("settings.auto_launch_desc", "当发起 ICC-CE 命令时，如果程序未运行则自动启动。");

    public string AutoFoldLabel => T("settings.auto_fold", "全屏时自动收纳");
    public string AutoFoldDescription => T("settings.auto_fold_desc", "当 LanMountainDesktop 进入全屏时，自动调用 ICC-CE fold 命令。");

    public string AutoUnfoldLabel => T("settings.auto_unfold", "退出全屏时自动展开");
    public string AutoUnfoldDescription => T("settings.auto_unfold_desc", "当 LanMountainDesktop 退出全屏时，自动调用 ICC-CE unfold 命令。");

    public string MonitorIntervalLabel => T("settings.monitor_interval", "窗口监控间隔（毫秒）");
    public string MonitorIntervalDescription => T("settings.monitor_interval_desc", "检查窗口状态的频率，建议 300-1000 毫秒。");

    public string SaveText => T("settingsview.save", "保存设置");
    public string ResetText => T("settingsview.reset", "重置");

    public string IccPath
    {
        get => _iccPath;
        set
        {
            if (_iccPath != value)
            {
                _iccPath = value;
                OnPropertyChanged();
            }
        }
    }

    public bool AutoLaunch
    {
        get => _autoLaunch;
        set
        {
            if (_autoLaunch != value)
            {
                _autoLaunch = value;
                OnPropertyChanged();
            }
        }
    }

    public bool AutoFold
    {
        get => _autoFold;
        set
        {
            if (_autoFold != value)
            {
                _autoFold = value;
                OnPropertyChanged();
            }
        }
    }

    public bool AutoUnfold
    {
        get => _autoUnfold;
        set
        {
            if (_autoUnfold != value)
            {
                _autoUnfold = value;
                OnPropertyChanged();
            }
        }
    }

    public int MonitorInterval
    {
        get => _monitorInterval;
        set
        {
            if (_monitorInterval != value)
            {
                _monitorInterval = Math.Clamp(value, 100, 5000);
                OnPropertyChanged();
            }
        }
    }

    private void LoadSettings()
    {
        var settings = _settingsService.GetSettings();
        _iccPath = settings.IccPath;
        _autoLaunch = settings.AutoLaunch;
        _autoFold = settings.AutoFold;
        _autoUnfold = settings.AutoUnfold;
        _monitorInterval = settings.MonitorIntervalMs;
    }

    private void SaveOriginalValues()
    {
        _originalIccPath = _iccPath;
        _originalAutoLaunch = _autoLaunch;
        _originalAutoFold = _autoFold;
        _originalAutoUnfold = _autoUnfold;
        _originalMonitorInterval = _monitorInterval;
    }

    public void SaveSettings()
    {
        _settingsService.UpdateSettings(settings =>
        {
            settings.IccPath = _iccPath;
            settings.AutoLaunch = _autoLaunch;
            settings.AutoFold = _autoFold;
            settings.AutoUnfold = _autoUnfold;
            settings.MonitorIntervalMs = _monitorInterval;
        });

        SaveOriginalValues();
    }

    public void ResetToOriginal()
    {
        IccPath = _originalIccPath;
        AutoLaunch = _originalAutoLaunch;
        AutoFold = _originalAutoFold;
        AutoUnfold = _originalAutoUnfold;
        MonitorInterval = _originalMonitorInterval;
    }

    private string T(string key, string fallback)
    {
        return _localizer?.GetString(key, fallback) ?? fallback;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string propertyName = "")
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
