using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace CaretVoice;

public partial class MainWindow : Window
{
    [DllImport("user32.dll")] private static extern bool RegisterHotKey(nint h, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(nint h, int id);

    private readonly Settings settings = Settings.Load();
    private readonly Speech speech = new();
    private readonly Stopwatch elapsed = new();
    private readonly Pill pill = new();
    private readonly DispatcherTimer timer = new();
    private readonly Forms.NotifyIcon tray = new();
    private readonly EventWaitHandle showSignal = new(false, EventResetMode.AutoReset, @"Local\CaretVoice.Show");
    private readonly string models = Path.Combine(AppContext.BaseDirectory, "models");
    private readonly string[] languages = ["Italian", "Auto-detect · 25 languages", "English", "Spanish", "French", "German", "Portuguese", "Bulgarian", "Croatian", "Czech", "Danish", "Dutch", "Estonian", "Finnish", "Greek", "Hungarian", "Latvian", "Lithuanian", "Maltese", "Polish", "Romanian", "Russian", "Slovak", "Slovenian", "Swedish", "Ukrainian", "Bangla (Bengali)", "Auto · Selected languages", "Auto · All 26 languages"];
    private nint handle;
    private bool ready, registered, closing, external, pending, inserting;
    private int phase;
    private Recorder? recorder;
    private Task loading = Task.CompletedTask;
    private int loadVersion;
    private void Preload()
    {
        var model = Model.All[settings.ModelIndex];
        int request = ++loadVersion;
        var prior = loading;
        loading = LoadAsync();
        async Task LoadAsync()
        {
            try
            {
                if (phase == 0) Headline.Text = $"Loading {model.Title}…";
                await prior;
                if (closing || request != loadVersion) return;
                await Task.Run(() => speech.Prepare(models, model));
                if (!closing && request == loadVersion && phase == 0) Headline.Text = "Ready to dictate";
            }
            catch (Exception) { if (!closing && request == loadVersion) { Headline.Text = "Model unavailable"; Hint.Text = Status.Text = "Check the models folder and Visual C++ x64 runtime."; } }
        }
    }
    private Task previewTask = Task.CompletedTask;
    private CancellationTokenSource? previewCancel;
    private string before = "";
    private double nextPreview;
    private bool heard;
    private async Task PreviewAsync(byte[] buffer, CancellationToken cancel)
    {
        try
        {
            string lang = settings.Detection;
            bool filter = settings.ReduceNoise;
            var text = await Task.Run(() => speech.Recognize(buffer, models, Model.All[settings.ModelIndex], lang, cancel, filter, true));
            if (!closing && phase == 1 && !cancel.IsCancellationRequested && text.Length > 0)
            {
                Transcript.Text = text; Transcript.ScrollToEnd(); pill.PreviewText(text);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception) { if (phase == 1) Status.Text = "Live preview unavailable. Final transcription will still run."; }
        finally { Array.Clear(buffer); }
    }
    private CancellationTokenSource? job;
    private Task<Target?>? target;
    private nint origin, initialControl;
    private DateTime hideFeedback;

    public MainWindow()
    {
        InitializeComponent();
        double scale = Math.Min(1, Math.Min((SystemParameters.WorkArea.Height - 8) / Height,
            (SystemParameters.WorkArea.Width - 8) / Width));
        Height *= scale;
        Width *= scale;
        LanguageList.ItemsSource = languages;
        LanguageList.SelectedIndex = settings.Language;
        RefreshModels();
        ShortcutList.ItemsSource = Settings.Shortcuts;
        ShortcutList.SelectedIndex = settings.Shortcut;
        Floating.IsChecked = settings.Floating;
        Live.IsChecked = settings.Live; Noise.IsChecked = settings.ReduceNoise; AutoStop.IsChecked = settings.AutoStop;
        Manual.IsChecked = settings.Review;
        Rules.Text=settings.Rules;
        Commands.IsChecked=settings.Commands;
        History.IsChecked=settings.History;
        Terminal.IsChecked=settings.Terminal;
        Identifiers.IsChecked=settings.Identifiers;
        pill.Toggle += () => { if (pending) InsertAgain(); else Toggle(); };
        pill.Abort += () => { if (pending) ResetPending(); else CancelJob(); };
        timer.Tick += Tick;
        SourceInitialized += (_, _) =>
        {
            handle = new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(handle).AddHook(HotKey);
            ready = true;
            SetupTray();
            Configure();
            SetPhase(0);
            timer.Start();
        };
        Closing += (_, e) =>
        {
            if (!closing) { e.Cancel = true; Hide(); }
        };
    }

    private void SetupTray()
    {
        tray.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        tray.Text = "CaretVoice";
        tray.ContextMenuStrip = new Forms.ContextMenuStrip();
        tray.ContextMenuStrip.Items.Add("Open CaretVoice", null, (_, _) => OpenPanel());
        tray.ContextMenuStrip.Items.Add("Quit", null, (_, _) => Quit());
        tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) OpenPanel(); };
        tray.Visible = true;
    }

