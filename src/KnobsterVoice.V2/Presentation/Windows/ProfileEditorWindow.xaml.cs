using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text;
using System.Windows;
using KnobsterVoice.V2.Application.Abstractions;
using KnobsterVoice.V2.Presentation.Editor;
using KnobsterVoice.V2.Presentation.Editor.Xml;
using CommandModel = KnobsterVoice.V2.Presentation.Editor.Command;
using KeyModel = KnobsterVoice.V2.Presentation.Editor.Key;
using WpfCheckBox = System.Windows.Controls.CheckBox;
using WpfComboBox = System.Windows.Controls.ComboBox;
using WpfMessageBox = KnobsterVoice.V2.Presentation.Dialogs.DarkMessageBox;
using WpfClipboard = System.Windows.Clipboard;

namespace KnobsterVoice.V2.Presentation.Windows;

public partial class ProfileEditorWindow : Window
{
    private readonly IStringEncoder _crockbase32Service;
    private readonly ObservableCollection<CommandModel> _commands = new();
    private readonly List<KeyModel> _keys;
    private bool _edited;
    private bool _editedCommand;
    private string? _fileName;

    public ProfileEditorWindow(IStringEncoder crockbase32Service)
    {
        _crockbase32Service = crockbase32Service;
        InitializeComponent();

        _keys = new KnobsterVoice.V2.Presentation.Editor.Keys().List.Where(it => it.ShowInCombo).ToList();

        BindKeyCombos();
        CommandsList.ItemsSource = _commands;
        ResetButtons();
        UpdateWindowTitle();
    }

    private void BindKeyCombos()
    {
        var combos = new[] { PushKey, ReleaseKey, InnerCCWKey, InnerCWKey, OuterCCWKey, OuterCWKey };
        foreach (var combo in combos)
        {
            combo.ItemsSource = _keys;
            combo.DisplayMemberPath = nameof(KeyModel.DisplayName);
            combo.SelectedValuePath = nameof(KeyModel.KeyValue);
            combo.SelectedIndex = 0;
        }
    }

    private string Encode()
    {
        var result = string.Empty;

        result += (char)Modificator.Get(PushModificatorControlLeft.IsChecked == true, PushModificatorAltLeft.IsChecked == true, PushModificatorShiftLeft.IsChecked == true);
        result += (char)Modificator.Get(PushModificatorControlRight.IsChecked == true, PushModificatorAltRight.IsChecked == true, PushModificatorShiftRight.IsChecked == true);
        result += (char)(((KeyModel?)PushKey.SelectedItem)?.KeyValue ?? 0);

        result += (char)Modificator.Get(ReleaseModificatorControlLeft.IsChecked == true, ReleaseModificatorAltLeft.IsChecked == true, ReleaseModificatorShiftLeft.IsChecked == true);
        result += (char)Modificator.Get(ReleaseModificatorControlRight.IsChecked == true, ReleaseModificatorAltRight.IsChecked == true, ReleaseModificatorShiftRight.IsChecked == true);
        result += (char)(((KeyModel?)ReleaseKey.SelectedItem)?.KeyValue ?? 0);

        result += (char)Modificator.Get(InnerCCWModificatorControlLeft.IsChecked == true, InnerCCWModificatorAltLeft.IsChecked == true, InnerCCWModificatorShiftLeft.IsChecked == true);
        result += (char)Modificator.Get(InnerCCWModificatorControlRight.IsChecked == true, InnerCCWModificatorAltRight.IsChecked == true, InnerCCWModificatorShiftRight.IsChecked == true);
        result += (char)(((KeyModel?)InnerCCWKey.SelectedItem)?.KeyValue ?? 0);

        result += (char)Modificator.Get(InnerCWModificatorControlLeft.IsChecked == true, InnerCWModificatorAltLeft.IsChecked == true, InnerCWModificatorShiftLeft.IsChecked == true);
        result += (char)Modificator.Get(InnerCWModificatorControlRight.IsChecked == true, InnerCWModificatorAltRight.IsChecked == true, InnerCWModificatorShiftRight.IsChecked == true);
        result += (char)(((KeyModel?)InnerCWKey.SelectedItem)?.KeyValue ?? 0);

        result += (char)Math.Max(1, (int)InnerSpeed.Value);

        result += (char)Modificator.Get(OuterCCWModificatorControlLeft.IsChecked == true, OuterCCWModificatorAltLeft.IsChecked == true, OuterCCWModificatorShiftLeft.IsChecked == true);
        result += (char)Modificator.Get(OuterCCWModificatorControlRight.IsChecked == true, OuterCCWModificatorAltRight.IsChecked == true, OuterCCWModificatorShiftRight.IsChecked == true);
        result += (char)(((KeyModel?)OuterCCWKey.SelectedItem)?.KeyValue ?? 0);

        result += (char)Modificator.Get(OuterCWModificatorControlLeft.IsChecked == true, OuterCWModificatorAltLeft.IsChecked == true, OuterCWModificatorShiftLeft.IsChecked == true);
        result += (char)Modificator.Get(OuterCWModificatorControlRight.IsChecked == true, OuterCWModificatorAltRight.IsChecked == true, OuterCWModificatorShiftRight.IsChecked == true);
        result += (char)(((KeyModel?)OuterCWKey.SelectedItem)?.KeyValue ?? 0);

        result += (char)Math.Max(1, (int)OuterSpeed.Value);

        var bytes = Encoding.Unicode.GetBytes(result);
        var encoded = _crockbase32Service.Encode(bytes);
        return encoded;
    }

