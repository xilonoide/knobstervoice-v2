using System.Windows;
using KnobsterVoice.V2.Presentation.Windows;

namespace KnobsterVoice.V2.Presentation.Dialogs;

public static class DarkMessageBox
{
    public static MessageBoxResult Show(string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon)
    {
        var primaryButtonText = button switch
        {
            MessageBoxButton.YesNo => "Yes",
            MessageBoxButton.YesNoCancel => "Yes",
            _ => "OK"
        };

        string? cancelButtonText = button switch
        {
            MessageBoxButton.OK => null,
            MessageBoxButton.OKCancel => "Cancel",
            MessageBoxButton.YesNo => "No",
            MessageBoxButton.YesNoCancel => "No",
            _ => "Cancel"
        };

        var dialog = new ExitConfirmationWindow(caption, messageBoxText, primaryButtonText, cancelButtonText);
        var accepted = dialog.ShowDialog() == true;

        return button switch
        {
            MessageBoxButton.OK => MessageBoxResult.OK,
            MessageBoxButton.OKCancel => accepted ? MessageBoxResult.OK : MessageBoxResult.Cancel,
            MessageBoxButton.YesNo => accepted ? MessageBoxResult.Yes : MessageBoxResult.No,
            MessageBoxButton.YesNoCancel => accepted ? MessageBoxResult.Yes : MessageBoxResult.No,
            _ => accepted ? MessageBoxResult.OK : MessageBoxResult.Cancel
        };
    }
}