    private void Configure()
    {
        if (registered) UnregisterHotKey(handle, 1);
        uint key = settings.Shortcut switch { 0 => 0x44, 1 => 0x4A, _ => 0x78 };
        registered = RegisterHotKey(handle, 1, settings.Shortcut == 2 ? 0x4006u : 0x4003u, key);
        Keys.Children.Clear();
        foreach (var part in Settings.Shortcuts[settings.Shortcut].Split(" + "))
            Keys.Children.Add(new Border
            {
                Style = (Style)FindResource("Keycap"),
                Child = new TextBlock { Text = part, FontWeight = FontWeights.SemiBold, FontSize = 13 }
            });
        LanguageName.Text = languages[settings.Language];
        ModelName.Text = Model.All[settings.ModelIndex].Title;
        string info = settings.Review ? "Review mode is on. Use Copy to move your text to another app." :
            "Click where you want to type. CaretVoice won’t press Enter.";
        if (!registered) info = "This shortcut is in use. Choose another one in Settings.";
        if (!Library.Complete(Library.Root(models,Model.All[settings.ModelIndex])))
            info = "Model missing. Extract the models folder next to CaretVoice.exe.";
        Status.Text = Hint.Text = info;
        if (!pending) Feedback("");
    }

    private nint HotKey(nint h, int msg, nint w, nint l, ref bool handled)
    {
        if (msg == 0x21 && Record.IsMouseOver && Record.IsEnabled)
        {
            handled = true;
            return 3;
        }
        if (msg == 0x0312 && w == 1)
        {
            handled = true;
            Toggle();
        }
        return 0;
    }

    private void Toggle()
    {
        if (managing || phase == 2 || closing || inserting) return;
        if (phase == 1) { Finish(); return; }
        if (pending) ResetPending();
        if (!Library.Complete(Library.Root(models,Model.All[settings.ModelIndex])))
        {
            OpenPanel();
            Status.Text = "Model missing. Extract the models folder next to CaretVoice.exe.";
            return;
        }
        external = !settings.Review;
        origin = 0;
        initialControl = 0;
        target = null;
        RememberDestination();
        try
        {
            recorder = new Recorder();
            recorder.Start();
            Preload();
            job = new CancellationTokenSource();
            before = Transcript.Text; nextPreview = 1.35; heard = false;
            previewCancel = CancellationTokenSource.CreateLinkedTokenSource(job.Token);
            elapsed.Restart();
            ShowHome();
            SetPhase(1);
            Status.Text = external ? (origin == 0 ? "Click where you want to type, then tap Stop on the floating mic." :
                "Stop dictation to insert text at the cursor.") :
                "Stop recording to see your transcript here.";
            if (settings.Live) { Transcript.Clear(); Status.Text = external ? "Live preview · Stop to insert the final text." : "Live preview · Stop to review the final text."; }
            if (settings.AutoStop) Status.Text = "Auto-stop is on · Pause for two seconds to finish.";
        }
        catch (Exception)
        {
            recorder?.Dispose();
            recorder = null;
            SetPhase(0);
            OpenPanel();
            Status.Text = "Microphone unavailable. Check your input device and Windows permissions.";
        }
    }

