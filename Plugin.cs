using System.IO;
using LanMountainDesktop.PluginSdk;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using IccCeLmdIntegration.Services;
using IccCeLmdIntegration.ViewModels;
using IccCeLmdIntegration.Views;
using IccCeLmdIntegration.Widgets;

namespace IccCeLmdIntegration;

[PluginEntrance]
public sealed class Plugin : PluginBase
{
    public override void Initialize(HostBuilderContext context, IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(services);

        var localizer = CreateLocalizer(context);

        services.AddSingleton(provider =>
        {
            var runtimeContext = provider.GetRequiredService<IPluginRuntimeContext>();
            Directory.CreateDirectory(runtimeContext.DataDirectory);
            return new IccCeSettingsService(runtimeContext.DataDirectory);
        });

        services.AddSingleton<IccCeProcessService>(provider =>
        {
            var settingsService = provider.GetRequiredService<IccCeSettingsService>();
            return new IccCeProcessService(settingsService);
        });

        services.AddTransient<IccCeSettingsViewModel>(provider =>
        {
            var settingsService = provider.GetRequiredService<IccCeSettingsService>();
            return new IccCeSettingsViewModel(settingsService, localizer);
        });

        services.AddPluginSettingsSection<IccCeSettingsView>(
            id: "iccce-settings",
            titleLocalizationKey: "settings.page_title",
            descriptionLocalizationKey: "plugin.description",
            iconKey: "Apps",
            sortOrder: 0);

        services.AddPluginDesktopComponent<IccCeLauncherWidget>(
            CreateLauncherComponentOptions(localizer));
    }

    private static PluginLocalizer CreateLocalizer(HostBuilderContext context)
    {
        var pluginDirectory = context.Properties.TryGetValue("LanMountainDesktop.PluginDirectory", out var directoryValue) &&
                              directoryValue is string resolvedPluginDirectory &&
                              !string.IsNullOrWhiteSpace(resolvedPluginDirectory)
            ? resolvedPluginDirectory
            : AppContext.BaseDirectory;

        var properties = context.Properties
            .Where(pair => pair.Key is string)
            .ToDictionary(pair => (string)pair.Key, pair => (object?)pair.Value, System.StringComparer.OrdinalIgnoreCase);

        return new PluginLocalizer(pluginDirectory, PluginLocalizer.ResolveLanguageCode(properties));
    }

    private static PluginDesktopComponentOptions CreateLauncherComponentOptions(PluginLocalizer localizer)
    {
        return new PluginDesktopComponentOptions
        {
            ComponentId = "IccCeLmdIntegration.Launcher",
            DisplayName = localizer.GetString("widget.display_name", "ICC-CE 速开"),
            DisplayNameLocalizationKey = "widget.display_name",
            IconKey = "Apps",
            Category = localizer.GetString("widget.category", "ICC-CE"),
            MinWidthCells = 2,
            MinHeightCells = 2,
            AllowDesktopPlacement = true,
            AllowStatusBarPlacement = true,
            ResizeMode = PluginDesktopComponentResizeMode.Proportional,
            CornerRadiusPreset = PluginCornerRadiusPreset.Default
        };
    }
}