    private void Decode(string token)
    {
        byte[] decoded;
        try
        {
            decoded = _crockbase32Service.Decode(token);
        }
        catch
        {
            return;
        }

        if (decoded.Length != 40)
        {
            txtDecode.Text = "Invalid code";
            return;
        }

        PushModificatorControlLeft.IsChecked = Modificator.CheckControl(decoded[0]);
        PushModificatorAltLeft.IsChecked = Modificator.CheckAlt(decoded[0]);
        PushModificatorShiftLeft.IsChecked = Modificator.CheckShift(decoded[0]);
        PushModificatorControlRight.IsChecked = Modificator.CheckControl(decoded[2]);
        PushModificatorAltRight.IsChecked = Modificator.CheckAlt(decoded[2]);
        PushModificatorShiftRight.IsChecked = Modificator.CheckShift(decoded[2]);
        SetSelectedKeyByValue(PushKey, BitConverter.ToInt16(decoded, 4));

        ReleaseModificatorControlLeft.IsChecked = Modificator.CheckControl(decoded[6]);
        ReleaseModificatorAltLeft.IsChecked = Modificator.CheckAlt(decoded[6]);
        ReleaseModificatorShiftLeft.IsChecked = Modificator.CheckShift(decoded[6]);
        ReleaseModificatorControlRight.IsChecked = Modificator.CheckControl(decoded[8]);
        ReleaseModificatorAltRight.IsChecked = Modificator.CheckAlt(decoded[8]);
        ReleaseModificatorShiftRight.IsChecked = Modificator.CheckShift(decoded[8]);
        SetSelectedKeyByValue(ReleaseKey, BitConverter.ToInt16(decoded, 10));

        InnerCCWModificatorControlLeft.IsChecked = Modificator.CheckControl(decoded[12]);
        InnerCCWModificatorAltLeft.IsChecked = Modificator.CheckAlt(decoded[12]);
        InnerCCWModificatorShiftLeft.IsChecked = Modificator.CheckShift(decoded[12]);
        InnerCCWModificatorControlRight.IsChecked = Modificator.CheckControl(decoded[14]);
        InnerCCWModificatorAltRight.IsChecked = Modificator.CheckAlt(decoded[14]);
        InnerCCWModificatorShiftRight.IsChecked = Modificator.CheckShift(decoded[14]);
        SetSelectedKeyByValue(InnerCCWKey, BitConverter.ToInt16(decoded, 16));

        InnerCWModificatorControlLeft.IsChecked = Modificator.CheckControl(decoded[18]);
        InnerCWModificatorAltLeft.IsChecked = Modificator.CheckAlt(decoded[18]);
        InnerCWModificatorShiftLeft.IsChecked = Modificator.CheckShift(decoded[18]);
        InnerCWModificatorControlRight.IsChecked = Modificator.CheckControl(decoded[20]);
        InnerCWModificatorAltRight.IsChecked = Modificator.CheckAlt(decoded[20]);
        InnerCWModificatorShiftRight.IsChecked = Modificator.CheckShift(decoded[20]);
        SetSelectedKeyByValue(InnerCWKey, BitConverter.ToInt16(decoded, 22));
        InnerSpeed.Value = BitConverter.ToInt16(decoded, 24);

        OuterCCWModificatorControlLeft.IsChecked = Modificator.CheckControl(decoded[26]);
        OuterCCWModificatorAltLeft.IsChecked = Modificator.CheckAlt(decoded[26]);
        OuterCCWModificatorShiftLeft.IsChecked = Modificator.CheckShift(decoded[26]);
        OuterCCWModificatorControlRight.IsChecked = Modificator.CheckControl(decoded[28]);
        OuterCCWModificatorAltRight.IsChecked = Modificator.CheckAlt(decoded[28]);
        OuterCCWModificatorShiftRight.IsChecked = Modificator.CheckShift(decoded[28]);
        SetSelectedKeyByValue(OuterCCWKey, BitConverter.ToInt16(decoded, 30));

        OuterCWModificatorControlLeft.IsChecked = Modificator.CheckControl(decoded[32]);
        OuterCWModificatorAltLeft.IsChecked = Modificator.CheckAlt(decoded[32]);
        OuterCWModificatorShiftLeft.IsChecked = Modificator.CheckShift(decoded[32]);
        OuterCWModificatorControlRight.IsChecked = Modificator.CheckControl(decoded[34]);
        OuterCWModificatorAltRight.IsChecked = Modificator.CheckAlt(decoded[34]);
        OuterCWModificatorShiftRight.IsChecked = Modificator.CheckShift(decoded[34]);
        SetSelectedKeyByValue(OuterCWKey, BitConverter.ToInt16(decoded, 36));
        OuterSpeed.Value = BitConverter.ToInt16(decoded, 38);
    }