    private void RememberDestination()
    {
        if (!external || origin != 0) return;
        var window = Target.GetForegroundWindow();
        if (window == 0 || window == handle) return;
        if(settings.Terminal && Target.IsTerminal(window)){external=false;return;}
        origin = window;
        initialControl = Target.Focus(window);
        target = Target.Capture(window);
    }

    private void ResetPending()
    {
        pending = false;
        Feedback("");
    }

    private void OfferInsert()
    {
        pending = true;
        hideFeedback = DateTime.MaxValue;
        pill.Update(3, "Insert", "Select a text field, then click to insert your latest transcript");
        if (!pill.IsVisible) pill.Show();
        Status.Text = "Click a text field, then choose Insert on the floating toolbar.";
    }

    private async void InsertAgain()
    {
        if (inserting || !pending || closing) return;
        var window = Target.GetForegroundWindow();
        if (window == handle || window == 0)
        {
            Status.Text = "Click in a message or search box first.";
            return;
        }
        inserting = true;
        try
        {
            var field = await Target.Capture(window);
            if (field != null && pending && !closing &&
                await field.Write(Transcript.Text, () => pending && !closing))
            {
                pending = false;
                Feedback("Done");
                Status.Text = "Text inserted at the cursor.";
            }
            else if (pending && !closing)
            {
                Status.Text = "This field can’t accept text. Choose another field or use Copy.";
                pill.Update(3, "Retry", "Select an editable field first");
            }
        }
        finally { inserting = false; }
    }

