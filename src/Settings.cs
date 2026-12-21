using System;
using System.IO;
using System.Text.Json;

namespace CaretVoice;

internal sealed class Settings
{
    public int Language { get; set; } = 2;
    public int ModelIndex { get; set; } = 1;
    public bool Ultra { get; set; } = true;
    public string Rules { get; set; } = "";
    public bool Terminal { get; set; }
    public bool Identifiers { get; set; }
    public bool Commands { get; set; }
    public bool History { get; set; }
    public string Pair {get;set;}="en+bn";
    internal const int Custom = 27, AllLanguages = 28, EnglishBangla = 29;
    internal string Detection => Language switch
    {
        Custom => Pair,
        AllLanguages => string.Join("+",System.Linq.Enumerable.Where(Languages,x=>x.Length==2)),
        EnglishBangla => "en+bn",
        _ => Languages[Language]
    };
    internal bool Bilingual => Model.IsEnglishBangla(Detection);
    internal bool UsesEnglish => Array.IndexOf(Detection.Split('+'), "en") >= 0;
    internal int SelectedModel => Bilingual ? 0 : Model.Select(Detection, Language >= Custom || Ultra);
    internal string ModelLabel => Bilingual ? "V2 + Zipformer" : !Detection.Contains('+') ? Model.All[SelectedModel].Title :
        (UsesEnglish ? "V2 + " : "") + "Ultra" + (Array.IndexOf(Detection.Split('+'), "bn") >= 0 ? " + Zipformer" : "");
    internal string? Missing(string directory)
    {
        bool Ready(int index) => Library.Complete(Library.Root(directory, Model.All[index]));
        if (UsesEnglish && !Ready(0))
            return "Download Parakeet V2 (English) in Settings → Library first.";
        if (!Ready(SelectedModel) || (Array.IndexOf(Detection.Split('+'), "bn") >= 0 && !Ready(3)))
            return "Model missing. Extract the complete models folder next to CaretVoice.exe.";
        if (Detection.Contains('+') && !File.Exists(Path.Combine(directory, "ggml-base-q5_1.bin")))
            return "Language detector missing. Extract the complete CaretVoice package.";
        return null;
    }
    public int Shortcut { get; set; }
    public bool Floating { get; set; } = true;
    internal bool CanQuickSwitch => Detection is "en" or "bn" || Bilingual;
    internal void SwitchSingleLanguage()
    {
        if (!CanQuickSwitch) return;
        bool toEnglish = Detection != "en";
        Language = Array.IndexOf(Languages, toEnglish ? "en" : "bn");
        ModelIndex = SelectedModel;
    }
    public bool Live { get; set; } = true;
    public bool ReduceNoise { get; set; } = true;
    public bool AutoStop { get; set; }
    public bool Review { get; set; }
    internal static readonly string[] Languages = ["it", "auto", "en", "es", "fr", "de", "pt", "bg", "hr", "cs", "da", "nl", "et", "fi", "el", "hu", "lv", "lt", "mt", "pl", "ro", "ru", "sk", "sl", "sv", "uk", "bn", "custom", "all", "en+bn"];
    internal static readonly string[] Shortcuts = ["Ctrl + Alt + D", "Ctrl + Alt + J", "Ctrl + Shift + F9"];

    private static readonly string PathName = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CaretVoice", "settings.json");

    public static Settings Load()
    {
        try
        {
            var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(PathName));
            if (s != null && s.Language >= 0 && s.Language < Languages.Length &&
                s.ModelIndex >= 0 && s.ModelIndex < Model.All.Length &&
                s.Shortcut >= 0 && s.Shortcut < Shortcuts.Length)
            {
                if (string.IsNullOrEmpty(s.Pair) || !s.Pair.Contains('+') ||
                    !Array.TrueForAll(s.Pair.Split('+'), code => code.Length == 2 && Array.IndexOf(Languages, code) >= 0))
                    s.Pair = "en+bn";
                if (s.Language == Custom && s.Bilingual) s.Language = EnglishBangla;
                return s;
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { }
        return new Settings();
    }

    public bool Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
            string temporary = PathName + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(this));
            File.Move(temporary, PathName, true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }
}
