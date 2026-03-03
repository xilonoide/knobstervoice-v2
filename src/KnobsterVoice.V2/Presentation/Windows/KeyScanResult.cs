namespace KnobsterVoice.V2.Presentation.Windows;

public sealed class KeyScanResult
{
    public bool LeftControl { get; set; }
    public bool LeftAlt { get; set; }
    public bool LeftShift { get; set; }
    public bool RightControl { get; set; }
    public bool RightAlt { get; set; }
    public bool RightShift { get; set; }
    public int KeyValue { get; set; }
}
