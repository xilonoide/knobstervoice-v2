using System.IO;
using KnobsterVoice.V2.Application.Abstractions;

namespace KnobsterVoice.V2.Infrastructure.Logging;

public sealed class EventLogger : IEventLogger
{
    private readonly string _logFilePath;

    public EventLogger()
    {
        _logFilePath = Path.Combine(AppContext.BaseDirectory, "log.txt");
    }

    public void LogEvent(string message)
    {
        try
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            var logEntry = $"[{timestamp}] {message}";

            File.AppendAllText(_logFilePath, logEntry + Environment.NewLine);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error writing to log file: {ex.Message}");
        }
    }

    public static void ClearLog()
    {
        try
        {
            var logFilePath = Path.Combine(AppContext.BaseDirectory, "log.txt");
            if (File.Exists(logFilePath))
            {
                File.Delete(logFilePath);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error clearing log file: {ex.Message}");
        }
    }
}
