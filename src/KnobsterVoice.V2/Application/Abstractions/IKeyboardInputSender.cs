namespace KnobsterVoice.V2.Application.Abstractions;

public interface IKeyboardInputSender
{
    void SendKeys(KnobsterKeyAction action, bool press, bool release);
}
