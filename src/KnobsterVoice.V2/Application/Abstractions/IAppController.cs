namespace KnobsterVoice.V2.Application.Abstractions;

public interface IAppController : IDisposable
{
    void Initialize();
    void Connect();
}