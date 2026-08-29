using SnipTrans.Models;
using SnipTrans.Services;
using System.Windows.Input;

namespace SnipTrans.Tests;

public sealed class GlobalHotkeyGestureTests
{
    [Theory]
    [InlineData("Ctrl+Shift+1", "Ctrl+Shift+1")]
    [InlineData("Alt+F8", "Alt+F8")]
    [InlineData("PrintScreen", "PrintScreen")]
    [InlineData("Win+Ctrl+A", "Ctrl+Win+A")]
    public void Parse_NormalizesSupportedGestures(string input, string expected)
    {
        var gesture = GlobalHotkeyGesture.Parse(input);

        Assert.Equal(expected, gesture.DisplayText);
        Assert.NotEqual(0u, gesture.VirtualKey);
    }

    [Fact]
    public void TryCreate_RejectsBareLetter()
    {
        var valid = GlobalHotkeyGesture.TryCreate(
            ModifierKeys.None,
            Key.A,
            out _,
            out var error);

        Assert.False(valid);
        Assert.Contains("至少需要", error);
    }

    [Fact]
    public void Validate_RejectsDuplicateBindings()
    {
        var settings = new AppSettings
        {
            CaptureHotkey = "Ctrl+Alt+A",
            TranslateHotkey = "Ctrl+Alt+A",
            PinClipboardHotkey = string.Empty
        };

        var exception = Assert.Throws<InvalidOperationException>(() => GlobalHotkeyService.Validate(settings));

        Assert.Contains("重复", exception.Message);
    }

    [Fact]
    public void Validate_AllowsDisabledBinding()
    {
        var settings = new AppSettings
        {
            CaptureHotkey = string.Empty,
            TranslateHotkey = "F8",
            PinClipboardHotkey = "Ctrl+Alt+P"
        };

        GlobalHotkeyService.Validate(settings);
    }
}