    private void SetSelectedKeyByValue(WpfComboBox comboBox, int keyValue)
    {
        comboBox.SelectedValue = keyValue;
        if (comboBox.SelectedIndex < 0)
        {
            comboBox.SelectedValue = _keys.First().KeyValue;
        }
    }

    private void SetEdited(bool value)
    {
        _edited = value;
        UpdateWindowTitle();
    }

    private void SetEditedCommand(bool value)
    {
        _editedCommand = value;
        if (!IsInitialized || btnUpdateCommand is null) return;
        btnUpdateCommand.Content = value ? "Update command" : "Save command";
    }

    private void UpdateWindowTitle()
    {
        var profileName = string.IsNullOrEmpty(_fileName) ? "New file" : System.IO.Path.GetFileName(_fileName);
        Title = $"Knobster Voice Encoder - {profileName}{(_edited ? "*" : string.Empty)}";
    }

    private void SaveOrUpdateCommand_Click(object sender, RoutedEventArgs e)
    {
        if (_editedCommand && CommandsList.SelectedIndex >= 0)
        {
            UpdateCommand();
            return;
        }

        SaveCommand();
    }

    private void UpdateCommand()
    {
        var token = Encode();
        _commands[CommandsList.SelectedIndex] = new CommandModel
        {
            Prefix = txtPrefix.Text,
            Category = txtCategory.Text,
            Say = txtSay.Text,
            Token = token,
            ThenSay = txtThenSay.Text,
            Volume = (int)trackVolume.Value,
            Pitch = (int)trackPitch.Value
        };

        RefreshCommandsList();
        txtEncode.Text = token;
        SetEdited(true);
        SetEditedCommand(false);
    }

