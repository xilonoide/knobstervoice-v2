using System.Runtime.InteropServices;
using System.ComponentModel;
using KnobsterVoice.V2.Application.Abstractions;

namespace KnobsterVoice.V2.Infrastructure.Input;

public sealed class WindowsKeyboardInputSender : IKeyboardInputSender
{
    private readonly IEventLogger _eventLogger;

    public WindowsKeyboardInputSender(IEventLogger eventLogger)
    {
        _eventLogger = eventLogger;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion U;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)]
        public MOUSEINPUT mi;

        [FieldOffset(0)]
        public KEYBDINPUT ki;

        [FieldOffset(0)]
        public HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public nuint dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HARDWAREINPUT
    {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public nuint dwExtraInfo;
    }

    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint KEYEVENTF_SCANCODE = 0x0008;
    private const uint MAPVK_VK_TO_VSC = 0;
    private const ushort KEY_NONE = 0;
    private const ushort KEY_SPACE = 32;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint MapVirtualKey(uint uCode, uint uMapType);

    public void SendKeys(KnobsterKeyAction action, bool press, bool release)
    {
        if (action.Speed == 0)
        {
            if (press)
            {
                Press(action.Modifiers, action.Character);
            }

            if (release)
            {
                Release(action.Modifiers, action.Character);
            }

            return;
        }

        if (press)
        {
            for (var i = 0; i < action.Speed; i++)
            {
                Press(action.Modifiers, action.Character);
                Thread.Sleep(5);
                Release(action.Modifiers, action.Character);
            }
        }

        if (release)
        {
            Thread.Sleep(5);
            Release(action.Modifiers, action.Character);
        }
    }

    private static INPUT CreateScanCodeInput(ushort keyValue, ushort scanCode, bool isDown)
    {
        var mappedScan = keyValue == 0 && scanCode != 0 ? scanCode : (ushort)MapVirtualKey(keyValue, MAPVK_VK_TO_VSC);
        var normalizedScan = (ushort)(mappedScan & 0xFF);

        var flags = (isDown ? 0u : KEYEVENTF_KEYUP) | KEYEVENTF_SCANCODE;
        if (keyValue is 33 or 34 or 35 or 36 or 45 or 46 || scanCode is 285 or 312 || mappedScan > 0xFF)
        {
            flags |= KEYEVENTF_EXTENDEDKEY;
        }

        return new INPUT
        {
            type = INPUT_KEYBOARD,
            U = new InputUnion
            {
                ki = new KEYBDINPUT
                {
                    wVk = 0,
                    wScan = normalizedScan,
                    dwFlags = flags,
                    time = 0,
                    dwExtraInfo = 0
                }
            }
        };
    }

    private void Press(KnobsterModifierScancodes modifiers, ushort keyValue)
    {
        var inputs = new List<INPUT>(7);

        if (modifiers.One != 0) inputs.Add(CreateScanCodeInput(0, modifiers.One, true));
        if (modifiers.Two != 0) inputs.Add(CreateScanCodeInput(0, modifiers.Two, true));
        if (modifiers.Three != 0) inputs.Add(CreateScanCodeInput(0, modifiers.Three, true));
        if (modifiers.Four != 0) inputs.Add(CreateScanCodeInput(0, modifiers.Four, true));
        if (modifiers.Five != 0) inputs.Add(CreateScanCodeInput(0, modifiers.Five, true));
        if (modifiers.Six != 0) inputs.Add(CreateScanCodeInput(0, modifiers.Six, true));
        if (IsKeyInputValueValid(keyValue)) inputs.Add(CreateScanCodeInput(keyValue, 0, true));

        if (inputs.Count > 0)
        {
            SendInputWithLog(inputs, "press", keyValue);
        }
        else
        {
            _eventLogger.LogEvent($"SendInput press skipped: no inputs generated (key={keyValue}).");
        }
    }

    private void Release(KnobsterModifierScancodes modifiers, ushort keyValue)
    {
        var inputs = new List<INPUT>(7);

        if (modifiers.One != 0) inputs.Add(CreateScanCodeInput(0, modifiers.One, false));
        if (modifiers.Two != 0) inputs.Add(CreateScanCodeInput(0, modifiers.Two, false));
        if (modifiers.Three != 0) inputs.Add(CreateScanCodeInput(0, modifiers.Three, false));
        if (modifiers.Four != 0) inputs.Add(CreateScanCodeInput(0, modifiers.Four, false));
        if (modifiers.Five != 0) inputs.Add(CreateScanCodeInput(0, modifiers.Five, false));
        if (modifiers.Six != 0) inputs.Add(CreateScanCodeInput(0, modifiers.Six, false));
        if (IsKeyInputValueValid(keyValue)) inputs.Add(CreateScanCodeInput(keyValue, 0, false));

        if (inputs.Count > 0)
        {
            SendInputWithLog(inputs, "release", keyValue);
        }
        else
        {
            _eventLogger.LogEvent($"SendInput release skipped: no inputs generated (key={keyValue}).");
        }
    }

    private static bool IsKeyInputValueValid(ushort keyValue)
    {
        return keyValue != KEY_NONE && keyValue != KEY_SPACE;
    }

    private void SendInputWithLog(List<INPUT> inputs, string phase, ushort keyValue)
    {
        try
        {
            var sent = SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<INPUT>());
            if (sent == 0)
            {
                var error = Marshal.GetLastWin32Error();
                var errorText = new Win32Exception(error).Message;
                _eventLogger.LogEvent($"SendInput {phase} failed: key={keyValue}, count={inputs.Count}, win32={error}, reason='{errorText}'");
                return;
            }

            if (sent < inputs.Count)
            {
                _eventLogger.LogEvent($"SendInput {phase} partial send: key={keyValue}, expected={inputs.Count}, sent={sent}");
            }
        }
        catch (Exception ex)
        {
            _eventLogger.LogEvent($"SendInput {phase} exception: key={keyValue}, count={inputs.Count}, error={ex.Message}");
        }
    }
}
