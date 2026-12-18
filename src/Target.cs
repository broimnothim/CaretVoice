using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Automation;

namespace CaretVoice;

internal sealed record Target(nint Window, nint Control, string Id)
{
    [StructLayout(LayoutKind.Sequential)]
    private struct GuiInfo
    {
        public int Size, Flags;
        public nint Active, Focus, Capture, MenuOwner, MoveSize, Caret;
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Explicit, Size = 40)]
    private struct Input
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(10)] public char Scan;
        [FieldOffset(12)] public uint Flags;
    }

    [DllImport("user32.dll")] internal static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("user32.dll")] private static extern bool GetGUIThreadInfo(uint thread, ref GuiInfo info);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] private static extern uint SendInput(uint count, Input[] inputs, int size);

    internal static nint Focus(nint window)
    {
        var info = new GuiInfo { Size = Marshal.SizeOf<GuiInfo>() };
        var thread = GetWindowThreadProcessId(window, out _);
        return thread != 0 && GetGUIThreadInfo(thread, ref info) ? info.Focus : 0;
    }

    public static async Task<Target?> Capture(nint window)
    {
        if (window == 0 || window != GetForegroundWindow()) return null;
        var original = Focus(window);
        for (int attempt = 0; attempt < 3; attempt++)
        {
            if (attempt != 0) await Task.Delay(110);
            if (window != GetForegroundWindow() || (original != 0 && Focus(window) != original)) break;
            var result = await Inspect(window);
            if (result != null) return result;
        }
        return null;
    }

    private static async Task<Target?> Inspect(nint window)
    {
        if (window == 0 || window != GetForegroundWindow()) return null;
        var control = Focus(window);
        if (control == 0) return null;
        try
        {
            var id = await Task.Run(() =>
            {
                var field = AutomationElement.FocusedElement;
                if (field == null || field.Current.IsPassword || !field.Current.IsEnabled) return null;
                var type = field.Current.ControlType;
                if (type != ControlType.Edit && type != ControlType.Document &&
                    type != ControlType.ComboBox && type != ControlType.Custom &&
                    !field.TryGetCurrentPattern(TextPattern.Pattern, out _)) return null;
                if (field.TryGetCurrentPattern(ValuePattern.Pattern, out var value)
                    && ((ValuePattern)value).Current.IsReadOnly) return null;
                string cls = field.Current.ClassName;
                if (type == ControlType.Edit && field.Current.FrameworkId == "Chrome" &&
                    cls is "BraveOmniboxViewViews" or "OmniboxViewViews" or "OmniboxView")
                    return "address:" + cls;
                return string.Join(".", field.GetRuntimeId());
            }).WaitAsync(TimeSpan.FromMilliseconds(1600));
            return string.IsNullOrEmpty(id) || window != GetForegroundWindow() || control != Focus(window)
                ? null : new Target(window, control, id);
        }
        catch (Exception e) { System.Diagnostics.Trace.WriteLine(e.Message); return null; }
    }

    private static bool KeysDown() => new[] { 16, 17, 18, 91, 92 }.Any(k => GetAsyncKeyState(k) < 0);

    public async Task<bool> Write(string text, Func<bool> allowed)
    {
        text = Speech.Clean(text);
        if (text.Length == 0) return false;
        for (int i = 0; i < 30 && KeysDown(); i++) await Task.Delay(40);
        if (!allowed() || this != await Capture(Window)) return false;
        var events = new Input[text.Length * 2];
        for (int i = 0; i < text.Length; i++)
        {
            events[2 * i] = new Input { Type = 1, Scan = text[i], Flags = 4 };
            events[2 * i + 1] = new Input { Type = 1, Scan = text[i], Flags = 6 };
        }
        if (!allowed() || KeysDown() || Window != GetForegroundWindow() || Control != Focus(Window)) return false;
        return SendInput((uint)events.Length, events, Marshal.SizeOf<Input>()) == events.Length;
    }
}
