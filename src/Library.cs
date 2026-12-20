using System;
using System.IO;
using System.Diagnostics;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using System.Text.RegularExpressions;

namespace CaretVoice;

internal static class Library
{
    static readonly HttpClient Client = new() { Timeout = TimeSpan.FromMinutes(40) };
    internal static readonly string Cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CaretVoice","models");
    internal static bool Complete(string path)
    {
        string suffix = Path.GetFileName(path) == "bn" ? ".onnx" : ".int8.onnx";
        foreach (var name in new[]{"encoder"+suffix,"decoder"+suffix,"joiner"+suffix,"tokens.txt"})
            if (!File.Exists(Path.Combine(path,name))) return false;
        return true;
    }

    internal static string Root(string directory, Model model)
    {
        var local=Path.Combine(directory,model.Folder);
        return Complete(local) || model.Folder is not ("v2" or "v3") ? local : Path.Combine(Cache,model.Folder);
    }

    internal static async Task Install(string version,IProgress<string> progress,CancellationToken token,string? archive=null,string? destination=null)
    {
        if(version is not ("v2" or "v3"))throw new ArgumentException("Unsupported model");
        var name=$"sherpa-onnx-nemo-parakeet-tdt-0.6b-{version}-int8";
        var cache=destination??Cache;
        var dest=Path.Combine(cache,version);
        if(Complete(dest))return;
        if(Directory.Exists(dest))throw new IOException("Incomplete folder: "+dest);
        var stage=Directory.CreateDirectory(Path.Combine(cache,Guid.NewGuid().ToString("N"))).FullName;
        try
        {
            string file=archive??Path.Combine(stage,"model.tar.bz2");
            if(archive==null)
            {
                using var response=await Client.GetAsync($"https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/{name}.tar.bz2",HttpCompletionOption.ResponseHeadersRead,token);
                response.EnsureSuccessStatusCode();
                await using var input=await response.Content.ReadAsStreamAsync(token);
                await using var output=File.Create(file);
                var buffer=new byte[131072];
                int n;long last=0;
                while((n=await input.ReadAsync(buffer,token))>0)
                {
                    await output.WriteAsync(buffer.AsMemory(0,n),token);
                    if(output.Length>600_000_000)throw new IOException("Unexpected model size.");
                    if(output.Length-last>=2_000_000){last=output.Length;progress.Report($"Downloading {version.ToUpperInvariant()} · {last/1_000_000} MB");}
                }
            }
            progress.Report("Checking SHA-256…");
            var hash=version=="v2"?"6FC4426B54AA549A0019B8A75B8DEA59164E71790A37AC56A045AD57F915F714":"A2BC508667E1016024D4A335627C1F3D866A0B9E70A2279FED299B18E756E3D1";
            await using(var stream=File.OpenRead(file))
                if(Convert.ToHexString(await SHA256.HashDataAsync(stream,token))!=hash)throw new InvalidDataException("Model checksum failed.");
            progress.Report("Installing model…");
            var unpack=Directory.CreateDirectory(Path.Combine(stage,"ready")).FullName;
            var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"tar.exe")){UseShellExecute=false,CreateNoWindow=true};
            foreach(var arg in new[]{"-xf",file,"-C",unpack,"--strip-components","1"})start.ArgumentList.Add(arg);
            foreach(var entry in new[]{"encoder.int8.onnx","decoder.int8.onnx","joiner.int8.onnx","tokens.txt","README.md"})start.ArgumentList.Add(name+"/"+entry);
            using var tar=Process.Start(start)??throw new IOException("Windows tar unavailable.");
            await tar.WaitForExitAsync();
            token.ThrowIfCancellationRequested();
            if(tar.ExitCode!=0||!Complete(unpack))throw new IOException("Model extraction failed.");
            Directory.Move(unpack,dest);
        }
        finally {try { Directory.Delete(stage,true); } catch(IOException){}}
    }

    internal static bool Terminal(string name) => name.ToLowerInvariant() is "windowsterminal" or "openconsole" or "cmd" or "conhost" or "powershell" or "pwsh";

    internal static string Identifier(string text)
    {
        var match=Regex.Match(text,@"(?i)^(snake|camel|pascal|kebab)\s*case[,:. ]+(.+)$");
        if(!match.Success)return text;
        var words=Regex.Matches(match.Groups[2].Value.ToLowerInvariant(),@"[\p{L}\p{M}\d]+");
        if(words.Count==0)return text;
        var mode=match.Groups[1].Value.ToLowerInvariant();
        var result=new System.Text.StringBuilder();
        foreach(Match word in words)
        {
            if(result.Length>0 && mode is "snake" or "kebab")result.Append(mode=="snake" ? "_" : "-");
            if(mode=="pascal" || mode=="camel" && result.Length>0)result.Append(char.ToUpperInvariant(word.Value[0])).Append(word.Value[1..]);
            else result.Append(word.Value);
        }
        return result.ToString();
    }

    internal static string Format(string text,string rules,bool commands)
    {
        if(commands)
        {
            var parts=Regex.Split(text,@"(?i)(?<!\w)(?:scratch that|cancella ultima frase)(?!\w)[.,!?:;]*\s*");
            text=parts[0];
            for(int i=1;i<parts.Length;i++)
            {
                var prior=text.TrimEnd().TrimEnd('.','?','!');
                int end=prior.LastIndexOfAny(new[]{'.','?','!','\n'});
                text=(end<0?"":prior[..(end+1)]+" ")+parts[i];
            }
            text=Regex.Replace(text,@"(?i)(?<!\w)(?:insert comma|inserisci virgola)(?!\w)[.,:;]* *",", ").Replace(" ,",",");
        }
        foreach(var line in rules.Split('\n',StringSplitOptions.RemoveEmptyEntries))
        {
            var pair=line.Split("=>",2,StringSplitOptions.TrimEntries);
            if(pair.Length==2&&pair[0].Length>0&&pair[1].Length>0)
                text=Regex.Replace(text,@"(?<!\w)"+Regex.Escape(pair[0])+@"(?!\w)",_=>pair[1],RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
            if(text.Length>32000)return "";
        }
        return text.Trim();
    }
}
