using System.Windows.Input;

namespace SnipTrans.Models;

public readonly record struct GlobalHotkeyGesture(uint Modifiers, uint VirtualKey, string DisplayText)
{
    public const uint AltModifier = 0x0001;
    public const uint ControlModifier = 0x0002;
    public const uint ShiftModifier = 0x0004;
    public const uint WindowsModifier = 0x0008;

    public static GlobalHotkeyGesture Parse(string value)
    {
        if (!TryParse(value, out var gesture, out var error))
        {
            throw new FormatException(error);
        }

        return gesture;
    }

    public static bool TryParse(string value, out GlobalHotkeyGesture gesture, out string error)
    {
        gesture = default;
        error = string.Empty;
        var parts = value.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            error = "快捷键不能为空。";
            return false;
        }

        uint modifiers = 0;
        for (var index = 0; index < parts.Length - 1; index++)
        {
            if (!TryAddModifier(parts[index], ref modifiers))
            {
                error = $"不支持的修饰键：{parts[index]}。";
                return false;
            }
        }

        if (!TryParseKey(parts[^1], out var key))
        {
            error = $"不支持的按键：{parts[^1]}。";
            return false;
        }

        return TryCreate(ToWpfModifiers(modifiers), key, out gesture, out error);
    }

    public static bool TryCreate(
        ModifierKeys modifiers,
        Key key,
        out GlobalHotkeyGesture gesture,
        out string error)
    {
        gesture = default;
        error = string.Empty;
        if (IsModifierKey(key) || key is Key.None or Key.Tab or Key.Escape)
        {
            error = "请按下一个完整快捷键。";
            return false;
        }

        if (modifiers == ModifierKeys.None && !CanBeUsedWithoutModifier(key))
        {
            error = "字母、数字和常用按键至少需要搭配 Ctrl、Alt、Shift 或 Win。";
            return false;
        }

        var virtualKey = (uint)KeyInterop.VirtualKeyFromKey(key);
        if (virtualKey == 0)
        {
            error = "该按键无法注册为全局快捷键。";
            return false;
        }

        var nativeModifiers = ToNativeModifiers(modifiers);
        gesture = new GlobalHotkeyGesture(nativeModifiers, virtualKey, Format(modifiers, key));
        return true;
    }

    private static bool TryAddModifier(string value, ref uint modifiers)
    {
        switch (value.ToLowerInvariant())
        {
            case "ctrl":
            case "control":
                modifiers |= ControlModifier;
                return true;
            case "alt":
                modifiers |= AltModifier;
                return true;
            case "shift":
                modifiers |= ShiftModifier;
                return true;
            case "win":
            case "windows":
                modifiers |= WindowsModifier;
                return true;
            default:
                return false;
        }
    }

    private static bool TryParseKey(string value, out Key key)
    {
        key = Key.None;
        if (value.Length == 1 && char.IsLetter(value[0]))
        {
            return Enum.TryParse(value.ToUpperInvariant(), out key);
        }

        if (value.Length == 1 && char.IsDigit(value[0]))
        {
            return Enum.TryParse($"D{value}", out key);
        }

        var normalized = value.Replace(" ", string.Empty, StringComparison.OrdinalIgnoreCase) switch
        {
            "PrtSc" or "PrintScr" => "PrintScreen",
            "PgUp" => "PageUp",
            "PgDn" => "PageDown",
            "Del" => "Delete",
            "Ins" => "Insert",
            _ => value.Replace(" ", string.Empty, StringComparison.OrdinalIgnoreCase)
        };
        return Enum.TryParse(normalized, true, out key);
    }

    private static string Format(ModifierKeys modifiers, Key key)
    {
        var parts = new List<string>(5);
        if (modifiers.HasFlag(ModifierKeys.Control))
        {
            parts.Add("Ctrl");
        }
        if (modifiers.HasFlag(ModifierKeys.Alt))
        {
            parts.Add("Alt");
        }
        if (modifiers.HasFlag(ModifierKeys.Shift))
        {
            parts.Add("Shift");
        }
        if (modifiers.HasFlag(ModifierKeys.Windows))
        {
            parts.Add("Win");
        }
        parts.Add(GetKeyDisplayName(key));
        return string.Join('+', parts);
    }

    private static string GetKeyDisplayName(Key key)
    {
        var value = (int)key;
        if (value >= (int)Key.D0 && value <= (int)Key.D9)
        {
            return (value - (int)Key.D0).ToString();
        }
        if (value >= (int)Key.NumPad0 && value <= (int)Key.NumPad9)
        {
            return $"Num {value - (int)Key.NumPad0}";
        }

        return key switch
        {
            Key.PrintScreen => "PrintScreen",
            Key.PageUp => "PageUp",
            Key.PageDown => "PageDown",
            _ => key.ToString()
        };
    }

    private static uint ToNativeModifiers(ModifierKeys modifiers)
    {
        uint result = 0;
        if (modifiers.HasFlag(ModifierKeys.Control))
        {
            result |= ControlModifier;
        }
        if (modifiers.HasFlag(ModifierKeys.Alt))
        {
            result |= AltModifier;
        }
        if (modifiers.HasFlag(ModifierKeys.Shift))
        {
            result |= ShiftModifier;
        }
        if (modifiers.HasFlag(ModifierKeys.Windows))
        {
            result |= WindowsModifier;
        }
        return result;
    }

    private static ModifierKeys ToWpfModifiers(uint modifiers)
    {
        var result = ModifierKeys.None;
        if ((modifiers & ControlModifier) != 0)
        {
            result |= ModifierKeys.Control;
        }
        if ((modifiers & AltModifier) != 0)
        {
            result |= ModifierKeys.Alt;
        }
        if ((modifiers & ShiftModifier) != 0)
        {
            result |= ModifierKeys.Shift;
        }
        if ((modifiers & WindowsModifier) != 0)
        {
            result |= ModifierKeys.Windows;
        }
        return result;
    }

    private static bool IsModifierKey(Key key) => key is
        Key.LeftCtrl or Key.RightCtrl or
        Key.LeftAlt or Key.RightAlt or
        Key.LeftShift or Key.RightShift or
        Key.LWin or Key.RWin;

    private static bool CanBeUsedWithoutModifier(Key key)
    {
        var value = (int)key;
        return value >= (int)Key.F1 && value <= (int)Key.F24 ||
               key is Key.PrintScreen or Key.Pause or Key.Scroll;
    }
}
