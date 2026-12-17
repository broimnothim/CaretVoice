using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Whisper.net;

namespace CaretVoice;

internal record Model(string FileName, string Digest)
{
    internal static readonly Model[] All = [
        new("ggml-base-q5_1.bin", "422F1AE452ADE6F30A004D7E5C6A43195E4433BC370BF23FAC9CC591F01A8898"),
        new("ggml-small-q5_1.bin", "AE85E4A935D7A567BD102FE55AFC16BB595BDB618E11B2FC7591BC08120411BB")
    ];

    public void Verify(string file)
    {
        using var stream = File.OpenRead(file);
        if (Convert.ToHexString(SHA256.HashData(stream)) != Digest)
            throw new InvalidDataException("The model file is damaged. Extract the full package again.");
    }
}

internal sealed class Speech : IDisposable
{
    private WhisperFactory? factory;
    private string? loaded;

    public static string Clean(string text) =>
        Regex.Replace(text, @"[\s\p{Cc}]+", " ").Trim();

    internal static float[] Samples(byte[] pcm)
    {
        int n = pcm.Length / 2;
        if (n < 6400) return [];
        float[] samples = new float[Math.Max(n, 17600)];
        double energy = 0;
        int active = 0;
        for (int i = 0; i < n; i++)
        {
            float value = BitConverter.ToInt16(pcm, i * 2) / 32768f;
            samples[i] = value;
            energy += value * value;
            if (i % 320 == 319)
            {
                if (energy / 320 > 0.000009) active++;
                energy = 0;
            }
        }
        return active >= 6 ? samples : [];
    }

    public async Task<string> Recognize(byte[] pcm, string directory, Model model, string language, CancellationToken token)
    {
        var samples = Samples(pcm);
        if (samples.Length == 0) return "";
        var path = Path.Combine(directory, model.FileName);
        if (factory == null || loaded != path)
        {
            Dispose();
            model.Verify(path);
            token.ThrowIfCancellationRequested();
            factory = WhisperFactory.FromPath(path);
            loaded = path;
        }
        var builder = factory.CreateBuilder().WithNoContext()
            .WithAudioContextSize(Math.Clamp(samples.Length / 320 + 160, 400, 1500))
            .WithThreads(Math.Clamp(Environment.ProcessorCount - 1, 1, 6))
            .WithTemperature(0).WithTemperatureInc(0);
        if (language == "auto") builder.WithLanguageDetection();
        else builder.WithLanguage(language);
        using var processor = builder.Build();
        var result = new StringBuilder();
        await foreach (var segment in processor.ProcessAsync(samples, token))
            result.Append(segment.Text).Append(' ');
        token.ThrowIfCancellationRequested();
        return Clean(result.ToString());
    }

    public void Dispose()
    {
        factory?.Dispose();
        factory = null;
        loaded = null;
    }
}
