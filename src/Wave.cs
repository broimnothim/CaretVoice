using System;
using System.Windows;
using System.Windows.Media;

namespace CaretVoice;

public sealed class Wave : FrameworkElement
{
    private readonly double[] history = new double[64];
    private static readonly Pen[] Ribbons = MakeRibbons();
    private static Pen[] MakeRibbons()
    {
        var pens = new Pen[30];
        for (int j = 0; j < pens.Length; j++)
        {
            var brush = new LinearGradientBrush();
            brush.StartPoint = new Point(0, .5);
            brush.EndPoint = new Point(1, .5);
            var stops = brush.GradientStops;
            stops.Add(new GradientStop(Color.FromArgb(0, 83, 238, 187), 0));
            stops.Add(new GradientStop(Color.FromRgb(80, 233, 193), .19));
            stops.Add(new GradientStop(Color.FromRgb(131, 250, 242), .43));
            stops.Add(new GradientStop(Color.FromRgb(119, 170, 255), .63));
            stops.Add(new GradientStop(Color.FromRgb(175, 137, 255), .84));
            stops.Add(new GradientStop(Color.FromArgb(0, 151, 108, 255), 1));
            brush.Opacity = .19 + .52 * Math.Pow(Math.Abs(j / 14.5 - 1), 2);
            var pen = new Pen(brush, j == 0 || j == 29 ? 1.65 : .92);
            pen.Freeze();
            pens[j] = pen;
        }
        return pens;
    }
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
        if (w < 1 || cy < 1) return;
        int step = state == 0 ? 1 : 2;
        for (int j = 0; j < Ribbons.Length; j += step)
        {
            var curve = new StreamGeometry();
            using (var ctx = curve.Open())
            {
                double t = j / 29.0;
                for (int i = 0; i <= 160; i++)
                {
                    double p = i / 160.0, x = p * 2 - 1;
                    double a = .67 * Bell(x + .41, .24) + Bell(x - .01, .25) + .82 * Bell(x - .47, .25);
                    double wave = Math.Sin(9.5 * x + t * 2.9 + .55) * .64 + Math.Sin(x * 14.5 - t * 1.6) * .32;
                    if (state == 1)
                    {
                        a = (.09 + .87 * history[Math.Min(63, i * 64 / 161)]) * (1 - x * x);
                        wave = Math.Sin(24 * x + t * 3.4 + time * 2);
                    }
                    if (state == 2) wave = Math.Sin(x * 7 + t * 3 + time) * .43;
                    var pt = new Point(p * w, cy + cy * (a * wave * .92 + (t - .5) * .11));
                    if (i == 0) ctx.BeginFigure(pt, false, false); else ctx.LineTo(pt, true, false);
                }
            }
            curve.Freeze();
            dc.DrawGeometry(null, Ribbons[j], curve);
        }
    }

    private static double Bell(double x, double spread) => Math.Exp(-Math.Pow(x / spread, 2));
}
