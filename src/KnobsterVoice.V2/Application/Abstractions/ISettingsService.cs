namespace KnobsterVoice.V2.Application.Abstractions;

public interface ISettingsService
{
    ApplicationSettings GetSettings();
    void SaveSettings(ApplicationSettings settings);
    void ReloadSettings();
}

public class ApplicationSettings
{
    public bool ShowLogOnStartup { get; set; }
    public bool ConnectOnStartup { get; set; }
    public int SearchTimeoutSeconds { get; set; }
    public int ClipboardReadIntervalMs { get; set; }
    public int PollingNoEventDelayMs { get; set; }
}
