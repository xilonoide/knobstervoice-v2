namespace KnobsterVoice.V2.Application.Abstractions;

public interface IClipboardKnobsterActionProvider
{
    KnobsterParsedParts? TryGetParsedPartsFromClipboard();
}
