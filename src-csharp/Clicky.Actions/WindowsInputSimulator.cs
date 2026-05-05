namespace Clicky.Actions;

using System.Runtime.InteropServices;

/// <summary>
/// Windows input simulator implementation using SendInput.
/// </summary>
public class WindowsInputSimulator : IInputSimulator
{
    private const uint INPUT_MOUSE = 0;
    private const uint INPUT_KEYBOARD = 1;

    private const uint MOUSEEVENTF_MOVE = 0x0001;
    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const uint MOUSEEVENTF_LEFTUP = 0x0004;
    private const uint MOUSEEVENTF_ABSOLUTE = 0x8000;

    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT lpPoint);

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
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    private static readonly Dictionary<string, ushort> VirtualKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        { "ENTER", 0x0D },
        { "RETURN", 0x0D },
        { "TAB", 0x09 },
        { "ESC", 0x1B },
        { "ESCAPE", 0x1B },
        { "SPACE", 0x20 },
        { "CTRL", 0x11 },
        { "CONTROL", 0x11 },
        { "ALT", 0x12 },
        { "SHIFT", 0x10 },
        { "WIN", 0x5B },
        { "LEFT", 0x25 },
        { "UP", 0x26 },
        { "RIGHT", 0x27 },
        { "DOWN", 0x28 },
        { "DELETE", 0x2E },
        { "DEL", 0x2E },
        { "BACK", 0x08 },
        { "BACKSPACE", 0x08 },
        { "F1", 0x70 }, { "F2", 0x71 }, { "F3", 0x72 }, { "F4", 0x73 },
        { "F5", 0x74 }, { "F6", 0x75 }, { "F7", 0x76 }, { "F8", 0x77 },
        { "F9", 0x78 }, { "F10", 0x79 }, { "F11", 0x7A }, { "F12", 0x7B },
        { "A", 0x41 }, { "B", 0x42 }, { "C", 0x43 }, { "D", 0x44 },
        { "E", 0x45 }, { "F", 0x46 }, { "G", 0x47 }, { "H", 0x48 },
        { "I", 0x49 }, { "J", 0x4A }, { "K", 0x4B }, { "L", 0x4C },
        { "M", 0x4D }, { "N", 0x4E }, { "O", 0x4F }, { "P", 0x50 },
        { "Q", 0x51 }, { "R", 0x52 }, { "S", 0x53 }, { "T", 0x54 },
        { "U", 0x55 }, { "V", 0x56 }, { "W", 0x57 }, { "X", 0x58 },
        { "Y", 0x59 }, { "Z", 0x5A },
    };

    public Task MoveMouseToAsync(double x, double y, CancellationToken ct)
    {
        // Convert to normalized absolute coordinates (0-65535)
        var screenWidth = GetSystemMetrics(0); // SM_CXSCREEN
        var screenHeight = GetSystemMetrics(1); // SM_CYSCREEN

        var normalizedX = (int)(x / screenWidth * 65535);
        var normalizedY = (int)(y / screenHeight * 65535);

        var inputs = new[]
        {
            new INPUT
            {
                type = INPUT_MOUSE,
                U = new InputUnion
                {
                    mi = new MOUSEINPUT
                    {
                        dx = normalizedX,
                        dy = normalizedY,
                        dwFlags = MOUSEEVENTF_MOVE | MOUSEEVENTF_ABSOLUTE,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            }
        };

        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        return Task.CompletedTask;
    }

    public async Task LeftClickAsync(CancellationToken ct)
    {
        var inputs = new[]
        {
            new INPUT
            {
                type = INPUT_MOUSE,
                U = new InputUnion
                {
                    mi = new MOUSEINPUT
                    {
                        dx = 0,
                        dy = 0,
                        mouseData = 0,
                        dwFlags = MOUSEEVENTF_LEFTDOWN,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            },
            new INPUT
            {
                type = INPUT_MOUSE,
                U = new InputUnion
                {
                    mi = new MOUSEINPUT
                    {
                        dx = 0,
                        dy = 0,
                        mouseData = 0,
                        dwFlags = MOUSEEVENTF_LEFTUP,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            }
        };

        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        await Task.Delay(50, ct);
    }

    public async Task DoubleClickAsync(CancellationToken ct)
    {
        await LeftClickAsync(ct);
        await Task.Delay(100, ct);
        await LeftClickAsync(ct);
    }

    public Task TypeTextAsync(string text, CancellationToken ct)
    {
        foreach (var c in text)
        {
            var vk = CharToVirtualKey(c);
            if (vk.HasValue)
            {
                KeyDown(vk.Value);
                KeyUp(vk.Value);
            }
        }

        return Task.CompletedTask;
    }

    public async Task HotkeyAsync(IReadOnlyList<string> keys, CancellationToken ct)
    {
        if (keys.Count == 0)
            return;

        // Press all modifier keys
        var modifiers = new List<ushort>();
        foreach (var key in keys)
        {
            if (IsModifier(key))
            {
                var vk = GetVirtualKey(key);
                if (vk.HasValue)
                {
                    modifiers.Add(vk.Value);
                    KeyDown(vk.Value);
                    await Task.Delay(30, ct);
                }
            }
        }

        // Press the main key
        var mainKey = keys.LastOrDefault(k => !IsModifier(k));
        if (!string.IsNullOrEmpty(mainKey))
        {
            var vk = GetVirtualKey(mainKey);
            if (vk.HasValue)
            {
                KeyDown(vk.Value);
                await Task.Delay(30, ct);
                KeyUp(vk.Value);
            }
        }

        // Release modifiers in reverse order
        for (int i = modifiers.Count - 1; i >= 0; i--)
        {
            KeyUp(modifiers[i]);
            await Task.Delay(30, ct);
        }
    }

    public PointDto GetCursorPosition()
    {
        if (GetCursorPos(out var point))
        {
            return new PointDto(point.X, point.Y);
        }
        return new PointDto(0, 0);
    }

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    private void KeyDown(ushort vk)
    {
        var inputs = new[]
        {
            new INPUT
            {
                type = INPUT_KEYBOARD,
                U = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = vk,
                        wScan = 0,
                        dwFlags = 0,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            }
        };

        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    private void KeyUp(ushort vk)
    {
        var inputs = new[]
        {
            new INPUT
            {
                type = INPUT_KEYBOARD,
                U = new InputUnion
                {
                    ki = new KEYBDINPUT
                    {
                        wVk = vk,
                        wScan = 0,
                        dwFlags = KEYEVENTF_KEYUP,
                        time = 0,
                        dwExtraInfo = IntPtr.Zero
                    }
                }
            }
        };

        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
    }

    private ushort? CharToVirtualKey(char c)
    {
        if (char.IsLetter(c))
        {
            return (ushort)(char.ToUpper(c) - 'A' + 0x41);
        }

        if (char.IsDigit(c))
        {
            return (ushort)(c - '0' + 0x30);
        }

        switch (c)
        {
            case ' ': return 0x20;
            case '\n': return 0x0D;
            case '\t': return 0x09;
        }

        // For special characters, a more complete implementation would use VkKeyScan
        return null;
    }

    private ushort? GetVirtualKey(string key)
    {
        return VirtualKeys.TryGetValue(key, out var vk) ? vk : null;
    }

    private static bool IsModifier(string key)
    {
        var modifiers = new[] { "CTRL", "CONTROL", "ALT", "SHIFT", "WIN" };
        return modifiers.Contains(key.ToUpperInvariant());
    }
}
