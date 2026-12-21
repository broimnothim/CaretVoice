using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using CaretVoice;
using System.Windows.Forms;
using System.Threading.Tasks;

static class Program
{
    static void Check(bool success, string what)
    {
        if (!success) throw new Exception(what);
        Console.WriteLine("OK  " + what);
    }

    [STAThread]
    static void Main(string[] args)
    {
        if(args.Length==4 && args[0]=="--switch"){
            var cfg=new Settings{Language=Settings.EnglishBangla,Ultra=true};
            using var engine=new Speech();
            foreach(var pair in new[]{(args[2],"en","[A-Za-z]"),(args[3],"bn",@"[\u0980-\u09ff]"),(args[2],"en","[A-Za-z]")}){
                cfg.SwitchSingleLanguage();
                Check(cfg.Missing(args[1])==null && cfg.Detection==pair.Item2 && cfg.SelectedModel==(pair.Item2=="en"?0:3),"Model ready for "+pair.Item2);
                var result=engine.Recognize(File.ReadAllBytes(pair.Item1),args[1],Model.All[cfg.SelectedModel],cfg.Detection,CancellationToken.None).Result;
                Check(System.Text.RegularExpressions.Regex.IsMatch(result,pair.Item3),"Expected script for "+pair.Item2);
            }
            return;
        }
        if(args.Length==4 && args[0]=="--detect"){
            using var lid=new Detector();
            foreach(var pair in new[]{(args[2],"en"),(args[3],"bn")}){
                var audio=Speech.Samples(File.ReadAllBytes(pair.Item1));
                var lang=lid.Pick(audio,args[1],"en+bn");
                Console.WriteLine(lang);
                Check(lang==pair.Item2,"Auto "+pair.Item2);
            }
            using var engine=new Speech();
            byte[] both=[..File.ReadAllBytes(args[2]),..new byte[32000],..File.ReadAllBytes(args[3])];
            string result=engine.Recognize(both,args[1],Model.All[0],"en+bn",CancellationToken.None).Result;
            Console.WriteLine(result);
            Check(System.Text.RegularExpressions.Regex.IsMatch(result,@"[a-zA-Z].*[\u0980-\u09ff]"),"Two scripts");
            byte[] reverse=[..File.ReadAllBytes(args[3]),..new byte[32000],..File.ReadAllBytes(args[2])];
            string preview=engine.Recognize(reverse,args[1],Model.All[0],"bn+en",CancellationToken.None,true,true).Result;
            Console.WriteLine(preview);
            Check(System.Text.RegularExpressions.Regex.IsMatch(preview,@"[\u0980-\u09ff].*[a-zA-Z]"),"Reverse preview");
            return;
        }
        var pairSettings=new Settings{Language=Settings.EnglishBangla};
        var quick = new Settings{Language=Settings.EnglishBangla,Ultra=false};
        quick.SwitchSingleLanguage();
        Check(quick.Detection=="en" && quick.SelectedModel==0,"Quick switch from pair to English V2");
        quick.SwitchSingleLanguage();
        Check(quick.Detection=="bn" && quick.SelectedModel==3 && !quick.Bilingual,"Quick switch to Bangla only");
        quick.SwitchSingleLanguage();
        Check(quick.Detection=="en" && quick.SelectedModel==0,"Quick switch always returns to V2");
        quick.Language=0;
        quick.SwitchSingleLanguage();
        Check(quick.Detection=="it","Other language selections are unchanged");
        Check(pairSettings.SelectedModel==0 && pairSettings.Detection=="en+bn","Dedicated pair");
        var legacy=new Settings{Language=Settings.Custom,Pair="bn+en"};
        Check(legacy.SelectedModel==0 && legacy.Bilingual,"Legacy bilingual selection");
        Check(Model.ForPhrase("en+bn","en").Folder=="v2" && Model.ForPhrase("bn+en","bn").Folder=="bn","Monolingual routing");
        Check(Model.ForPhrase("it+en","it").Folder=="ultra","Custom language routing");
        Check(Model.ForPhrase("it+en","en").Folder=="v2" && Model.Select("en",true)==0,"English always uses V2");
        Check(new Settings { Language=Settings.AllLanguages }.ModelLabel=="V2 + Ultra + Zipformer","Automatic model label");
        try { Model.ForPhrase("bn+en","fr"); throw new Exception("Unexpected third language"); } catch(InvalidDataException) {}
        Check(new Settings{Language=Settings.AllLanguages}.Detection.Split('+').Length==26,"All language count");
        Check(new Settings{Language=26}.SelectedModel==3 && new Settings{Language=2,Ultra=false}.SelectedModel==0,"Single language routing");
        byte[] word = new byte[32000];
        Array.Fill(word,(byte)10);
        byte[] shortPair=[..word,..new byte[32000],..word];
        Check(System.Linq.Enumerable.Count(Detector.Phrases(shortPair))==2,"Pause after short phrase");
        Check(System.Linq.Enumerable.Count(Detector.Phrases(word))==1,"No break inside word");
        Check(Library.Identifier("Snake case current user ID.")=="current_user_id","snake case");
        Check(Library.Identifier("Camel case current user ID.")=="currentUserId","camel case");
        Check(Library.Identifier("I like camel case")=="I like camel case","literal prefix");
        Check(Library.Terminal("WindowsTerminal") && !Library.Terminal("notepad"),"terminal review");
        Check(Library.Format("Hello. Wrong. Scratch that. Correct.","",true)=="Hello. Correct.","voice correction");
        Check(Library.Format("carrot voice is ready","carrot voice => CaretVoice",false)=="CaretVoice is ready","vocabulary");
        Check(Library.Format("Scratch that","",false)=="Scratch that","literal mode");
        if(args.Length==3 && args[0]=="--install"){
            foreach(var version in new[]{"v2","v3"}){
                Library.Install(version,new Progress<string>(Console.WriteLine),CancellationToken.None,Path.Combine(args[1],version+".tar.bz2"),args[2]).GetAwaiter().GetResult();
                Check(Library.Complete(Path.Combine(args[2],version)),version+" verified install");
            }
            return;
        }
        Check(Speech.Clean("  un\r\n\t messaggio\0 bello  ") == "un messaggio bello", "Single line");
        Check(Speech.Clean("È l’ora 😊") == "È l’ora 😊", "Unicode");
        Check(Speech.Samples(new byte[32000]).Length == 0, "Silence");
        var pcm = new byte[32000];
        pcm[999] = 100;
        Check(Speech.Samples(pcm).Length == 0, "Isolated click");
        Array.Fill<byte>(pcm, 42);
        Check(Speech.Samples(pcm).Length == 17600, "Short utterance padded");
        Check(Speech.Samples(pcm[..800]).Length == 0, "Too short");
        var detector=new PauseDetector();
        for(int i=0;i<60;i++)detector.Observe(.001);
        Check(!detector.Ready,"No finish before speech");
        for(int i=0;i<16;i++)detector.Observe(.05);
        for(int i=0;i<39;i++)detector.Observe(.002);
        Check(!detector.Ready,"Short pause");
        detector.Observe(.001);
        Check(detector.Ready,"Two-second endpoint");
        var noise=new float[32000];double raw=0,clean=0;
        var random=new Random(42);
        for(int i=0;i<noise.Length;i++){noise[i]=(float)(.02*(random.NextDouble()-.5)+.01*Math.Sin(i*2*Math.PI*60/16000));raw+=noise[i]*noise[i];}
        var background = new byte[noise.Length * 2];
        for (int i = 0; i < noise.Length; i++)
            BitConverter.TryWriteBytes(background.AsSpan(2 * i), (short)(noise[i] * 32767));
        Check(Speech.Samples(background).Length != 0, "Control with noise reduction disabled");
        Check(Speech.Samples(background, true).Length == 0, "Steady background skipped before decoding");
        Check(Speech.Samples(background[..16000], true).Length == 0, "Padding excluded from noise estimate");
        for (int i = 9000; i < 16000; i++)
            BitConverter.TryWriteBytes(background.AsSpan(2 * i), (short)(noise[i] * 32767 + 2000 * Math.Sin(.16 * i)));
        Check(Speech.Samples(background, true).Length == noise.Length, "Foreground retained over noise");
        NoiseReducer.Apply(noise, noise.Length);foreach(var x in noise)clean+=x*x;
        Console.WriteLine($"Stationary noise reduction {10*Math.Log10(raw/clean):F1} dB");
        Check(clean<raw*.6,"Stationary noise attenuated");
        if (args.Length == 1 && args[0] == "--input")
        {
            using var form = new Form { Text = "CaretVoice · Local test", TopMost = true };
            var first = new TextBox { Dock = DockStyle.Top };
            var second = new TextBox { Dock = DockStyle.Bottom };
            form.Controls.AddRange([first, second]);
            form.Shown += async (_, _) =>
            {
                try
                {
                    form.Activate();
                    first.Focus();
                    var window = form.Handle;
                    if (Target.GetForegroundWindow() != window)
                        await Task.Run(() => System.Windows.Automation.AutomationElement.FromHandle(window).SetFocus());
                    first.Focus();
                    for (int i = 0; i < 80 && form.Handle != Target.GetForegroundWindow(); i++)
                        await Task.Delay(150);
                    await Task.Delay(300);
                    Check(form.Handle == Target.GetForegroundWindow(), "Test window foreground");
                    Check(first.Focused, "First field focused");
                    var target = await Target.Capture(form.Handle);
                    Check(target != null, "Focus acquired");
                    Check(await target!.Write("Caffè e tè!", () => true), "SendInput");
                    await Task.Delay(250);
                    Check(first.Text == "Caffè e tè!", "Unicode received");
                    first.Select(5, 0);
                    var next = await Target.Capture(window);
                    Check(next != null && first.Focused, "Caret in test field");
                    Check(await next!.Write(", latte", () => true), "Insert at caret");
                    await Task.Delay(250);
                    Check(first.Text == "Caffè, latte e tè!", "Surrounding text preserved");
                    first.SelectAll();
                    Check(await next!.Write("আমি বাংলা বলি। English",()=>true),"Unicode paste");
                    await Task.Delay(350);
                    Check(first.Text=="আমি বাংলা বলি। English","Bangla exact match");
                    second.Focus();
                    Check(!await target.Write("abc", () => true), "Focus change blocks typing");
                    second.UseSystemPasswordChar = true;
                    second.Focus();
                    Check(await Target.Capture(form.Handle) == null, "Password field blocked");
                }
                catch (Exception ex) { Console.Error.WriteLine(ex); Environment.ExitCode = 1; }
                finally { form.Close(); }
            };
            Application.Run(form);
        }
        else if (args.Length == 4 && args[0]=="--extended")
        {
            Check(Model.Select("bn",true)==3 && Model.Select("en",false)==0 && Model.Select("it",true)==2, "model selection");
            using var speech=new Speech();
            foreach(var index in new[]{3,2,3})
            {
                var buffer = File.ReadAllBytes(index==2?args[2]:args[3]);
                if(index==3) buffer=buffer[44..];
                var text=speech.Recognize(buffer,args[1],Model.All[index],index==2?"it":"bn",CancellationToken.None,true).Result;
                Console.WriteLine(text);
                Check(index==2?text.Contains("stazione"):System.Text.RegularExpressions.Regex.IsMatch(text,@"[\u0980-\u09FF]{3}"),"decode "+Model.All[index].Title);
            }
        }
        else if (args.Length == 3)
        {
            using var speech=new Speech();
            foreach (var model in Model.All[..2]){
                var audio=File.ReadAllBytes(args[model==Model.All[0]?1:2]);
                var timer=Stopwatch.StartNew();
                string lang=model==Model.All[0]?"en":"it";
                var part=speech.Recognize(audio[..Math.Min(audio.Length,80000)],args[0],model,lang,CancellationToken.None,true,true).GetAwaiter().GetResult();
                Console.WriteLine($"{model.Folder} first preview {timer.Elapsed.TotalSeconds:F2}s  {part}");
                timer.Restart();
                var result=speech.Recognize(audio,args[0],model,lang,CancellationToken.None,true).GetAwaiter().GetResult();
                Console.WriteLine($"{model.Folder} warm {timer.Elapsed.TotalSeconds:F2}s  {result}");
                Check(result.Contains(lang=="it"?"stazione":"station",StringComparison.OrdinalIgnoreCase),lang+" speech");
            }
        }
    }
}
