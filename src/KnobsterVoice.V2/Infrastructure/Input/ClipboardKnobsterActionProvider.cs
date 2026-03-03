using KnobsterVoice.V2.Application.Abstractions;

namespace KnobsterVoice.V2.Infrastructure.Input;

public sealed class ClipboardKnobsterActionProvider : IClipboardKnobsterActionProvider
{
    private readonly IStringEncoder _stringEncoder;

    public ClipboardKnobsterActionProvider(IStringEncoder stringEncoder)
    {
        _stringEncoder = stringEncoder;
    }

    public KnobsterParsedParts? TryGetParsedPartsFromClipboard()
    {
        var clipboard = GetClipboardText();
        if (string.IsNullOrWhiteSpace(clipboard))
        {
            return null;
        }

        byte[] decoded;
        try
        {
            decoded = _stringEncoder.Decode(clipboard);
        }
        catch
        {
            return null;
        }

        if (decoded.Length != 40)
        {
            return null;
        }

        var pushPressed = new KnobsterKeyAction(
            BuildModifierScancodes(ReadWord(decoded, 0), ReadWord(decoded, 2)),
            ReadWord(decoded, 4),
            0);

        var pushReleased = new KnobsterKeyAction(
            BuildModifierScancodes(ReadWord(decoded, 6), ReadWord(decoded, 8)),
            ReadWord(decoded, 10),
            0);

        var innerSpeed = ReadWord(decoded, 24);
        if (innerSpeed == 0) innerSpeed = 1;

        var innerCcw = new KnobsterKeyAction(
            BuildModifierScancodes(ReadWord(decoded, 12), ReadWord(decoded, 14)),
            ReadWord(decoded, 16),
            innerSpeed);

        var innerCw = new KnobsterKeyAction(
            BuildModifierScancodes(ReadWord(decoded, 18), ReadWord(decoded, 20)),
            ReadWord(decoded, 22),
            innerSpeed);

        var outerSpeed = ReadWord(decoded, 38);
        if (outerSpeed == 0) outerSpeed = 1;

        var outerCcw = new KnobsterKeyAction(
            BuildModifierScancodes(ReadWord(decoded, 26), ReadWord(decoded, 28)),
            ReadWord(decoded, 30),
            outerSpeed);

        var outerCw = new KnobsterKeyAction(
            BuildModifierScancodes(ReadWord(decoded, 32), ReadWord(decoded, 34)),
            ReadWord(decoded, 36),
            outerSpeed);

        return new KnobsterParsedParts(pushPressed, pushReleased, innerCcw, innerCw, outerCcw, outerCw);
    }

    private static ushort ReadWord(byte[] decoded, int offset)
    {
        return (ushort)(decoded[offset] | (decoded[offset + 1] << 8));
    }

    private static int NormalizeModifierValue(ushort value)
    {
        if (value >= '0' && value <= '7')
        {
            return value - '0';
        }

        return value;
    }

    private static KnobsterModifierScancodes BuildModifierScancodes(ushort leftCode, ushort rightCode)
    {
        const ushort SCANCODE_LCONTROL = 0x1D;
        const ushort SCANCODE_LALT = 0x38;
        const ushort SCANCODE_LSHIFT = 0x2A;
        const ushort SCANCODE_RCONTROL = 0x11D;
        const ushort SCANCODE_RALT = 0x138;
        const ushort SCANCODE_RSHIFT = 0x36;

        var left = NormalizeModifierValue(leftCode);
        var right = NormalizeModifierValue(rightCode);

        var one = (ushort)((left == 1 || left == 4 || left == 5 || left == 6) ? SCANCODE_LCONTROL : 0);
        var two = (ushort)((left == 2 || left == 4 || left == 5 || left == 7) ? SCANCODE_LALT : 0);
        var three = (ushort)((left == 3 || left == 5 || left == 6 || left == 7) ? SCANCODE_LSHIFT : 0);

        var four = (ushort)((right == 1 || right == 4 || right == 5 || right == 6) ? SCANCODE_RCONTROL : 0);
        var five = (ushort)((right == 2 || right == 4 || right == 5 || right == 7) ? SCANCODE_RALT : 0);
        var six = (ushort)((right == 3 || right == 5 || right == 6 || right == 7) ? SCANCODE_RSHIFT : 0);

        return new KnobsterModifierScancodes(one, two, three, four, five, six);
    }

    private static string GetClipboardText()
    {
        try
        {
            return System.Windows.Application.Current.Dispatcher.Invoke(() =>
                System.Windows.Clipboard.ContainsText() ? System.Windows.Clipboard.GetText() : string.Empty);
        }
        catch
        {
            return string.Empty;
        }
    }
}
