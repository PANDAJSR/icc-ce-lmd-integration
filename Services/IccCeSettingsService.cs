using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace IccCeLmdIntegration.Services;

public sealed class IccCeSettings
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    [JsonPropertyName("iccPath")]
    public string IccPath { get; set; } = string.Empty;

    [JsonPropertyName("autoLaunch")]
    public bool AutoLaunch { get; set; } = true;

    [JsonPropertyName("autoFold")]
    public bool AutoFold { get; set; } = true;

    [JsonPropertyName("autoUnfold")]
    public bool AutoUnfold { get; set; } = true;

    [JsonPropertyName("monitorIntervalMs")]
    public int MonitorIntervalMs { get; set; } = 500;

    public static IccCeSettings Load(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        if (!File.Exists(filePath))
        {
            return new IccCeSettings();
        }

        try
        {
            var json = File.ReadAllText(filePath).TrimStart('\uFEFF');
            var settings = JsonSerializer.Deserialize<IccCeSettings>(json, JsonOptions);
            return settings ?? new IccCeSettings();
        }
        catch
        {
            return new IccCeSettings();
        }
    }

    public void Save(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        try
        {
            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(this, JsonOptions);
            File.WriteAllText(filePath, json);
        }
        catch
        {
        }
    }
}

public sealed class IccCeSettingsService
{
    private readonly string _settingsPath;
    private IccCeSettings _settings;
    private readonly object _lock = new();

    public event EventHandler<IccCeSettings>? SettingsChanged;

    public IccCeSettingsService(string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        _settingsPath = Path.Combine(dataDirectory, "settings.json");
        _settings = IccCeSettings.Load(_settingsPath);
    }

    public IccCeSettings GetSettings()
    {
        lock (_lock)
        {
            return _settings;
        }
    }

    public void UpdateSettings(Action<IccCeSettings> updateAction)
    {
        ArgumentNullException.ThrowIfNull(updateAction);

        lock (_lock)
        {
            updateAction(_settings);
            _settings.Save(_settingsPath);
        }

        SettingsChanged?.Invoke(this, _settings);
    }

    public void UpdateIccPath(string path)
    {
        UpdateSettings(s => s.IccPath = path);
    }

    public void UpdateAutoLaunch(bool autoLaunch)
    {
        UpdateSettings(s => s.AutoLaunch = autoLaunch);
    }

    public void UpdateAutoFold(bool autoFold)
    {
        UpdateSettings(s => s.AutoFold = autoFold);
    }

    public void UpdateAutoUnfold(bool autoUnfold)
    {
        UpdateSettings(s => s.AutoUnfold = autoUnfold);
    }

    public void UpdateMonitorInterval(int intervalMs)
    {
        UpdateSettings(s => s.MonitorIntervalMs = Math.Clamp(intervalMs, 100, 5000));
    }
}