    private async void Finish()
    {
        if (phase != 1 || job == null || recorder == null) return;
        var token = job.Token;
        RememberDestination();
        previewCancel?.Cancel();
        SetPhase(2);
        Status.Text = "Transcribing on your device…";
        string message = "Dictation canceled.";
        string feedback = "Canceled";
        bool reveal = false;
        byte[]? pcm = null;
        try
        {
            using (var active = recorder)
            {
                recorder = null;
                pcm = await active.Stop();
            }
            token.ThrowIfCancellationRequested();
            await previewTask;
            token.ThrowIfCancellationRequested();
            await loading; token.ThrowIfCancellationRequested();
            var model = Model.All[settings.ModelIndex];
            string language = settings.Detection;
            var result = await Task.Run(() => speech.Recognize(pcm, models, model, language, token, settings.ReduceNoise), token);
            token.ThrowIfCancellationRequested();
            result = Library.Format(result,settings.Rules,settings.Commands);
            if(settings.Identifiers)result=Library.Identifier(result);
            if (result.Length == 0)
            {
                message = "No speech detected. Move closer to the microphone and try again.";
                feedback = "No speech";
            }
            else
            {
                var field = target == null ? null : await target;
                token.ThrowIfCancellationRequested();
                if (field == null && origin != 0 && origin == Target.GetForegroundWindow()
                    && initialControl != 0 && initialControl == Target.Focus(origin))
                    field = await Target.Capture(origin);
                bool sent = field != null && await field.Write(result, () => !token.IsCancellationRequested);
                token.ThrowIfCancellationRequested();
                if(settings.History){recent.Insert(0,result);if(recent.Count>10)recent.RemoveAt(10);}
                before = result;
                Transcript.Text = result;
                Transcript.ScrollToHome();
                reveal = !external;
                pending = external && !sent;
                feedback = sent ? "Done" : "Ready";
                message = sent ? "Text inserted. Check it in the app before sending." :
                    external ? "Select a field and click Insert." :
                    "Edit your transcript here, then copy it into your chat.";
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception e)
        {
            message = e is InvalidDataException ? e.Message :
                "Transcription failed. Check your mic, model and Visual C++ x64 runtime.";
            feedback = "Error";
            reveal = true;
        }
        finally
        {
            await previewTask;
            await loading;
            speech.Dispose();
            previewCancel?.Dispose(); previewCancel = null;
            pill.PreviewText("");
            if (!closing && settings.Live && Transcript.Text != before) Transcript.Text = before;
            before = "";
            if (pcm != null) Array.Clear(pcm);
            job.Dispose();
            job = null;
            target = null;
            if (!closing)
            {
                SetPhase(0);
                Status.Text = message;
                if (pending) OfferInsert();
                else Feedback(feedback);
                if (reveal) OpenPanel();
            }
        }
    }

    private void CancelJob()
    {
        job?.Cancel();
        if (phase == 1) Finish();
        else if (phase == 2) Status.Text = "Canceling…";
    }

    private void SetPhase(int value)
    {
        phase = value;
        bool idle = value == 0;
        Options.IsEnabled = Floating.IsEnabled = LanguageButton.IsEnabled = idle;
        Record.IsEnabled = value != 2;
        RecordLabel.Text = idle ? "Start dictation" : value == 1 ? "Stop" : "Transcribing…";
        RecordIcon.Text = idle ? "\uE720" : value == 1 ? "\uE71A" : "\uE9D9";
        Cancel.Visibility = idle ? Visibility.Collapsed : Visibility.Visible;
        Headline.Text = idle ? "Ready to dictate" : value == 1 ? "Listening" : "Transcribing…";
        timer.Interval = TimeSpan.FromMilliseconds(idle ? 350 : 65);
        Meter.Update(phase, 0);
        if (!idle)
        {
            pill.Update(value, value == 1 ? "00:00" : "Transcribing", value == 1 ? "Stop and transcribe" : "Transcribing");
            if (!pill.IsVisible) pill.Show();
        }
        TextUpdated(this, null);
    }

    private void Feedback(string text)
    {
        hideFeedback = text == "" ? DateTime.MaxValue : DateTime.UtcNow.AddSeconds(2);
        pill.Update(0, text, "Dictate in the active field  ·  " + Settings.Shortcuts[settings.Shortcut]);
        if (settings.Floating || text != "") { if (!pill.IsVisible) pill.Show(); }
        else pill.Hide();
    }

    private void Tick(object? sender, EventArgs e)
    {
        if (showSignal.WaitOne(0)) OpenPanel();
        if (phase == 0)
        {
            if (DateTime.UtcNow >= hideFeedback) Feedback("");
            return;
        }
        Meter.Update(phase, recorder?.Level ?? 0);
        if (phase == 2) pill.Meter("", 0);
        if (phase == 1)
        {
            var time = elapsed.Elapsed;
            var stamp = time.ToString(@"mm\:ss");
            Headline.Text = "Listening   " + stamp;
            pill.Meter(stamp, recorder?.Level ?? 0);
            if (time.TotalSeconds >= Recorder.LimitSeconds || recorder?.Ended == true || (settings.AutoStop && recorder?.Paused == true)) { Finish(); return; }
            if (recorder != null && settings.Live && previewCancel != null)
            {
                heard |= recorder.Level > .008f;
                if (heard && loading.IsCompleted && time.TotalSeconds >= nextPreview && previewTask.IsCompleted)
                {
                    heard = false; nextPreview = time.TotalSeconds + 1.6;
                    previewTask = PreviewAsync(recorder.Snapshot(9), previewCancel.Token);
                }
            }
        }
    }

    private void Save()
    {
        Configure();
        if (!settings.Save()) Status.Text = Hint.Text = "Couldn’t save settings. Changes apply to this session only.";
    }

    private bool switching;
    private void RefreshModels()
    {
        switching = true;
        settings.ModelIndex = settings.SelectedModel;
        if(settings.Language>=27){
            EngineList.ItemsSource=new[]{"Ultra + Zipformer · Auto"};
            EngineList.SelectedIndex=0;
            EngineList.IsEnabled=false;
            switching=false;
            return;
        }
        bool bn = settings.ModelIndex == 3;
        bool installed=Library.Complete(Library.Root(models,Model.All[settings.Language==2?0:1]));
        if(!bn && !installed)settings.Ultra=true;
        settings.ModelIndex=settings.SelectedModel;
        var normal=settings.Language==2?"Parakeet V2 · English":"Parakeet V3 · 25 languages";
        EngineList.ItemsSource=bn?new[]{"Zipformer · Bangla"}:new[]{installed?normal:"Download "+normal,"Parakeet Ultra · 25 languages"};
        EngineList.SelectedIndex = !bn && settings.Ultra ? 1 : 0;
        EngineList.IsEnabled = !bn;
        switching = false;
    }

    private void EngineChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ready || switching || EngineList.SelectedIndex < 0 || settings.SelectedModel == 3) return;
        if(EngineList.SelectedIndex==0 && !Library.Complete(Library.Root(models,Model.All[settings.Language==2?0:1])))
        {
            RefreshModels();
            Dispatcher.InvokeAsync(()=>OpenLibrary(this,new RoutedEventArgs()));
            return;
        }
        settings.Ultra = EngineList.SelectedIndex == 1;
        settings.ModelIndex = settings.SelectedModel;
        Save();
    }

    private void Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!ready) return;
        settings.Language = LanguageList.SelectedIndex;
        RefreshModels();
        settings.Shortcut = ShortcutList.SelectedIndex;
        Save();
    }

    private void ChooseLanguages(object sender,RoutedEventArgs e)
    {
        var dialog=new Window{Owner=this,Title="Auto-detect languages",Width=390,Height=510,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Background,Foreground=Foreground};
        var dock=new DockPanel{Margin=new Thickness(18)};
        var ok=new Button{Content="Use selected languages",Height=42};
        DockPanel.SetDock(ok,Dock.Bottom);dock.Children.Add(ok);
        var list=new StackPanel();
        var boxes=new System.Collections.Generic.List<CheckBox>();
        foreach(var code in Settings.Languages){
            if(code.Length!=2)continue;
            var box=new CheckBox{Tag=code,Content=languages[Array.IndexOf(Settings.Languages,code)],IsChecked=Array.IndexOf(settings.Pair.Split('+'),code)>=0,Margin=new Thickness(4),Foreground=Foreground};
            boxes.Add(box);list.Children.Add(box);
        }
        dock.Children.Add(new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        ok.Click+=(_,_)=>{
            var selected=boxes.FindAll(b=>b.IsChecked==true).ConvertAll(b=>(string)b.Tag);
            if(selected.Count<2){ok.Content="Select at least two languages";return;}
            settings.Pair=string.Join("+",selected);
            LanguageList.SelectedIndex=27;
            Save();dialog.Close();
        };
        dialog.Content=dock;dialog.ShowDialog();
    }

    private void WritingClick(object sender,RoutedEventArgs e)
    {
        bool open=WritingPanel.Visibility!=Visibility.Visible;
        WritingPanel.Visibility=open?Visibility.Visible:Visibility.Collapsed;
        ModelCard.Visibility=CaptureCard.Visibility=open?Visibility.Collapsed:Visibility.Visible;
        WritingButton.Content=open?"Recording":"Writing";
        if(open)WritingPanel.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }

    private void RulesChanged(object sender,RoutedEventArgs e)
    {
        if(!ready||settings.Rules==Rules.Text)return;
        settings.Rules=Rules.Text;
        Save();
    }

    private void ChangeMode(object sender, RoutedEventArgs e)
    {
        settings.Live = Live.IsChecked == true; settings.ReduceNoise = Noise.IsChecked == true; settings.AutoStop = AutoStop.IsChecked == true;
        settings.Review = Manual.IsChecked == true;
        settings.Commands=Commands.IsChecked==true;
        settings.History=History.IsChecked==true;
        settings.Terminal=Terminal.IsChecked==true;
        settings.Identifiers=Identifiers.IsChecked==true;
        if(!settings.History)recent.Clear();
        settings.Floating = Floating.IsChecked == true;
        Save();
    }

    private void TextUpdated(object sender, TextChangedEventArgs? e)
    {
        bool empty = string.IsNullOrEmpty(Transcript.Text);
        if (empty && pending) ResetPending();
        Empty.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        ClearText.IsEnabled = CopyText.IsEnabled = !empty && phase == 0;
        Transcript.IsReadOnly = phase != 0;
    }

    private void Copy(object sender, RoutedEventArgs e)
    {
        try { Clipboard.SetText(Transcript.Text); Status.Text = "Copied. Press Ctrl + V to paste."; }
        catch (COMException) { Status.Text = "Clipboard busy. Try again in a moment."; }
    }

    private void Clear(object sender, RoutedEventArgs e)
    {
        Transcript.Clear();
        Status.Text = "Transcript cleared.";
    }

    private void SettingsClick(object sender, RoutedEventArgs e)
    {
        if (phase == 0) ChangePage(true);
    }
    private void HomeClick(object sender, RoutedEventArgs e) => ShowHome();

    private void ToggleSettings(object sender, RoutedEventArgs e)
    {
        ChangePage(Preferences.Visibility != Visibility.Visible);
    }

    private void ShowHome() => ChangePage(false);

    private void ChangePage(bool settingsPage)
    {
        if (settingsPage && phase != 0) return;
        var target = settingsPage ? 110d : 0d;
        if (SystemParameters.ClientAreaAnimation && IsVisible)
        {
            var slide = new System.Windows.Media.Animation.DoubleAnimation(target, TimeSpan.FromMilliseconds(205))
            {
                EasingFunction = new System.Windows.Media.Animation.BackEase { Amplitude = .25, EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut }
            };
            ThumbSlide.BeginAnimation(System.Windows.Media.TranslateTransform.XProperty, slide);
        }
        else ThumbSlide.X = target;
        Options.Foreground = (System.Windows.Media.Brush)FindResource(settingsPage ? "Ink" : "Muted");
        HomeTab.Foreground = (System.Windows.Media.Brush)FindResource(settingsPage ? "Muted" : "Ink");
        Home.Visibility = settingsPage ? Visibility.Collapsed : Visibility.Visible;
        Preferences.Visibility = settingsPage ? Visibility.Visible : Visibility.Collapsed;
    }

    internal async Task RenderPreview()
    {
        var root = (FrameworkElement)Content;
        ModelName.Text = Model.All[settings.ModelIndex].Title; LanguageName.Text = languages[settings.Language];
        foreach (string value in new[] { "Ctrl", "Alt", "D" })
            Keys.Children.Add(new Border { Style = (Style)FindResource("Keycap"), Child = new TextBlock { Text = value, FontSize = 13, FontWeight = FontWeights.SemiBold } });
        Hint.Text = Status.Text = "Click where you want to type. CaretVoice won’t press Enter.";
        SetPhase(0);
        Live.IsChecked = true; Noise.IsChecked = false;
        if (Live.IsChecked != true || Noise.IsChecked != false) throw new InvalidOperationException();
        foreach (bool prefs in new[] { false, true })
        {
            ChangePage(prefs);
            root.Measure(new Size(578, 684)); root.Arrange(new Rect(0, 0, 578, 684)); root.UpdateLayout();
            await Task.Delay(260);
            root.UpdateLayout();
            if (prefs && Noise.TranslatePoint(new Point(), Preferences).Y - Live.TranslatePoint(new Point(), Preferences).Y < 60)
                throw new InvalidOperationException("Overlapping settings");
            var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap(578, 684, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
            bmp.Render(root);
            using var file = File.Create(prefs ? "settings.png" : "home.png");
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp)); enc.Save(file);
        }
        WritingClick(this,new RoutedEventArgs());
        root.UpdateLayout();
        Snapshot(root,578,684,"writing.png");
        OpenLibrary(this,new RoutedEventArgs());
        tray.Dispose(); showSignal.Dispose();
    }

    private void OpenPanel()
    {
        ShowHome();
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private void ToggleLocal(object sender, RoutedEventArgs e) => Toggle();
    private void Abort(object sender, RoutedEventArgs e) => CancelJob();
    private void HidePanel(object sender, RoutedEventArgs e) => Hide();
    private void Minimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void DragHeader(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void Exit(object sender, RoutedEventArgs e) => Quit();
    private void Quit()
    {
        closing = true;
        timer.Stop();
        if (registered) UnregisterHotKey(handle, 1);
        job?.Cancel();
        recorder?.Dispose();
        if (phase != 2 && loading.IsCompleted && previewTask.IsCompleted) speech.Dispose();
        tray.Visible = false;
        tray.Dispose();
        showSignal.Dispose();
        Application.Current.Shutdown();
    }
}
