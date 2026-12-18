using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using SherpaOnnx;

namespace CaretVoice;

internal record Model(string Folder)
{
    internal static readonly Model[] All = [new("v2"), new("v3")];
    public string FileName => Path.Combine(Folder, "encoder.int8.onnx");
}

internal sealed class Speech : IDisposable
{
    private OfflineRecognizer? recognizer;
    private string? loaded;

    public static string Clean(string text) =>
        Regex.Replace(text, @"[\s\p{Cc}]+", " ").Trim();

    internal static float[] Samples(byte[] pcm, bool denoise = false)
    {
        int n = pcm.Length / 2;
        if (n < 6400) return [];
        float[] samples = new float[Math.Max(n, 17600)];
        for (int i = 0; i < n; i++)
            samples[i] = BitConverter.ToInt16(pcm, i * 2) / 32768f;

        if (denoise) NoiseReducer.Apply(samples, n);
        double energy = 0;
        int active = 0;
        for (int i = 0; i < n; i++)
        {
            energy += samples[i] * samples[i];
            if (i % 320 == 319)
            {
                if (energy / 320 > 0.000009 && ++active >= 6) return samples;
                energy = 0;
            }
        }
        Array.Clear(samples);
        return [];
    }

    public void Prepare(string directory, Model model)
    {
        string root = Path.Combine(directory, model.Folder);
        if (recognizer == null || loaded != root)
        {
            Dispose();
            string FileFor(string name)
            {
                var path = Path.Combine(root, name);
                if (!File.Exists(path)) throw new InvalidDataException("Model files missing. Extract the complete package.");
                return path;
            }
            var cfg = new OfflineRecognizerConfig();
            cfg.ModelConfig.Transducer.Encoder = FileFor("encoder.int8.onnx");
            cfg.ModelConfig.Transducer.Decoder = FileFor("decoder.int8.onnx");
            cfg.ModelConfig.Transducer.Joiner = FileFor("joiner.int8.onnx");
            cfg.ModelConfig.Tokens = FileFor("tokens.txt");
            cfg.ModelConfig.Provider = "cpu";
            cfg.ModelConfig.ModelType = "nemo_transducer";
            cfg.ModelConfig.NumThreads = Math.Clamp(Environment.ProcessorCount - 1, 1, 4);
            cfg.DecodingMethod = "greedy_search";
            recognizer = new OfflineRecognizer(cfg);
            loaded = root;
        }
    }
    public Task<string> Recognize(byte[] pcm, string directory, Model model, string language, CancellationToken token, bool denoise = false, bool preview = false)
    {
        token.ThrowIfCancellationRequested();
        var samples = Samples(pcm, denoise);
        if (samples.Length == 0) return Task.FromResult("");
        try
        {
            Prepare(directory, model);
            token.ThrowIfCancellationRequested();
            using var stream = recognizer!.CreateStream();
            stream.AcceptWaveform(16000, samples);
            recognizer.Decode(stream);
            token.ThrowIfCancellationRequested();
            return Task.FromResult(Clean(stream.Result.Text));
        }
        finally { Array.Clear(samples); }
    }
    public void Dispose() { recognizer?.Dispose(); recognizer = null; loaded = null; }
}
