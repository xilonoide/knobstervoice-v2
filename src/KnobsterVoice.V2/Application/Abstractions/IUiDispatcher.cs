namespace KnobsterVoice.V2.Application.Abstractions;

public interface IUiDispatcher
{
    void Invoke(Action action);
}