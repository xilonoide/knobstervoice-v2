namespace KnobsterVoice.V2.Application.Abstractions;

public readonly record struct KnobsterModifierScancodes(ushort One, ushort Two, ushort Three, ushort Four, ushort Five, ushort Six)
{
    public bool Any => One != 0 || Two != 0 || Three != 0 || Four != 0 || Five != 0 || Six != 0;
}

public readonly record struct KnobsterKeyAction(KnobsterModifierScancodes Modifiers, ushort Character, ushort Speed)
{
    public bool HasData => Modifiers.Any || Character != 32;
}

public readonly record struct KnobsterParsedParts(
    KnobsterKeyAction PushPressed,
    KnobsterKeyAction PushReleased,
    KnobsterKeyAction InnerCcw,
    KnobsterKeyAction InnerCw,
    KnobsterKeyAction OuterCcw,
    KnobsterKeyAction OuterCw);
