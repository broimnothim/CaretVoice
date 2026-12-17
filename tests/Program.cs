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
        Check(Speech.Clean("  un\r\n\t messaggio\0 bello  ") == "un messaggio bello", "Single line");
        Check(Speech.Clean("È l’ora 😊") == "È l’ora 😊", "Unicode");
        Check(Speech.Samples(new byte[32000]).Length == 0, "Silence");
        var pcm = new byte[32000];
        pcm[999] = 100;
        Check(Speech.Samples(pcm).Length == 0, "Isolated click");
        Array.Fill<byte>(pcm, 42);
        Check(Speech.Samples(pcm).Length == 17600, "Short utterance padded");
        Check(Speech.Samples(pcm[..800]).Length == 0, "Too short");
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
        else if (args.Length == 2)
        {
            using var speech = new Speech();
            foreach (var model in Model.All)
            {
                var timer = Stopwatch.StartNew();
                var result = speech.Recognize(File.ReadAllBytes(args[1]), args[0], model, "it", CancellationToken.None)
                    .GetAwaiter().GetResult();
                Console.WriteLine($"{model.FileName} {timer.Elapsed.TotalSeconds:F2}s  {result}");
                Check(result.Contains("stazione", StringComparison.OrdinalIgnoreCase), "Italian speech");
            }
        }
    }
}
