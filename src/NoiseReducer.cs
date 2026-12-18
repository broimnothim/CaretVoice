using System;
using NAudio.Dsp;

namespace CaretVoice;

internal static class NoiseReducer
{
    const int Size = 512, Hop = 256;
    static readonly float[] Window = MakeWindow();
    static float[] MakeWindow()
    {
        var w = new float[Size];
        for (int i = 0; i < Size; i++) w[i] = MathF.Sin(MathF.PI * (i + .5f) / Size);
        return w;
    }
    internal static void Apply(float[] data, int length)
    {
        if (length < Size) return;
        int frames = (length + Hop - 1) / Hop + 1;
        var fft = new Complex[Size];
        var prior = new float[Hop + 1];
        var floor = new float[Hop + 1];
        var sample = new float[Math.Min(80, frames - 2)];
        var power = new float[sample.Length, Hop + 1];
        void Analyze(int offset)
        {
            for (int i = 0; i < Size; i++) fft[i] = new Complex { X = (uint)(offset + i) < length ? data[offset + i] * Window[i] : 0 };
            FastFourierTransform.FFT(true, 9, fft);
        }
        float Energy(int i) => fft[i].X * fft[i].X + fft[i].Y * fft[i].Y;
        for (int j = 0; j < sample.Length; j++)
        {
            Analyze(j * (length - Size) / Math.Max(1, sample.Length - 1));
            for (int i = 0; i <= Hop; i++) power[j, i] = Energy(i);
        }
        for (int i = 0; i <= Hop; i++)
        {
            for (int j = 0; j < sample.Length; j++) sample[j] = power[j, i];
            Array.Sort(sample); floor[i] = sample[sample.Length / 5] * 4.5f;
        }
        var result = new float[length];
        for (int pos = -Hop; pos < length; pos += Hop)
        {
            Analyze(pos);
            for (int i = 0; i <= Hop; i++)
            {
                float snr = Energy(i) / (floor[i] + 1e-14f);
                float gain = Math.Clamp((snr - 1f) / (snr + 1.5f), .14f, 1f);
                if (i < 3) gain *= .18f;
                gain = Math.Max(gain, prior[i] * .78f); prior[i] = gain;
                fft[i].X *= gain; fft[i].Y *= gain;
                if (i > 0 && i < Hop) { fft[Size - i].X *= gain; fft[Size - i].Y *= gain; }
            }
            FastFourierTransform.FFT(false, 9, fft);
            for (int i = 0; i < Size; i++) if ((uint)(pos + i) < length) result[pos + i] += fft[i].X * Window[i];
        }
        result.CopyTo(data, 0); Array.Clear(result);
    }
}

internal sealed class PauseDetector
{
    double floor = .003;
    int voiced, quiet;
    public bool Ready => voiced >= 8 && quiet >= 40;
    public void Observe(double rms)
    {
        if (rms > Math.Max(.007, floor * 2.7)) { voiced++; quiet = 0; }
        else { quiet++; floor = .96 * floor + .04 * Math.Min(.02, rms); }
        if (quiet >= 20 && voiced < 8) voiced = 0;
    }
}