    private void SaveCommand()
    {
        if (string.IsNullOrWhiteSpace(txtSay.Text))
        {
            WpfMessageBox.Show("'When I say' is empty", "Save command", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        var token = Encode();
        var newCommand = new CommandModel
        {
            Prefix = txtPrefix.Text,
            Category = txtCategory.Text,
            Say = txtSay.Text,
            Token = token,
            ThenSay = txtThenSay.Text,
            Volume = (int)trackVolume.Value,
            Pitch = (int)trackPitch.Value
        };

        if (_commands.Any(it => it.DisplayName == newCommand.DisplayName))
        {
            WpfMessageBox.Show("Can't add existing command", "New command", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        _commands.Add(newCommand);
        if (!string.IsNullOrWhiteSpace(txtCategory.Text) && !txtCategory.Items.Contains(txtCategory.Text)) txtCategory.Items.Add(txtCategory.Text);
        if (!string.IsNullOrWhiteSpace(txtPrefix.Text) && !txtPrefix.Items.Contains(txtPrefix.Text)) txtPrefix.Items.Add(txtPrefix.Text);

        txtEncode.Text = token;
        txtSay.Text = string.Empty;
        ResetButtonsOnly();
        SetEdited(true);
        SetEditedCommand(false);
    }

    private void RefreshCommandsList()
    {
        var selected = CommandsList.SelectedIndex;
        CommandsList.ItemsSource = null;
        CommandsList.ItemsSource = _commands;
        if (selected >= 0 && selected < _commands.Count) CommandsList.SelectedIndex = selected;
    }

    private void NewCommand_Click(object sender, RoutedEventArgs e)
    {
        if (_editedCommand)
        {
            var confirm = WpfMessageBox.Show("I will reset all keys, checkboxes and sliders. Are you sure?", "New command", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.OK) return;
        }

        txtCategory.Text = string.Empty;
        txtPrefix.Text = string.Empty;
        trackVolume.Value = trackVolume.Maximum;
        trackPitch.Value = 0;
        ResetButtonsOnly();
        SetEditedCommand(false);
    }

    private void RemoveCommand_Click(object sender, RoutedEventArgs e)
    {
        if (CommandsList.SelectedIndex < 0) return;
        var confirm = WpfMessageBox.Show("I will remove this command. Are you sure?", "Remove", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.OK) return;

        _commands.RemoveAt(CommandsList.SelectedIndex);
        SetEdited(true);
    }

    private void RemoveAllCommands_Click(object sender, RoutedEventArgs e)
    {
        if (_commands.Count == 0) return;
        var confirm = WpfMessageBox.Show("I will remove ALL commands. Are you sure?", "Remove all", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.OK) return;

        _commands.Clear();
        txtCategory.Items.Clear();
        txtPrefix.Items.Clear();
        SetEdited(true);
    }

    private void CommandsList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (CommandsList.SelectedItem is not CommandModel selected) return;

        Decode(selected.Token);
        txtEncode.Text = Encode();
        txtCategory.Text = selected.Category;
        txtPrefix.Text = selected.Prefix;
        txtSay.Text = selected.Say;
        txtThenSay.Text = selected.ThenSay;
        trackVolume.Value = selected.Volume;
        trackPitch.Value = selected.Pitch;
        SetEditedCommand(false);
    }

    private void DecodeButton_Click(object sender, RoutedEventArgs e) => Decode(txtDecode.Text);
    private void DecodeTextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e) => txtDecode.Foreground = System.Windows.Media.Brushes.White;

    private void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtEncode.Text))
        {
            WpfClipboard.Clear();
            return;
        }

