namespace KnobsterVoice.V2.Application.Abstractions;

public interface IStringEncoder
{
    string Encode(byte[] buffer);
    byte[] Decode(string input);
}
