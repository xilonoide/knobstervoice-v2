using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using KeyModel = KnobsterVoice.V2.Presentation.Editor.Key;

namespace KnobsterVoice.V2.Presentation.Windows;

public partial class KeyScanWindow : Window
{
    private readonly List<KeyModel> _availableKeys;
    private readonly HashSet<int> _modifierKeyValues = new()
    {
        (int)System.Windows.Forms.Keys.LControlKey,
        (int)System.Windows.Forms.Keys.LMenu,
        (int)System.Windows.Forms.Keys.LShiftKey,
        (int)System.Windows.Forms.Keys.RControlKey,
        (int)System.Windows.Forms.Keys.RMenu,
        (int)System.Windows.Forms.Keys.RShiftKey,
    };

    public KeyScanResult Result { get; private set; } = new() { KeyValue = (int)System.Windows.Forms.Keys.None };

    public KeyScanWindow(string controlName, IReadOnlyCollection<KeyModel> keys)
    {
        InitializeComponent();
        _availableKeys = keys.ToList();
        txtTitle.Text = $"Scanning keys for {controlName}";
        Loaded += (_, _) => Focus();
        WriteKeys();
    }

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        var key = e.Key == System.Windows.Input.Key.System ? e.SystemKey : e.Key;

        switch (key)
        {
            case System.Windows.Input.Key.LeftCtrl:
                Result.LeftControl = true;
                break;
            case System.Windows.Input.Key.LeftAlt:
                Result.LeftAlt = true;
                break;
            case System.Windows.Input.Key.LeftShift:
                Result.LeftShift = true;
                break;
            case System.Windows.Input.Key.RightCtrl:
                Result.RightControl = true;
                break;
            case System.Windows.Input.Key.RightAlt:
                Result.RightAlt = true;
                break;
            case System.Windows.Input.Key.RightShift:
                Result.RightShift = true;
                break;
            default:
                var winFormsKey = KeyInterop.VirtualKeyFromKey(key);
                if (_availableKeys.Any(it => it.KeyValue == winFormsKey))
                {
                    Result.KeyValue = winFormsKey;
                }
                break;
        }

        WriteKeys();
        e.Handled = true;
    }

    private void WriteKeys()
    {
        lblLeftControl.FontWeight = Result.LeftControl ? FontWeights.Bold : FontWeights.Normal;
        lblLeftAlt.FontWeight = Result.LeftAlt ? FontWeights.Bold : FontWeights.Normal;
        lblLeftShift.FontWeight = Result.LeftShift ? FontWeights.Bold : FontWeights.Normal;
        lblRightControl.FontWeight = Result.RightControl ? FontWeights.Bold : FontWeights.Normal;
        lblRightAlt.FontWeight = Result.RightAlt ? FontWeights.Bold : FontWeights.Normal;
        lblRightShift.FontWeight = Result.RightShift ? FontWeights.Bold : FontWeights.Normal;

        var keyDisplay = _availableKeys.FirstOrDefault(it => it.KeyValue == Result.KeyValue)?.DisplayName;
        txtKeys.Text = string.IsNullOrWhiteSpace(keyDisplay) ? "No key selected" : keyDisplay;
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        Result = new KeyScanResult { KeyValue = (int)System.Windows.Forms.Keys.None };
        WriteKeys();
    }

    private void OkButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}



