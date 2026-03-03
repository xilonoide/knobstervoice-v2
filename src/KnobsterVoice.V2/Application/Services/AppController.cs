using KnobsterVoice.V2.Application.Abstractions;
using KnobsterWrapper;

namespace KnobsterVoice.V2.Application.Services;

public sealed class AppController : IAppController
{
    private readonly ITrayIconService _trayIconService;
    private readonly IExitConfirmationService _exitConfirmationService;
    private readonly IKnobsterService _knobsterService;
    private readonly IEventLogger _eventLogger;
    private readonly ISettingsService _settingsService;
    private readonly IStringEncoder _crockbase32Service;
    private readonly IClipboardKnobsterActionProvider _clipboardKnobsterActionProvider;
    private readonly IKeyboardInputSender _keyboardInputSender;
    private CancellationTokenSource? _pollingCancellationTokenSource;
    private Task? _pollingTask;
    private int _isConnecting;
    private bool _isDisposed;

    public AppController(
        ITrayIconService trayIconService,
        IExitConfirmationService exitConfirmationService,
        IKnobsterService knobsterService,
        IEventLogger eventLogger,
        ISettingsService settingsService,
        IStringEncoder crockbase32Service,
        IClipboardKnobsterActionProvider clipboardKnobsterActionProvider,
        IKeyboardInputSender keyboardInputSender)
    {
        _trayIconService = trayIconService;
        _exitConfirmationService = exitConfirmationService;
        _knobsterService = knobsterService;
        _eventLogger = eventLogger;
        _settingsService = settingsService;
        _crockbase32Service = crockbase32Service;
        _clipboardKnobsterActionProvider = clipboardKnobsterActionProvider;
        _keyboardInputSender = keyboardInputSender;
    }

    public void Initialize()
    {
        _trayIconService.Initialize(HandleConnect, HandleDisconnect, HandleSettings, HandleEditor, HandleShowLog, HandleExit);
    }

    public void Connect()
    {
        HandleConnect();
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        StopPolling();
        _knobsterService.Dispose();
        _trayIconService.Dispose();
        _isDisposed = true;
    }

    private void HandleConnect()
    {
        if (Interlocked.Exchange(ref _isConnecting, 1) == 1)
        {
            return;
        }

        _ = Task.Run(ConnectAsync);
    }

    private async Task ConnectAsync()
    {
        try
        {
            if (_knobsterService.IsConnected)
            {
                return;
            }

            _trayIconService.SetStatus(TrayStatus.Searching);
            _eventLogger.LogEvent("Searching for knobsters...");

            IReadOnlyList<KnobsterDevice> devices = Array.Empty<KnobsterDevice>();
            var settings = _settingsService.GetSettings();
            var scanEndAt = DateTime.UtcNow + TimeSpan.FromSeconds(settings.SearchTimeoutSeconds);

            while (DateTime.UtcNow < scanEndAt)
            {
                devices = _knobsterService.Scan();
                if (devices.Count > 0)
                {
                    break;
                }

                await Task.Delay(100);
            }

            if (devices.Count == 0)
            {
                _trayIconService.SetStatus(TrayStatus.Disconnected);
                _eventLogger.LogEvent("No knobsters where found to connect to");
                return;
            }

            _eventLogger.LogEvent($"Found {devices.Count} knobsters");
            _eventLogger.LogEvent("Connecting to first knobster we found");

            if (!_knobsterService.Connect(devices[0]))
            {
                for (var i = 0; i < devices.Count; i++)
                {
                    devices[i].Dispose();
                }

                _trayIconService.SetStatus(TrayStatus.Disconnected);
                _eventLogger.LogEvent("Failed to connect to Knobster");
                return;
            }

            for (var i = 1; i < devices.Count; i++)
            {
                devices[i].Dispose();
            }

            _trayIconService.SetStatus(TrayStatus.Connected);
            _eventLogger.LogEvent("Connected to Knobster, waiting for events...");
            StartPolling();
        }
        finally
        {
            Interlocked.Exchange(ref _isConnecting, 0);
        }
    }

    private void HandleDisconnect()
    {
        _ = Task.Run(DisconnectAsync);
    }

    private async Task DisconnectAsync()
    {
        StopPolling();
        _knobsterService.Disconnect();
        _trayIconService.SetStatus(TrayStatus.Disconnected);
        _eventLogger.LogEvent("Disconnected from Knobster");
    }

    private void HandleSettings()
    {
        var settingsWindow = new KnobsterVoice.V2.Presentation.Windows.SettingsWindow(_settingsService);
        settingsWindow.Show();
    }

    private void HandleEditor()
    {
        var profileEditor = new KnobsterVoice.V2.Presentation.Windows.ProfileEditorWindow(_crockbase32Service);
        profileEditor.Show();
    }

