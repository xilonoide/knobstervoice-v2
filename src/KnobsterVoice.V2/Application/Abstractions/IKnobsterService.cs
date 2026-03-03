using KnobsterWrapper;

namespace KnobsterVoice.V2.Application.Abstractions;

public interface IKnobsterService : IDisposable
{
    bool IsConnected { get; }

    IReadOnlyList<KnobsterDevice> Scan();

    bool Connect(KnobsterDevice device);

    KnobsterEvent Poll();

    int GetChannel();

    void Disconnect();
}
