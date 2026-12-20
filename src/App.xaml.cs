using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows;
using NAudio.Wave;

namespace CaretVoice;

public partial class App : Application
{
    private Mutex? single;

    protected override void OnStartup(StartupEventArgs e)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        base.OnStartup(e);
        if (e.Args.Length == 2 && e.Args[0] == "--wav")
        {
            ConvertFile(e.Args[1]);
            return;
        }
        if (e.Args.Length == 1 && e.Args[0] == "--preview")
        {
            Preview(); return;
        }
        single = new Mutex(true, @"Local\CaretVoice.SingleInstance", out var first);
        if (!first)
        {
            EventWaitHandle.TryOpenExisting(@"Local\CaretVoice.Show", out var signal);
            signal?.Set();
            signal?.Dispose();
            Shutdown();
            return;
        }
        var main = new MainWindow();
        MainWindow = main;
        main.Show();
    }

    private async void Preview()
    {
        try { await new MainWindow().RenderPreview(); Shutdown(0); }
        catch (Exception ex) { Console.Error.WriteLine(ex); Shutdown(1); }
    }

    private async void ConvertFile(string file)
    {
        try
        {
            using var reader = new WaveFileReader(file);
            var format = reader.WaveFormat;
            if (format.Encoding != WaveFormatEncoding.Pcm || format.SampleRate != 16000 ||
                format.BitsPerSample != 16 || format.Channels != 1 || reader.Length > Recorder.LimitSeconds * 32000)
                throw new InvalidDataException("Use a 16 kHz, 16-bit mono PCM WAV file up to 120 seconds long.");
            var audio = new byte[reader.Length];
            reader.ReadExactly(audio);
            using var speech = new Speech();
            var options = Settings.Load();
            var directory = Path.Combine(AppContext.BaseDirectory, "models");
            if (options.SelectedModel == 1 && !Library.Complete(Library.Root(directory,Model.All[1]))) options.Ultra = true;
            if (options.Missing(directory) is string missing) throw new InvalidDataException(missing);
            var text = await speech.Recognize(audio, directory, Model.All[options.SelectedModel], options.Detection, CancellationToken.None, options.ReduceNoise);
            using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false));
            output.WriteLine(text);
            Shutdown(text == "" ? 2 : 0);
        }
        catch (Exception ex)
        {
            using var error = new StreamWriter(Console.OpenStandardError(), new UTF8Encoding(false));
            error.WriteLine(ex.Message);
            Shutdown(1);
        }
    }
}
