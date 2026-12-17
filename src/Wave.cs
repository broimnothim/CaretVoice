using System;
using System.Windows;
using System.Windows.Media;

namespace CaretVoice;

public sealed class Wave : FrameworkElement
{
    private readonly double[] history = new double[64];
    private readonly Brush ink = new SolidColorBrush(Color.FromRgb(16, 104, 88));
    private readonly Brush dot = new SolidColorBrush(Color.FromArgb(43, 26, 114, 94));
    private int state;
    private double time;

    public void Update(int phase, float peak)
    {
        state = phase;
        time += 0.18;
        if (phase == 1)
        {
            Array.Copy(history, 1, history, 0, history.Length - 1);
            history[^1] = Math.Min(1, Math.Sqrt(peak * 3));
        }
        else Array.Clear(history);
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, cy = ActualHeight / 2;
        for (double x = w / 2 % 14; x < w; x += 14)
            for (double y = cy % 14; y < ActualHeight; y += 14)
                dc.DrawEllipse(dot, null, new Point(x, y), 0.85, 0.85);
        for (int i = -40; i <= 40; i++)
        {
            double x = i / 40.0, d = Math.Abs(x);
            double swell = 0.82 * Bell(x + .47, .12) + Bell(x + .065, .135)
                + .64 * Bell(x - .23, .085) + .4 * Bell(x - .58, .11);
            double texture = .57 + .27 * Math.Cos(i * 1.77) + .16 * Math.Sin(i * .83);
            if (state == 1) swell = history[63 - Math.Abs(i)] * (1 - d*d);
            if (state == 2) swell = .28 + .24 * Math.Sin(time - x * 7);
            double h = 3.6 + (cy - 2) * 2 * texture * swell;
            dc.PushOpacity(.16 + .84 * (1 - d*d));
            dc.DrawRoundedRectangle(ink, null, new Rect((x + 1) * (w - 4) / 2, cy - h / 2, 4, h), 2, 2);
            dc.Pop();
        }
    }

    private static double Bell(double x, double spread) => Math.Exp(-Math.Pow(x / spread, 2));
}
