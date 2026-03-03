using System.IO;
using System.Text.Json;
using KnobsterVoice.V2.Application.Abstractions;

namespace KnobsterVoice.V2.Infrastructure.Settings;

public sealed class SettingsService : ISettingsService
{
    private readonly string _settingsFilePath;
    private ApplicationSettings _currentSettings;

    public SettingsService()
    {
        _settingsFilePath = Path.Combine(AppContext.BaseDirectory, "settings.json");
        _currentSettings = LoadSettingsFromDisk();
    }

    public ApplicationSettings GetSettings()
    {
        return _currentSettings;
    }

    public void SaveSettings(ApplicationSettings settings)
    {
        _currentSettings = settings;
        try
        {
            var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_settingsFilePath, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving settings: {ex.Message}");
        }
    }

    public void ReloadSettings()
    {
        _currentSettings = LoadSettingsFromDisk();
    }

    private ApplicationSettings LoadSettingsFromDisk()
    {
        try
        {
            if (File.Exists(_settingsFilePath))
            {
                var json = File.ReadAllText(_settingsFilePath);
                var settings = JsonSerializer.Deserialize<ApplicationSettings>(json);
                if (settings is null)
                {
                    return GetDefaultSettings();
                }

                if (settings.ClipboardReadIntervalMs <= 0)
                {
                    settings.ClipboardReadIntervalMs = 25;
                }

                if (settings.PollingNoEventDelayMs <= 0)
                {
                    settings.PollingNoEventDelayMs = 5;
                }

                return settings;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading settings: {ex.Message}");
        }

        return GetDefaultSettings();
    }

    private static ApplicationSettings GetDefaultSettings()
    {
        return new ApplicationSettings
        {
            ShowLogOnStartup = false,
            ConnectOnStartup = false,
            SearchTimeoutSeconds = 10,
            ClipboardReadIntervalMs = 25,
            PollingNoEventDelayMs = 5
        };
    }
}
