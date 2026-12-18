using System;
using System.IO;
using System.Threading.Tasks;
using NAudio.Wave;

namespace CaretVoice;

internal sealed class Recorder : IDisposable
{
    internal const int LimitSeconds = 120;
    private readonly WaveInEvent input = new()
    {
        DeviceNumber = -1,
        WaveFormat = new WaveFormat(16000, 16, 1),
        BufferMilliseconds = 50,
        NumberOfBuffers = 4
    };
    private readonly MemoryStream audio = new();
    private readonly TaskCompletionSource stopped = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal volatile float Level;
    readonly PauseDetector pause = new();
    internal volatile bool Paused;
    public byte[] Snapshot(int lastSeconds)
    {
        lock (audio)
        {
            int length = (int)audio.Length;
            int start = Math.Max(0, length - lastSeconds * 32000);
            return audio.GetBuffer().AsSpan(start, length - start).ToArray();
        }
    }
    internal bool Ended => stopped.Task.IsCompleted;

    public void Start()
    {
        input.DataAvailable += Capture;
        input.RecordingStopped += (_, e) =>
        {
            if (e.Exception != null) stopped.TrySetException(e.Exception);
            else stopped.TrySetResult();
        };
        input.StartRecording();
    }

    private void Capture(object? sender, WaveInEventArgs e)
    {
        float peak = 0; double energy = 0;
        for (int i = 0; i + 1 < e.BytesRecorded; i += 2)
        {
            float v = BitConverter.ToInt16(e.Buffer, i) / 32768f;
            peak = Math.Max(peak, Math.Abs(v)); energy += v * v;
        }
        pause.Observe(Math.Sqrt(energy / Math.Max(1, e.BytesRecorded / 2))); Paused = pause.Ready;
        Level = peak;
        lock (audio)
        {
            int remaining = LimitSeconds * 32000 - (int)audio.Length;
            if (remaining > 0) audio.Write(e.Buffer, 0, Math.Min(e.BytesRecorded, remaining));
        }
    }

    public async Task<byte[]> Stop()
    {
        if (!Ended) input.StopRecording();
        await stopped.Task.WaitAsync(TimeSpan.FromSeconds(4));
        lock (audio) return audio.ToArray();
    }

    public void Dispose()
    {
        input.DataAvailable -= Capture;
        input.Dispose();
        lock (audio)
        {
            Array.Clear(audio.GetBuffer());
            audio.SetLength(0);
        }
    }
}
