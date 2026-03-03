using KnobsterVoice.V2.Application.Abstractions;
using KnobsterWrapper;

namespace KnobsterVoice.V2.Infrastructure.Knobster;

public sealed class KnobsterService : IKnobsterService
{
    private KnobsterDevice? _currentDevice;
    private bool _isDisposed;

    public bool IsConnected => _currentDevice is not null;

    public IReadOnlyList<KnobsterDevice> Scan()
    {
        ThrowIfDisposed();
        return KnobsterWrapper.Knobster.Scan();
    }

    public bool Connect(KnobsterDevice device)
    {
        ThrowIfDisposed();

        Disconnect();

        if (!device.Connect())
        {
            return false;
        }

        _currentDevice = device;
        return true;
    }

    public KnobsterEvent Poll()
    {
        ThrowIfDisposed();

        if (_currentDevice is null)
        {
            return KnobsterEvent.NoEvent;
        }

        return _currentDevice.Poll();
    }

    public int GetChannel()
    {
        ThrowIfDisposed();

        if (_currentDevice is null)
        {
            return 0;
        }

        return _currentDevice.GetChannel();
    }

    public void Disconnect()
    {
        _currentDevice?.Dispose();
        _currentDevice = null;
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        Disconnect();
        _isDisposed = true;
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);
    }
}
