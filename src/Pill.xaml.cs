using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Forms = System.Windows.Forms;

namespace CaretVoice;

public partial class Pill : Window
{
    internal event Action? Toggle, Abort;
    [DllImport("user32.dll")] private static extern int GetWindowLong(nint h, int index);
    [DllImport("user32.dll")] private static extern int SetWindowLong(nint h, int index, int style);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint h, nint after, int x, int y, int w, int height, uint flags);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint h, out NativeRect rect);
    [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
    private readonly ScaleTransform[] bars = new ScaleTransform[5];
    private readonly Stopwatch clock = new();
    private double last, x, y, vx, vy, goalX, goalY, tilt, stretchX = 1, stretchY = 1;
    private double liftSpeed, squashSpeed, tiltSpeed;
    private bool moving, held, dragging, onButton, onCancel;
    private System.Drawing.Point pointer;
    private int startX, startY, state = -1;
    private nint hwnd;

    public Pill()
    {
        InitializeComponent();
        for (int i = 0; i < bars.Length; i++)
            Levels.Children[i].RenderTransform = bars[i] = new ScaleTransform(1, .2);
        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Bottom - Height - 8;
        SourceInitialized += (_, _) =>
        {
            hwnd = new WindowInteropHelper(this).Handle;
            SetWindowLong(hwnd, -20, GetWindowLong(hwnd, -20) | 0x08000080);
            HwndSource.FromHwnd(hwnd).AddHook(PreventFocus);
        };
        IsVisibleChanged += (_, _) => { if (!IsVisible) EndMotion(); };
    }

    private static nint PreventFocus(nint h, int msg, nint w, nint l, ref bool handled)
    {
        if (msg != 0x21) return 0;
        handled = true;
        return 3;
    }

    internal void Update(int phase, string label, string hint)
    {
        Symbol.Text = phase switch { 1 => "\uE71A", 2 => "\uE9D9", 3 => "\uE8C9", _ => "\uE720" };
        Caption.Text = label;
        Caption.Visibility = label == "" ? Visibility.Collapsed : Visibility.Visible;
        Levels.Visibility = phase is 1 or 2 ? Visibility.Visible : Visibility.Collapsed;
        Discard.Visibility = phase != 0 ? Visibility.Visible : Visibility.Collapsed;
        Action.IsEnabled = phase != 2;
        Action.ToolTip = hint;
        System.Windows.Automation.AutomationProperties.SetName(Action, hint);
        if (IsVisible && SystemParameters.ClientAreaAnimation && phase != state)
        {
            stretchX = .85;
            liftSpeed = 1.6;
            stretchY = 1.04;
            Row.BeginAnimation(OpacityProperty, new DoubleAnimation(.38, 1, TimeSpan.FromMilliseconds(155)));
            Animate();
        }
        state = phase;
    }

    internal void PreviewText(string text)
    {
        LiveText.Text = text.Length > 85 ? "…" + text[^85..] : text;
        LiveBox.Visibility = text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }
    internal void Meter(string stamp, float peak)
    {
        if (state == 1) Caption.Text = stamp;
        if (!SystemParameters.ClientAreaAnimation) return;
        for (int i = 0; i < bars.Length; i++)
        {
            double pulse = .5 + .5 * Math.Sin(Environment.TickCount64 * .012 - i * 1.4);
            var height = state == 2 ? .18 + .55 * pulse :
                .16 + Math.Min(.84, Math.Sqrt(peak * 3) * (.44 + .56 * pulse));
            bars[i].ScaleY += (height - bars[i].ScaleY) * .68;
        }
    }

    private void Pressed(object sender, MouseButtonEventArgs e)
    {
        if (!Capsule.IsMouseOver || !GetWindowRect(hwnd, out var r)) return;
        onButton = Action.IsMouseOver && Action.IsEnabled;
        onCancel = Discard.IsMouseOver;
        pointer = Forms.Cursor.Position;
        startX = r.Left;
        startY = r.Top;
        goalX = x = startX;
        goalY = y = startY;
        vx = vy = 0;
        moving = dragging = false;
        held = CaptureMouse();
        e.Handled = true;
        if (held) Animate();
    }

    private void Released(object sender, MouseButtonEventArgs e)
    {
        if (!held) return;
        SamplePointer();
        bool click = !dragging;
        held = false;
        ReleaseMouseCapture();
        e.Handled = true;
        if (!click) return;
        if (onCancel) Abort?.Invoke();
        else if (onButton) Toggle?.Invoke();
    }

    private void Lost(object sender, MouseEventArgs e) => held = false;

    private void SamplePointer()
    {
        var p = Forms.Cursor.Position;
        int dx = p.X - pointer.X, dy = p.Y - pointer.Y;
        if (!dragging && Math.Abs(dx) + Math.Abs(dy) < 5) return;
        moving = dragging = true;
        var area = Forms.Screen.FromPoint(p).WorkingArea;
        double scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        double half = Width * scale / 2;
        double pad = 118 * scale;
        goalX = Math.Clamp(startX + dx + half, area.Left + pad, area.Right - pad) - half;
        goalY = Math.Clamp(startY + dy, area.Top - 8 * scale, area.Bottom - (Height - 8) * scale);
    }

    private void Animate()
    {
        if (clock.IsRunning) return;
        clock.Restart();
        last = 0;
        CompositionTarget.Rendering += Frame;
    }

    private static void Spring(ref double value, ref double speed, double goal, double dt, double k, double drag)
    {
        speed += ((goal - value) * k - speed * drag) * dt;
        value += speed * dt;
    }

    private void Frame(object? sender, EventArgs e)
    {
        double now = clock.Elapsed.TotalSeconds;
        double dt = Math.Min(.05, now - last);
        last = now;
        if (held)
        {
            if (Mouse.LeftButton == MouseButtonState.Pressed) SamplePointer();
            else { held = false; ReleaseMouseCapture(); }
        }
        bool animate = SystemParameters.ClientAreaAnimation;
        if (!animate) { x = goalX; y = goalY; vx = vy = 0; }
        while (dt > 0)
        {
            double step = Math.Min(dt, .006);
            dt -= step;
            if (moving)
            {
                Spring(ref x, ref vx, goalX, step, 3100, held ? 91 : 68);
                Spring(ref y, ref vy, goalY, step, 3100, held ? 91 : 68);
            }
            double lift = !held ? 1 : dragging ? 1.055 : .94;
            double pull = Math.Clamp((Math.Abs(vx) - Math.Abs(vy)) / 23000, -.06, .08);
            Spring(ref stretchX, ref liftSpeed, lift + pull, step, 520, 27);
            Spring(ref stretchY, ref squashSpeed, lift - pull * .72, step, 520, 27);
            Spring(ref tilt, ref tiltSpeed, Math.Clamp(vx / 345, -4.5, 4.5), step, 390, 26);
        }
        if (moving)
        {
            bool settled = Math.Abs(goalX - x) + Math.Abs(goalY - y) < .6 && Math.Abs(vx) + Math.Abs(vy) < 8;
            SetWindowPos(hwnd, 0, (int)Math.Round(settled ? goalX : x), (int)Math.Round(settled ? goalY : y), 0, 0, 0x15);
            if (!held && settled) moving = false;
        }
        if (animate)
        {
            Stretch.ScaleX = stretchX;
            Stretch.ScaleY = stretchY;
            Lean.Angle = tilt;
            Shade.ShadowDepth = 4 + 55 * Math.Max(0, stretchY - 1);
        }
        if (!held && !moving && (!animate || (Math.Abs(stretchX - 1) + Math.Abs(stretchY - 1) < .002 &&
            Math.Abs(tilt) < .04 && Math.Abs(liftSpeed) + Math.Abs(squashSpeed) < .06))) EndMotion();
    }

    private void EndMotion()
    {
        CompositionTarget.Rendering -= Frame;
        clock.Stop();
        held = dragging = moving = false;
        if (IsMouseCaptured) ReleaseMouseCapture();
        Stretch.ScaleX = Stretch.ScaleY = stretchX = stretchY = 1;
        Lean.Angle = tilt = vx = vy = tiltSpeed = liftSpeed = squashSpeed = 0;
        Shade.ShadowDepth = 4;
    }

    private void Clicked(object sender, RoutedEventArgs e) => Toggle?.Invoke();
    private void Cancel(object sender, RoutedEventArgs e) => Abort?.Invoke();
}
