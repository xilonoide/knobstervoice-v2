using System.Windows;

namespace KnobsterVoice.V2.Presentation.Windows;

public partial class ExitConfirmationWindow : Window
{
    public ExitConfirmationWindow(
        string title = "Confirm Exit",
        string message = "Do you want to exit Knobster Voice v2?",
        string primaryButtonText = "Exit",
        string? cancelButtonText = "Cancel")
    {
        InitializeComponent();
        Title = title;
        txtMessage.Text = message;
        btnPrimary.Content = primaryButtonText;
        if (string.IsNullOrWhiteSpace(cancelButtonText))
        {
            btnCancel.Visibility = Visibility.Collapsed;
            btnPrimary.Margin = new Thickness(0);
        }
        else
        {
            btnCancel.Content = cancelButtonText;
        }
    }

    private void ExitButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}