namespace KnobsterVoice.V2.Application.Abstractions;

public interface ITrayIconService : IDisposable
{
    void Initialize(Action onConnect, Action onDisconnect, Action onSettings, Action onEditor, Action onShowLog, Action onExit);

    void SetStatus(TrayStatus status);
}