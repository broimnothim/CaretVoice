using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using SherpaOnnx;

namespace CaretVoice;

internal record Model(string Folder)
{
    internal static readonly Model[] All = [new("v2"), new("v3"), new("ultra"), new("bn")];
    internal static bool IsEnglishBangla(string language) => language is "en+bn" or "bn+en";
    internal static Model ForPhrase(string languages, string chosen)
    {
        if (Array.IndexOf(languages.Split('+'), chosen) < 0)
            throw new InvalidDataException("Detected language is outside the selection.");
        if (chosen == "bn") return All[3];
        return IsEnglishBangla(languages) ? All[0] : All[2];
    }
    internal static int Select(string lang, bool ultra) => lang == "bn" ? 3 : ultra ? 2 : lang == "en" ? 0 : 1;
    public string Title => Folder switch { "v2" => "Parakeet V2", "v3" => "Parakeet V3", "ultra" => "Parakeet Ultra", _ => "Zipformer BN" };
    public string FileName => Path.Combine(Folder, Folder == "bn" ? "encoder.onnx" : "encoder.int8.onnx");
}

internal sealed class Speech : IDisposable
{
    private OfflineRecognizer? recognizer;
    private OnlineRecognizer? bangla;
    private string? loaded;
    private readonly Detector detector=new();
    private Speech? alternate;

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
        string root = Library.Root(directory, model);
        if (loaded != root)
        {
            Dispose();
            string FileFor(string name)
            {
                var path = Path.Combine(root, name);
                if (!File.Exists(path)) throw new InvalidDataException("Model files missing. Extract the complete package.");
                return path;
            }
            if (model.Folder == "bn")
            {
                var bn = new OnlineRecognizerConfig();
                bn.ModelConfig.Transducer.Encoder = FileFor("encoder.onnx");
                bn.ModelConfig.Transducer.Decoder = FileFor("decoder.onnx");
                bn.ModelConfig.Transducer.Joiner = FileFor("joiner.onnx");
                bn.ModelConfig.Tokens = FileFor("tokens.txt");
                bn.ModelConfig.Provider = "cpu";
                bn.ModelConfig.ModelType = "zipformer2";
                bn.ModelConfig.NumThreads = Math.Clamp(Environment.ProcessorCount - 1, 1, 3);
                bn.DecodingMethod = "greedy_search";
                bangla = new OnlineRecognizer(bn);
                loaded = root;
                return;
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
        if(language.Contains('+')){
            var parts=new System.Collections.Generic.List<string>();
            foreach(var segment in Detector.Phrases(pcm)){
                token.ThrowIfCancellationRequested();
                var audio=Samples(segment,false);
                if(audio.Length==0) continue;
                string chosen;
                try{chosen=detector.Pick(audio,directory,language);}
                finally{Array.Clear(audio);}
                var engine=chosen=="bn"?(alternate??=new Speech()):this;
                var text=engine.Recognize(segment,directory,Model.ForPhrase(language,chosen),chosen,token,denoise,preview).GetAwaiter().GetResult();
                if(text.Length>0)parts.Add(text);
            }
            return Task.FromResult(string.Join(" ",parts));
        }
        var samples = Samples(pcm, denoise);
        if (samples.Length == 0) return Task.FromResult("");
        try
        {
            Prepare(directory, model);
            token.ThrowIfCancellationRequested();
            if (bangla != null)
            {
                using var input = bangla.CreateStream();
                input.AcceptWaveform(16000, samples);
                input.AcceptWaveform(16000, new float[8000]);
                input.InputFinished();
                while (bangla.IsReady(input))
                {
                    token.ThrowIfCancellationRequested();
                    bangla.Decode(input);
                }
                return Task.FromResult(Clean(bangla.GetResult(input).Text));
            }
            using var stream = recognizer!.CreateStream();
            stream.AcceptWaveform(16000, samples);
            recognizer.Decode(stream);
            token.ThrowIfCancellationRequested();
            return Task.FromResult(Clean(stream.Result.Text));
        }
        finally { Array.Clear(samples); }
    }
    public void Dispose() { alternate?.Dispose(); alternate=null; detector.Dispose(); recognizer?.Dispose(); recognizer = null; bangla?.Dispose(); bangla = null; loaded = null; }
}
