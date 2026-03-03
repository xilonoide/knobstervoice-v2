using System.Windows;
using KnobsterVoice.V2.Application.Abstractions;
using WpfMessageBox = KnobsterVoice.V2.Presentation.Dialogs.DarkMessageBox;

namespace KnobsterVoice.V2.Presentation.Windows;

public partial class SettingsWindow : Window
{
    private readonly ISettingsService _settingsService;

    public SettingsWindow(ISettingsService settingsService)
    {
        InitializeComponent();
        _settingsService = settingsService;
        LoadSettings();
    }

    private void LoadSettings()
    {
        var settings = _settingsService.GetSettings();
        ShowLogOnStartupCheckBox.IsChecked = settings.ShowLogOnStartup;
        ConnectOnStartupCheckBox.IsChecked = settings.ConnectOnStartup;
        SearchTimeoutTextBox.Text = settings.SearchTimeoutSeconds.ToString();
        ClipboardReadIntervalTextBox.Text = settings.ClipboardReadIntervalMs.ToString();
        PollingNoEventDelayTextBox.Text = settings.PollingNoEventDelayMs.ToString();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!int.TryParse(SearchTimeoutTextBox.Text, out var timeout) || timeout < 1 || timeout > 30)
            {
                WpfMessageBox.Show("Search timeout must be a number between 1 and 30.", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(ClipboardReadIntervalTextBox.Text, out var clipboardReadIntervalMs) || clipboardReadIntervalMs < 1 || clipboardReadIntervalMs > 500)
            {
                WpfMessageBox.Show("Clipboard read interval must be a number between 1 and 500 ms.", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(PollingNoEventDelayTextBox.Text, out var pollingNoEventDelayMs) || pollingNoEventDelayMs < 1 || pollingNoEventDelayMs > 200)
            {
                WpfMessageBox.Show("Polling no-event delay must be a number between 1 and 200 ms.", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var settings = new ApplicationSettings
            {
                ShowLogOnStartup = ShowLogOnStartupCheckBox.IsChecked ?? false,
                ConnectOnStartup = ConnectOnStartupCheckBox.IsChecked ?? false,
                SearchTimeoutSeconds = timeout,
                ClipboardReadIntervalMs = clipboardReadIntervalMs,
                PollingNoEventDelayMs = pollingNoEventDelayMs
            };

            _settingsService.SaveSettings(settings);
            _settingsService.ReloadSettings();
            Close();
        }
        catch (Exception ex)
        {
            WpfMessageBox.Show($"Error saving settings: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
