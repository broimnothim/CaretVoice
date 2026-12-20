using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Collections.Generic;
namespace CaretVoice;
internal sealed class Detector : IDisposable
{
    const string Lib = "whisper.dll";
    [DllImport(Lib)] static extern IntPtr whisper_init_from_buffer(byte[] data, nuint len);
    [DllImport(Lib)] static extern int whisper_pcm_to_mel(IntPtr ctx,float[] samples,int n,int threads);
    [DllImport(Lib)] static extern int whisper_lang_auto_detect(IntPtr ctx,int offset,int threads,[Out]float[] scores);
    [DllImport(Lib)] static extern int whisper_lang_max_id();
    [DllImport(Lib)] static extern int whisper_lang_id(string code);
    [DllImport(Lib)] static extern void whisper_free(IntPtr ctx);
    IntPtr ctx;
    public string Pick(float[] samples,string dir,string languages)
    {
        if(ctx==IntPtr.Zero){
            var bytes=File.ReadAllBytes(Path.Combine(dir,"ggml-base-q5_1.bin"));
            ctx=whisper_init_from_buffer(bytes,(nuint)bytes.Length);
            if(ctx==IntPtr.Zero) throw new InvalidDataException("Language detector unavailable.");
        }
        var p=new float[whisper_lang_max_id()+1];
        int threads=Math.Clamp(Environment.ProcessorCount-1,1,4);
        if(whisper_pcm_to_mel(ctx,samples,samples.Length,threads)!=0 || whisper_lang_auto_detect(ctx,0,threads,p)<0)
            throw new InvalidDataException("Language detection failed.");
        return languages.Split('+').Where(x=>whisper_lang_id(x)>=0).MaxBy(x=>p[whisper_lang_id(x)])!;
    }
    public static IEnumerable<byte[]> Phrases(byte[] pcm)
    {
        int start=0,quiet=0;
        for(int i=0;i+640<=pcm.Length;i+=640){
            double e=0;
            for(int j=i;j<i+640;j+=2){double a=BitConverter.ToInt16(pcm,j);e+=a*a;}
            quiet=e/320<10000?quiet+1:0;
            if(quiet==34 && i-start>=38400 && pcm.Length-i>16000){
                int end=i-9600;
                yield return pcm[start..end];start=end;
            }
        }
        yield return pcm[start..];
    }
    public void Dispose(){if(ctx!=IntPtr.Zero)whisper_free(ctx);ctx=IntPtr.Zero;}
}
