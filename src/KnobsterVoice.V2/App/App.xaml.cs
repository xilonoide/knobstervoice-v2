using System.Windows;
using KnobsterVoice.V2.Application.Abstractions;
using KnobsterVoice.V2.Application.Services;
using KnobsterVoice.V2.Infrastructure.Encoding;
using KnobsterVoice.V2.Infrastructure.Input;
using KnobsterVoice.V2.Infrastructure.Knobster;
using KnobsterVoice.V2.Infrastructure.Logging;
using KnobsterVoice.V2.Infrastructure.Settings;
using KnobsterVoice.V2.Infrastructure.Tray;
using KnobsterVoice.V2.Infrastructure.UI;
using KnobsterVoice.V2.Presentation.Windows;

namespace KnobsterVoice.V2;

public partial class App : System.Windows.Application
{
    private IAppController? _appController;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        EventLogger.ClearLog();

        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        IUiDispatcher uiDispatcher = new WpfUiDispatcher();
        ITrayIconService trayIconService = new TrayIconService(uiDispatcher);
        IExitConfirmationService exitConfirmationService = new ExitConfirmationService();
        IKnobsterService knobsterService = new KnobsterService();
        IEventLogger eventLogger = new EventLogger();
        ISettingsService settingsService = new SettingsService();
        IStringEncoder crockbase32Service = new Crockbase32Service();
        IClipboardKnobsterActionProvider clipboardKnobsterActionProvider = new ClipboardKnobsterActionProvider(crockbase32Service);
        IKeyboardInputSender keyboardInputSender = new WindowsKeyboardInputSender(eventLogger);

        _appController = new AppController(
            trayIconService,
            exitConfirmationService,
            knobsterService,
            eventLogger,
            settingsService,
            crockbase32Service,
            clipboardKnobsterActionProvider,
            keyboardInputSender);
        _appController.Initialize();

        var settings = settingsService.GetSettings();

        if (settings.ShowLogOnStartup)
        {
            var logViewWindow = new LogViewWindow();
            logViewWindow.Show();
        }

        if (settings.ConnectOnStartup)
        {
            _appController.Connect();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _appController?.Dispose();
        base.OnExit(e);
    }
}