    private void HandleShowLog()
    {
        var logViewWindow = new KnobsterVoice.V2.Presentation.Windows.LogViewWindow();
        logViewWindow.Show();
    }

    private void HandleExit()
    {
        if (!_exitConfirmationService.ConfirmExit())
        {
            return;
        }

        System.Windows.Application.Current.Shutdown();
    }

    private void StartPolling()
    {
        StopPolling();

        _pollingCancellationTokenSource = new CancellationTokenSource();
        _pollingTask = Task.Run(() => PollAsync(_pollingCancellationTokenSource.Token));
    }

    private void StopPolling()
    {
        if (_pollingCancellationTokenSource is null)
        {
            return;
        }

        _pollingCancellationTokenSource.Cancel();

        try
        {
            _pollingTask?.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
            // Ignore exceptions from cancelled task
        }

        _pollingCancellationTokenSource.Dispose();
        _pollingCancellationTokenSource = null;
        _pollingTask = null;
    }

    private async Task PollAsync(CancellationToken cancellationToken)
    {
        var isPushing = false;
        var runtimeSettings = _settingsService.GetSettings();
        var clipboardReadIntervalMs = runtimeSettings.ClipboardReadIntervalMs > 0 ? runtimeSettings.ClipboardReadIntervalMs : 25;
        var pollingNoEventDelayMs = runtimeSettings.PollingNoEventDelayMs > 0 ? runtimeSettings.PollingNoEventDelayMs : 5;

        KnobsterParsedParts? parts = null;
        var nextClipboardReadAt = DateTime.MinValue;

        static async Task<bool> DelayWithCancellation(int milliseconds, CancellationToken token)
        {
            try
            {
                await Task.Delay(milliseconds, token);
                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
        }

        while (!cancellationToken.IsCancellationRequested && _knobsterService.IsConnected)
        {
            if (DateTime.UtcNow >= nextClipboardReadAt)
            {
                parts = _clipboardKnobsterActionProvider.TryGetParsedPartsFromClipboard();
                nextClipboardReadAt = DateTime.UtcNow.AddMilliseconds(clipboardReadIntervalMs);
            }

            if (parts is null)
            {
                if (!await DelayWithCancellation(pollingNoEventDelayMs, cancellationToken))
                {
                    return;
                }

                continue;
            }

            if (isPushing && parts.Value.PushPressed.HasData)
            {
                _keyboardInputSender.SendKeys(parts.Value.PushPressed, press: true, release: false);
            }

            var ev = _knobsterService.Poll();

            if (ev == KnobsterEvent.NoEvent)
            {
                if (!await DelayWithCancellation(pollingNoEventDelayMs, cancellationToken))
                {
                    return;
                }

                continue;
            }

            var actionToSend = default(KnobsterKeyAction);
            var shouldSend = false;

            switch (ev)
            {
                case KnobsterEvent.Channel:
                    _eventLogger.LogEvent($"Got channel: {(char)('A' + _knobsterService.GetChannel())}");
                    break;
                case KnobsterEvent.ButtonPressed:
                    isPushing = true;
                    _eventLogger.LogEvent("Button is pressed");
                    break;
                case KnobsterEvent.ButtonReleased:
                    _keyboardInputSender.SendKeys(parts.Value.PushPressed, press: false, release: true);
                    isPushing = false;
                    actionToSend = parts.Value.PushReleased;
                    shouldSend = true;
                    _eventLogger.LogEvent("Button is released");
                    break;
                case KnobsterEvent.DialMinorCw:
                    actionToSend = parts.Value.InnerCw;
                    shouldSend = true;
                    _eventLogger.LogEvent("Minor dial is turned clockwise");
                    break;
                case KnobsterEvent.DialMinorCcw:
                    actionToSend = parts.Value.InnerCcw;
                    shouldSend = true;
                    _eventLogger.LogEvent("Minor dial is turned counterclockwise");
                    break;
                case KnobsterEvent.DialMajorCw:
                    actionToSend = parts.Value.OuterCw;
                    shouldSend = true;
                    _eventLogger.LogEvent("Major dial is turned clockwise");
                    break;
                case KnobsterEvent.DialMajorCcw:
                    actionToSend = parts.Value.OuterCcw;
                    shouldSend = true;
                    _eventLogger.LogEvent("Major dial is turned counterclockwise");
                    break;
                case KnobsterEvent.ErrorNoResponse:
                case KnobsterEvent.ErrorTransfer:
                    _trayIconService.SetStatus(TrayStatus.Disconnected);
                    _eventLogger.LogEvent("Lost connection with the Knobster");
                    _knobsterService.Disconnect();
                    return;
            }

            if (shouldSend && actionToSend.HasData)
            {
                _keyboardInputSender.SendKeys(actionToSend, press: true, release: true);
            }
        }
    }
}