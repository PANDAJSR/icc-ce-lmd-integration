using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace IccCeLmdIntegration.Services;

public sealed class IccCeProcessService : IDisposable
{
    private Process? _iccProcess;
    private CancellationTokenSource? _monitorCts;
    private Task? _monitorTask;
    private bool _isDisposed;
    private bool _wasInFullscreen;

    private readonly IccCeSettingsService _settingsService;
    private readonly object _lock = new();

    // ICC-CE URI commands
    public const string UriRandone = "icc://randone";
    public const string UriRand = "icc://rand";
    public const string UriTimer = "icc://timer";
    public const string UriWhiteboard = "icc://whiteboard";
    public const string UriFold = "icc://fold";
    public const string UriUnfold = "icc://unfold";

    // Win32 API for window monitoring
    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc enumProc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetShellWindow();

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern int GetWindowThreadProcessId(IntPtr hWnd, out int lpdwProcessId);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    // LanMountainDesktop process name (adjust if different)
    private const string LanMountainProcessName = "LanMountainDesktop";

    public event EventHandler<bool>? FullscreenStateChanged;

    public IccCeProcessService(IccCeSettingsService settingsService)
    {
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
    }

    public bool IsIccCeRunning
    {
        get
        {
            lock (_lock)
            {
                return _iccProcess != null && !_iccProcess.HasExited;
            }
        }
    }

    public void StartMonitoring()
    {
        if (_isDisposed) return;

        _monitorCts = new CancellationTokenSource();
        _monitorTask = Task.Run(() => MonitorLoop(_monitorCts.Token));
    }

    public void StopMonitoring()
    {
        _monitorCts?.Cancel();
    }

    private async Task MonitorLoop(CancellationToken cancellationToken)
    {
        var settings = _settingsService.GetSettings();
        var intervalMs = settings.MonitorIntervalMs > 0 ? settings.MonitorIntervalMs : 500;

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(intervalMs, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            var isInFullscreen = CheckIfLanMountainIsFullscreen();

            if (isInFullscreen != _wasInFullscreen)
            {
                _wasInFullscreen = isInFullscreen;

                if (isInFullscreen && settings.AutoFold)
                {
                    SendIccCommand(UriFold);
                }
                else if (!isInFullscreen && settings.AutoUnfold)
                {
                    SendIccCommand(UriUnfold);
                }

                FullscreenStateChanged?.Invoke(this, isInFullscreen);
            }
        }
    }

    private bool CheckIfLanMountainIsFullscreen()
    {
        var lanMountainWindow = FindLanMountainWindow();
        if (lanMountainWindow == IntPtr.Zero)
        {
            return false;
        }

        if (!IsWindowVisible(lanMountainWindow))
        {
            return false;
        }

        // Get the screen bounds
        var shellWindow = GetShellWindow();
        if (shellWindow == IntPtr.Zero)
        {
            return false;
        }

        if (!GetWindowRect(lanMountainWindow, out var windowRect))
        {
            return false;
        }

        // Get the foreground window to check if LanMountainDesktop is active
        var foregroundWindow = GetForegroundWindow();
        if (foregroundWindow != lanMountainWindow)
        {
            // Not in foreground, check if it's minimized or in background
            return false;
        }

        // Check if window covers the entire screen
        int screenWidth = GetSystemMetrics(0); // SM_CXSCREEN
        int screenHeight = GetSystemMetrics(1); // SM_CYSCREEN

        var windowWidth = windowRect.Right - windowRect.Left;
        var windowHeight = windowRect.Bottom - windowRect.Top;

        // Consider it fullscreen if window size matches screen size (with small tolerance)
        const int tolerance = 8;
        return windowWidth >= screenWidth - tolerance &&
               windowHeight >= screenHeight - tolerance &&
               windowRect.Left <= tolerance &&
               windowRect.Top <= tolerance;
    }

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    private IntPtr FindLanMountainWindow()
    {
        var windows = new List<IntPtr>();

        EnumWindows((hWnd, lParam) =>
        {
            if (!IsWindowVisible(hWnd))
                return true;

            var length = GetWindowTextLength(hWnd);
            if (length == 0)
                return true;

            var sb = new System.Text.StringBuilder(length + 1);
            GetWindowText(hWnd, sb, sb.Capacity);
            var title = sb.ToString();

            // Check if window belongs to LanMountainDesktop process
            GetWindowThreadProcessId(hWnd, out var processId);

            try
            {
                var process = Process.GetProcessById(processId);
                if (process.ProcessName.Contains(LanMountainProcessName, StringComparison.OrdinalIgnoreCase))
                {
                    windows.Add(hWnd);
                }
            }
            catch
            {
                // Process may have exited
            }

            return true;
        }, IntPtr.Zero);

        // Return the main window (usually the first or largest one)
        if (windows.Count == 0)
            return IntPtr.Zero;

        // Prefer the visible, non-minimized window
        foreach (var hWnd in windows)
        {
            if (GetWindowRect(hWnd, out var rect))
            {
                if (rect.Right - rect.Left > 100 && rect.Bottom - rect.Top > 100)
                {
                    return hWnd;
                }
            }
        }

        return windows[0];
    }

    public bool LaunchIccCe()
    {
        var settings = _settingsService.GetSettings();
        var iccPath = ResolveIccPath(settings.IccPath);

        if (string.IsNullOrEmpty(iccPath) || !File.Exists(iccPath))
        {
            return false;
        }

        try
        {
            lock (_lock)
            {
                if (_iccProcess != null && !_iccProcess.HasExited)
                {
                    return true; // Already running
                }

                _iccProcess = Process.Start(new ProcessStartInfo
                {
                    FileName = iccPath,
                    UseShellExecute = true
                });
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    public void SendIccCommand(string uri)
    {
        var settings = _settingsService.GetSettings();

        // Auto-launch ICC-CE if needed and allowed
        if (settings.AutoLaunch && !IsIccCeRunning)
        {
            if (!LaunchIccCe())
            {
                return;
            }
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = uri,
                UseShellExecute = true
            });
        }
        catch
        {
            // Silently fail - ICC-CE might not be installed
        }
    }

    public void SendRandone() => SendIccCommand(UriRandone);
    public void SendRand() => SendIccCommand(UriRand);
    public void SendTimer() => SendIccCommand(UriTimer);
    public void SendWhiteboard() => SendIccCommand(UriWhiteboard);

    private string? ResolveIccPath(string? configuredPath)
    {
        if (!string.IsNullOrWhiteSpace(configuredPath) && File.Exists(configuredPath))
        {
            return configuredPath;
        }

        // Common installation paths for ICC-CE
        var possiblePaths = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ICC-CE", "ICC-CE.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "ICC-CE", "ICC-CE.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "ICC-CE", "ICC-CE.exe"),
        };

        foreach (var path in possiblePaths)
        {
            if (File.Exists(path))
            {
                return path;
            }
        }

        return configuredPath;
    }

    public void Dispose()
    {
        if (_isDisposed) return;
        _isDisposed = true;

        _monitorCts?.Cancel();
        _monitorCts?.Dispose();

        lock (_lock)
        {
            if (_iccProcess != null && !_iccProcess.HasExited)
            {
                try
                {
                    _iccProcess.Kill();
                }
                catch
                {
                }
            }
            _iccProcess?.Dispose();
        }
    }
}