        WpfClipboard.SetText(txtEncode.Text);
    }

    private void PasteButton_Click(object sender, RoutedEventArgs e)
    {
        if (!WpfClipboard.ContainsText()) return;
        txtDecode.Text = WpfClipboard.GetText();
        Decode(txtDecode.Text);
    }

    private void OpenEditableComboOnClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is not WpfComboBox combo) return;
        if (combo.IsDropDownOpen) return;

        combo.IsDropDownOpen = true;
        e.Handled = true;
    }

    private void SaveMenu_Click(object sender, RoutedEventArgs e) => SaveProfile();
    private void SaveAsMenu_Click(object sender, RoutedEventArgs e) => SaveProfileAs();

    private void SaveProfile()
    {
        if (_commands.Count == 0)
        {
            WpfMessageBox.Show("Empty command list. I can't save an empty profile.", "Save", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        if (string.IsNullOrEmpty(_fileName))
        {
            SaveProfileAs();
            return;
        }

        if (string.IsNullOrWhiteSpace(txtName.Text))
        {
            var confirm = WpfMessageBox.Show("Empty profile name. Are you sure?", "Save", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.OK) return;
        }

        var xDoc = new Exporter().GetXML(txtName.Text, new BindingList<CommandModel>(_commands.ToList()));
        xDoc.Save(_fileName);
        SetEdited(false);
    }

    private void SaveProfileAs()
    {
        if (_commands.Count == 0)
        {
            WpfMessageBox.Show("I can't save an empty profile. Empty command list.", "Save", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "VoiceAttack profile files (*.vap)|*.vap|All files (*.*)|*.*",
            FileName = string.IsNullOrWhiteSpace(txtName.Text) ? "New profile.vap" : $"{txtName.Text}.vap"
        };

        if (dlg.ShowDialog() != true) return;

        var xDoc = new Exporter().GetXML(txtName.Text, new BindingList<CommandModel>(_commands.ToList()));
        xDoc.Save(dlg.FileName);
        _fileName = dlg.FileName;
        SetEdited(false);
    }

    private void OpenProfileMenu_Click(object sender, RoutedEventArgs e)
    {
        if (_edited)
        {
            var confirm = WpfMessageBox.Show("I will discard changes. Are you sure?", "Open", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.OK) return;
        }

        var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "VoiceAttack profile files (*.vap)|*.vap|All files (*.*)|*.*" };
        if (dlg.ShowDialog() != true) return;

        var importer = new Importer(dlg.FileName);
        var imported = importer.GetBindings();

        _commands.Clear();
        foreach (var command in imported) _commands.Add(command);

        txtCategory.Items.Clear();
        foreach (var category in imported.Where(it => !string.IsNullOrEmpty(it.Category)).Select(it => it.Category).Distinct()) txtCategory.Items.Add(category);

        txtPrefix.Items.Clear();
        foreach (var prefix in imported.Where(it => !string.IsNullOrEmpty(it.Prefix)).Select(it => it.Prefix).Distinct()) txtPrefix.Items.Add(prefix);

        CommandsList.SelectedIndex = _commands.Count > 0 ? 0 : -1;
        txtEncode.Text = Encode();
        txtName.Text = importer.ProfileName;
        _fileName = dlg.FileName;
        SetEdited(false);
    }

    private void NewProfileMenu_Click(object sender, RoutedEventArgs e)
    {
        if (_edited)
        {
            var confirm = WpfMessageBox.Show("I will close this profile to create a new one. Are you sure?", "New profile", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.OK) return;
        }

        ResetButtons();
        _fileName = null;
        txtName.Text = string.Empty;
        txtSay.Text = string.Empty;
        txtPrefix.Text = string.Empty;
        txtPrefix.Items.Clear();
        txtCategory.Text = string.Empty;
        txtCategory.Items.Clear();
        txtThenSay.Text = string.Empty;
        trackVolume.Value = trackVolume.Maximum;
        trackPitch.Value = 0;
        _commands.Clear();
        SetEdited(false);
    }

    private void ExitMenu_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (!_edited) return;
        var confirm = WpfMessageBox.Show("Changes not saved. Are you sure?", "Exit", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        e.Cancel = confirm == MessageBoxResult.No;
    }

    private void Edited(object sender, RoutedEventArgs e) => SetEdited(true);
    private void EditedCommand(object sender, RoutedEventArgs e) => SetEditedCommand(true);

    private void ResetButtons()
    {
        CommandsList.SelectedIndex = -1;
        ResetButtonsOnly();
        txtSay.Text = string.Empty;
        txtThenSay.Text = string.Empty;
    }

    private void ResetButtonsOnly()
    {
        PushModificatorControlLeft.IsChecked = false;
        PushModificatorAltLeft.IsChecked = false;
        PushModificatorShiftLeft.IsChecked = false;
        PushModificatorControlRight.IsChecked = false;
        PushModificatorAltRight.IsChecked = false;
        PushModificatorShiftRight.IsChecked = false;
        PushKey.SelectedIndex = 0;

        ReleaseModificatorControlLeft.IsChecked = false;
        ReleaseModificatorAltLeft.IsChecked = false;
        ReleaseModificatorShiftLeft.IsChecked = false;
        ReleaseModificatorControlRight.IsChecked = false;
        ReleaseModificatorAltRight.IsChecked = false;
        ReleaseModificatorShiftRight.IsChecked = false;
        ReleaseKey.SelectedIndex = 0;

        InnerCCWModificatorControlLeft.IsChecked = false;
        InnerCCWModificatorAltLeft.IsChecked = false;
        InnerCCWModificatorShiftLeft.IsChecked = false;
        InnerCCWModificatorControlRight.IsChecked = false;
        InnerCCWModificatorAltRight.IsChecked = false;
        InnerCCWModificatorShiftRight.IsChecked = false;
        InnerCCWKey.SelectedIndex = 0;

        InnerCWModificatorControlLeft.IsChecked = false;
        InnerCWModificatorAltLeft.IsChecked = false;
        InnerCWModificatorShiftLeft.IsChecked = false;
        InnerCWModificatorControlRight.IsChecked = false;
        InnerCWModificatorAltRight.IsChecked = false;
        InnerCWModificatorShiftRight.IsChecked = false;
        InnerCWKey.SelectedIndex = 0;
        InnerSpeed.Value = 1;

        OuterCCWModificatorControlLeft.IsChecked = false;
        OuterCCWModificatorAltLeft.IsChecked = false;
        OuterCCWModificatorShiftLeft.IsChecked = false;
        OuterCCWModificatorControlRight.IsChecked = false;
        OuterCCWModificatorAltRight.IsChecked = false;
        OuterCCWModificatorShiftRight.IsChecked = false;
        OuterCCWKey.SelectedIndex = 0;

        OuterCWModificatorControlLeft.IsChecked = false;
        OuterCWModificatorAltLeft.IsChecked = false;
        OuterCWModificatorShiftLeft.IsChecked = false;
        OuterCWModificatorControlRight.IsChecked = false;
        OuterCWModificatorAltRight.IsChecked = false;
        OuterCWModificatorShiftRight.IsChecked = false;
        OuterCWKey.SelectedIndex = 0;
        OuterSpeed.Value = 1;
    }

    private void ApplyScanResult(KeyScanResult result, WpfCheckBox lCtrl, WpfCheckBox lAlt, WpfCheckBox lShift, WpfCheckBox rCtrl, WpfCheckBox rAlt, WpfCheckBox rShift, WpfComboBox keyCombo)
    {
        lCtrl.IsChecked = result.LeftControl;
        lAlt.IsChecked = result.LeftAlt;
        lShift.IsChecked = result.LeftShift;
        rCtrl.IsChecked = result.RightControl;
        rAlt.IsChecked = result.RightAlt;
        rShift.IsChecked = result.RightShift;

        SetSelectedKeyByValue(keyCombo, result.KeyValue);
        txtEncode.Text = Encode();
        SetEdited(true);
    }

    private void OpenScanAndApply(string title, Action<KeyScanResult> apply)
    {
        var scan = new KeyScanWindow(title, _keys);
        scan.Owner = this;
        if (scan.ShowDialog() == true) apply(scan.Result);
    }

    private void PushScan_Click(object sender, RoutedEventArgs e) => OpenScanAndApply("Push button", result => ApplyScanResult(result, PushModificatorControlLeft, PushModificatorAltLeft, PushModificatorShiftLeft, PushModificatorControlRight, PushModificatorAltRight, PushModificatorShiftRight, PushKey));
    private void ReleaseScan_Click(object sender, RoutedEventArgs e) => OpenScanAndApply("Release button", result => ApplyScanResult(result, ReleaseModificatorControlLeft, ReleaseModificatorAltLeft, ReleaseModificatorShiftLeft, ReleaseModificatorControlRight, ReleaseModificatorAltRight, ReleaseModificatorShiftRight, ReleaseKey));
    private void InnerCcwScan_Click(object sender, RoutedEventArgs e) => OpenScanAndApply("Inner Counter ClockWise", result => ApplyScanResult(result, InnerCCWModificatorControlLeft, InnerCCWModificatorAltLeft, InnerCCWModificatorShiftLeft, InnerCCWModificatorControlRight, InnerCCWModificatorAltRight, InnerCCWModificatorShiftRight, InnerCCWKey));
    private void InnerCwScan_Click(object sender, RoutedEventArgs e) => OpenScanAndApply("Inner Clock Wise", result => ApplyScanResult(result, InnerCWModificatorControlLeft, InnerCWModificatorAltLeft, InnerCWModificatorShiftLeft, InnerCWModificatorControlRight, InnerCWModificatorAltRight, InnerCWModificatorShiftRight, InnerCWKey));
    private void OuterCcwScan_Click(object sender, RoutedEventArgs e) => OpenScanAndApply("Outer Counter ClockWise", result => ApplyScanResult(result, OuterCCWModificatorControlLeft, OuterCCWModificatorAltLeft, OuterCCWModificatorShiftLeft, OuterCCWModificatorControlRight, OuterCCWModificatorAltRight, OuterCCWModificatorShiftRight, OuterCCWKey));
    private void OuterCwScan_Click(object sender, RoutedEventArgs e) => OpenScanAndApply("Outer ClockWise", result => ApplyScanResult(result, OuterCWModificatorControlLeft, OuterCWModificatorAltLeft, OuterCWModificatorShiftLeft, OuterCWModificatorControlRight, OuterCWModificatorAltRight, OuterCWModificatorShiftRight, OuterCWKey));
}




