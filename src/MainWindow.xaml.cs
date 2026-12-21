using System;
using System.Diagnostics;
using System.Linq;
using System.Windows.Automation;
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
    private readonly string[] languages = ["Italian", "Auto-detect · 25 languages", "English", "Spanish", "French", "German", "Portuguese", "Bulgarian", "Croatian", "Czech", "Danish", "Dutch", "Estonian", "Finnish", "Greek", "Hungarian", "Latvian", "Lithuanian", "Maltese", "Polish", "Romanian", "Russian", "Slovak", "Slovenian", "Swedish", "Ukrainian", "Bangla (Bengali)", "Auto · Selected languages", "Auto · All 26 languages", "English + Bangla"];
    private nint handle;
    private bool ready, registered, closing, external, pending, inserting;
    private bool switchRegistered;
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
        ShowLanguage();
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
        pill.SwitchLanguage += SwitchLanguage;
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
        tray.ContextMenuStrip.Items.Add("Switch English / Bangla", null, (_, _) => SwitchLanguage());
        tray.ContextMenuStrip.Items.Add("Quit", null, (_, _) => Quit());
        tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) OpenPanel(); };
        tray.Visible = true;
    }

    private void Configure()
    {
        if (registered) UnregisterHotKey(handle, 1);
        uint key = settings.Shortcut switch { 0 => 0x44, 1 => 0x4A, _ => 0x78 };
        registered = RegisterHotKey(handle, 1, settings.Shortcut == 2 ? 0x4006u : 0x4003u, key);
        if (switchRegistered && !settings.CanQuickSwitch)
        {
            UnregisterHotKey(handle, 2);
            switchRegistered = false;
        }
        if (settings.CanQuickSwitch && !switchRegistered)
            switchRegistered = RegisterHotKey(handle, 2, 0x4003, 0x42);
        SwitchHint.Text = settings.CanQuickSwitch
            ? (switchRegistered ? "Ctrl + Alt + B  ·  English / Bangla" : "Right-click the mic to switch English / Bangla")
            : "";
        SwitchHint.Visibility = settings.CanQuickSwitch ? Visibility.Visible : Visibility.Collapsed;
        Keys.Children.Clear();
        foreach (var part in Settings.Shortcuts[settings.Shortcut].Split(" + "))
            Keys.Children.Add(new Border
            {
                Style = (Style)FindResource("Keycap"),
                Child = new TextBlock { Text = part, FontWeight = FontWeights.SemiBold, FontSize = 13 }
            });
        ShowLanguage();
        ModelName.Text = settings.ModelLabel;
        string info = settings.Review ? "Review mode is on. Use Copy to move your text to another app." :
            "Click where you want to type. CaretVoice won’t press Enter.";
        if (!registered) info = "This shortcut is in use. Choose another one in Settings.";
        if (settings.Missing(models) is string missing) info = missing;
        Status.Text = info;
        Hint.Text = info.StartsWith("Click where") || info.StartsWith("Review mode") ? "" : info;
        if (!pending) Feedback("");
    }

    private void SwitchLanguage()
    {
        if (closing || inserting || pending || phase != 0 || managing || Picker.IsVisible) return;
        if (!settings.CanQuickSwitch) { Feedback("Select EN or BN"); return; }
        settings.SwitchSingleLanguage();
        RefreshModels();
        Save();
        Feedback(settings.Detection == "en" ? "English" : "Bangla");
    }

    private nint HotKey(nint h, int msg, nint w, nint l, ref bool handled)
    {
        if (msg == 0x21 && Record.IsMouseOver && Record.IsEnabled)
        {
            handled = true;
            return 3;
        }
        if (msg == 0x0312 && w == 2)
        {
            handled = true;
            SwitchLanguage();
            return 0;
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
        if (Picker.Visibility==Visibility.Visible || managing || phase == 2 || closing || inserting) return;
        if (phase == 1) { Finish(); return; }
        if (pending) ResetPending();
        if (settings.Missing(models) is string missing)
        {
            OpenPanel();
            Status.Text = missing;
            if (NeedsEnglish) OpenLibrary(this, new RoutedEventArgs());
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
        var hint = "Drag to move · " + Settings.Shortcuts[settings.Shortcut] + " to dictate";
        if (settings.CanQuickSwitch) hint += "\n" + LanguageName.Text + " · Right-click to switch English / Bangla";
        pill.Update(0, text, hint);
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
    private bool NeedsEnglish => settings.UsesEnglish && !Library.Complete(Library.Root(models, Model.All[0]));
    private void RefreshModels()
    {
        switching = true;
        settings.ModelIndex = settings.SelectedModel;
        if(settings.Language==2 || settings.Language>=Settings.Custom){
            var title = NeedsEnglish ? "Download V2 in Library" : settings.Language == 2 ? "Parakeet V2 · English" : settings.ModelLabel;
            EngineList.ItemsSource=new[]{title};
            EngineList.SelectedIndex=0;
            EngineList.IsEnabled=false;
            switching=false;
            return;
        }
        bool bn = settings.ModelIndex == 3;
        bool installed=Library.Complete(Library.Root(models,Model.All[1]));
        if(!bn && !installed)settings.Ultra=true;
        settings.ModelIndex=settings.SelectedModel;
        var normal="Parakeet V3 · 25 languages";
        EngineList.ItemsSource=bn?new[]{"Zipformer · Bangla"}:new[]{installed?normal:"Download "+normal,"Parakeet Ultra · 25 languages"};
        EngineList.SelectedIndex = !bn && settings.Ultra ? 1 : 0;
        EngineList.IsEnabled = !bn;
        switching = false;
    }

    private void EngineChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!ready || switching || EngineList.SelectedIndex < 0 || settings.Language == 2 || settings.SelectedModel == 3 || settings.Language>=Settings.Custom) return;
        if(EngineList.SelectedIndex==0 && !Library.Complete(Library.Root(models,Model.All[1])))
        {
            RefreshModels();
            Dispatcher.InvokeAsync(()=>OpenLibrary(this,new RoutedEventArgs()));
            return;
        }
        settings.Ultra = EngineList.SelectedIndex == 1;
        settings.ModelIndex = settings.SelectedModel;
        Save();
    }

    private readonly System.Collections.Generic.List<CheckBox> choices = new();
    private bool returnToSettings;
    private void ShowLanguage()
    {
        var codes=settings.Detection.Split('+');
        string label = settings.Language == Settings.AllLanguages || settings.Language == Settings.Custom
            ? codes.Length <= 3 ? string.Join(" + ", codes).ToUpperInvariant() : $"{codes.Length} languages"
            : languages[settings.Language];
        LanguageSummary.Text=LanguageName.Text=label;
    }

    private void Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!ready || ShortcutList.SelectedIndex < 0) return;
        settings.Shortcut = ShortcutList.SelectedIndex;
        Save();
    }

    private void ChooseLanguages(object sender,RoutedEventArgs e)
    {
        if(phase!=0 || managing || Picker.IsVisible)return;
        returnToSettings=Preferences.Visibility==Visibility.Visible;
        if(choices.Count==0)
        {
            foreach(var code in Settings.Languages.Where(x=>x.Length==2).OrderBy(x=>x=="en"?0:x=="bn"?1:2).ThenBy(x=>languages[Array.IndexOf(Settings.Languages,x)]))
            {
                var name=languages[Array.IndexOf(Settings.Languages,code)];
                var box=new CheckBox{Tag=code.ToUpperInvariant(),Content=name,Style=(Style)FindResource("Choice"),Height=48,Margin=new Thickness(4),FontSize=14};
                AutomationProperties.SetName(box,name);
                box.Click+=(_,_)=>UpdateSelection();
                choices.Add(box);LanguageChoices.Children.Add(box);
            }
        }
        var current=settings.Detection=="auto"?Settings.Languages[..26]:settings.Detection.Split('+');
        LanguageChoices.Children.Clear();
        foreach(var box in choices.OrderByDescending(b=>current.Contains((string)b.Tag,StringComparer.OrdinalIgnoreCase))) LanguageChoices.Children.Add(box);
        SelectCodes(current);
        Home.Visibility=Preferences.Visibility=Footer.Visibility=Options.Visibility=Brand.Visibility=Visibility.Collapsed;
        BackHeader.Visibility=Picker.Visibility=Visibility.Visible;
        PageTitle.Text="Spoken languages";
        Reveal(Picker);
        if(IsVisible)Search.Focus();
    }

    private void SelectCodes(string[] selected)
    {
        foreach(var b in choices)b.IsChecked=selected.Contains((string)b.Tag,StringComparer.OrdinalIgnoreCase);
        Search.Clear();
        LanguageScroll.ScrollToTop();
        UpdateSelection();
    }
    private void QuickPair(object sender,RoutedEventArgs e)=>SelectCodes(["en","bn"]);
    private void QuickAll(object sender,RoutedEventArgs e)=>SelectCodes(Settings.Languages);
    private void ClearLanguages(object sender,RoutedEventArgs e)=>SelectCodes([]);
    private void FilterLanguages(object sender,TextChangedEventArgs e)
    {
        if(LanguageChoices==null || NoMatches==null)return;
        string term=Search.Text.Trim();
        Placeholder.Visibility=term.Length==0?Visibility.Visible:Visibility.Collapsed;
        foreach(var b in choices)b.Visibility=((string)b.Content).Contains(term,StringComparison.OrdinalIgnoreCase) || ((string)b.Tag).Contains(term,StringComparison.OrdinalIgnoreCase)?Visibility.Visible:Visibility.Collapsed;
        NoMatches.Visibility=choices.Any(b=>b.Visibility==Visibility.Visible)?Visibility.Collapsed:Visibility.Visible;
        LanguageScroll.ScrollToTop();
    }
    private string[] Chosen()=>choices.Where(b=>b.IsChecked==true).Select(b=>((string)b.Tag).ToLowerInvariant()).ToArray();
    private void UpdateSelection()
    {
        var selected=Chosen();
        ConfirmLanguages.IsEnabled=selected.Length>0;
        SelectionInfo.Text=selected.Length switch
        {
            0=>"Select at least one language",
            1=>languages[Array.IndexOf(Settings.Languages,selected[0])],
            2 when Model.IsEnglishBangla(string.Join("+",selected))=>"English + Bangla",
            <=4=>string.Join(" + ",selected).ToUpperInvariant(),
            _=>$"{selected.Length} languages selected"
        };
    }
    private void ApplyLanguages(object sender,RoutedEventArgs e)
    {
        var selected=Chosen();
        if(selected.Length==0 || phase!=0)return;
        int index=Array.IndexOf(Settings.Languages,selected[0]);
        if(selected.Length>1)
        {
            settings.Pair=string.Join("+",selected);
            index=Model.IsEnglishBangla(settings.Pair)?Settings.EnglishBangla:Settings.Custom;
        }
        settings.Language=index;
        RefreshModels();
        Save();
        ChangePage(returnToSettings);
        if(NeedsEnglish)OpenLibrary(this,new RoutedEventArgs());
    }
    private void RecordingClick(object sender,RoutedEventArgs e)=>Section(false);
    private void WritingClick(object sender,RoutedEventArgs e)=>Section(true);
    private void Section(bool writing)
    {
        WritingPanel.Visibility=writing?Visibility.Visible:Visibility.Collapsed;
        ModelCard.Visibility=CaptureCard.Visibility=writing?Visibility.Collapsed:Visibility.Visible;
        var active=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(30,52,49));
        (writing?WritingButton:RecordingTab).Background=active;
        (writing?WritingButton:RecordingTab).Foreground=(System.Windows.Media.Brush)FindResource("Accent");
        (writing?RecordingTab:WritingButton).Background=System.Windows.Media.Brushes.Transparent;
        (writing?RecordingTab:WritingButton).Foreground=(System.Windows.Media.Brush)FindResource("Muted");
        Reveal(writing?WritingPanel:ModelCard);
        if(!writing)Reveal(CaptureCard);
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
    private void Back(object sender,RoutedEventArgs e)=>ChangePage((managing || Picker.Visibility==Visibility.Visible) && returnToSettings);
    private void KeyNavigation(object sender,KeyEventArgs e)
    {
        if(e.Key!=Key.Escape || Home.Visibility==Visibility.Visible || EngineList.IsDropDownOpen || ShortcutList.IsDropDownOpen)return;
        Back(this,e);e.Handled=true;
    }
    private void ShowHome()=>ChangePage(false);

    private void Reveal(FrameworkElement element)
    {
        if(!SystemParameters.ClientAreaAnimation || !IsVisible)return;
        var shift=new System.Windows.Media.TranslateTransform();
        element.RenderTransform=shift;
        var tween=new System.Windows.Media.Animation.DoubleAnimation(8,0,TimeSpan.FromMilliseconds(205))
        {
            EasingFunction=new System.Windows.Media.Animation.CubicEase{EasingMode=System.Windows.Media.Animation.EasingMode.EaseOut},
            FillBehavior=System.Windows.Media.Animation.FillBehavior.Stop
        };
        shift.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty,tween);
        element.BeginAnimation(OpacityProperty,new System.Windows.Media.Animation.DoubleAnimation(.35,1,TimeSpan.FromMilliseconds(155)){FillBehavior=System.Windows.Media.Animation.FillBehavior.Stop});
    }
    private void ChangePage(bool settingsPage)
    {
        if(settingsPage && phase!=0)return;
        if(managing){
            if(download!=null){download.Cancel();return;}
            managing=false;
            LibraryPage.Content=null;
            LibraryPage.Visibility=Visibility.Collapsed;
        }
        Picker.Visibility=Visibility.Collapsed;
        Footer.Visibility=Visibility.Visible;
        PageTitle.Text="Settings";
        BackHeader.Visibility=QuitButton.Visibility=Preferences.Visibility=settingsPage?Visibility.Visible:Visibility.Collapsed;
        Home.Visibility=Options.Visibility=LanguageButton.Visibility=Brand.Visibility=settingsPage?Visibility.Collapsed:Visibility.Visible;
        Reveal(settingsPage?Preferences:Home);
    }

    internal async Task RenderPreview()
    {
        var root = (FrameworkElement)Content;
        pill.CheckLayout();
        ModelName.Text = settings.ModelLabel; ShowLanguage();
        foreach (string value in new[] { "Ctrl", "Alt", "D" })
            Keys.Children.Add(new Border { Style = (Style)FindResource("Keycap"), Child = new TextBlock { Text = value, FontSize = 13, FontWeight = FontWeights.SemiBold } });
        Status.Text = "Click where you want to type. CaretVoice won’t press Enter.";
        SwitchHint.Visibility=settings.CanQuickSwitch?Visibility.Visible:Visibility.Collapsed;
        SwitchHint.Text="Ctrl + Alt + B  ·  English / Bangla";
        SetPhase(0);
        Live.IsChecked = true; Noise.IsChecked = false;
        if (Live.IsChecked != true || Noise.IsChecked != false) throw new InvalidOperationException();
        foreach (bool prefs in new[] { false, true })
        {
            ChangePage(prefs);
            root.Measure(new Size(578, 684)); root.Arrange(new Rect(0, 0, 578, 684)); root.UpdateLayout();
            await Task.Delay(260);
            root.UpdateLayout();
            if (prefs && Noise.TranslatePoint(new Point(), Preferences).Y - Live.TranslatePoint(new Point(), Preferences).Y < 58)
                throw new InvalidOperationException("Overlapping settings");
            var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap(578, 684, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
            bmp.Render(root);
            using var file = File.Create(prefs ? "settings.png" : "home.png");
            var enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
            enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp)); enc.Save(file);
        }
        WritingClick(this,new RoutedEventArgs());
        root.UpdateLayout();
        await Task.Delay(240);
        Snapshot(root,578,684,"writing.png");
        OpenLibrary(this,new RoutedEventArgs());
        root.UpdateLayout();
        Snapshot(root,578,684,"library.png");
        Back(this,new RoutedEventArgs());
        ChooseLanguages(this,new RoutedEventArgs());
        root.UpdateLayout();
        Snapshot(root,578,684,"languages.png");
        if(choices[1].TranslatePoint(new Point(),LanguageChoices).X < 200)throw new InvalidOperationException("Expected two language columns");
        Search.Text="Bangla";
        if(choices.Count(b=>b.Visibility==Visibility.Visible)!=1)throw new InvalidOperationException("Language search failed");
        QuickPair(this,new RoutedEventArgs());
        if(!Chosen().SequenceEqual(new[]{"en","bn"}))throw new InvalidOperationException("Pair selection failed");
        ClearLanguages(this,new RoutedEventArgs());
        if(ConfirmLanguages.IsEnabled)throw new InvalidOperationException("Empty selection enabled");
        Back(this,new RoutedEventArgs());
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
        download?.Cancel();
        closing = true;
        timer.Stop();
        if (registered) UnregisterHotKey(handle, 1);
        if (switchRegistered) UnregisterHotKey(handle, 2);
        job?.Cancel();
        recorder?.Dispose();
        if (phase != 2 && loading.IsCompleted && previewTask.IsCompleted) speech.Dispose();
        tray.Visible = false;
        tray.Dispose();
        showSignal.Dispose();
        Application.Current.Shutdown();
    }
}
