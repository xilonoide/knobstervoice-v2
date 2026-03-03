using System.IO;
using System.Windows;

namespace KnobsterVoice.V2.Presentation.Windows;

public partial class LogViewWindow : Window
{
    private readonly string _logFilePath;
    private FileSystemWatcher? _watcher;

    public LogViewWindow()
    {
        InitializeComponent();
        _logFilePath = Path.Combine(AppContext.BaseDirectory, "log.txt");
        LoadLogContent();
        SetupFileWatcher();
    }

    private void LoadLogContent()
    {
        try
        {
            if (File.Exists(_logFilePath))
            {
                var content = File.ReadAllText(_logFilePath);
                LogTextBox.Text = content;
                LogTextBox.ScrollToEnd();
            }
            else
            {
                LogTextBox.Text = "Log file not found.";
            }
        }
        catch (Exception ex)
        {
            LogTextBox.Text = $"Error reading log file: {ex.Message}";
        }
    }

    private void SetupFileWatcher()
    {
        try
        {
            var logDirectory = Path.GetDirectoryName(_logFilePath);
            var logFileName = Path.GetFileName(_logFilePath);

            _watcher = new FileSystemWatcher(logDirectory, logFileName)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size
            };

            _watcher.Changed += (sender, e) =>
            {
                Dispatcher.Invoke(LoadLogContent);
            };

            _watcher.EnableRaisingEvents = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error setting up file watcher: {ex.Message}");
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        _watcher?.Dispose();
        base.OnClosed(e);
    }
}
