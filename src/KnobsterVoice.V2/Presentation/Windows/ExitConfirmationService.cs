using KnobsterVoice.V2.Application.Abstractions;

namespace KnobsterVoice.V2.Presentation.Windows;

public sealed class ExitConfirmationService : IExitConfirmationService
{
    public bool ConfirmExit()
    {
        var window = new ExitConfirmationWindow();
        var result = window.ShowDialog();
        return result == true;
    }
}